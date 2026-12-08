namespace RecipeApp.Shared.Text;

public static class IngredientMatcher
{
	/// <summary>
	/// Scores how well a typed text matches an ingredient name or alias, between 0 and 1.
	/// Both texts must already be normalized. A typed plural ("oeufs") is also tried in the singular.
	/// </summary>
	public static double Score(string query, string candidate)
	{
		var score = ScoreExact(query, candidate);
		if (query.Length > 3 && (query.EndsWith('s') || query.EndsWith('x')))
			score = Math.Max(score, ScoreExact(query[..^1], candidate));
		return score;
	}

	/// <summary>
	/// Exact match, then beginning of the name (the user is still typing), then typos.
	/// </summary>
	private static double ScoreExact(string query, string candidate)
	{
		if (query.Length == 0 || candidate.Length == 0)
			return 0;
		if (candidate == query)
			return 1;
		if (candidate.StartsWith(query))
			return 0.85 + 0.1 * query.Length / candidate.Length;

		var score = Levenshtein.Similarity(query, candidate);

		// Typo while still typing: compare with the beginning of the name, slightly penalized
		for (var length = Math.Max(1, query.Length - 1); length <= Math.Min(candidate.Length - 1, query.Length + 2); length++)
			score = Math.Max(score, 0.85 * Levenshtein.Similarity(query, candidate[..length]));

		if (query.Length >= 3 && candidate.Contains(query))
			score = Math.Max(score, 0.75);
		return score;
	}
}
