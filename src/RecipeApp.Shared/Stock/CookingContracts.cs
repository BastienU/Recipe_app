using RecipeApp.Shared.Ingredients;

namespace RecipeApp.Shared.Stock;

// One ingredient of a recipe against a household's stock. Needed and InStock are in the
// ingredient's base unit; InStock includes its kinds (spaghetti for pasta). ToTaste: no quantity.
public record CookLineDto(IngredientDto Ingredient, decimal Needed, decimal InStock, bool IsOptional, bool ToTaste);

// Quantity in the ingredient's base unit; the stock of its kinds is used too
public record ConsumeItem(int IngredientId, decimal Quantity);

public record ConsumeRequest(List<ConsumeItem> Items);

public record ConsumeResultDto(int UpdatedBatches, int RemovedBatches);
