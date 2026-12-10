using System.Net;
using System.Net.Http.Json;
using RecipeApp.Shared.Ingredients;

namespace RecipeApp.Web.Services;

public record CreateIngredientOutcome(IngredientDto? Created, IngredientDto? Existing);

public class IngredientApi(HttpClient http)
{
	/// <summary>
	/// Returns the whole ingredient reference.
	/// </summary>
	public async Task<List<IngredientDto>> GetAllAsync()
	{
		return await http.GetFromJsonAsync<List<IngredientDto>>($"api/ingredients?culture={AppCulture.Current}") ?? [];
	}

	/// <summary>
	/// Returns the ingredients closest to the typed text.
	/// </summary>
	public async Task<List<IngredientSuggestionDto>> SearchAsync(string query, CancellationToken cancellationToken = default)
	{
		var url = $"api/ingredients/search?culture={AppCulture.Current}&q={Uri.EscapeDataString(query)}";
		return await http.GetFromJsonAsync<List<IngredientSuggestionDto>>(url, cancellationToken) ?? [];
	}

	/// <summary>
	/// Matches the names of a quick entry list against the reference, in the same order.
	/// </summary>
	public async Task<List<IngredientMatchDto>> MatchAsync(List<string> names)
	{
		var response = await http.PostAsJsonAsync("api/ingredients/match", new MatchIngredientsRequest(names, AppCulture.Current));
		response.EnsureSuccessStatusCode();
		return await response.Content.ReadFromJsonAsync<List<IngredientMatchDto>>() ?? [];
	}

	/// <summary>
	/// Adds an ingredient. If it already exists, returns the existing one instead.
	/// </summary>
	public async Task<CreateIngredientOutcome> CreateAsync(string name, string category, string baseUnit, int? parentId)
	{
		var response = await http.PostAsJsonAsync("api/ingredients", new CreateIngredientRequest(name, category, baseUnit, AppCulture.Current, parentId));
		if (response.StatusCode == HttpStatusCode.Conflict)
			return new CreateIngredientOutcome(null, await response.Content.ReadFromJsonAsync<IngredientDto>());
		response.EnsureSuccessStatusCode();
		return new CreateIngredientOutcome(await response.Content.ReadFromJsonAsync<IngredientDto>(), null);
	}
}
