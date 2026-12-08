namespace RecipeApp.Shared.Text;

public static class IngredientNameFormatter
{
	private static readonly string[] FrenchLinkWords = [" de ", " d'", " à ", " au ", " aux "];

	/// <summary>
	/// Cleans a name typed by a user: trimmed, single spaces, first letter uppercase and the rest lowercase.
	/// </summary>
	public static string Capitalize(string name)
	{
		var cleaned = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
		if (cleaned.Length == 0)
			return cleaned;
		return char.ToUpperInvariant(cleaned[0]) + cleaned[1..];
	}

	/// <summary>
	/// In French, the plural starts at 2: "1,5 kilo" but "2 œufs".
	/// </summary>
	public static bool UsesPlural(decimal quantity)
	{
		return quantity >= 2;
	}

	/// <summary>
	/// Returns the plural of an ingredient name: the stored exception if any, otherwise the language rule.
	/// </summary>
	public static string Pluralize(string name, string? pluralName, string culture)
	{
		if (!string.IsNullOrEmpty(pluralName))
			return pluralName;
		return culture.StartsWith("en") ? PluralizeEnglish(name) : PluralizeFrench(name);
	}

	/// <summary>
	/// "Gousse d'ail" -> "Gousses d'ail": only the part before the link word changes.
	/// "Oignon rouge" -> "Oignons rouges": otherwise every word changes.
	/// </summary>
	private static string PluralizeFrench(string name)
	{
		var linkIndex = FrenchLinkWords
			.Select(word => name.IndexOf(word, StringComparison.Ordinal))
			.Where(index => index > 0)
			.DefaultIfEmpty(name.Length)
			.Min();

		var head = name[..linkIndex].Split(' ').Select(PluralizeFrenchWord);
		return string.Join(' ', head) + name[linkIndex..];
	}

	/// <summary>
	/// Noix -> noix, poireau -> poireaux, tomate -> tomates.
	/// </summary>
	private static string PluralizeFrenchWord(string word)
	{
		if (word.EndsWith('s') || word.EndsWith('x') || word.EndsWith('z'))
			return word;
		if (word.EndsWith("au") || word.EndsWith("eu"))
			return word + "x";
		return word + "s";
	}

	/// <summary>
	/// "Clove of garlic" -> "Cloves of garlic", otherwise the last word changes: "Garlic clove" -> "Garlic cloves".
	/// </summary>
	private static string PluralizeEnglish(string name)
	{
		var ofIndex = name.IndexOf(" of ", StringComparison.Ordinal);
		var end = ofIndex > 0 ? ofIndex : name.Length;
		var start = name.LastIndexOf(' ', end - 1) + 1;
		return name[..start] + PluralizeEnglishWord(name[start..end]) + name[end..];
	}

	/// <summary>
	/// Box -> boxes, berry -> berries, egg -> eggs.
	/// </summary>
	private static string PluralizeEnglishWord(string word)
	{
		if (word.EndsWith('s') || word.EndsWith('x') || word.EndsWith('z') || word.EndsWith("ch") || word.EndsWith("sh"))
			return word + "es";
		if (word.Length > 1 && word.EndsWith('y') && !"aeiou".Contains(word[^2]))
			return word[..^1] + "ies";
		return word + "s";
	}
}
