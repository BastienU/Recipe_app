using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Stock;

namespace RecipeApp.Shared.Shopping;

// Category: the ingredient's category ("Dairy"), null for free text lines
public record ShoppingItemDto(int Id, int? IngredientId, string Label, string? Category, bool IsChecked);

// Ingredient used lately that is no longer in stock
public record ShoppingSuggestionDto(IngredientDto Ingredient, DateTime LastUsed);

public record ShoppingListDto(List<ShoppingItemDto> Items, List<ShoppingSuggestionDto> Suggestions);

// Either an ingredient of the reference or a free label
public record AddShoppingItemRequest(int? IngredientId, string? Label);

public record AddShoppingItemsRequest(List<int> IngredientIds);

public record SetShoppingItemCheckedRequest(bool IsChecked);

public record LinkShoppingItemRequest(int IngredientId);

// AddedToStock: batch created in the stock when an ingredient line is ticked as bought
public record ShoppingCheckResultDto(StockItemDto? AddedToStock);
