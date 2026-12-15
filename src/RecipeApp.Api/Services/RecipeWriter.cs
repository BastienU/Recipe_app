using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Data;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Recipes;
using RecipeApp.Shared.Units;

namespace RecipeApp.Api.Services;

/// <summary>
/// Validation and writing of a recipe's content, shared by the recipe routes and the shipped recipes import.
/// </summary>
public static class RecipeWriter
{
	private const int MaxTitleLength = 150;
	private const int MaxDescriptionLength = 2000;
	private const int MaxStepLength = 1000;
	private const int MaxSteps = 50;
	private const int MaxServings = 50;
	private const int MaxMinutes = 2880;
	private const int MaxSourceLength = 200;
	private const int MaxSourceUrlLength = 500;

	/// <summary>
	/// Checks the request and copies it into the recipe, replacing its ingredients, steps and utensils.
	/// Returns the validation errors; the recipe must not be saved when there are some.
	/// </summary>
	public static async Task<Dictionary<string, string[]>> ApplyAsync(Recipe recipe, SaveRecipeRequest request, AppDbContext db)
	{
		var errors = new Dictionary<string, string[]>();
		var title = request.Title?.Trim() ?? "";
		var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
		var steps = (request.Steps ?? []).Select(s => s?.Trim() ?? "").Where(s => s.Length > 0).ToList();
		var requestedIngredients = request.Ingredients ?? [];

		if (title.Length == 0 || title.Length > MaxTitleLength)
			errors["Title"] = [$"The title must be 1 to {MaxTitleLength} characters long."];
		if (description?.Length > MaxDescriptionLength)
			errors["Description"] = [$"The description must be at most {MaxDescriptionLength} characters long."];
		if (request.Servings < 1 || request.Servings > MaxServings)
			errors["Servings"] = [$"Servings must be between 1 and {MaxServings}."];
		if (request.PrepTimeMinutes < 0 || request.PrepTimeMinutes > MaxMinutes || request.CookTimeMinutes < 0 || request.CookTimeMinutes > MaxMinutes)
			errors["Times"] = [$"Times must be between 0 and {MaxMinutes} minutes."];
		if (!Enum.IsDefined((Difficulty)request.Difficulty))
			errors["Difficulty"] = ["Difficulty must be 1, 2 or 3."];
		var course = recipe.Course;
		if (request.Course is not null && !(Enum.TryParse(request.Course, out course) && Enum.IsDefined(course)))
			errors["Course"] = ["Course must be Starter, Main or Dessert."];
		var source = string.IsNullOrWhiteSpace(request.Source) ? null : request.Source.Trim();
		var sourceUrl = string.IsNullOrWhiteSpace(request.SourceUrl) ? null : request.SourceUrl.Trim();
		if (source?.Length > MaxSourceLength)
			errors["Source"] = [$"The source is at most {MaxSourceLength} characters."];
		if (sourceUrl is not null && (sourceUrl.Length > MaxSourceUrlLength || !Uri.TryCreate(sourceUrl, UriKind.Absolute, out var link) || link.Scheme is not ("http" or "https")))
			errors["SourceUrl"] = ["The source link must be a web address (http or https)."];
		if (steps.Count == 0 || steps.Count > MaxSteps || steps.Any(s => s.Length > MaxStepLength))
			errors["Steps"] = [$"A recipe needs 1 to {MaxSteps} steps of at most {MaxStepLength} characters."];
		if (requestedIngredients.Count == 0)
			errors["Ingredients"] = ["A recipe needs at least one ingredient."];
		else if (requestedIngredients.Select(i => i.IngredientId).Distinct().Count() != requestedIngredients.Count)
			errors["Ingredients"] = ["Each ingredient can only appear once."];

		var utensils = new List<Utensil>();
		foreach (var name in request.Utensils ?? [])
		{
			if (Enum.TryParse<Utensil>(name, out var utensil) && Enum.IsDefined(utensil))
				utensils.Add(utensil);
			else
				errors["Utensils"] = ["Unknown utensil."];
		}

		var ingredientIds = requestedIngredients.Select(i => i.IngredientId).ToList();
		var ingredients = await db.Ingredients.Where(i => ingredientIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id);
		var recipeIngredients = new List<RecipeIngredient>();
		foreach (var requested in requestedIngredients)
		{
			if (!ingredients.TryGetValue(requested.IngredientId, out var ingredient))
			{
				errors["Ingredients"] = ["Unknown ingredient."];
				continue;
			}

			var toTaste = requested.Quantity is null or 0;
			decimal quantity = 0;
			if (!toTaste)
			{
				var converted = requested.Unit is null || requested.Quantity < 0
					? null
					: UnitConverter.ToBase(requested.Quantity!.Value, requested.Unit.Value, ingredient.BaseUnit.ToString(), ingredient.UnitWeightGrams);
				if (converted is null or <= 0)
				{
					errors["Ingredients"] = ["A quantity or unit doesn't fit its ingredient."];
					continue;
				}
				quantity = converted.Value;
			}

			recipeIngredients.Add(new RecipeIngredient
			{
				IngredientId = ingredient.Id,
				Quantity = quantity,
				DisplayUnit = toTaste ? null : requested.Unit.ToString(),
				IsOptional = requested.IsOptional
			});
		}

		if (errors.Count > 0)
			return errors;

		recipe.Title = title;
		recipe.Description = description;
		recipe.Language = IngredientCatalog.NormalizeCulture(request.Language);
		recipe.Servings = request.Servings;
		recipe.PrepTimeMinutes = request.PrepTimeMinutes;
		recipe.CookTimeMinutes = request.CookTimeMinutes;
		recipe.Difficulty = (Difficulty)request.Difficulty;
		recipe.Course = course;
		recipe.Source = source;
		recipe.SourceUrl = sourceUrl;
		ReplaceIngredients(recipe, recipeIngredients);
		ReplaceSteps(recipe, steps);
		ReplaceUtensils(recipe, utensils.Distinct().ToList());
		return errors;
	}

