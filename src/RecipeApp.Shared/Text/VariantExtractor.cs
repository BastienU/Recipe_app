namespace RecipeApp.Shared.Text;

public static class VariantExtractor
{
	public const int MaxLength = 60;

	// Small words left at the edges once the product name is removed ("au chocolat" -> "chocolat")
	private static readonly HashSet<string> LinkWords = ["de", "du", "des", "d", "la", "le", "les", "l", "au", "aux", "a", "en", "et", "with", "of", "the"];

	/// <summary>
	/// Keeps what a typed label adds to the product name: "Crème dessert au chocolat" for the
	/// product "Crème dessert" gives "chocolat". Returns null when nothing is left.
	/// </summary>
	public static string? Extract(string label, string productName)
	{
		var productWords = productName.Split([' ', '-', '\''], StringSplitOptions.RemoveEmptyEntries)
			.Select(Key)
			.ToHashSet();
		var words = label.Split(' ', StringSplitOptions.RemoveEmptyEntries)
			.Where(word => !productWords.Contains(Key(word)))
			.ToList();

		while (words.Count > 0 && LinkWords.Contains(Key(words[0])))
			words.RemoveAt(0);
		while (words.Count > 0 && LinkWords.Contains(Key(words[^1])))
			words.RemoveAt(words.Count - 1);

		var variant = string.Join(' ', words).Trim();
		return Clean(variant);
	}

	/// <summary>
	/// Trims a precision typed by the user; null when empty, cut at the maximum length.
	/// </summary>
	public static string? Clean(string? variant)
	{
		var trimmed = variant?.Trim() ?? "";
		if (trimmed.Length == 0)
			return null;
		return trimmed.Length > MaxLength ? trimmed[..MaxLength] : trimmed;
	}

	/// <summary>
	/// Compares words without case, accents or a final plural s/x.
	/// </summary>
	private static string Key(string word)
	{
		var normalized = TextNormalizer.Normalize(word);
		return normalized.Length > 3 && (normalized.EndsWith('s') || normalized.EndsWith('x')) ? normalized[..^1] : normalized;
	}
}
