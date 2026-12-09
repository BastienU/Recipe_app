using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Data;
using RecipeApp.Api.Filters;
using RecipeApp.Api.Services;
using RecipeApp.Domain.Entities;
using RecipeApp.Shared.Ingredients;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Shopping;
using RecipeApp.Shared.Stock;

namespace RecipeApp.Api.Endpoints;

public static class ShoppingEndpoints
{
	private const int MaxLabelLength = 100;
	private const int SuggestionDays = 30;
	private const int MaxSuggestions = 15;

	/// <summary>
	/// Maps the shopping list routes of a household, restricted to its members.
	/// </summary>
	public static void MapShoppingEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/households/{householdId:int}/shopping")
			.RequireAuthorization()
			.AddEndpointFilter<HouseholdMemberFilter>();
		group.MapGet("/", GetList);
		group.MapPost("/", AddItem);
		group.MapPost("/batch", AddItems);
		group.MapPut("/{itemId:int}", SetChecked);
		group.MapPut("/{itemId:int}/ingredient", LinkIngredient);
		group.MapDelete("/checked", DeleteChecked);
		group.MapDelete("/{itemId:int}", DeleteItem);
	}

	/// <summary>
	/// Returns the list (lines to buy first, by category) and the ingredients used in the last
	/// days that are no longer in stock nor on the list.
	/// </summary>
	private static async Task<IResult> GetList(int householdId, string? culture, AppDbContext db, IngredientCatalog catalog)
	{
		var ingredients = (await catalog.GetAllAsync(IngredientCatalog.NormalizeCulture(culture))).ToDictionary(i => i.Id);
		var items = await db.ShoppingItems.Where(s => s.HouseholdId == householdId).ToListAsync();
		var itemDtos = items
			.Select(s => ToDto(s, ingredients))
			.OrderBy(s => s.IsChecked)
			.ThenBy(s => s.Category ?? "~")
			.ThenBy(s => s.Label)
			.ToList();

		var since = DateTime.UtcNow.AddDays(-SuggestionDays);
		var recentlyUsed = await db.ConsumptionLogs
			.Where(c => c.HouseholdId == householdId && c.ConsumedAt >= since)
			.GroupBy(c => c.IngredientId)
			.Select(g => new { IngredientId = g.Key, LastUsed = g.Max(c => c.ConsumedAt) })
			.ToListAsync();
		var inStock = await db.StockItems
			.Where(s => s.HouseholdId == householdId)
			.Select(s => s.IngredientId)
			.Distinct()
			.ToListAsync();
		var onList = items.Where(s => !s.IsChecked && s.IngredientId != null).Select(s => s.IngredientId!.Value).ToHashSet();

		var suggestions = recentlyUsed
			.Where(u => !inStock.Contains(u.IngredientId) && !onList.Contains(u.IngredientId) && ingredients.ContainsKey(u.IngredientId))
			.Where(u => !ingredients[u.IngredientId].IsPantryStaple)
			.OrderByDescending(u => u.LastUsed)
			.Take(MaxSuggestions)
			.Select(u => new ShoppingSuggestionDto(ingredients[u.IngredientId], u.LastUsed))
			.ToList();

		return Results.Ok(new ShoppingListDto(itemDtos, suggestions));
	}

	/// <summary>
	/// Adds an ingredient (once: an ingredient already to buy is not added twice) or a free label.
	/// </summary>
	private static async Task<IResult> AddItem(int householdId, AddShoppingItemRequest request, string? culture, AppDbContext db, IngredientCatalog catalog)
	{
		var ingredients = (await catalog.GetAllAsync(IngredientCatalog.NormalizeCulture(culture))).ToDictionary(i => i.Id);
		ShoppingItem item;
		if (request.IngredientId is not null)
		{
			if (!ingredients.TryGetValue(request.IngredientId.Value, out var ingredient))
				return Results.ValidationProblem(new Dictionary<string, string[]> { ["IngredientId"] = ["Unknown ingredient."] });

			var existing = await db.ShoppingItems.FirstOrDefaultAsync(s => s.HouseholdId == householdId && s.IngredientId == ingredient.Id && !s.IsChecked);
			if (existing is not null)
				return Results.Ok(ToDto(existing, ingredients));
			item = new ShoppingItem { HouseholdId = householdId, IngredientId = ingredient.Id, Label = ingredient.Name };
		}
		else
		{
			var label = request.Label?.Trim() ?? "";
			if (label.Length == 0 || label.Length > MaxLabelLength)
				return Results.ValidationProblem(new Dictionary<string, string[]> { ["Label"] = [$"The label must be 1 to {MaxLabelLength} characters long."] });
			item = new ShoppingItem { HouseholdId = householdId, Label = label };
		}

		db.ShoppingItems.Add(item);
		await db.SaveChangesAsync();
		return Results.Created($"/api/households/{householdId}/shopping/{item.Id}", ToDto(item, ingredients));
	}

	/// <summary>
	/// Adds several ingredients at once (the missing ones of a recipe), skipping those already to buy.
	/// Returns how many were added.
	/// </summary>
	private static async Task<IResult> AddItems(int householdId, AddShoppingItemsRequest request, string? culture, AppDbContext db, IngredientCatalog catalog)
	{
		var ingredients = (await catalog.GetAllAsync(IngredientCatalog.NormalizeCulture(culture))).ToDictionary(i => i.Id);
		var alreadyListed = (await db.ShoppingItems
			.Where(s => s.HouseholdId == householdId && !s.IsChecked && s.IngredientId != null)
			.Select(s => s.IngredientId!.Value)
			.ToListAsync())
			.ToHashSet();

		var added = 0;
		foreach (var id in (request.IngredientIds ?? []).Distinct())
		{
			if (!ingredients.TryGetValue(id, out var ingredient) || alreadyListed.Contains(id))
				continue;
			db.ShoppingItems.Add(new ShoppingItem { HouseholdId = householdId, IngredientId = id, Label = ingredient.Name });
			added++;
		}

		await db.SaveChangesAsync();
		return Results.Ok(added);
	}

	/// <summary>
	/// Ticks or unticks a line. Ticking an ingredient as bought puts a usual quantity of it in the
	/// stock, at its usual place, for the user to correct; unticking takes that batch back out.
	/// </summary>
	private static async Task<IResult> SetChecked(int householdId, int itemId, SetShoppingItemCheckedRequest request, string? culture, AppDbContext db, IngredientCatalog catalog)
	{
		var item = await db.ShoppingItems
			.Include(s => s.AddedStockItem)
			.FirstOrDefaultAsync(s => s.Id == itemId && s.HouseholdId == householdId);
		if (item is null)
			return Results.NotFound();

		item.IsChecked = request.IsChecked;
		StockItemDto? added = null;
		if (request.IsChecked && item.IngredientId is not null && item.AddedStockItemId is null)
		{
			var ingredients = (await catalog.GetAllAsync(IngredientCatalog.NormalizeCulture(culture))).ToDictionary(i => i.Id);
			if (ingredients.TryGetValue(item.IngredientId.Value, out var ingredient))
			{
				var lot = new StockItem
				{
					HouseholdId = householdId,
					IngredientId = ingredient.Id,
					Quantity = StockDefaults.DefaultQuantity(ingredient.BaseUnit, ingredient.UnitWeightGrams),
					Location = Enum.Parse<StorageLocation>(StockDefaults.DefaultLocation(ingredient.Category))
				};
				item.AddedStockItem = lot;
				db.StockItems.Add(lot);
				await db.SaveChangesAsync();
				added = new StockItemDto(lot.Id, ingredient, lot.Quantity, null, null, lot.Location.ToString(), lot.AddedAt);
			}
		}
		else if (!request.IsChecked && item.AddedStockItem is not null)
		{
			db.StockItems.Remove(item.AddedStockItem);
			item.AddedStockItemId = null;
		}

		await db.SaveChangesAsync();
		return Results.Ok(new ShoppingCheckResultDto(added));
	}

	/// <summary>
	/// Ties a free text line ("crème chocolat la laitière") to an ingredient of the reference chosen
	/// by the user, so that ticking it can put it in the stock. The typed text is kept.
	/// </summary>
	private static async Task<IResult> LinkIngredient(int householdId, int itemId, LinkShoppingItemRequest request, AppDbContext db)
	{
		var item = await db.ShoppingItems.FirstOrDefaultAsync(s => s.Id == itemId && s.HouseholdId == householdId);
		if (item is null)
			return Results.NotFound();
		if (!await db.Ingredients.AnyAsync(i => i.Id == request.IngredientId))
			return Results.ValidationProblem(new Dictionary<string, string[]> { ["IngredientId"] = ["Unknown ingredient."] });

		item.IngredientId = request.IngredientId;
		await db.SaveChangesAsync();
		return Results.NoContent();
	}

	/// <summary>
	/// Removes every ticked line (shopping done).
	/// </summary>
	private static async Task<IResult> DeleteChecked(int householdId, AppDbContext db)
	{
		await db.ShoppingItems.Where(s => s.HouseholdId == householdId && s.IsChecked).ExecuteDeleteAsync();
		return Results.NoContent();
	}

	/// <summary>
	/// Removes one line.
	/// </summary>
	private static async Task<IResult> DeleteItem(int householdId, int itemId, AppDbContext db)
	{
		var deleted = await db.ShoppingItems.Where(s => s.Id == itemId && s.HouseholdId == householdId).ExecuteDeleteAsync();
		return deleted == 0 ? Results.NotFound() : Results.NoContent();
	}

	/// <summary>
	/// Builds the DTO. The label stays as written, so that a precision typed by the user
	/// ("la laitière") isn't lost when the line is tied to an ingredient.
	/// </summary>
	private static ShoppingItemDto ToDto(ShoppingItem item, Dictionary<int, IngredientDto> ingredients)
	{
		IngredientDto? ingredient = null;
		if (item.IngredientId is not null)
			ingredients.TryGetValue(item.IngredientId.Value, out ingredient);
		return new ShoppingItemDto(item.Id, item.IngredientId, item.Label, ingredient?.Category, item.IsChecked);
	}
}
