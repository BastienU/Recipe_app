using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Data;
using RecipeApp.Domain.Entities;
using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Text;

namespace RecipeApp.Api.Services;

/// <summary>
/// In-memory copy of the ingredient reference (a few hundred rows), so that searching
/// with typo tolerance doesn't hit the database at every keystroke.
/// </summary>
public class IngredientCatalog(IServiceScopeFactory scopes)
{
	public const string DefaultCulture = "fr";
	public static readonly string[] Cultures = [DefaultCulture, "en"];
	private const double MinScore = 0.6;
	private const double MatchScore = 0.8;
	private const double WordPenalty = 0.95;
	private const int MaxAlternatives = 4;

	private record Entry(IngredientDto Ingredient, string NormalizedText, string? Alias);
	private record Snapshot(Dictionary<string, List<IngredientDto>> Ingredients, Dictionary<string, IReadOnlyDictionary<int, IngredientDto>> ById, Dictionary<string, List<Entry>> Entries);

	private readonly SemaphoreSlim loadLock = new(1, 1);
	private volatile Snapshot? snapshot;

	/// <summary>
	/// Returns "fr" or "en", French being the default.
	/// </summary>
	public static string NormalizeCulture(string? culture)
	{
		return culture == "en" ? "en" : DefaultCulture;
	}

	/// <summary>
	/// Returns every ingredient named in the given language, sorted by name.
	/// </summary>
	public async Task<List<IngredientDto>> GetAllAsync(string culture)
	{
		var data = await GetSnapshotAsync();
		return data.Ingredients[culture];
	}

	/// <summary>
	/// Returns every ingredient named in the given language, by id.
	/// </summary>
	public async Task<IReadOnlyDictionary<int, IngredientDto>> GetByIdAsync(string culture)
	{
		var data = await GetSnapshotAsync();
		return data.ById[culture];
	}

	/// <summary>
	/// Returns the ingredients whose name or alias best matches the typed text, best first.
	/// </summary>
	public async Task<List<IngredientSuggestionDto>> SearchAsync(string query, string culture, int max)
	{
		var normalized = TextNormalizer.Normalize(query);
		if (normalized.Length == 0)
			return [];

		var data = await GetSnapshotAsync();
		return data.Entries[culture]
			.Select(entry => (entry, score: IngredientMatcher.Score(normalized, entry.NormalizedText)))
			.Where(match => match.score >= MinScore)
			.GroupBy(match => match.entry.Ingredient.Id)
			.Select(group => group.OrderByDescending(match => match.score).ThenBy(match => match.entry.Alias is null ? 0 : 1).First())
			.OrderByDescending(match => match.score)
			.ThenBy(match => match.entry.Ingredient.Name.Length)
			.Take(max)
			.Select(match => new IngredientSuggestionDto(match.entry.Ingredient, Math.Round(match.score, 2), match.entry.Alias))
			.ToList();
	}

	/// <summary>
	/// Finds the ingredient a quick entry name stands for: the whole name first, then each of its words
	/// ("yaourt nature bio" -> "Yaourt"), slightly less trusted. Best is null when nothing is close enough.
	/// </summary>
	public async Task<IngredientMatchDto> MatchAsync(string name, string culture)
	{
		var candidates = await SearchAsync(name, culture, MaxAlternatives + 1);
		if (candidates.FirstOrDefault()?.Score is not >= MatchScore)
			foreach (var word in name.Split([' ', '\'', '-'], StringSplitOptions.RemoveEmptyEntries).Where(w => TextNormalizer.Normalize(w).Length >= 3))
				candidates.AddRange((await SearchAsync(word, culture, 3)).Select(s => s with { Score = Math.Round(s.Score * WordPenalty, 2) }));

		var ranked = candidates
			.OrderByDescending(s => s.Score)
			.ThenBy(s => s.Ingredient.Name.Length)
			.DistinctBy(s => s.Ingredient.Id)
			.ToList();
		var best = ranked.FirstOrDefault(s => s.Score >= MatchScore);
		var alternatives = ranked
			.Where(s => s != best)
			.Take(MaxAlternatives)
			.Select(s => s.Ingredient)
			.ToList();
		return new IngredientMatchDto(name, best?.Ingredient, best?.MatchedAlias, alternatives);
	}

	/// <summary>
	/// Forgets the copy; the next call reloads it from the database (after an ingredient was added).
	/// </summary>
	public void Invalidate()
	{
		snapshot = null;
	}

	/// <summary>
	/// Returns the in-memory copy, loading it once even if several requests arrive together.
	/// </summary>
	private async Task<Snapshot> GetSnapshotAsync()
	{
		var current = snapshot;
		if (current is not null)
			return current;

		await loadLock.WaitAsync();
		try
		{
			snapshot ??= await LoadAsync();
			return snapshot;
		}
		finally
		{
			loadLock.Release();
		}
	}

	/// <summary>
	/// Reads the ingredients, their names and aliases, and prepares one list per language.
	/// </summary>
	private async Task<Snapshot> LoadAsync()
	{
		using var scope = scopes.CreateScope();
		var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		var ingredients = await db.Ingredients
			.AsNoTracking()
			.Include(i => i.Translations)
			.Include(i => i.Aliases)
			.ToListAsync();

		var byCulture = new Dictionary<string, List<IngredientDto>>();
		var byId = new Dictionary<string, IReadOnlyDictionary<int, IngredientDto>>();
		var entries = new Dictionary<string, List<Entry>>();
		foreach (var culture in Cultures)
		{
			var dtos = new List<IngredientDto>();
			var cultureEntries = new List<Entry>();
			foreach (var ingredient in ingredients)
			{
				var dto = ToDto(ingredient, culture);
				if (dto is null)
					continue;

				dtos.Add(dto);
				cultureEntries.Add(new Entry(dto, TextNormalizer.Normalize(dto.Name), null));
				foreach (var alias in ingredient.Aliases.Where(a => a.Culture == culture))
					cultureEntries.Add(new Entry(dto, TextNormalizer.Normalize(alias.Alias), alias.Alias));
			}
			byCulture[culture] = dtos.OrderBy(d => d.Name, StringComparer.Create(new System.Globalization.CultureInfo(culture), true)).ToList();
			byId[culture] = dtos.ToDictionary(d => d.Id);
			entries[culture] = cultureEntries;
		}
		return new Snapshot(byCulture, byId, entries);
	}

	/// <summary>
	/// Names the ingredient in the requested language, falling back to any other language
	/// (an ingredient added by a French user has no English name yet).
	/// </summary>
	public static IngredientDto? ToDto(Ingredient ingredient, string culture)
	{
		var translation = ingredient.Translations.FirstOrDefault(t => t.Culture == culture)
			?? ingredient.Translations.FirstOrDefault();
		if (translation is null)
			return null;

		return new IngredientDto(
			ingredient.Id,
			translation.Name,
			translation.PluralName,
			ingredient.Category.ToString(),
			ingredient.BaseUnit.ToString(),
			ingredient.IsPantryStaple,
			ingredient.ParentId,
			ingredient.UnitWeightGrams,
			ingredient.WholeOnly);
	}
}
