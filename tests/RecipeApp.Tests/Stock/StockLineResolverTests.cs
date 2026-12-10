using RecipeApp.Shared.Ingredients;
using RecipeApp.Shared.Stock;
using RecipeApp.Shared.Units;

namespace RecipeApp.Tests.Stock;

public class StockLineResolverTests
{
	private static readonly IngredientDto Flour = new(1, "Farine", null, "Grocery", "Gram", true, null, null);
	private static readonly IngredientDto Egg = new(2, "Œuf", "Œufs", "Egg", "Piece", false, null, 60, true);
	private static readonly IngredientDto Milk = new(3, "Lait", null, "Dairy", "Milliliter", false, null, null);
	private static readonly IngredientDto Tomato = new(4, "Tomate", null, "Vegetable", "Gram", false, null, 120);

	[Fact]
	public void Resolve_KeepsATypedAmountThatFits()
	{
		var draft = StockLineResolver.Resolve(StockLineParser.ParseLine("1 kg de farine")!, Flour);

		Assert.Equal(new StockLineDraft(null, 1, InputUnit.Kilogram, false), draft);
	}

	[Fact]
	public void Resolve_CountsABareNumberInPiecesWhenPossible()
	{
		Assert.Equal(new StockLineDraft(null, 6, InputUnit.Piece, false), StockLineResolver.Resolve(StockLineParser.ParseLine("6 œufs")!, Egg));
		Assert.Equal(new StockLineDraft(null, 3, InputUnit.Piece, false), StockLineResolver.Resolve(StockLineParser.ParseLine("3 tomates")!, Tomato));
	}

	[Fact]
	public void Resolve_GuessesUsualPackagesForABareNumber()
	{
		var draft = StockLineResolver.Resolve(StockLineParser.ParseLine("2 farine")!, Flour);

		Assert.Equal(new StockLineDraft(2, 500, InputUnit.Gram, true), draft);
	}

	[Fact]
	public void Resolve_KeepsPackagesWithTheirSize()
	{
		var draft = StockLineResolver.Resolve(StockLineParser.ParseLine("2 bouteilles de 1,5 L de lait")!, Milk);

		Assert.Equal(new StockLineDraft(2, 1.5m, InputUnit.Liter, false), draft);
	}

	[Fact]
	public void Resolve_GuessesTheSizeOfPackagesWithoutOne()
	{
		var draft = StockLineResolver.Resolve(StockLineParser.ParseLine("2 bouteilles de lait")!, Milk);

		Assert.Equal(new StockLineDraft(2, 1, InputUnit.Liter, true), draft);
	}

	[Fact]
	public void Resolve_GuessesOneUsualPurchaseWithoutAmountOrWithAWrongUnit()
	{
		Assert.Equal(new StockLineDraft(null, 500, InputUnit.Gram, true), StockLineResolver.Resolve(StockLineParser.ParseLine("farine")!, Flour));
		Assert.Equal(new StockLineDraft(null, 500, InputUnit.Gram, true), StockLineResolver.Resolve(StockLineParser.ParseLine("1 L de farine")!, Flour));
		Assert.Equal(new StockLineDraft(null, 1, InputUnit.Piece, true), StockLineResolver.Resolve(StockLineParser.ParseLine("œufs")!, Egg));
	}

	[Fact]
	public void ToRequest_SendsPackagesAsCountAndSize()
	{
		var request = StockLineResolver.ToRequest(new StockLineDraft(3, 125, InputUnit.Gram, false), 7, "Fridge", "nature");

		Assert.Equal(new SaveStockItemRequest(7, 3, InputUnit.Gram, 125, null, "Fridge", "nature"), request);
	}
}
