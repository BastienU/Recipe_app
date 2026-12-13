using System.Net.Http.Json;
using RecipeApp.Shared.Suggestions;

namespace RecipeApp.Web.Services;

// Null values are not sent: no limit on that criterion
public record SuggestionQuery(int? MaxPrepMinutes, int? MaxCookMinutes, int? MaxTotalMinutes, int? MaxDifficulty, int? Servings, int MaxMissing, string? Course = null);

public class SuggestionApi(HttpClient http)
{
	/// <summary>
	/// Returns the recipes the household can cook, best first. Sends the local date for expiry dates.
	/// </summary>
	public async Task<List<RecipeSuggestionDto>> GetAsync(int householdId, SuggestionQuery query)
	{
		var parameters = new List<string>
		{
			$"culture={AppCulture.Current}",
			$"today={DateTime.Today:yyyy-MM-dd}",
			$"maxMissing={query.MaxMissing}"
		};
		if (query.MaxPrepMinutes is not null)
			parameters.Add($"maxPrepMinutes={query.MaxPrepMinutes}");
		if (query.MaxCookMinutes is not null)
			parameters.Add($"maxCookMinutes={query.MaxCookMinutes}");
		if (query.MaxTotalMinutes is not null)
			parameters.Add($"maxTotalMinutes={query.MaxTotalMinutes}");
		if (query.MaxDifficulty is not null)
			parameters.Add($"maxDifficulty={query.MaxDifficulty}");
		if (!string.IsNullOrEmpty(query.Course))
			parameters.Add($"course={query.Course}");
		if (query.Servings is not null)
			parameters.Add($"servings={query.Servings}");

		var url = $"api/households/{householdId}/suggestions?{string.Join('&', parameters)}";
		return await http.GetFromJsonAsync<List<RecipeSuggestionDto>>(url) ?? [];
	}
}
