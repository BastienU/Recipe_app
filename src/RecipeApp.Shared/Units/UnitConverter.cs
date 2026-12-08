using System.Globalization;

namespace RecipeApp.Shared.Units;

// Units a quantity can be typed in, converted to the ingredient's base unit before storage
public enum InputUnit
{
	Gram,
	Kilogram,
	Milliliter,
	Centiliter,
	Liter,
	Piece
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
	/// Converts a typed quantity to the ingredient's base unit, rounded to 2 decimals.
	/// Returns null when the unit doesn't fit the ingredient (litres of flour).
	/// </summary>
	public static decimal? ToBase(decimal quantity, InputUnit unit, string baseUnit, decimal? unitWeightGrams)
	{
		if (!AllowedUnits(baseUnit, unitWeightGrams).Contains(unit))
			return null;

		var value = unit switch
		{
			InputUnit.Kilogram => quantity * 1000,
			InputUnit.Centiliter => quantity * 10,
			InputUnit.Liter => quantity * 1000,
			_ => quantity
		};

		if (baseUnit == "Gram" && unit == InputUnit.Piece)
			value = quantity * unitWeightGrams!.Value;
		else if (baseUnit == "Piece" && unit != InputUnit.Piece)
			value /= unitWeightGrams!.Value;

		return Math.Round(value, 2);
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
}
