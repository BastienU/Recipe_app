using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Data;
using RecipeApp.Domain.Entities;
using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Stock;
using RecipeApp.Shared.Units;

namespace RecipeApp.Api.Services;

/// <summary>
/// Compares a recipe with a household's stock, and takes cooked quantities out of the stock.
/// An ingredient's kinds count for it (spaghetti for pasta), converted through grams when needed.
/// </summary>
public class StockConsumer(AppDbContext db, IngredientCatalog catalog)
{
	// Below this, a batch is considered empty and removed (rounding leftovers)
	private const decimal EmptyThreshold = 0.01m;

	/// <summary>
	/// Lists the recipe's ingredients (staples excepted) with the quantity needed for the given
	/// number of people and the quantity the household has.
	/// </summary>
	public async Task<List<CookLineDto>> PreviewAsync(int householdId, Recipe recipe, int servings, string culture)
	{
		var ingredients = (await catalog.GetAllAsync(culture)).ToDictionary(i => i.Id);
		var lots = await db.StockItems.Where(s => s.HouseholdId == householdId).ToListAsync();
		var factor = (decimal)servings / recipe.Servings;

		var lines = new List<CookLineDto>();
		foreach (var need in recipe.Ingredients)
		{
			if (!ingredients.TryGetValue(need.IngredientId, out var ingredient) || ingredient.IsPantryStaple)
				continue;

			var needed = UnitConverter.RoundForIngredient(need.Quantity * factor, ingredient.BaseUnit, ingredient.WholeOnly);
			var inStock = 0m;
			foreach (var lot in lots)
			{
				if (!IsKindOf(lot.IngredientId, ingredient.Id, ingredients))
					continue;
				var from = ingredients[lot.IngredientId];
				// Units that can't be compared: being in stock is taken as enough
				inStock += UnitConverter.ConvertBetween(lot.Quantity, from.BaseUnit, from.UnitWeightGrams, ingredient.BaseUnit, ingredient.UnitWeightGrams)
					?? Math.Max(needed, 1);
			}

			lines.Add(new CookLineDto(ingredient, Math.Round(needed, 2), Math.Round(inStock, 2), need.IsOptional, need.Quantity == 0));
		}
		return lines.OrderBy(l => l.IsOptional).ThenBy(l => l.Ingredient.Name).ToList();
	}

	/// <summary>
	/// Takes the quantities out of the household's stock, batches expiring first, then the oldest.
	/// Empty batches are removed. Every quantity taken is written to the consumption log.
	/// What the stock doesn't cover is simply ignored.
	/// </summary>
	public async Task<ConsumeResultDto> ConsumeAsync(int householdId, IEnumerable<ConsumeItem> items)
	{
		var ingredients = (await catalog.GetAllAsync("fr")).ToDictionary(i => i.Id);
		var lots = await db.StockItems
			.Where(s => s.HouseholdId == householdId)
			.OrderBy(s => s.ExpiryDate == null)
			.ThenBy(s => s.ExpiryDate)
			.ThenBy(s => s.AddedAt)
			.ToListAsync();

		var touched = new HashSet<int>();
		var removed = 0;
		foreach (var item in items.Where(i => i.Quantity > 0))
		{
			if (!ingredients.TryGetValue(item.IngredientId, out var target))
				continue;

			var remaining = item.Quantity;
			foreach (var lot in lots.Where(l => l.Quantity > 0 && IsKindOf(l.IngredientId, target.Id, ingredients)))
			{
				if (remaining <= 0)
					break;

				var from = ingredients[lot.IngredientId];
				var available = UnitConverter.ConvertBetween(lot.Quantity, from.BaseUnit, from.UnitWeightGrams, target.BaseUnit, target.UnitWeightGrams);
				if (available is null)
					continue;

				var taken = Math.Min(remaining, available.Value);
				var takenFromLot = UnitConverter.ConvertBetween(taken, target.BaseUnit, target.UnitWeightGrams, from.BaseUnit, from.UnitWeightGrams)!.Value;
				remaining -= taken;
				lot.Quantity = Math.Round(lot.Quantity - takenFromLot, 2);
				touched.Add(lot.Id);
				db.ConsumptionLogs.Add(new ConsumptionLog { HouseholdId = householdId, IngredientId = lot.IngredientId, Quantity = Math.Round(takenFromLot, 2), Variant = lot.Variant });

				if (lot.Quantity < EmptyThreshold)
				{
					db.StockItems.Remove(lot);
					removed++;
				}
			}
		}

		await db.SaveChangesAsync();
		return new ConsumeResultDto(touched.Count - removed, removed);
	}

	/// <summary>
	/// Writes a quantity taken out of the stock by hand (batch deleted or reduced) to the log.
	/// The caller saves the changes.
	/// </summary>
	public void Log(int householdId, int ingredientId, decimal quantity, string? variant)
	{
		if (quantity > 0)
			db.ConsumptionLogs.Add(new ConsumptionLog { HouseholdId = householdId, IngredientId = ingredientId, Quantity = Math.Round(quantity, 2), Variant = variant });
	}

	/// <summary>
	/// True when the stock ingredient is the wanted one or one of its kinds.
	/// </summary>
	private static bool IsKindOf(int stockIngredientId, int wantedId, Dictionary<int, IngredientDto> ingredients)
	{
		return stockIngredientId == wantedId
			|| (ingredients.TryGetValue(stockIngredientId, out var stockIngredient) && stockIngredient.ParentId == wantedId);
	}
}
