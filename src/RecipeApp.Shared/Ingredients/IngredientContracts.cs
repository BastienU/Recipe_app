namespace RecipeApp.Shared.Ingredients;

// Category and BaseUnit are sent as the enum names ("Vegetable", "Gram"); the front translates them
// WholeOnly: counted in whole pieces only (eggs)
public record IngredientDto(int Id, string Name, string? PluralName, string Category, string BaseUnit, bool IsPantryStaple, int? ParentId, decimal? UnitWeightGrams, bool WholeOnly = false);

// MatchedAlias is the alias that matched, when it isn't the name itself ("pdt" -> Pomme de terre)
public record IngredientSuggestionDto(IngredientDto Ingredient, double Score, string? MatchedAlias);

// ParentId: the more general ingredient this one can replace in a recipe ("Pâtes" for "Spaghetti")
public record CreateIngredientRequest(string Name, string Category, string BaseUnit, string Culture, int? ParentId);
