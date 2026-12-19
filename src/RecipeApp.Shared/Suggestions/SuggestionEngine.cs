using RecipeApp.Shared.Units;

namespace RecipeApp.Shared.Suggestions;

public record IngredientInfo(int Id, int? ParentId, string BaseUnit, decimal? UnitWeightGrams, bool IsPantryStaple, bool WholeOnly = false);

public record StockLot(int IngredientId, decimal Quantity, DateOnly? ExpiryDate);

// Quantity in the ingredient's base unit, 0 meaning "to taste"
public record RecipeNeed(int IngredientId, decimal Quantity, bool IsOptional);

public record RecipeCandidate(
	int Id,
	int Servings,
	int PrepTimeMinutes,
	int CookTimeMinutes,
	int Difficulty,
	IReadOnlyCollection<string> Utensils,
	IReadOnlyList<RecipeNeed> Ingredients);

// Null filters are ignored. Utensils null means the household hasn't filled its list: no utensil filter then.
// WantedIngredients keeps only the recipes using all of them (or a kind of them, or what they are a kind of).
public record SuggestionFilters(
	int? MaxPrepMinutes,
	int? MaxCookMinutes,
	int? MaxTotalMinutes,
	int? MaxDifficulty,
	int? Servings,
	int MaxMissing,
	IReadOnlyCollection<string>? Utensils,
	IReadOnlyCollection<int>? WantedIngredients = null);

public record SuggestionResult(
	int RecipeId,
	int Servings,
	int RequiredCount,
	int AvailableCount,
	List<int> MissingIds,
	List<int> NotEnoughIds,
	List<int> SoonExpiringIds,
	double Score);

public static class SuggestionEngine
{
	public const int SoonDays = 3;

	private enum Availability
	{
		Missing,
		NotEnough,
		Enough
	}

	/// <summary>
	/// Ranks the recipes a household can cook with its stock: fewest missing ingredients first,
	/// then those using products that expire soon, then the best covered, then the quickest.
	/// Recipes needing a utensil the household lacks, or using nothing from the stock, are left out.
	/// </summary>
	public static List<SuggestionResult> Suggest(
		IEnumerable<RecipeCandidate> recipes,
		IEnumerable<StockLot> stock,
		IReadOnlyDictionary<int, IngredientInfo> ingredients,
		SuggestionFilters filters,
		DateOnly today)
	{
		var stockByIngredient = stock
			.GroupBy(lot => lot.IngredientId)
			.ToDictionary(group => group.Key, group => (Quantity: group.Sum(lot => lot.Quantity), Expiry: group.Min(lot => lot.ExpiryDate)));
		var childrenByParent = ingredients.Values
			.Where(i => i.ParentId is not null)
			.GroupBy(i => i.ParentId!.Value)
			.ToDictionary(group => group.Key, group => group.ToList());

		var recipeList = recipes.ToList();
		var results = new List<SuggestionResult>();
		foreach (var recipe in recipeList.Where(r => PassesFilters(r, filters) && UsesWanted(r, filters.WantedIngredients, ingredients)))
		{
			var servings = filters.Servings ?? recipe.Servings;
			var factor = (decimal)servings / recipe.Servings;
			var required = 0;
			var available = 0;
			var missing = new List<int>();
			var notEnough = new List<int>();
			var soonExpiring = new List<int>();

			foreach (var need in recipe.Ingredients)
			{
				if (!ingredients.TryGetValue(need.IngredientId, out var info))
					continue;

				var (availability, expiresSoon) = Check(need, info, factor, stockByIngredient, childrenByParent, today);
				if (expiresSoon)
					soonExpiring.Add(need.IngredientId);

				// Optional ingredients and staples (salt, oil...) don't count in the score
				if (need.IsOptional || info.IsPantryStaple)
					continue;

				required++;
				if (availability == Availability.Enough)
					available++;
				else if (availability == Availability.NotEnough)
					notEnough.Add(need.IngredientId);
				else
					missing.Add(need.IngredientId);
			}

			if (required == 0 || available + notEnough.Count == 0 || missing.Count > filters.MaxMissing)
				continue;

			var score = (available + 0.5 * notEnough.Count) / required;
			results.Add(new SuggestionResult(recipe.Id, servings, required, available, missing, notEnough, soonExpiring, Math.Round(score, 2)));
		}

		var totalTimes = recipeList.ToDictionary(r => r.Id, r => r.PrepTimeMinutes + r.CookTimeMinutes);
		return results
			.OrderBy(r => r.MissingIds.Count)
			.ThenByDescending(r => r.SoonExpiringIds.Count)
			.ThenByDescending(r => r.Score)
			.ThenBy(r => totalTimes[r.RecipeId])
			.ToList();
	}

