using System.Net.Http.Json;
using RecipeApp.Shared.Stock;

namespace RecipeApp.Web.Services;

public record SaveStockOutcome(StockItemDto? Item, string? Error);

public class StockApi(HttpClient http)
{
	private const string InvalidRequest = "Vérifiez la quantité et l'unité.";

	/// <summary>
	/// Returns the household's batches, the ones expiring first on top.
	/// </summary>
	public async Task<List<StockItemDto>> GetAsync(int householdId)
	{
		return await http.GetFromJsonAsync<List<StockItemDto>>($"api/households/{householdId}/stock?culture={AppCulture.Current}") ?? [];
	}

	/// <summary>
	/// Adds a batch to the household's stock.
	/// </summary>
	public async Task<SaveStockOutcome> AddAsync(int householdId, SaveStockItemRequest request)
	{
		var response = await http.PostAsJsonAsync($"api/households/{householdId}/stock?culture={AppCulture.Current}", request);
		return await ReadOutcomeAsync(response);
	}

	/// <summary>
	/// Adds several batches at once; false when the API refused them.
	/// </summary>
	public async Task<bool> AddBatchAsync(int householdId, List<SaveStockItemRequest> items)
	{
		var response = await http.PostAsJsonAsync($"api/households/{householdId}/stock/batch?culture={AppCulture.Current}", new AddStockItemsRequest(items));
		if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
			return false;
		response.EnsureSuccessStatusCode();
		return true;
	}

	/// <summary>
	/// Updates a batch.
	/// </summary>
	public async Task<SaveStockOutcome> UpdateAsync(int householdId, int itemId, SaveStockItemRequest request)
	{
		var response = await http.PutAsJsonAsync($"api/households/{householdId}/stock/{itemId}?culture={AppCulture.Current}", request);
		return await ReadOutcomeAsync(response);
	}

	/// <summary>
	/// Removes a batch.
	/// </summary>
	public async Task DeleteAsync(int householdId, int itemId)
	{
		var response = await http.DeleteAsync($"api/households/{householdId}/stock/{itemId}");
		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Compares a recipe, for the given number of people, with the household's stock.
	/// </summary>
	public async Task<List<CookLineDto>> GetCookingPreviewAsync(int householdId, int recipeId, int servings)
	{
		var url = $"api/households/{householdId}/cooking/{recipeId}?servings={servings}&culture={AppCulture.Current}";
		return await http.GetFromJsonAsync<List<CookLineDto>>(url) ?? [];
	}

	/// <summary>
	/// Takes the given quantities (base units) out of the household's stock.
	/// </summary>
	public async Task<ConsumeResultDto> ConsumeAsync(int householdId, List<ConsumeItem> items)
	{
		var response = await http.PostAsJsonAsync($"api/households/{householdId}/stock/consume", new ConsumeRequest(items));
		response.EnsureSuccessStatusCode();
		return (await response.Content.ReadFromJsonAsync<ConsumeResultDto>())!;
	}

	/// <summary>
	/// Returns the saved batch, or a message when the API rejected the values.
	/// </summary>
	private static async Task<SaveStockOutcome> ReadOutcomeAsync(HttpResponseMessage response)
	{
		if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
			return new SaveStockOutcome(null, InvalidRequest);
		response.EnsureSuccessStatusCode();
		return new SaveStockOutcome(await response.Content.ReadFromJsonAsync<StockItemDto>(), null);
	}
}
