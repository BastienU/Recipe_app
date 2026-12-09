namespace RecipeApp.Web.Services;

/// <summary>
/// French labels of the categories and units sent by the API as enum names.
/// </summary>
public static class IngredientLabels
{
	public static readonly IReadOnlyList<(string Key, string Label)> Categories =
	[
		("Vegetable", "Légumes"),
		("Fruit", "Fruits"),
		("Meat", "Viandes"),
		("Fish", "Poissons"),
		("Seafood", "Fruits de mer"),
		("Egg", "Œufs"),
		("Dairy", "Produits laitiers"),
		("Cheese", "Fromages"),
		("Starch", "Féculents"),
		("Legume", "Légumineuses"),
		("Bakery", "Boulangerie"),
		("Baking", "Pâtisserie"),
		("Sweet", "Sucré"),
		("Dessert", "Desserts"),
		("Breakfast", "Petit-déjeuner"),
		("Snack", "Apéritif"),
		("FrozenFood", "Surgelés"),
		("Fat", "Matières grasses"),
		("Herb", "Herbes"),
		("Spice", "Épices"),
		("Condiment", "Condiments"),
		("Sauce", "Sauces"),
		("NutAndSeed", "Fruits secs et graines"),
		("Drink", "Boissons"),
		("Other", "Autres")
	];

	public static readonly IReadOnlyList<(string Key, string Label)> Units =
	[
		("Gram", "Grammes"),
		("Milliliter", "Millilitres"),
		("Piece", "Pièces")
	];

	/// <summary>
	/// Returns the French label of a category, or the raw key if unknown.
	/// </summary>
	public static string Category(string key)
	{
		return Categories.FirstOrDefault(c => c.Key == key).Label ?? key;
	}
}
