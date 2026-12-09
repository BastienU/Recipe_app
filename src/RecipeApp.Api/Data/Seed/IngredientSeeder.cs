using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Api.Data.Seed;

public record IngredientSeedName(string Name, string? Plural, List<string>? Aliases);

public record IngredientSeedEntry(
	string Code,
	IngredientCategory Category,
	BaseUnit Unit,
	decimal? UnitWeightGrams,
	string? Parent,
	bool PantryStaple,
	IngredientSeedName Fr,
	IngredientSeedName En,
	bool WholeOnly = false);

public class IngredientSeeder(AppDbContext db, ILogger<IngredientSeeder> logger)
{
	private const string ResourceName = "RecipeApp.Api.Seed.ingredients.json";
	private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() }
	};

	/// <summary>
	/// Adds or updates the ingredients shipped in Data/Seed/ingredients.json, matched on their code.
	/// Ingredients added by users are left untouched, unless one has the exact name of a shipped
	/// ingredient: it is then adopted instead of being duplicated.
	/// </summary>
	public async Task SeedAsync()
	{
		var entries = LoadEntries();
		var ingredients = await db.Ingredients
			.Include(i => i.Translations)
			.Include(i => i.Aliases)
			.ToListAsync();
		var byCode = ingredients.Where(i => i.Code is not null).ToDictionary(i => i.Code!);

		foreach (var entry in entries)
		{
			if (!byCode.TryGetValue(entry.Code, out var ingredient))
			{
				ingredient = ingredients.FirstOrDefault(i => i.Code is null && i.Translations.Any(t =>
					(t.Culture == "fr" && t.Name == entry.Fr.Name) || (t.Culture == "en" && t.Name == entry.En.Name)));
				if (ingredient is null)
				{
					ingredient = new Ingredient();
					db.Ingredients.Add(ingredient);
				}
				ingredient.Code = entry.Code;
				byCode[entry.Code] = ingredient;
			}

			ingredient.Category = entry.Category;
			ingredient.BaseUnit = entry.Unit;
			ingredient.UnitWeightGrams = entry.UnitWeightGrams;
			ingredient.IsPantryStaple = entry.PantryStaple;
			ingredient.WholeOnly = entry.WholeOnly;
			ApplyName(ingredient, "fr", entry.Fr);
			ApplyName(ingredient, "en", entry.En);
		}

		foreach (var entry in entries)
			byCode[entry.Code].Parent = entry.Parent is null ? null : byCode[entry.Parent];

		var changes = await db.SaveChangesAsync();
		logger.LogInformation("Ingredient seed: {Count} entries, {Changes} rows written", entries.Count, changes);
	}

	/// <summary>
	/// Reads the JSON file embedded in the assembly.
	/// </summary>
	private static List<IngredientSeedEntry> LoadEntries()
	{
		using var stream = typeof(IngredientSeeder).Assembly.GetManifestResourceStream(ResourceName)
			?? throw new InvalidOperationException($"Embedded resource {ResourceName} not found.");
		return JsonSerializer.Deserialize<List<IngredientSeedEntry>>(stream, JsonOptions)!;
	}

	/// <summary>
	/// Sets the name, plural and aliases of one language as they are in the file.
	/// </summary>
	private static void ApplyName(Ingredient ingredient, string culture, IngredientSeedName name)
	{
		var translation = ingredient.Translations.FirstOrDefault(t => t.Culture == culture);
		if (translation is null)
		{
			translation = new IngredientTranslation { Culture = culture, Name = name.Name };
			ingredient.Translations.Add(translation);
		}
		translation.Name = name.Name;
		translation.PluralName = name.Plural;

		var aliases = name.Aliases ?? [];
		ingredient.Aliases.RemoveAll(a => a.Culture == culture && !aliases.Contains(a.Alias));
		foreach (var alias in aliases)
			if (!ingredient.Aliases.Any(a => a.Culture == culture && a.Alias == alias))
				ingredient.Aliases.Add(new IngredientAlias { Culture = culture, Alias = alias });
	}
}
