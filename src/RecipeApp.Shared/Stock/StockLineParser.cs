using System.Globalization;
using System.Text.RegularExpressions;
using RecipeApp.Shared.Units;

namespace RecipeApp.Shared.Stock;

// One product read from a typed or dictated list. Name is what's left once the amount is removed.
// PackageCount: number of boxes, jars, bottles ("2 boîtes de thon"); PackageSize and Unit then describe one of them when given.
// Without packages, Quantity is the amount in Unit ("1 kg"), or a bare number ("6 œufs") when Unit is null.
public record ParsedStockLine(string Text, string Name, decimal? Quantity, InputUnit? Unit, decimal? PackageCount, decimal? PackageSize);

public static partial class StockLineParser
{
	public const int MaxLines = 100;
	public const int MaxNameLength = 100;

	private const string Number = @"\d+(?:[.,]\d+)?|\d+/\d+|un|une|deux|trois|quatre|cinq|six|sept|huit|neuf|dix|onze|douze|quinze|vingt|trente|demi|half|one|two|three|four|five|six|ten|twelve";
	private const string Unit = @"kilogrammes?|kilos?|kg|grammes?|gr|g|millilitres?|ml|centilitres?|cl|litres?|l|pi[eè]ces?|pcs?";
	private const string Package = @"bo[iî]tes?|paquets?|pots?|bouteilles?|sachets?|briques?|conserves?|barquettes?|canettes?|bocal|bocaux|tubes?|tablettes?|plaquettes?|filets?|bottes?|cans?|jars?|bottles?|packs?|packets?|boxes|box|bags?";
	private const string Link = @"(?:(?:de|du|des|of)\s+|d')?";

	private static readonly Dictionary<string, decimal> NumberWords = new()
	{
		["un"] = 1, ["une"] = 1, ["one"] = 1, ["deux"] = 2, ["two"] = 2, ["trois"] = 3, ["three"] = 3, ["quatre"] = 4, ["four"] = 4,
		["cinq"] = 5, ["five"] = 5, ["six"] = 6, ["sept"] = 7, ["huit"] = 8, ["neuf"] = 9, ["dix"] = 10, ["ten"] = 10,
		["onze"] = 11, ["douze"] = 12, ["twelve"] = 12, ["quinze"] = 15, ["vingt"] = 20, ["trente"] = 30, ["demi"] = 0.5m, ["half"] = 0.5m
	};

	// "3 x 100 g de yaourt"
	[GeneratedRegex($@"^(?<count>{Number})\s*[x×]\s*(?<size>{Number})\s*(?<unit>{Unit})(?=\s|$)\s*{Link}(?<name>.+)$", RegexOptions.IgnoreCase)]
	private static partial Regex CountTimesSize();

	// "2 paquets de 500 g de pâtes"
	[GeneratedRegex($@"^(?<count>{Number})\s+(?<package>{Package})\s+(?:de\s+|of\s+)?(?<size>{Number})\s*(?<unit>{Unit})(?=\s|$)\s*{Link}(?<name>.+)$", RegexOptions.IgnoreCase)]
	private static partial Regex PackagesWithSize();

	// "2 boîtes de thon"
	[GeneratedRegex($@"^(?<count>{Number})\s+(?<package>{Package})(?=\s|$)\s*{Link}(?<name>.+)$", RegexOptions.IgnoreCase)]
	private static partial Regex Packages();

	// "1 kg de farine", "500g beurre"
	[GeneratedRegex($@"^(?<quantity>{Number})\s*(?<unit>{Unit})(?=\s|$)\s*{Link}(?<name>.+)$", RegexOptions.IgnoreCase)]
	private static partial Regex QuantityWithUnit();

	// "6 œufs"
	[GeneratedRegex($@"^(?<quantity>{Number})\s+{Link}(?<name>.+)$", RegexOptions.IgnoreCase)]
	private static partial Regex BareQuantity();

	// "farine 1 kg", "yaourts 4 x 125 g", "œufs 6"
	[GeneratedRegex($@"^(?<name>.+?)\s*[:\-]?\s+(?:(?<count>{Number})\s*[x×]\s*)?(?<quantity>{Number})\s*(?<unit>{Unit})?$", RegexOptions.IgnoreCase)]
	private static partial Regex TrailingQuantity();

	// Separators between products: new lines, commas (not inside "1,5"), semicolons, and "et" before an amount
	[GeneratedRegex($@"[\r\n;]+|,(?!\d)|\s+(?:et|and)\s+(?=(?:{Number})\b)", RegexOptions.IgnoreCase)]
	private static partial Regex Separators();

	[GeneratedRegex($@"^(?:{Unit})$", RegexOptions.IgnoreCase)]
	private static partial Regex WholeUnit();

	[GeneratedRegex(@"^(?:(?:le|la|les|du|de\s+la|des|the|some)\s+|l'|d')", RegexOptions.IgnoreCase)]
	private static partial Regex LeadingArticle();

	[GeneratedRegex(@"^[\s\-•*·]+|^\d+[.)]\s+")]
	private static partial Regex ListMarker();

	[GeneratedRegex(@"\b(?:une\s+)?(?<half>demi-)?douzaines?\s+(?:d'|de\s+)", RegexOptions.IgnoreCase)]
	private static partial Regex Dozen();

