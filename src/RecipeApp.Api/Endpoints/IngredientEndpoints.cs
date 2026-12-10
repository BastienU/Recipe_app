using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Data;
using RecipeApp.Api.Services;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Stock;
using RecipeApp.Shared.Text;

namespace RecipeApp.Api.Endpoints;

public static class IngredientEndpoints
{
	private const int MaxNameLength = 100;
	private const int MaxSuggestions = 8;

	/// <summary>
	/// Maps the ingredient reference routes, for logged-in users.
	/// </summary>
	public static void MapIngredientEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/ingredients").RequireAuthorization();
		group.MapGet("/", GetAll);
		group.MapGet("/search", Search);
		group.MapPost("/", Create);
		group.MapPost("/match", Match);
	}

	/// <summary>
	/// Returns the whole reference in the requested language.
	/// </summary>
	private static async Task<IResult> GetAll(string? culture, IngredientCatalog catalog)
	{
		return Results.Ok(await catalog.GetAllAsync(IngredientCatalog.NormalizeCulture(culture)));
	}

	/// <summary>
	/// Returns the ingredients closest to the typed text, typos and plurals included.
	/// </summary>
	private static async Task<IResult> Search([FromQuery(Name = "q")] string? query, string? culture, IngredientCatalog catalog)
	{
		if (string.IsNullOrWhiteSpace(query))
			return Results.Ok(new List<IngredientSuggestionDto>());
		return Results.Ok(await catalog.SearchAsync(query, IngredientCatalog.NormalizeCulture(culture), MaxSuggestions));
	}

	/// <summary>
	/// Matches every name of a quick entry list against the reference, in the same order.
	/// </summary>
	private static async Task<IResult> Match(MatchIngredientsRequest request, IngredientCatalog catalog)
	{
		var names = request.Names ?? [];
		if (names.Count > StockLineParser.MaxLines || names.Any(n => string.IsNullOrWhiteSpace(n) || n.Length > StockLineParser.MaxNameLength))
			return Results.ValidationProblem(new Dictionary<string, string[]> { ["Names"] = [$"Up to {StockLineParser.MaxLines} names of 1 to {StockLineParser.MaxNameLength} characters."] });

		var culture = IngredientCatalog.NormalizeCulture(request.Culture);
		var matches = new List<IngredientMatchDto>();
		foreach (var name in names)
			matches.Add(await catalog.MatchAsync(name.Trim(), culture));
		return Results.Ok(matches);
	}

	/// <summary>
	/// Adds an ingredient missing from the reference, optionally as a kind of a more general one.
	/// Refused (409, with the existing one) when the name or an alias already matches exactly.
	/// </summary>
	private static async Task<IResult> Create(CreateIngredientRequest request, AppDbContext db, IngredientCatalog catalog)
	{
		var name = IngredientNameFormatter.Capitalize(request.Name ?? "");
		var errors = new Dictionary<string, string[]>();
		if (name.Length == 0 || name.Length > MaxNameLength)
			errors["Name"] = [$"The name must be 1 to {MaxNameLength} characters long."];
		if (!Enum.TryParse<IngredientCategory>(request.Category, out var category) || !Enum.IsDefined(category))
			errors["Category"] = ["Unknown category."];
		if (!Enum.TryParse<BaseUnit>(request.BaseUnit, out var baseUnit) || !Enum.IsDefined(baseUnit))
			errors["BaseUnit"] = ["Unknown unit."];
		if (request.ParentId is not null)
		{
			// One level only: the parent must itself be a general ingredient
			var parent = await db.Ingredients.FirstOrDefaultAsync(i => i.Id == request.ParentId);
			if (parent is null || parent.ParentId is not null)
				errors["ParentId"] = ["The parent must be an existing ingredient without parent."];
		}
		if (errors.Count > 0)
			return Results.ValidationProblem(errors);

		var culture = IngredientCatalog.NormalizeCulture(request.Culture);
		var exactMatch = (await catalog.SearchAsync(name, culture, 1)).FirstOrDefault(s => s.Score >= 1);
		if (exactMatch is not null)
			return Results.Conflict(exactMatch.Ingredient);

		var ingredient = new Ingredient
		{
			Category = category,
			BaseUnit = baseUnit,
			ParentId = request.ParentId,
			Translations = [new IngredientTranslation { Culture = culture, Name = name }]
		};
		db.Ingredients.Add(ingredient);
		await db.SaveChangesAsync();
		catalog.Invalidate();

		return Results.Created($"/api/ingredients/{ingredient.Id}", IngredientCatalog.ToDto(ingredient, culture));
	}
}
