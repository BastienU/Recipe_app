namespace RecipeApp.Shared.Stock;

/// <summary>
/// Values proposed when a product enters the stock without the user typing them.
/// </summary>
public static class StockDefaults
{
	private static readonly HashSet<string> FridgeCategories = ["Vegetable", "Dessert", "Meat", "Fish", "Seafood", "Dairy", "Cheese", "Egg", "Herb"];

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

	/// <summary>
	/// A usual purchase, in base unit: one piece, one piece's weight when known (else 500 g), or 1 L.
	/// The user corrects it afterwards if needed.
	/// </summary>
	public static decimal DefaultQuantity(string baseUnit, decimal? unitWeightGrams)
	{
		return baseUnit switch
		{
			"Piece" => 1,
			"Milliliter" => 1000,
			_ => unitWeightGrams ?? 500
		};
	}
}
