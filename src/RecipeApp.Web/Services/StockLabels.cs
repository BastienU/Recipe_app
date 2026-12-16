using RecipeApp.Shared.Units;

namespace RecipeApp.Web.Services;

/// <summary>
/// French labels of storage places and units.
/// </summary>
public static class StockLabels
{
	public static readonly IReadOnlyList<(string Key, string Label)> Locations =
	[
		("Fridge", "Frigo"),
		("Pantry", "Placard"),
		("Freezer", "Congélateur")
	];

	/// <summary>
	/// "Frigo", "Placard" or "Congélateur", or the raw key if unknown.
	/// </summary>
	public static string Location(string key)
	{
		return Locations.FirstOrDefault(l => l.Key == key).Label ?? key;
	}

	/// <summary>
	/// Small picture in front of each place of the stock.
	/// </summary>
	public static string LocationIcon(string key)
	{
		return key switch
		{
			"Fridge" => "🧊",
			"Freezer" => "❄️",
			_ => "🥫"
		};
	}

	/// <summary>
	/// Short label of a unit for a quantity field.
	/// </summary>
	public static string Unit(InputUnit unit)
	{
		return unit switch
		{
			InputUnit.Gram => "g",
			InputUnit.Kilogram => "kg",
			InputUnit.Milliliter => "ml",
			InputUnit.Centiliter => "cl",
			InputUnit.Liter => "L",
			InputUnit.Tablespoon => "c. à soupe",
			InputUnit.Teaspoon => "c. à café",
			InputUnit.Pinch => "pincée(s)",
			_ => "pièce(s)"
		};
	}
}