	/// <summary>
	/// Cuts a typed or dictated text ("6 œufs, 1 kg de farine et 2 boîtes de thon") into products,
	/// reading the amount of each when there is one. Blank pieces are skipped.
	/// </summary>
	public static List<ParsedStockLine> Parse(string text)
	{
		return Separators().Split(text)
			.Select(piece => ParseLine(piece))
			.OfType<ParsedStockLine>()
			.Take(MaxLines)
			.ToList();
	}

	/// <summary>
	/// Reads one product; null when nothing is left to name it ("2 kg" alone, or a blank piece).
	/// </summary>
	public static ParsedStockLine? ParseLine(string piece)
	{
		var text = ListMarker().Replace(piece.Replace('’', '\'').Replace('‘', '\'').Trim().TrimEnd('.'), "").Trim();
		if (text.Length == 0)
			return null;

		// "une douzaine d'œufs" -> "12 œufs"
		var line = Dozen().Replace(text, match => match.Groups["half"].Success ? "6 " : "12 ");

		ParsedStockLine? parsed = null;
		Match match;
		if ((match = CountTimesSize().Match(line)).Success || (match = PackagesWithSize().Match(line)).Success)
			parsed = new ParsedStockLine(text, match.Groups["name"].Value, null, ReadUnit(match.Groups["unit"].Value), ReadNumber(match.Groups["count"].Value), ReadNumber(match.Groups["size"].Value));
		else if ((match = Packages().Match(line)).Success)
			parsed = new ParsedStockLine(text, match.Groups["name"].Value, null, null, ReadNumber(match.Groups["count"].Value), null);
		else if ((match = QuantityWithUnit().Match(line)).Success)
			parsed = new ParsedStockLine(text, match.Groups["name"].Value, ReadNumber(match.Groups["quantity"].Value), ReadUnit(match.Groups["unit"].Value), null, null);
		else if ((match = BareQuantity().Match(line)).Success)
			parsed = new ParsedStockLine(text, match.Groups["name"].Value, ReadNumber(match.Groups["quantity"].Value), null, null, null);
		else if ((match = TrailingQuantity().Match(line)).Success)
			parsed = ReadTrailing(text, match);

		parsed ??= new ParsedStockLine(text, line, null, null, null, null);
		var name = CleanName(parsed.Name);
		if (name.Length == 0 || ReadUnit(name) is not null)
			return null;
		return parsed with { Name = name };
	}

	/// <summary>
	/// Builds the line when the amount comes after the name; "yaourts 4 x 125 g" are packages.
	/// </summary>
	private static ParsedStockLine ReadTrailing(string text, Match match)
	{
		var name = match.Groups["name"].Value;
		var unit = match.Groups["unit"].Success ? ReadUnit(match.Groups["unit"].Value) : null;
		var quantity = ReadNumber(match.Groups["quantity"].Value);
		if (match.Groups["count"].Success)
			return new ParsedStockLine(text, name, null, unit, ReadNumber(match.Groups["count"].Value), quantity);
		return new ParsedStockLine(text, name, quantity, unit, null, null);
	}

	/// <summary>
	/// Removes the article left in front of the name ("du beurre" -> "beurre") and cuts it to the maximum length.
	/// </summary>
	private static string CleanName(string name)
	{
		var cleaned = LeadingArticle().Replace(name.Trim(), "").Trim().TrimEnd(':', '-').Trim();
		return cleaned.Length > MaxNameLength ? cleaned[..MaxNameLength].Trim() : cleaned;
	}

	/// <summary>
	/// Reads "6", "1,5", "1.5", "1/2" or a number word ("deux", "demi"); null when it isn't one.
	/// </summary>
	public static decimal? ReadNumber(string text)
	{
		var value = text.Trim().ToLowerInvariant();
		if (NumberWords.TryGetValue(value, out var word))
			return word;

		var slash = value.IndexOf('/');
		if (slash > 0
			&& decimal.TryParse(value[..slash], NumberStyles.None, CultureInfo.InvariantCulture, out var numerator)
			&& decimal.TryParse(value[(slash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var denominator)
			&& denominator > 0)
			return Math.Round(numerator / denominator, 2);

		return decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ? number : null;
	}

	/// <summary>
	/// Reads a unit written in full or abbreviated ("kg", "kilos", "L", "pièces").
	/// </summary>
	public static InputUnit? ReadUnit(string text)
	{
		var value = text.Trim().ToLowerInvariant();
		if (!WholeUnit().IsMatch(value))
			return null;
		if (value is "kg" || value.StartsWith("kilo"))
			return InputUnit.Kilogram;
		if (value is "g" or "gr" || value.StartsWith("gramme"))
			return InputUnit.Gram;
		if (value is "ml" || value.StartsWith("millilitre"))
			return InputUnit.Milliliter;
		if (value is "cl" || value.StartsWith("centilitre"))
			return InputUnit.Centiliter;
		if (value is "l" || value.StartsWith("litre"))
			return InputUnit.Liter;
		if (value.StartsWith("pi") || value.StartsWith("pc"))
			return InputUnit.Piece;
		return null;
	}
}
