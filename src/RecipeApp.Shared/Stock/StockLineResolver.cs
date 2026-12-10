using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Units;

namespace RecipeApp.Shared.Stock;

// Amount proposed for a product of a quick entry, in a unit that fits the ingredient.
// PackageCount set: PackageCount packages of Quantity each. Guessed: the amount wasn't (fully) typed, to be checked.
public record StockLineDraft(decimal? PackageCount, decimal Quantity, InputUnit Unit, bool Guessed);

public static class StockLineResolver
{
	/// <summary>
	/// Turns the amount read from a line into one the stock accepts for this ingredient.
	/// What's missing or doesn't fit is filled with a usual purchase and marked as guessed.
	/// </summary>
	public static StockLineDraft Resolve(ParsedStockLine line, IngredientDto ingredient)
	{
		var allowed = UnitConverter.AllowedUnits(ingredient.BaseUnit, ingredient.UnitWeightGrams);
		var unitFits = line.Unit is not null && allowed.Contains(line.Unit.Value);

		if (line.PackageCount > 0)
		{
			if (line.PackageSize > 0 && unitFits)
				return new StockLineDraft(line.PackageCount, line.PackageSize.Value, line.Unit!.Value, false);
			return UsualPackages(line.PackageCount.Value, ingredient);
		}

		if (line.Quantity > 0)
		{
			if (unitFits)
				return new StockLineDraft(null, line.Quantity.Value, line.Unit!.Value, false);
			if (line.Unit is null && allowed.Contains(InputUnit.Piece))
				return new StockLineDraft(null, line.Quantity.Value, InputUnit.Piece, false);
			// "2 farine": two usual packages rather than 2 g
			if (line.Unit is null && line.Quantity == Math.Floor(line.Quantity.Value))
				return UsualPackages(line.Quantity.Value, ingredient);
		}

		return Usual(ingredient) with { Guessed = true };
	}

	/// <summary>
	/// One usual purchase: one piece when it can be counted, else its default weight or volume.
	/// </summary>
	public static StockLineDraft Usual(IngredientDto ingredient)
	{
		var allowed = UnitConverter.AllowedUnits(ingredient.BaseUnit, ingredient.UnitWeightGrams);
		if (allowed.Contains(InputUnit.Piece))
			return new StockLineDraft(null, 1, InputUnit.Piece, false);

		var amount = StockDefaults.DefaultQuantity(ingredient.BaseUnit, ingredient.UnitWeightGrams);
		return ingredient.BaseUnit == "Milliliter"
			? new StockLineDraft(null, amount / 1000, InputUnit.Liter, false)
			: new StockLineDraft(null, amount, InputUnit.Gram, false);
	}

	/// <summary>
	/// Several packages of the usual size, the size being guessed.
	/// </summary>
	private static StockLineDraft UsualPackages(decimal count, IngredientDto ingredient)
	{
		var usual = Usual(ingredient);
		if (usual.Unit == InputUnit.Piece)
			return new StockLineDraft(null, count, InputUnit.Piece, true);
		return new StockLineDraft(count, usual.Quantity, usual.Unit, true);
	}

	/// <summary>
	/// The request sent to the API for this draft.
	/// </summary>
	public static SaveStockItemRequest ToRequest(StockLineDraft draft, int ingredientId, string location, string? variant)
	{
		return draft.PackageCount is null
			? new SaveStockItemRequest(ingredientId, draft.Quantity, draft.Unit, null, null, location, variant)
			: new SaveStockItemRequest(ingredientId, draft.PackageCount.Value, draft.Unit, draft.Quantity, null, location, variant);
	}
}
