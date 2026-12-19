using RecipeApp.Shared.Suggestions;

namespace RecipeApp.Tests.Suggestions;

public class SuggestionEngineTests
{
	private static readonly DateOnly Today = new(2026, 12, 8);

	// 1 pasta, 2 spaghetti (kind of pasta), 3 egg, 4 salt (staple), 5 cream, 6 chicken, 7 chicken breast (150 g per piece)
	private static readonly Dictionary<int, IngredientInfo> Ingredients = new()
	{
		[1] = new(1, null, "Gram", null, false),
		[2] = new(2, 1, "Gram", null, false),
		[3] = new(3, null, "Piece", 50, false),
		[4] = new(4, null, "Gram", null, true),
		[5] = new(5, null, "Milliliter", null, false),
		[6] = new(6, null, "Gram", null, false),
		[7] = new(7, 6, "Piece", 150, false)
	};

	private static readonly SuggestionFilters NoFilter = new(null, null, null, null, null, 3, null);

	private static RecipeCandidate Recipe(int id, params RecipeNeed[] needs)
	{
		return new RecipeCandidate(id, 4, 10, 20, 1, ["Hob"], needs);
	}

	[Fact]
	public void Suggest_CountsChildrenStockForParentIngredient()
	{
		var recipe = Recipe(1, new RecipeNeed(1, 400, false));
		var results = SuggestionEngine.Suggest([recipe], [new StockLot(2, 500, null)], Ingredients, NoFilter, Today);

		Assert.Single(results);
		Assert.Equal(1, results[0].AvailableCount);
	}

	[Fact]
	public void Suggest_ConvertsPiecesToGramsForParent()
	{
		// 3 breasts of 150 g = 450 g of chicken
		var recipe = Recipe(1, new RecipeNeed(6, 400, false));
		var results = SuggestionEngine.Suggest([recipe], [new StockLot(7, 3, null)], Ingredients, NoFilter, Today);

		Assert.Equal(1, results[0].AvailableCount);
	}

	[Fact]
	public void Suggest_FlagsNotEnoughAndMissing()
	{
		var recipe = Recipe(1, new RecipeNeed(3, 4, false), new RecipeNeed(5, 200, false), new RecipeNeed(1, 400, false));
		var results = SuggestionEngine.Suggest([recipe], [new StockLot(3, 2, null), new StockLot(1, 500, null)], Ingredients, NoFilter, Today);

		var result = Assert.Single(results);
		Assert.Equal(new[] { 3 }, result.NotEnoughIds);
		Assert.Equal(new[] { 5 }, result.MissingIds);
		Assert.Equal(0.5, result.Score);
	}

	[Fact]
	public void Suggest_IgnoresStaplesAndOptionalIngredients()
	{
		var recipe = Recipe(1, new RecipeNeed(1, 400, false), new RecipeNeed(4, 0, false), new RecipeNeed(5, 100, true));
		var results = SuggestionEngine.Suggest([recipe], [new StockLot(1, 400, null)], Ingredients, NoFilter, Today);

		var result = Assert.Single(results);
		Assert.Equal(1, result.RequiredCount);
		Assert.Empty(result.MissingIds);
	}

	[Fact]
	public void Suggest_ScalesQuantitiesWithServings()
	{
		// 400 g for 4 people, 8 people need 800 g
		var recipe = Recipe(1, new RecipeNeed(1, 400, false));
		var filters = NoFilter with { Servings = 8 };
		var results = SuggestionEngine.Suggest([recipe], [new StockLot(1, 500, null)], Ingredients, filters, Today);

		Assert.Equal(new[] { 1 }, results[0].NotEnoughIds);
	}

	[Fact]
	public void Suggest_LeavesOutRecipesWithoutUtensilOrStock()
	{
		var needsOven = Recipe(1, new RecipeNeed(1, 100, false)) with { Utensils = ["Oven"] };
		var nothingInStock = Recipe(2, new RecipeNeed(5, 100, false));
		var filters = NoFilter with { Utensils = ["Hob"] };
		var results = SuggestionEngine.Suggest([needsOven, nothingInStock], [new StockLot(1, 500, null)], Ingredients, filters, Today);

		Assert.Empty(results);
	}

