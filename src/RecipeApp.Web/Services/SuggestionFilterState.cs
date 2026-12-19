using RecipeApp.Shared.Ingredients;

namespace RecipeApp.Web.Services;

public record SuggestionFilterValues(int? Servings, string MaxTotal, string MaxPrep, string MaxCook, string MaxDifficulty, int MaxMissing, string Course, List<IngredientDto> Wanted);

/// <summary>
/// Remembers the filters of the suggestions page for each household while the app is open,
/// so that coming back from a recipe shows the same list.
/// </summary>
public class SuggestionFilterState
{
	private readonly Dictionary<int, SuggestionFilterValues> byHousehold = [];

	/// <summary>
	/// Filters last used for this household, or null the first time.
	/// </summary>
	public SuggestionFilterValues? Get(int householdId)
	{
		return byHousehold.GetValueOrDefault(householdId);
	}

	/// <summary>
	/// Keeps the filters just used for this household.
	/// </summary>
	public void Save(int householdId, SuggestionFilterValues values)
	{
		byHousehold[householdId] = values;
	}
}
