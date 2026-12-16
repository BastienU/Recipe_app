using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Stock;

namespace RecipeApp.Shared.Shopping;

// Limits shared by the API checks and the list buttons
public static class ShoppingLimits
{
	public const int MaxQuantity = 99;
}

// Category: the ingredient's category ("Dairy"), null for free text lines
public record ShoppingItemDto(int Id, int? IngredientId, string Label, string? Category, bool IsChecked, int Quantity = 1);

// Ingredient (with its precision, if any) used lately that is no longer in stock
public record ShoppingSuggestionDto(IngredientDto Ingredient, string? Variant, DateTime LastUsed);

public record ShoppingListDto(List<ShoppingItemDto> Items, List<ShoppingSuggestionDto> Suggestions);

// An ingredient of the reference (Label then optional, to add a precision: "Crème dessert chocolat"), or a free label
public record AddShoppingItemRequest(int? IngredientId, string? Label, int Quantity = 1);

public record AddShoppingItemsRequest(List<int> IngredientIds);

public record SetShoppingItemCheckedRequest(bool IsChecked);

public record LinkShoppingItemRequest(int IngredientId);

public record SetShoppingItemQuantityRequest(int Quantity);

// AddedToStock: batch created in the stock when an ingredient line is ticked as bought
public record ShoppingCheckResultDto(StockItemDto? AddedToStock);
