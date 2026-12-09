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
	public static readonly string[] Cultures = ["fr", "en"];
	private const double MinScore = 0.6;

	private record Entry(IngredientDto Ingredient, string NormalizedText, string? Alias);
	private record Snapshot(Dictionary<string, List<IngredientDto>> Ingredients, Dictionary<string, List<Entry>> Entries);

	private readonly SemaphoreSlim loadLock = new(1, 1);
	private volatile Snapshot? snapshot;

	/// <summary>
	/// Returns "fr" or "en", French being the default.
	/// </summary>
	public static string NormalizeCulture(string? culture)
	{
		return culture == "en" ? "en" : "fr";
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
			entries[culture] = cultureEntries;
		}
		return new Snapshot(byCulture, entries);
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