	[Fact]
	public void Suggest_PutsRecipesUsingSoonExpiringProductsFirst()
	{
		var withPasta = Recipe(1, new RecipeNeed(1, 100, false));
		var withEggs = Recipe(2, new RecipeNeed(3, 2, false));
		var stock = new[] { new StockLot(1, 500, Today.AddDays(30)), new StockLot(3, 6, Today.AddDays(1)) };
		var results = SuggestionEngine.Suggest([withPasta, withEggs], stock, Ingredients, NoFilter, Today);

		Assert.Equal(2, results[0].RecipeId);
		Assert.Equal(new[] { 3 }, results[0].SoonExpiringIds);
	}

	[Fact]
	public void Suggest_RoundsUpWholeOnlyPieces()
	{
		// 1 egg for 4 people, 7 people need 1.75 eggs, so 2 whole eggs: 1 in stock is not enough
		var ingredients = new Dictionary<int, IngredientInfo>(Ingredients) { [3] = new(3, null, "Piece", 50, false, WholeOnly: true) };
		var recipe = Recipe(1, new RecipeNeed(3, 1, false));
		var filters = NoFilter with { Servings = 7 };

		var withOne = SuggestionEngine.Suggest([recipe], [new StockLot(3, 1.8m, null)], ingredients, filters, Today);
		var withTwo = SuggestionEngine.Suggest([recipe], [new StockLot(3, 2, null)], ingredients, filters, Today);

		Assert.Equal(new[] { 3 }, withOne[0].NotEnoughIds);
		Assert.Empty(withTwo[0].NotEnoughIds);
	}

	[Fact]
	public void Suggest_AppliesTimeAndDifficultyFilters()
	{
		var quick = Recipe(1, new RecipeNeed(1, 100, false));
		var slow = Recipe(2, new RecipeNeed(1, 100, false)) with { CookTimeMinutes = 120, Difficulty = 3 };
		var filters = NoFilter with { MaxTotalMinutes = 60 };
		var results = SuggestionEngine.Suggest([quick, slow], [new StockLot(1, 500, null)], Ingredients, filters, Today);

		Assert.Equal(new[] { 1 }, results.Select(r => r.RecipeId));
	}

	[Fact]
	public void Suggest_KeepsOnlyRecipesUsingAllWantedIngredients()
	{
		var withBoth = Recipe(1, new RecipeNeed(3, 2, false), new RecipeNeed(5, 100, false));
		var withEggOnly = Recipe(2, new RecipeNeed(3, 2, false), new RecipeNeed(6, 200, false));
		var filters = NoFilter with { WantedIngredients = [3, 5] };
		var stock = new[] { new StockLot(3, 6, null), new StockLot(5, 200, null), new StockLot(6, 300, null) };

		var results = SuggestionEngine.Suggest([withBoth, withEggOnly], stock, Ingredients, filters, Today);

		Assert.Equal(new[] { 1 }, results.Select(r => r.RecipeId));
	}

	[Fact]
	public void Suggest_WantedIngredientMatchesKindsBothWays()
	{
		var asksPasta = Recipe(1, new RecipeNeed(1, 400, false));
		var asksSpaghetti = Recipe(2, new RecipeNeed(2, 400, false));
		var stock = new[] { new StockLot(2, 500, null) };

		var wantSpaghetti = SuggestionEngine.Suggest([asksPasta], stock, Ingredients, NoFilter with { WantedIngredients = [2] }, Today);
		var wantPasta = SuggestionEngine.Suggest([asksSpaghetti], stock, Ingredients, NoFilter with { WantedIngredients = [1] }, Today);

		Assert.Single(wantSpaghetti);
		Assert.Single(wantPasta);
	}
}
