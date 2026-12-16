using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Data;
using RecipeApp.Api.Filters;
using RecipeApp.Api.Services;
using RecipeApp.Api.Validation;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Recipes;
using RecipeApp.Shared.Stock;
using RecipeApp.Shared.Text;
using RecipeApp.Shared.Units;

namespace RecipeApp.Api.Endpoints;

public static class StockEndpoints
{
	private const decimal MaxQuantity = 1_000_000;
	private const int MaxBatchItems = 100;

	// A request once checked, its amounts converted to the ingredient's base unit
	private record CheckedStockItem(Ingredient Ingredient, decimal Quantity, decimal? PackageSize, StorageLocation Location);

	/// <summary>
	/// Maps the stock routes of a household, restricted to its members.
	/// </summary>
	public static void MapStockEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/households/{householdId:int}/stock")
			.RequireAuthorization()
			.AddEndpointFilter<HouseholdMemberFilter>();
		group.MapGet("/", GetStock);
		group.MapPost("/", AddItem);
		group.MapPost("/batch", AddItems);
		group.MapPut("/{itemId:int}", UpdateItem);
		group.MapDelete("/{itemId:int}", DeleteItem);
		group.MapPost("/consume", Consume);

		app.MapGet("/api/households/{householdId:int}/cooking/{recipeId:int}", GetCookingPreview)
			.RequireAuthorization()
			.AddEndpointFilter<HouseholdMemberFilter>();
	}

	/// <summary>
	/// Returns the household's batches, the ones expiring first on top.
	/// </summary>
	private static async Task<IResult> GetStock(int householdId, string? culture, AppDbContext db)
	{
		var language = IngredientCatalog.NormalizeCulture(culture);
		var items = await db.StockItems
			.AsNoTracking()
			.Where(s => s.HouseholdId == householdId)
			.Include(s => s.Ingredient).ThenInclude(i => i.Translations)
			.ToListAsync();

		var dtos = items
			.Select(s => ToDto(s, language))
			.OrderBy(s => s.ExpiryDate is null)
			.ThenBy(s => s.ExpiryDate)
			.ThenBy(s => s.Ingredient.Name)
			.ToList();
		return Results.Ok(dtos);
	}

	/// <summary>
	/// Adds a batch to the household's stock.
	/// </summary>
	private static async Task<IResult> AddItem(int householdId, SaveStockItemRequest request, string? culture, AppDbContext db)
	{
		var (errors, values) = await ValidateAsync(request, db);
		if (values is null)
			return Results.ValidationProblem(errors);

		var item = new StockItem { HouseholdId = householdId };
		Apply(item, request, values);
		db.StockItems.Add(item);
		await db.SaveChangesAsync();

		var dto = ToDto(item, IngredientCatalog.NormalizeCulture(culture));
		return Results.Created($"/api/households/{householdId}/stock/{item.Id}", dto);
	}

	/// <summary>
	/// Adds several batches at once (quick entry). Nothing is added when one of them is invalid;
	/// errors are keyed by position ("2.Unit").
	/// </summary>
	private static async Task<IResult> AddItems(int householdId, AddStockItemsRequest request, string? culture, AppDbContext db)
	{
		var requests = request.Items ?? [];
		if (requests.Count == 0 || requests.Count > MaxBatchItems)
			return RequestChecks.Invalid("Items", $"Send 1 to {MaxBatchItems} items.");

		var ids = requests.Select(r => r.IngredientId).Distinct().ToList();
		var ingredients = await db.Ingredients
			.Include(i => i.Translations)
			.Where(i => ids.Contains(i.Id))
			.ToDictionaryAsync(i => i.Id);

		var errors = new Dictionary<string, string[]>();
		var items = new List<StockItem>();
		for (var index = 0; index < requests.Count; index++)
		{
			var itemRequest = requests[index];
			var (itemErrors, values) = Validate(itemRequest, ingredients.GetValueOrDefault(itemRequest.IngredientId));
			foreach (var (field, messages) in itemErrors)
				errors[$"{index}.{field}"] = messages;
			if (values is null)
				continue;

			var item = new StockItem { HouseholdId = householdId };
			Apply(item, itemRequest, values);
			items.Add(item);
		}
		if (errors.Count > 0)
			return Results.ValidationProblem(errors);

		db.StockItems.AddRange(items);
		await db.SaveChangesAsync();

		var language = IngredientCatalog.NormalizeCulture(culture);
		return Results.Ok(items.Select(item => ToDto(item, language)).ToList());
	}

	/// <summary>
	/// Changes a batch (quantity left, expiry date, place...).
	/// </summary>
	private static async Task<IResult> UpdateItem(int householdId, int itemId, SaveStockItemRequest request, string? culture, AppDbContext db, StockConsumer consumer)
	{
		var item = await db.StockItems.FirstOrDefaultAsync(s => s.Id == itemId && s.HouseholdId == householdId);
		if (item is null)
			return Results.NotFound();

		var (errors, values) = await ValidateAsync(request, db);
		if (values is null)
			return Results.ValidationProblem(errors);

		// A smaller quantity of the same ingredient means some was used
		if (item.IngredientId == values.Ingredient.Id && values.Quantity < item.Quantity)
			consumer.Log(householdId, item.IngredientId, item.Quantity - values.Quantity, item.Variant);

		Apply(item, request, values);
		await db.SaveChangesAsync();

		return Results.Ok(ToDto(item, IngredientCatalog.NormalizeCulture(culture)));
	}

	/// <summary>
	/// Removes a batch (eaten, thrown away...) and logs it as used.
	/// </summary>
	private static async Task<IResult> DeleteItem(int householdId, int itemId, AppDbContext db, StockConsumer consumer)
	{
		var item = await db.StockItems.FirstOrDefaultAsync(s => s.Id == itemId && s.HouseholdId == householdId);
		if (item is null)
			return Results.NotFound();

		consumer.Log(householdId, item.IngredientId, item.Quantity, item.Variant);
		db.StockItems.Remove(item);
		await db.SaveChangesAsync();
		return Results.NoContent();
	}

	/// <summary>
	/// Takes the quantities used by a cooked recipe out of the stock.
	/// </summary>
	private static async Task<IResult> Consume(int householdId, ConsumeRequest request, StockConsumer consumer)
	{
		return Results.Ok(await consumer.ConsumeAsync(householdId, request.Items ?? []));
	}

	/// <summary>
	/// Compares a recipe, for the given number of people, with the household's stock.
	/// </summary>
	private static async Task<IResult> GetCookingPreview(int householdId, int recipeId, int? servings, string? culture, AppDbContext db, StockConsumer consumer)
	{
		var recipe = await db.Recipes.AsNoTracking().Include(r => r.Ingredients).FirstOrDefaultAsync(r => r.Id == recipeId);
		if (recipe is null)
			return Results.NotFound();

		var people = RecipeLimits.ValidServings(servings) ?? recipe.Servings;
		return Results.Ok(await consumer.PreviewAsync(householdId, recipe, people, IngredientCatalog.NormalizeCulture(culture)));
	}

	/// <summary>
	/// Checks the request and converts the typed quantity (or package size) to the ingredient's base unit.
	/// </summary>
	private static async Task<(Dictionary<string, string[]> Errors, CheckedStockItem? Values)> ValidateAsync(SaveStockItemRequest request, AppDbContext db)
	{
		var ingredient = await db.Ingredients
			.Include(i => i.Translations)
			.FirstOrDefaultAsync(i => i.Id == request.IngredientId);
		return Validate(request, ingredient);
	}

	/// <summary>
	/// Checks the request against its already loaded ingredient (null when unknown) and converts the amounts.
	/// Values is null when there are errors.
	/// </summary>
	private static (Dictionary<string, string[]> Errors, CheckedStockItem? Values) Validate(SaveStockItemRequest request, Ingredient? ingredient)
	{
		var errors = new Dictionary<string, string[]>();
		if (ingredient is null)
			errors["IngredientId"] = ["Unknown ingredient."];

		if (!RequestChecks.TryParseEnum<StorageLocation>(request.Location, out var location))
			errors["Location"] = ["Unknown location."];

		decimal quantity = 0;
		decimal? packageSize = null;
		if (request.Quantity <= 0 || request.Quantity > MaxQuantity || request.PackageSize <= 0 || request.PackageSize > MaxQuantity)
			errors["Quantity"] = ["The quantity must be positive."];
		else if (ingredient is not null)
		{
			// With packages, the unit applies to one package and the quantity is their number
			var typedAmount = request.PackageSize ?? request.Quantity;
			var converted = UnitConverter.ToBase(typedAmount, request.Unit, ingredient.BaseUnit.ToString(), ingredient.UnitWeightGrams);
			if (converted is null)
				errors["Unit"] = ["This unit doesn't fit the ingredient."];
			else if (converted <= 0)
				errors["Quantity"] = ["The quantity is too small."];
			else if (request.PackageSize is null)
				quantity = converted.Value;
			else
			{
				packageSize = converted.Value;
				quantity = Math.Round(converted.Value * request.Quantity, 2);
			}
		}

		return (errors, errors.Count == 0 ? new CheckedStockItem(ingredient!, quantity, packageSize, location) : null);
	}

	/// <summary>
	/// Copies the checked values, and the request's other fields, into the batch.
	/// </summary>
	private static void Apply(StockItem item, SaveStockItemRequest request, CheckedStockItem values)
	{
		item.IngredientId = values.Ingredient.Id;
		item.Ingredient = values.Ingredient;
		item.Quantity = values.Quantity;
		item.PackageSize = values.PackageSize;
		item.ExpiryDate = request.ExpiryDate;
		item.Location = values.Location;
		item.Variant = VariantExtractor.Clean(request.Variant);
		item.DisplayUnit = request.Unit.ToString();
	}

	/// <summary>
	/// Builds the DTO; the ingredient and its translations must be loaded.
	/// </summary>
	private static StockItemDto ToDto(StockItem item, string culture)
	{
		return new StockItemDto(
			item.Id,
			IngredientCatalog.ToDto(item.Ingredient, culture)!,
			item.Quantity,
			item.PackageSize,
			item.ExpiryDate,
			item.Location.ToString(),
			item.AddedAt,
			item.Variant,
			item.DisplayUnit);
	}
}
