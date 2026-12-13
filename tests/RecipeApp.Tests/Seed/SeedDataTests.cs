using System.Text.Json;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Units;

namespace RecipeApp.Tests.Seed;

/// <summary>
/// The shipped JSON files are only read when the API starts: these tests catch their mistakes before that.
/// </summary>
public class SeedDataTests
{
	private static readonly JsonElement Ingredients = Load("ingredients.json");
	private static readonly JsonElement Recipes = Load("recipes.json");

	[Fact]
	public void Ingredients_HaveUniqueCodesAndKnownParents()
	{
		var codes = Ingredients.EnumerateArray().Select(i => i.GetProperty("code").GetString()).ToList();
		Assert.Equal(codes.Count, codes.Distinct().Count());

		foreach (var ingredient in Ingredients.EnumerateArray())
			if (ingredient.TryGetProperty("parent", out var parent))
				Assert.Contains(parent.GetString(), codes);
	}

	[Fact]
	public void Recipes_HaveUniqueCodes()
	{
		var codes = Recipes.EnumerateArray().Select(r => r.GetProperty("code").GetString()).ToList();
		Assert.Equal(codes.Count, codes.Distinct().Count());
	}

	[Fact]
	public void Recipes_UseKnownIngredientsWithFittingUnits()
	{
		var ingredients = Ingredients.EnumerateArray().ToDictionary(i => i.GetProperty("code").GetString()!);
		foreach (var recipe in Recipes.EnumerateArray())
		{
			var recipeCode = recipe.GetProperty("code").GetString();
			foreach (var item in recipe.GetProperty("ingredients").EnumerateArray())
			{
				var code = item.GetProperty("code").GetString()!;
				Assert.True(ingredients.TryGetValue(code, out var ingredient), $"{recipeCode}: unknown ingredient {code}");
				if (!item.TryGetProperty("unit", out var unitElement))
					continue;

				var unit = Enum.Parse<InputUnit>(unitElement.GetString()!);
				var baseUnit = ingredient.GetProperty("unit").GetString()!;
				decimal? unitWeight = ingredient.TryGetProperty("unitWeightGrams", out var weight) ? weight.GetDecimal() : null;
				var quantity = item.GetProperty("quantity").GetDecimal();
				Assert.True(UnitConverter.ToBase(quantity, unit, baseUnit, unitWeight) > 0, $"{recipeCode}: {unit} doesn't fit {code}");
			}
		}
	}

	[Fact]
	public void Recipes_HaveValidFields()
	{
		foreach (var recipe in Recipes.EnumerateArray())
		{
			var code = recipe.GetProperty("code").GetString();
			Assert.InRange(recipe.GetProperty("difficulty").GetInt32(), 1, 3);
			Assert.True(recipe.TryGetProperty("course", out var course) && Enum.TryParse<Course>(course.GetString(), out _), $"{code}: course must be Starter, Main or Dessert");
			Assert.InRange(recipe.GetProperty("servings").GetInt32(), 1, 50);
			Assert.NotEmpty(recipe.GetProperty("steps").EnumerateArray());
			Assert.NotEmpty(recipe.GetProperty("ingredients").EnumerateArray());
			foreach (var utensil in recipe.GetProperty("utensils").EnumerateArray())
				Assert.True(Enum.TryParse<Utensil>(utensil.GetString(), out _), $"{code}: unknown utensil {utensil}");
		}
	}

	/// <summary>
	/// Reads a seed file copied next to the test assembly.
	/// </summary>
	private static JsonElement Load(string fileName)
	{
		var path = Path.Combine(AppContext.BaseDirectory, "Seed", fileName);
		return JsonDocument.Parse(File.ReadAllText(path)).RootElement;
	}
}
