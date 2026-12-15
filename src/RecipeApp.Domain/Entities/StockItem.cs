using RecipeApp.Domain.Enums;

namespace RecipeApp.Domain.Entities;

/// <summary>
/// A batch of an ingredient in a household. Two packs bought on different days are two batches.
/// </summary>
public class StockItem
{
	public int Id { get; set; }

	public int HouseholdId { get; set; }
	public Household Household { get; set; } = null!;

	public int IngredientId { get; set; }
	public Ingredient Ingredient { get; set; } = null!;

	// Precision the reference doesn't hold: "chocolat" for a dessert cream, a brand...
	public string? Variant { get; set; }

	// Expressed in the ingredient's base unit
	public decimal Quantity { get; set; }

	// Size of one package (pot, pack...) in the same unit, when the batch was entered as "3 × 100 g"
	public decimal? PackageSize { get; set; }

	// Unit the batch was typed in ("Kilogram"), shown again when it's edited; null for batches added before it existed
	public string? DisplayUnit { get; set; }

	public DateOnly? ExpiryDate { get; set; }
	public StorageLocation Location { get; set; }
	public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
