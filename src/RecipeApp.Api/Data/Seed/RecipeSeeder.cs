using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Services;
using RecipeApp.Domain.Entities;
using RecipeApp.Shared.Recipes;
using RecipeApp.Shared.Units;

namespace RecipeApp.Api.Data.Seed;

// Quantity and Unit missing means "to taste"
public record RecipeSeedIngredient(string Code, decimal? Quantity, InputUnit? Unit, bool Optional);

public record RecipeSeedEntry(
	string Code,
	string Title,
	string? Description,
	int Servings,
	int PrepTimeMinutes,
	int CookTimeMinutes,
	int Difficulty,
	List<string> Utensils,
	List<RecipeSeedIngredient> Ingredients,
	List<string> Steps,
	string? Course = null,
	string? Source = null,
	string? SourceUrl = null);

public class RecipeSeeder(AppDbContext db, ILogger<RecipeSeeder> logger)
{
	private const string ResourceName = "RecipeApp.Api.Seed.recipes.json";
	private const string Language = IngredientCatalog.DefaultCulture;
	private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() }
	};

	/// <summary>
	/// Adds or updates the recipes shipped in Data/Seed/recipes.json, matched on their code.
	/// Must run after the ingredient import, since recipes refer to ingredients by code.
	/// A recipe that doesn't pass validation is skipped and logged, it doesn't stop the API.
	/// </summary>
	public async Task SeedAsync()
	{
		var entries = LoadEntries();
		var ingredientIds = await db.Ingredients
			.Where(i => i.Code != null)
			.ToDictionaryAsync(i => i.Code!, i => i.Id);
		var existing = await db.Recipes
			.Where(r => r.Code != null)
			.Include(r => r.Ingredients)
			.Include(r => r.Steps)
			.Include(r => r.Utensils)
			.AsSplitQuery()
			.ToDictionaryAsync(r => r.Code!);

		var skipped = 0;
		foreach (var entry in entries)
		{
			var unknown = entry.Ingredients.Where(i => !ingredientIds.ContainsKey(i.Code)).Select(i => i.Code).ToList();
			if (unknown.Count > 0)
			{
				logger.LogWarning("Recipe seed {Code} skipped: unknown ingredients {Unknown}", entry.Code, string.Join(", ", unknown));
				skipped++;
				continue;
			}

			var isNew = !existing.TryGetValue(entry.Code, out var recipe);
			recipe ??= new Recipe { Code = entry.Code, Title = entry.Title, Language = Language };

			var request = new SaveRecipeRequest(
				entry.Title,
				entry.Description,
				Language,
				entry.Servings,
				entry.PrepTimeMinutes,
				entry.CookTimeMinutes,
				entry.Difficulty,
				entry.Ingredients.Select(i => new SaveRecipeIngredient(ingredientIds[i.Code], i.Quantity, i.Unit, i.Optional)).ToList(),
				entry.Steps,
				entry.Utensils,
				entry.Course,
				entry.Source,
				entry.SourceUrl);
			var errors = await RecipeWriter.ApplyAsync(recipe, request, db);
			if (errors.Count > 0)
			{
				logger.LogWarning("Recipe seed {Code} skipped: {Errors}", entry.Code, string.Join(" ", errors.SelectMany(e => e.Value)));
				skipped++;
				continue;
			}

			if (isNew)
				db.Recipes.Add(recipe);
		}

		var changes = await db.SaveChangesAsync();
		logger.LogInformation("Recipe seed: {Count} entries, {Skipped} skipped, {Changes} rows written", entries.Count, skipped, changes);
	}

	/// <summary>
	/// Reads the JSON file embedded in the assembly.
	/// </summary>
	private static List<RecipeSeedEntry> LoadEntries()
	{
		using var stream = typeof(RecipeSeeder).Assembly.GetManifestResourceStream(ResourceName)
			?? throw new InvalidOperationException($"Embedded resource {ResourceName} not found.");
		return JsonSerializer.Deserialize<List<RecipeSeedEntry>>(stream, JsonOptions)!;
	}
}
