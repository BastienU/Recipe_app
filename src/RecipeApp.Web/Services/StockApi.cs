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
