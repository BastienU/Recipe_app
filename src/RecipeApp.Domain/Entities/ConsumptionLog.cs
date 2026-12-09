namespace RecipeApp.Domain.Entities;

/// <summary>
/// Quantity of an ingredient taken out of a household's stock (cooked, eaten, thrown away).
/// Feeds the shopping list suggestions.
/// </summary>
public class ConsumptionLog
{
	public int Id { get; set; }

	public int HouseholdId { get; set; }
	public Household Household { get; set; } = null!;

	public int IngredientId { get; set; }
	public Ingredient Ingredient { get; set; } = null!;

	// Precision of the batch it came from ("chocolat")
	public string? Variant { get; set; }

	// Expressed in the ingredient's base unit
	public decimal Quantity { get; set; }
	public DateTime ConsumedAt { get; set; } = DateTime.UtcNow;
}