	/// <summary>
	/// Updates the rows in place rather than deleting and re-adding them: a removed row and a new one
	/// with the same key (same recipe and ingredient) in a single save would collide.
	/// </summary>
	private static void ReplaceIngredients(Recipe recipe, List<RecipeIngredient> wanted)
	{
		recipe.Ingredients.RemoveAll(existing => wanted.All(w => w.IngredientId != existing.IngredientId));
		foreach (var ingredient in wanted)
		{
			var existing = recipe.Ingredients.FirstOrDefault(e => e.IngredientId == ingredient.IngredientId);
			if (existing is null)
			{
				recipe.Ingredients.Add(ingredient);
				continue;
			}
			existing.Quantity = ingredient.Quantity;
			existing.DisplayUnit = ingredient.DisplayUnit;
			existing.IsOptional = ingredient.IsOptional;
		}
	}

	/// <summary>
	/// Same idea for the steps: the texts are rewritten position by position, because of the
	/// unique (recipe, position) index.
	/// </summary>
	private static void ReplaceSteps(Recipe recipe, List<string> texts)
	{
		var ordered = recipe.Steps.OrderBy(s => s.Position).ToList();
		for (var i = 0; i < texts.Count; i++)
		{
			if (i < ordered.Count)
				ordered[i].Text = texts[i];
			else
				recipe.Steps.Add(new RecipeStep { Position = i + 1, Text = texts[i] });
		}
		foreach (var surplus in ordered.Skip(texts.Count))
			recipe.Steps.Remove(surplus);
	}

	/// <summary>
	/// Removes the utensils no longer needed and adds the new ones.
	/// </summary>
	private static void ReplaceUtensils(Recipe recipe, List<Utensil> wanted)
	{
		recipe.Utensils.RemoveAll(existing => !wanted.Contains(existing.Utensil));
		foreach (var utensil in wanted.Where(w => recipe.Utensils.All(e => e.Utensil != w)))
			recipe.Utensils.Add(new RecipeUtensil { Utensil = utensil });
	}
}