	/// <summary>
	/// Time, difficulty and utensil filters.
	/// </summary>
	private static bool PassesFilters(RecipeCandidate recipe, SuggestionFilters filters)
	{
		if (recipe.PrepTimeMinutes > filters.MaxPrepMinutes || recipe.CookTimeMinutes > filters.MaxCookMinutes)
			return false;
		if (recipe.PrepTimeMinutes + recipe.CookTimeMinutes > filters.MaxTotalMinutes || recipe.Difficulty > filters.MaxDifficulty)
			return false;
		return filters.Utensils is null || recipe.Utensils.All(filters.Utensils.Contains);
	}

	/// <summary>
	/// Whether the recipe uses every wanted ingredient. Kinds count both ways: wanting pasta keeps
	/// a recipe with spaghetti, and wanting spaghetti keeps a recipe asking for pasta.
	/// </summary>
	private static bool UsesWanted(RecipeCandidate recipe, IReadOnlyCollection<int>? wanted, IReadOnlyDictionary<int, IngredientInfo> ingredients)
	{
		if (wanted is null || wanted.Count == 0)
			return true;
		return wanted.All(id => recipe.Ingredients.Any(need => IsSameOrKindOf(need.IngredientId, id, ingredients) || IsSameOrKindOf(id, need.IngredientId, ingredients)));
	}

	/// <summary>
	/// Whether an ingredient is the other one, or a kind of it at any depth.
	/// </summary>
	private static bool IsSameOrKindOf(int ingredientId, int otherId, IReadOnlyDictionary<int, IngredientInfo> ingredients)
	{
		int? current = ingredientId;
		var steps = 0;
		while (current is not null && steps++ < 10)
		{
			if (current == otherId)
				return true;
			current = ingredients.TryGetValue(current.Value, out var info) ? info.ParentId : null;
		}
		return false;
	}

	/// <summary>
	/// Whether the stock covers an ingredient of the recipe. The stock of its kinds counts too
	/// (spaghetti for "pasta"), converted to its unit when possible. When the units can't be
	/// compared, or for "to taste" ingredients, being in stock is enough.
	/// </summary>
	private static (Availability Availability, bool ExpiresSoon) Check(
		RecipeNeed need,
		IngredientInfo info,
		decimal factor,
		Dictionary<int, (decimal Quantity, DateOnly? Expiry)> stock,
		Dictionary<int, List<IngredientInfo>> childrenByParent,
		DateOnly today)
	{
		var candidates = new List<IngredientInfo> { info };
		if (childrenByParent.TryGetValue(info.Id, out var children))
			candidates.AddRange(children);

		decimal inStock = 0;
		var found = false;
		var comparable = true;
		DateOnly? earliestExpiry = null;
		foreach (var candidate in candidates)
		{
			if (!stock.TryGetValue(candidate.Id, out var lot))
				continue;

			found = true;
			if (lot.Expiry is not null && (earliestExpiry is null || lot.Expiry < earliestExpiry))
				earliestExpiry = lot.Expiry;

			var converted = UnitConverter.ConvertBetween(lot.Quantity, candidate.BaseUnit, candidate.UnitWeightGrams, info.BaseUnit, info.UnitWeightGrams);
			if (converted is null)
				comparable = false;
			else
				inStock += converted.Value;
		}

		if (!found)
			return (Availability.Missing, false);

		var expiresSoon = earliestExpiry is not null && earliestExpiry.Value.DayNumber - today.DayNumber <= SoonDays;
		var needed = UnitConverter.RoundForIngredient(need.Quantity * factor, info.BaseUnit, info.WholeOnly);
		if (needed == 0 || !comparable || inStock >= needed)
			return (Availability.Enough, expiresSoon);
		return (Availability.NotEnough, expiresSoon);
	}
}
