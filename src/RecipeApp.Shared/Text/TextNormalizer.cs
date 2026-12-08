using System.Globalization;
using System.Text;

namespace RecipeApp.Shared.Text;

public static class TextNormalizer
{
	/// <summary>
	/// Reduces a text to lowercase letters and digits, without accents, spaces or punctuation,
	/// so that "Noix de coco", "noix-de-coco" and "noixdecoco" compare equal.
	/// </summary>
	public static string Normalize(string text)
	{
		var lowered = text.ToLowerInvariant().Replace("œ", "oe").Replace("æ", "ae");
		var builder = new StringBuilder(lowered.Length);
		foreach (var c in lowered.Normalize(NormalizationForm.FormD))
			if (char.IsLetterOrDigit(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
				builder.Append(c);
		return builder.ToString();
	}
}
