using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Units;

namespace RecipeApp.Shared.Recipes;

// Limits shared by the API checks and the form fields
public static class RecipeLimits
{
	public const int MaxServings = 50;

	/// <summary>
	/// The asked number of people when it is a valid one, otherwise null.
	/// </summary>
	public static int? ValidServings(int? servings)
	{
		return servings is >= 1 and <= MaxServings ? servings : null;
	}
}

// Difficulty: 1 easy, 2 medium, 3 hard; Course: "Starter", "Main" or "Dessert"; IsShipped: recipe provided with the app; Utensils: enum names ("Oven")
public record RecipeSummaryDto(int Id, string Title, int Servings, int PrepTimeMinutes, int CookTimeMinutes, int Difficulty, string Course, int IngredientCount, bool IsMine, bool IsShipped, List<string> Utensils);

// Quantity is in the ingredient's base unit, 0 meaning "to taste"; DisplayUnit is the unit chosen by the author
public record RecipeIngredientDto(IngredientDto Ingredient, decimal Quantity, InputUnit? DisplayUnit, bool IsOptional);

public record RecipeDetailsDto(
	int Id,
	string Title,
	string? Description,
	string Language,
	int Servings,
	int PrepTimeMinutes,
	int CookTimeMinutes,
	int Difficulty,
	string Course,
	bool IsMine,
	bool IsShipped,
	List<string> Utensils,
	List<RecipeIngredientDto> Ingredients,
	List<string> Steps,
	string? Source = null,
	string? SourceUrl = null);

// Quantity null or 0 means "to taste" (salt, pepper...)
public record SaveRecipeIngredient(int IngredientId, decimal? Quantity, InputUnit? Unit, bool IsOptional);

public record SaveRecipeRequest(
	string Title,
	string? Description,
	string Language,
	int Servings,
	int PrepTimeMinutes,
	int CookTimeMinutes,
	int Difficulty,
	List<SaveRecipeIngredient> Ingredients,
	List<string> Steps,
	List<string>? Utensils,
	string? Course = null,
	string? Source = null,
	string? SourceUrl = null);
