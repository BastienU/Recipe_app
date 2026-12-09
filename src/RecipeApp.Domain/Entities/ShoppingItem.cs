namespace RecipeApp.Domain.Entities;

/// <summary>
/// Line of a household's shopping list: an ingredient of the reference, or free text ("piles AA").
/// </summary>
public class ShoppingItem
{
	public int Id { get; set; }

	public int HouseholdId { get; set; }
	public Household Household { get; set; } = null!;

	public int? IngredientId { get; set; }
	public Ingredient? Ingredient { get; set; }

	public required string Label { get; set; }

	// How many to buy: 5 bananas, 2 packs of milk...
	public int Quantity { get; set; } = 1;

	// Stock batch created when the line was ticked as bought, removed again if it is unticked
	public int? AddedStockItemId { get; set; }
	public StockItem? AddedStockItem { get; set; }
	public bool IsChecked { get; set; }
	public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
