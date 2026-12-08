using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Units;

namespace RecipeApp.Shared.Stock;

// Quantity is in the ingredient's base unit; Location is "Fridge", "Pantry" or "Freezer"
public record StockItemDto(int Id, IngredientDto Ingredient, decimal Quantity, DateOnly? ExpiryDate, string Location, DateTime AddedAt);

// Used to add a batch and to update one; Quantity is in Unit, converted by the API
public record SaveStockItemRequest(int IngredientId, decimal Quantity, InputUnit Unit, DateOnly? ExpiryDate, string Location);
