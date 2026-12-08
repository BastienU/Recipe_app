namespace RecipeApp.Domain.Entities;

public class RecipeIngredient
{
	public int RecipeId { get; set; }
	public Recipe Recipe { get; set; } = null!;

	public int IngredientId { get; set; }
	public Ingredient Ingredient { get; set; } = null!;

	// Expressed in the ingredient's base unit
	public decimal Quantity { get; set; }

	// A missing optional ingredient doesn't lower the match score
	public bool IsOptional { get; set; }
}
