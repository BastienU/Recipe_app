using RecipeApp.Shared.Units;

namespace RecipeApp.Web.Services;

/// <summary>
/// French labels of storage places and units, and the default place of each category.
/// </summary>
public static class StockLabels
{
	public static readonly IReadOnlyList<(string Key, string Label)> Locations =
	[
		("Fridge", "Frigo"),
		("Pantry", "Placard"),
		("Freezer", "Congélateur")
	];

	private static readonly HashSet<string> FridgeCategories = ["Vegetable", "Dessert", "Meat", "Fish", "Seafood", "Dairy", "Cheese", "Egg", "Herb"];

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

	/// <summary>
	/// Where an ingredient of this category is usually kept: frozen food in the freezer,
	/// fresh products (vegetables included) in the fridge, the rest in the pantry.
	/// </summary>
	public static string DefaultLocation(string category)
	{
		if (category == "FrozenFood")
			return "Freezer";
		return FridgeCategories.Contains(category) ? "Fridge" : "Pantry";
	}
}
