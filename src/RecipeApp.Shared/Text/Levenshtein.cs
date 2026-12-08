namespace RecipeApp.Shared.Text;

public static class Levenshtein
{
	/// <summary>
	/// Minimum number of insertions, deletions or substitutions to turn one text into the other.
	/// </summary>
	public static int Distance(string a, string b)
	{
		var previous = new int[b.Length + 1];
		var current = new int[b.Length + 1];
		for (var j = 0; j <= b.Length; j++)
			previous[j] = j;

		for (var i = 1; i <= a.Length; i++)
		{
			current[0] = i;
			for (var j = 1; j <= b.Length; j++)
			{
				var cost = a[i - 1] == b[j - 1] ? 0 : 1;
				current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
			}
			(previous, current) = (current, previous);
		}
		return previous[b.Length];
	}

	/// <summary>
	/// Similarity between 0 (nothing in common) and 1 (identical), relative to the longest text.
	/// </summary>
	public static double Similarity(string a, string b)
	{
		var length = Math.Max(a.Length, b.Length);
		if (length == 0)
			return 1;
		return 1 - (double)Distance(a, b) / length;
	}
}
