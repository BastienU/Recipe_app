using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Auth;
using RecipeApp.Api.Data;
using RecipeApp.Api.Services;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Recipes;
using RecipeApp.Shared.Units;

namespace RecipeApp.Api.Endpoints;

public static class RecipeEndpoints
{
	private const int MaxTitleLength = 150;
	private const int MaxDescriptionLength = 2000;
	private const int MaxStepLength = 1000;
	private const int MaxSteps = 50;
	private const int MaxServings = 50;
	private const int MaxMinutes = 2880;

	/// <summary>
	/// Maps the recipe routes. Every logged-in user sees every recipe; only its author can change it.
	/// </summary>
	public static void MapRecipeEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/recipes").RequireAuthorization();
		group.MapGet("/", GetRecipes);
		group.MapGet("/{recipeId:int}", GetRecipe);
		group.MapPost("/", CreateRecipe);
		group.MapPut("/{recipeId:int}", UpdateRecipe);
		group.MapDelete("/{recipeId:int}", DeleteRecipe);
	}

	/// <summary>
	/// Lists the recipes, optionally those whose title contains the searched text.
	/// </summary>
	private static async Task<IResult> GetRecipes(string? search, ClaimsPrincipal user, AppDbContext db)
	{
		var userId = user.GetUserId();
		var query = db.Recipes.AsNoTracking();
		if (!string.IsNullOrWhiteSpace(search))
			query = query.Where(r => EF.Functions.ILike(r.Title, $"%{search.Trim()}%"));

		var recipes = await query
			.OrderBy(r => r.Title)
			.Select(r => new RecipeSummaryDto(
				r.Id,
				r.Title,
				r.Servings,
				r.PrepTimeMinutes,
				r.CookTimeMinutes,
				(int)r.Difficulty,
				r.Ingredients.Count,
				r.AuthorId == userId))
			.ToListAsync();
		return Results.Ok(recipes);
	}

	/// <summary>
	/// Returns a recipe with its ingredients (named in the requested language) and its steps.
	/// </summary>
	private static async Task<IResult> GetRecipe(int recipeId, string? culture, ClaimsPrincipal user, AppDbContext db)
	{
		var recipe = await LoadRecipeAsync(db, recipeId, tracking: false);
		if (recipe is null)
			return Results.NotFound();
		return Results.Ok(ToDetailsDto(recipe, user.GetUserId(), IngredientCatalog.NormalizeCulture(culture)));
	}

	/// <summary>
	/// Creates a recipe authored by the user.
	/// </summary>
	private static async Task<IResult> CreateRecipe(SaveRecipeRequest request, string? culture, ClaimsPrincipal user, AppDbContext db)
	{
		var recipe = new Recipe { Title = "", Language = "fr", AuthorId = user.GetUserId() };
		var errors = await ApplyAsync(recipe, request, db);
		if (errors.Count > 0)
			return Results.ValidationProblem(errors);

		db.Recipes.Add(recipe);
		await db.SaveChangesAsync();

		var saved = await LoadRecipeAsync(db, recipe.Id, tracking: false);
		return Results.Created($"/api/recipes/{recipe.Id}", ToDetailsDto(saved!, user.GetUserId(), IngredientCatalog.NormalizeCulture(culture)));
	}

	/// <summary>
	/// Replaces a recipe's content. Author only.
	/// </summary>
	private static async Task<IResult> UpdateRecipe(int recipeId, SaveRecipeRequest request, string? culture, ClaimsPrincipal user, AppDbContext db)
	{
		var recipe = await LoadRecipeAsync(db, recipeId, tracking: true);
		if (recipe is null)
			return Results.NotFound();
		if (recipe.AuthorId != user.GetUserId())
			return Results.Forbid();

		var errors = await ApplyAsync(recipe, request, db);
		if (errors.Count > 0)
			return Results.ValidationProblem(errors);
		await db.SaveChangesAsync();

		var saved = await LoadRecipeAsync(db, recipe.Id, tracking: false);
		return Results.Ok(ToDetailsDto(saved!, user.GetUserId(), IngredientCatalog.NormalizeCulture(culture)));
	}

	/// <summary>
	/// Deletes a recipe. Author only.
	/// </summary>
	private static async Task<IResult> DeleteRecipe(int recipeId, ClaimsPrincipal user, AppDbContext db)
	{
		var recipe = await db.Recipes.FirstOrDefaultAsync(r => r.Id == recipeId);
		if (recipe is null)
			return Results.NotFound();
		if (recipe.AuthorId != user.GetUserId())
			return Results.Forbid();

		db.Recipes.Remove(recipe);
		await db.SaveChangesAsync();
		return Results.NoContent();
	}

	/// <summary>
	/// Loads a recipe with its steps and its ingredients' names.
	/// </summary>
	private static Task<Recipe?> LoadRecipeAsync(AppDbContext db, int recipeId, bool tracking)
	{
		var query = tracking ? db.Recipes : db.Recipes.AsNoTracking();
		return query
			.Include(r => r.Steps)
			.Include(r => r.Ingredients).ThenInclude(ri => ri.Ingredient).ThenInclude(i => i.Translations)
			.AsSplitQuery()
			.FirstOrDefaultAsync(r => r.Id == recipeId);
	}

	/// <summary>
	/// Checks the request and copies it into the recipe, replacing its ingredients and steps.
	/// Returns the validation errors; the recipe must not be saved when there are some.
	/// </summary>
	private static async Task<Dictionary<string, string[]>> ApplyAsync(Recipe recipe, SaveRecipeRequest request, AppDbContext db)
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
		if (steps.Count == 0 || steps.Count > MaxSteps || steps.Any(s => s.Length > MaxStepLength))
			errors["Steps"] = [$"A recipe needs 1 to {MaxSteps} steps of at most {MaxStepLength} characters."];
		if (requestedIngredients.Count == 0)
			errors["Ingredients"] = ["A recipe needs at least one ingredient."];
		else if (requestedIngredients.Select(i => i.IngredientId).Distinct().Count() != requestedIngredients.Count)
			errors["Ingredients"] = ["Each ingredient can only appear once."];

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
		ReplaceIngredients(recipe, recipeIngredients);
		ReplaceSteps(recipe, steps);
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
	/// Builds the DTO; ingredients, their translations and steps must be loaded.
	/// </summary>
	private static RecipeDetailsDto ToDetailsDto(Recipe recipe, int userId, string culture)
	{
		var ingredients = recipe.Ingredients
			.Select(ri => new RecipeIngredientDto(
				IngredientCatalog.ToDto(ri.Ingredient, culture)!,
				ri.Quantity,
				Enum.TryParse<InputUnit>(ri.DisplayUnit, out var unit) ? unit : null,
				ri.IsOptional))
			.OrderBy(ri => ri.IsOptional)
			.ThenBy(ri => ri.Ingredient.Name)
			.ToList();

		return new RecipeDetailsDto(
			recipe.Id,
			recipe.Title,
			recipe.Description,
			recipe.Language,
			recipe.Servings,
			recipe.PrepTimeMinutes,
			recipe.CookTimeMinutes,
			(int)recipe.Difficulty,
			recipe.AuthorId == userId,
			ingredients,
			recipe.Steps.OrderBy(s => s.Position).Select(s => s.Text).ToList());
	}
}
