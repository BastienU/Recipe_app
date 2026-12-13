using System.Globalization;

namespace RecipeApp.Shared.Units;

// Units a quantity can be typed in, converted to the ingredient's base unit before storage.
// New values go at the end: they are sent as numbers in JSON.
public enum InputUnit
{
	Gram,
	Kilogram,
	Milliliter,
	Centiliter,
	Liter,
	Piece,
	Tablespoon,
	Teaspoon,
	Pinch
}

public static class UnitConverter
{
	/// <summary>
	/// Units that make sense for an ingredient: those of its base unit, plus pieces and grams
	/// when the weight of one piece is known ("3 pommes de terre" or "450 g").
	/// </summary>
	public static List<InputUnit> AllowedUnits(string baseUnit, decimal? unitWeightGrams)
	{
		return baseUnit switch
		{
			"Gram" => unitWeightGrams is null ? [InputUnit.Gram, InputUnit.Kilogram] : [InputUnit.Gram, InputUnit.Kilogram, InputUnit.Piece],
			"Milliliter" => [InputUnit.Milliliter, InputUnit.Centiliter, InputUnit.Liter],
			"Piece" => unitWeightGrams is null ? [InputUnit.Piece] : [InputUnit.Piece, InputUnit.Gram, InputUnit.Kilogram],
			_ => []
		};
	}

	/// <summary>
	/// The unit proposed first when typing a quantity of this ingredient.
	/// </summary>
	public static InputUnit DefaultUnit(string baseUnit)
	{
		return baseUnit switch
		{
			"Milliliter" => InputUnit.Milliliter,
			"Piece" => InputUnit.Piece,
			_ => InputUnit.Gram
		};
	}

	/// <summary>
	/// Units offered in a recipe: those of the stock, plus spoons (and pinches for solids).
	/// </summary>
	public static List<InputUnit> AllowedRecipeUnits(string baseUnit, decimal? unitWeightGrams)
	{
		var units = AllowedUnits(baseUnit, unitWeightGrams);
		if (baseUnit == "Gram")
			units.AddRange([InputUnit.Tablespoon, InputUnit.Teaspoon, InputUnit.Pinch]);
		else if (baseUnit == "Milliliter")
			units.AddRange([InputUnit.Tablespoon, InputUnit.Teaspoon]);
		return units;
	}

	/// <summary>
	/// Converts a typed quantity to the ingredient's base unit, rounded to 2 decimals.
	/// Spoons are approximations (1 tablespoon = 15 g or 15 ml, whatever the ingredient).
	/// Returns null when the unit doesn't fit the ingredient (litres of flour).
	/// </summary>
	public static decimal? ToBase(decimal quantity, InputUnit unit, string baseUnit, decimal? unitWeightGrams)
	{
		if (!AllowedRecipeUnits(baseUnit, unitWeightGrams).Contains(unit))
			return null;

		decimal value;
		if (baseUnit == "Gram" && unit == InputUnit.Piece)
			value = quantity * unitWeightGrams!.Value;
		else if (baseUnit == "Piece" && unit != InputUnit.Piece)
			value = quantity * Factor(unit) / unitWeightGrams!.Value;
		else
			value = quantity * Factor(unit);

		return Math.Round(value, 2);
	}

	/// <summary>
	/// Converts a quantity stored in base unit back to the unit chosen by the recipe author.
	/// </summary>
	public static decimal FromBase(decimal quantity, InputUnit unit, string baseUnit, decimal? unitWeightGrams)
	{
		if (baseUnit == "Gram" && unit == InputUnit.Piece && unitWeightGrams > 0)
			return quantity / unitWeightGrams.Value;
		if (baseUnit == "Piece" && unit != InputUnit.Piece && unitWeightGrams > 0)
			return quantity * unitWeightGrams.Value / Factor(unit);
		return quantity / Factor(unit);
	}

	/// <summary>
	/// Grams or millilitres in one unit (pieces count as 1).
	/// </summary>
	private static decimal Factor(InputUnit unit)
	{
		return unit switch
		{
			InputUnit.Kilogram => 1000,
			InputUnit.Centiliter => 10,
			InputUnit.Liter => 1000,
			InputUnit.Tablespoon => 15,
			InputUnit.Teaspoon => 5,
			InputUnit.Pinch => 0.5m,
			_ => 1
		};
	}

	/// <summary>
	/// Drops the zeros the database adds after the decimal point, so an input shows "2" and not "2.00"
	/// (a real fraction such as 1.5 is kept).
	/// </summary>
	public static decimal Trim(decimal value)
	{
		return value / 1.0000000000000000000000000000m;
	}

	/// <summary>
	/// Formats a quantity stored in base unit: "250 g", "1,5 kg", "75 ml", "2 L", "6".
	/// </summary>
	public static string Format(decimal quantity, string baseUnit, string culture)
	{
		var format = CultureInfo.GetCultureInfo(culture == "en" ? "en-US" : "fr-FR");
		return baseUnit switch
		{
			"Gram" when quantity >= 1000 => (quantity / 1000).ToString("0.##", format) + " kg",
			"Gram" => quantity.ToString("0.##", format) + " g",
			"Milliliter" when quantity >= 1000 => (quantity / 1000).ToString("0.##", format) + " L",
			"Milliliter" => quantity.ToString("0.##", format) + " ml",
			_ => quantity.ToString("0.##", format)
		};
	}

	/// <summary>
	/// Formats a stock batch: "3 × 100 g" for whole packages, "1 × 500 g + 200 g" when one is opened,
	/// "200 g (sur 500 g)" for a single opened package, or the plain quantity without packages.
	/// </summary>
	public static string FormatStock(decimal quantity, decimal? packageSize, string baseUnit, string culture)
	{
		if (packageSize is null || packageSize <= 0)
			return Format(quantity, baseUnit, culture);

		var size = Format(packageSize.Value, baseUnit, culture);
		var fullPackages = Math.Floor(quantity / packageSize.Value);
		var rest = quantity - fullPackages * packageSize.Value;
		if (rest == 0)
			return $"{fullPackages:0} × {size}";
		if (fullPackages == 0)
			return $"{Format(rest, baseUnit, culture)} ({(culture == "en" ? "of" : "sur")} {size})";
		return $"{fullPackages:0} × {size} + {Format(rest, baseUnit, culture)}";
	}

	/// <summary>
	/// Converts a quantity of one ingredient into the base unit of another (a kind of it),
	/// through grams when needed. Null when it can't be done (millilitres, unknown piece weight).
	/// </summary>
	public static decimal? ConvertBetween(decimal quantity, string fromBaseUnit, decimal? fromUnitWeight, string toBaseUnit, decimal? toUnitWeight)
	{
		if (fromBaseUnit == toBaseUnit)
			return quantity;

		decimal? grams = fromBaseUnit switch
		{
			"Gram" => quantity,
			"Piece" when fromUnitWeight > 0 => quantity * fromUnitWeight.Value,
			_ => null
		};
		if (grams is null)
			return null;

		return toBaseUnit switch
		{
			"Gram" => grams,
			"Piece" when toUnitWeight > 0 => grams / toUnitWeight.Value,
			_ => null
		};
	}

	/// <summary>
	/// Rounds up to a whole number the pieces of an ingredient that can't be split (1.75 eggs -> 2).
	/// </summary>
	public static decimal RoundForIngredient(decimal quantity, string baseUnit, bool wholeOnly)
	{
		return wholeOnly && baseUnit == "Piece" ? Math.Ceiling(quantity) : quantity;
	}
}
