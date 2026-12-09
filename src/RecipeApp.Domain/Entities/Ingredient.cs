using RecipeApp.Domain.Enums;

namespace RecipeApp.Domain.Entities;

/// <summary>
/// Shared ingredient reference. Names live in <see cref="IngredientTranslation"/> (one per language).
/// </summary>
public class Ingredient
{
	public int Id { get; set; }

	// Stable key of the ingredients shipped with the app ("tomato"), null for ingredients added by users
	public string? Code { get; set; }

	public IngredientCategory Category { get; set; }
	public BaseUnit BaseUnit { get; set; }

	// A recipe asking for the parent ("Pasta") accepts any child ("Spaghetti")
	public int? ParentId { get; set; }
	public Ingredient? Parent { get; set; }
	public List<Ingredient> Children { get; set; } = [];

	// Salt, pepper, oil, water: assumed to be available in every household
	public bool IsPantryStaple { get; set; }

	// Counted in whole pieces only: 1.75 eggs needed means 2 eggs
	public bool WholeOnly { get; set; }

	// Weight of one piece (one egg ≈ 50 g), used to convert pieces to grams for calories
	public decimal? UnitWeightGrams { get; set; }
	public decimal? KcalPer100g { get; set; }

	public List<IngredientTranslation> Translations { get; set; } = [];
	public List<IngredientAlias> Aliases { get; set; } = [];
}
