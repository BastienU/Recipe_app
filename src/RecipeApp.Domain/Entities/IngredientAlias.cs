namespace RecipeApp.Domain.Entities;

/// <summary>
/// Synonym that fuzzy search can't guess ("pdt" for "Pomme de terre").
/// </summary>
public class IngredientAlias
{
	public int Id { get; set; }
	public int IngredientId { get; set; }
	public Ingredient Ingredient { get; set; } = null!;

	public required string Culture { get; set; }
	public required string Alias { get; set; }
}
