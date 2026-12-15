using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Units;

namespace RecipeApp.Shared.Stock;

// Quantity and PackageSize are in the ingredient's base unit; Location is "Fridge", "Pantry" or "Freezer"
// Variant: precision such as "chocolat" for a dessert cream
public record StockItemDto(int Id, IngredientDto Ingredient, decimal Quantity, decimal? PackageSize, DateOnly? ExpiryDate, string Location, DateTime AddedAt, string? Variant = null, string? DisplayUnit = null);

// Used to add a batch and to update one, converted by the API to the base unit.
// Without PackageSize: Quantity is the amount in Unit ("300 g").
// With PackageSize: Quantity is the number of packages, each of PackageSize in Unit ("3 × 100 g").
public record SaveStockItemRequest(int IngredientId, decimal Quantity, InputUnit Unit, decimal? PackageSize, DateOnly? ExpiryDate, string Location, string? Variant = null);

// Several batches added together (quick entry); all are refused if one is invalid
public record AddStockItemsRequest(List<SaveStockItemRequest> Items);
