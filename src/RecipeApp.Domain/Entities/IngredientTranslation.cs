namespace RecipeApp.Domain.Entities;

public class IngredientTranslation
{
	public int IngredientId { get; set; }
	public Ingredient Ingredient { get; set; } = null!;

	public required string Culture { get; set; }
	public required string Name { get; set; }

	// Only filled when the plural doesn't follow the default rule (chou -> choux, noix -> noix)
	public string? PluralName { get; set; }
}
