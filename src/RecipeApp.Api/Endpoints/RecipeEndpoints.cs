using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Auth;
using RecipeApp.Api.Data;
using RecipeApp.Api.Services;
using RecipeApp.Api.Validation;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Recipes;
using RecipeApp.Shared.Units;

namespace RecipeApp.Api.Endpoints;

public static class RecipeEndpoints
{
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
	/// Lists the recipes, optionally those whose title contains the searched text and of one course.
	/// </summary>
	private static async Task<IResult> GetRecipes(string? search, string? course, ClaimsPrincipal user, AppDbContext db)
	{
		var userId = user.GetUserId();
		var query = db.Recipes.AsNoTracking();
		if (RequestChecks.TryParseEnum<Course>(course, out var wanted, ignoreCase: true))
			query = query.Where(r => r.Course == wanted);
		if (!string.IsNullOrWhiteSpace(search))
			query = query.Where(r => EF.Functions.ILike(r.Title, $"%{search.Trim()}%"));

		var recipes = await query
			.OrderBy(r => r.Title)
			.Select(ToSummary(userId))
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
		var recipe = new Recipe { Title = "", Language = IngredientCatalog.DefaultCulture, AuthorId = user.GetUserId() };
		var errors = await RecipeWriter.ApplyAsync(recipe, request, db);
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

		var errors = await RecipeWriter.ApplyAsync(recipe, request, db);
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
	/// Loads a recipe with its steps, utensils and its ingredients' names.
	/// </summary>
	public static Task<Recipe?> LoadRecipeAsync(AppDbContext db, int recipeId, bool tracking)
	{
		var query = tracking ? db.Recipes : db.Recipes.AsNoTracking();
		return query
			.Include(r => r.Steps)
			.Include(r => r.Utensils)
			.Include(r => r.Ingredients).ThenInclude(ri => ri.Ingredient).ThenInclude(i => i.Translations)
			.AsSplitQuery()
			.FirstOrDefaultAsync(r => r.Id == recipeId);
	}

	/// <summary>
	/// Turns a recipe into its summary, in a database query or, once compiled, on loaded recipes
	/// (ingredients and utensils included). IsMine compares the author with the given user.
	/// </summary>
	public static Expression<Func<Recipe, RecipeSummaryDto>> ToSummary(int userId)
	{
		return r => new RecipeSummaryDto(
			r.Id,
			r.Title,
			r.Servings,
			r.PrepTimeMinutes,
			r.CookTimeMinutes,
			(int)r.Difficulty,
			r.Course.ToString(),
			r.Ingredients.Count,
			r.AuthorId == userId,
			r.Code != null,
			r.Utensils.Select(u => u.Utensil.ToString()).ToList());
	}

	/// <summary>
	/// Builds the DTO; ingredients, their translations, steps and utensils must be loaded.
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
			recipe.Course.ToString(),
			recipe.AuthorId == userId,
			recipe.Code is not null,
			recipe.Utensils.Select(u => u.Utensil.ToString()).OrderBy(u => u).ToList(),
			ingredients,
			recipe.Steps.OrderBy(s => s.Position).Select(s => s.Text).ToList(),
			recipe.Source,
			recipe.SourceUrl);
	}
}
