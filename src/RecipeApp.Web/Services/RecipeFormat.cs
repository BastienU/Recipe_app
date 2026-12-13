using System.Globalization;
using RecipeApp.Shared.Recipes;
using RecipeApp.Shared.Text;
using RecipeApp.Shared.Units;

namespace RecipeApp.Web.Services;

/// <summary>
/// French texts shown for recipes: course, difficulty, durations, quantities.
/// </summary>
public static class RecipeFormat
{
	private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

	public static readonly IReadOnlyList<(string Value, string Label)> Courses =
	[
		("Starter", "Entrée"),
		("Main", "Plat"),
		("Dessert", "Dessert")
	];

	/// <summary>
	/// "Entrée", "Plat" or "Dessert".
	/// </summary>
	public static string Course(string course)
	{
		return Courses.FirstOrDefault(c => c.Value == course).Label ?? "";
	}

	public static readonly IReadOnlyList<(int Value, string Label)> Difficulties =
	[
		(1, "Facile"),
		(2, "Moyen"),
		(3, "Difficile")
	];

	/// <summary>
	/// "Facile", "Moyen" or "Difficile".
	/// </summary>
	public static string Difficulty(int difficulty)
	{
		return Difficulties.FirstOrDefault(d => d.Value == difficulty).Label ?? "";
	}

	/// <summary>
	/// "45 min", "1 h", "1 h 15".
	/// </summary>
	public static string Duration(int minutes)
	{
		if (minutes < 60)
			return $"{minutes} min";
		return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60:00}";
	}

	/// <summary>
	/// Quantity of a recipe ingredient in the author's unit, scaled by the servings factor:
	/// "2 c. à soupe", "300 g", "3", or "selon le goût". Eggs and other whole-only pieces are rounded up.
	/// </summary>
	public static string Quantity(RecipeIngredientDto ingredient, decimal factor)
	{
		if (ingredient.Quantity == 0 || ingredient.DisplayUnit is null)
			return "selon le goût";

		var unit = ingredient.DisplayUnit.Value;
		var value = UnitConverter.FromBase(ingredient.Quantity * factor, unit, ingredient.Ingredient.BaseUnit, ingredient.Ingredient.UnitWeightGrams);
		if (unit == InputUnit.Piece && ingredient.Ingredient.WholeOnly)
			value = Math.Ceiling(value);
		var number = Math.Round(value, 2).ToString("0.##", French);
		return unit == InputUnit.Piece ? number : $"{number} {StockLabels.Unit(unit)}";
	}

	/// <summary>
	/// Ingredient name, in the plural when counted as 2 pieces or more ("3 œufs").
	/// </summary>
	public static string Name(RecipeIngredientDto ingredient, decimal factor)
	{
		var name = ingredient.Ingredient.Name;
		if (ingredient.DisplayUnit != InputUnit.Piece)
			return name;

		var count = UnitConverter.FromBase(ingredient.Quantity * factor, InputUnit.Piece, ingredient.Ingredient.BaseUnit, ingredient.Ingredient.UnitWeightGrams);
		if (ingredient.Ingredient.WholeOnly)
			count = Math.Ceiling(count);
		return IngredientNameFormatter.UsesPlural(count)
			? IngredientNameFormatter.Pluralize(name, ingredient.Ingredient.PluralName, AppCulture.Current)
			: name;
	}
}
