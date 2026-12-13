using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Auth;
using RecipeApp.Api.Data;
using RecipeApp.Api.Filters;
using RecipeApp.Api.Services;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Recipes;
using RecipeApp.Shared.Suggestions;

namespace RecipeApp.Api.Endpoints;

public static class SuggestionEndpoints
{
	private const int MaxResults = 30;
	private const int DefaultMaxMissing = 2;

	/// <summary>
	/// Maps the "what do we eat?" route of a household, restricted to its members.
	/// </summary>
	public static void MapSuggestionEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapGet("/api/households/{householdId:int}/suggestions", GetSuggestions)
			.RequireAuthorization()
			.AddEndpointFilter<HouseholdMemberFilter>();
	}

	/// <summary>
	/// Returns the recipes the household can cook with its stock and utensils, best first, optionally of one course.
	/// The client sends its own date (today), so that "expires soon" follows the user's time zone.
	/// </summary>
	private static async Task<IResult> GetSuggestions(
		int householdId,
		int? maxPrepMinutes,
		int? maxCookMinutes,
		int? maxTotalMinutes,
		int? maxDifficulty,
		string? course,
		int? servings,
		int? maxMissing,
		DateOnly? today,
		string? culture,
		ClaimsPrincipal user,
		AppDbContext db,
		IngredientCatalog catalog)
	{
		var language = IngredientCatalog.NormalizeCulture(culture);
		var ingredientDtos = (await catalog.GetAllAsync(language)).ToDictionary(i => i.Id);
		var ingredients = ingredientDtos.Values.ToDictionary(
			i => i.Id,
			i => new IngredientInfo(i.Id, i.ParentId, i.BaseUnit, i.UnitWeightGrams, i.IsPantryStaple, i.WholeOnly));

		var stock = await db.StockItems
			.Where(s => s.HouseholdId == householdId)
			.Select(s => new StockLot(s.IngredientId, s.Quantity, s.ExpiryDate))
			.ToListAsync();
		var utensils = (await db.HouseholdUtensils
			.Where(u => u.HouseholdId == householdId)
			.Select(u => u.Utensil)
			.ToListAsync())
			.Select(u => u.ToString())
			.ToList();
		var recipeQuery = db.Recipes.AsNoTracking();
		if (Enum.TryParse<Course>(course, true, out var wanted))
			recipeQuery = recipeQuery.Where(r => r.Course == wanted);
		var recipes = await recipeQuery
			.Include(r => r.Ingredients)
			.Include(r => r.Utensils)
			.AsSplitQuery()
			.ToListAsync();

		var candidates = recipes.Select(r => new RecipeCandidate(
			r.Id,
			r.Servings,
			r.PrepTimeMinutes,
			r.CookTimeMinutes,
			(int)r.Difficulty,
			r.Utensils.Select(u => u.Utensil.ToString()).ToList(),
			r.Ingredients.Select(i => new RecipeNeed(i.IngredientId, i.Quantity, i.IsOptional)).ToList()));
		var filters = new SuggestionFilters(
			maxPrepMinutes,
			maxCookMinutes,
			maxTotalMinutes,
			maxDifficulty,
			servings is >= 1 and <= 50 ? servings : null,
			Math.Clamp(maxMissing ?? DefaultMaxMissing, 0, 10),
			utensils.Count == 0 ? null : utensils);

		var date = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
		var results = SuggestionEngine.Suggest(candidates, stock, ingredients, filters, date).Take(MaxResults);

		var userId = user.GetUserId();
		var recipesById = recipes.ToDictionary(r => r.Id);
		var dtos = results.Select(result =>
		{
			var recipe = recipesById[result.RecipeId];
			var summary = new RecipeSummaryDto(
				recipe.Id,
				recipe.Title,
				recipe.Servings,
				recipe.PrepTimeMinutes,
				recipe.CookTimeMinutes,
				(int)recipe.Difficulty,
				recipe.Course.ToString(),
				recipe.Ingredients.Count,
				recipe.AuthorId == userId,
				recipe.Code is not null,
				recipe.Utensils.Select(u => u.Utensil.ToString()).ToList());
			return new RecipeSuggestionDto(
				summary,
				result.Servings,
				result.RequiredCount,
				result.AvailableCount,
				result.MissingIds.Select(id => ingredientDtos[id]).ToList(),
				result.NotEnoughIds.Select(id => ingredientDtos[id]).ToList(),
				result.SoonExpiringIds.Select(id => ingredientDtos[id]).ToList());
		}).ToList();
		return Results.Ok(dtos);
	}
}
