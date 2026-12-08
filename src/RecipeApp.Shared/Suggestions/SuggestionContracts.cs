using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Recipes;

namespace RecipeApp.Shared.Suggestions;

// Servings: number of people the coverage was computed for
public record RecipeSuggestionDto(
	RecipeSummaryDto Recipe,
	int Servings,
	int RequiredCount,
	int AvailableCount,
	List<IngredientDto> Missing,
	List<IngredientDto> NotEnough,
	List<IngredientDto> SoonExpiring);
