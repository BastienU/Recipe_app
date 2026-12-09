using System.Net.Http.Json;
using RecipeApp.Shared.Shopping;

namespace RecipeApp.Web.Services;

public class ShoppingApi(HttpClient http)
{
	/// <summary>
	/// Returns the household's shopping list and the suggestions.
	/// </summary>
	public async Task<ShoppingListDto> GetAsync(int householdId)
	{
		return (await http.GetFromJsonAsync<ShoppingListDto>($"api/households/{householdId}/shopping?culture={AppCulture.Current}"))!;
	}

	/// <summary>
	/// Adds an ingredient of the reference, with an optional label carrying a precision ("Crème dessert chocolat").
	/// </summary>
	public async Task AddIngredientAsync(int householdId, int ingredientId, string? label = null, int quantity = 1)
	{
		var response = await http.PostAsJsonAsync($"api/households/{householdId}/shopping?culture={AppCulture.Current}", new AddShoppingItemRequest(ingredientId, label, quantity));
		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Adds a free text line ("piles AA").
	/// </summary>
	public async Task AddLabelAsync(int householdId, string label, int quantity = 1)
	{
		var response = await http.PostAsJsonAsync($"api/households/{householdId}/shopping", new AddShoppingItemRequest(null, label, quantity));
		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Adds several ingredients at once and returns how many were new on the list.
	/// </summary>
	public async Task<int> AddIngredientsAsync(int householdId, List<int> ingredientIds)
	{
		var response = await http.PostAsJsonAsync($"api/households/{householdId}/shopping/batch?culture={AppCulture.Current}", new AddShoppingItemsRequest(ingredientIds));
		response.EnsureSuccessStatusCode();
		return await response.Content.ReadFromJsonAsync<int>();
	}

	/// <summary>
	/// Ticks or unticks a line. Returns the stock batch created when an ingredient is ticked as bought.
	/// </summary>
	public async Task<ShoppingCheckResultDto> SetCheckedAsync(int householdId, int itemId, bool isChecked)
	{
		var url = $"api/households/{householdId}/shopping/{itemId}?culture={AppCulture.Current}";
		var response = await http.PutAsJsonAsync(url, new SetShoppingItemCheckedRequest(isChecked));
		response.EnsureSuccessStatusCode();
		return (await response.Content.ReadFromJsonAsync<ShoppingCheckResultDto>())!;
	}

	/// <summary>
	/// Ties a free text line to an ingredient of the reference.
	/// </summary>
	public async Task LinkIngredientAsync(int householdId, int itemId, int ingredientId)
	{
		var response = await http.PutAsJsonAsync($"api/households/{householdId}/shopping/{itemId}/ingredient", new LinkShoppingItemRequest(ingredientId));
		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Changes how many of a line to buy.
	/// </summary>
	public async Task SetQuantityAsync(int householdId, int itemId, int quantity)
	{
		var response = await http.PutAsJsonAsync($"api/households/{householdId}/shopping/{itemId}/quantity", new SetShoppingItemQuantityRequest(quantity));
		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Removes one line.
	/// </summary>
	public async Task DeleteAsync(int householdId, int itemId)
	{
		var response = await http.DeleteAsync($"api/households/{householdId}/shopping/{itemId}");
		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Removes every ticked line.
	/// </summary>
	public async Task DeleteCheckedAsync(int householdId)
	{
		var response = await http.DeleteAsync($"api/households/{householdId}/shopping/checked");
		response.EnsureSuccessStatusCode();
	}
}
