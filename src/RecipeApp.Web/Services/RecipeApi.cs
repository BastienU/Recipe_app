using System.Net;
using System.Net.Http.Json;
using RecipeApp.Shared.Recipes;

namespace RecipeApp.Web.Services;

public record SaveRecipeOutcome(RecipeDetailsDto? Recipe, string? Error);

public class RecipeApi(HttpClient http)
{
	/// <summary>
	/// Lists the recipes, optionally filtered on the title and on the course ("Starter", "Main", "Dessert").
	/// </summary>
	public async Task<List<RecipeSummaryDto>> GetAllAsync(string? search = null, string? course = null, CancellationToken cancellationToken = default)
	{
		var parameters = new List<string>();
		if (!string.IsNullOrWhiteSpace(search))
			parameters.Add($"search={Uri.EscapeDataString(search)}");
		if (!string.IsNullOrEmpty(course))
			parameters.Add($"course={course}");
		var url = parameters.Count == 0 ? "api/recipes" : $"api/recipes?{string.Join('&', parameters)}";
		return await http.GetFromJsonAsync<List<RecipeSummaryDto>>(url, cancellationToken) ?? [];
	}

	/// <summary>
	/// Returns a recipe, or null if it doesn't exist (anymore).
	/// </summary>
	public async Task<RecipeDetailsDto?> GetAsync(int recipeId)
	{
		var response = await http.GetAsync($"api/recipes/{recipeId}?culture={AppCulture.Current}");
		if (response.StatusCode == HttpStatusCode.NotFound)
			return null;
		response.EnsureSuccessStatusCode();
		return await response.Content.ReadFromJsonAsync<RecipeDetailsDto>();
	}

	/// <summary>
	/// Creates the recipe, or updates it when an id is given.
	/// </summary>
	public async Task<SaveRecipeOutcome> SaveAsync(int? recipeId, SaveRecipeRequest request)
	{
		var response = recipeId is null
			? await http.PostAsJsonAsync($"api/recipes?culture={AppCulture.Current}", request)
			: await http.PutAsJsonAsync($"api/recipes/{recipeId}?culture={AppCulture.Current}", request);
		if (response.StatusCode == HttpStatusCode.BadRequest)
			return new SaveRecipeOutcome(null, "La recette n'a pas pu être enregistrée : vérifiez les quantités et les unités.");
		if (response.StatusCode == HttpStatusCode.Forbidden)
			return new SaveRecipeOutcome(null, "Seul l'auteur de la recette peut la modifier.");
		response.EnsureSuccessStatusCode();
		return new SaveRecipeOutcome(await response.Content.ReadFromJsonAsync<RecipeDetailsDto>(), null);
	}

	/// <summary>
	/// Deletes a recipe (author only).
	/// </summary>
	public async Task DeleteAsync(int recipeId)
	{
		var response = await http.DeleteAsync($"api/recipes/{recipeId}");
		response.EnsureSuccessStatusCode();
	}
}
