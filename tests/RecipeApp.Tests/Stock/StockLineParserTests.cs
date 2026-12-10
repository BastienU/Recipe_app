using RecipeApp.Shared.Stock;
using RecipeApp.Shared.Units;

namespace RecipeApp.Tests.Stock;

public class StockLineParserTests
{
	[Fact]
	public void Parse_SplitsOnLinesCommasAndEtBeforeAnAmount()
	{
		var lines = StockLineParser.Parse("6 œufs, 1,5 L de lait et 2 boîtes de thon\nsel et poivre\n\n- beurre");

		Assert.Equal(["œufs", "lait", "thon", "sel et poivre", "beurre"], lines.Select(l => l.Name));
	}

	[Theory]
	[InlineData("6 œufs", "œufs", 6, null)]
	[InlineData("1 kg de farine", "farine", 1, InputUnit.Kilogram)]
	[InlineData("500g beurre", "beurre", 500, InputUnit.Gram)]
	[InlineData("1/2 litre de crème", "crème", 0.5, InputUnit.Liter)]
	[InlineData("deux poireaux", "poireaux", 2, null)]
	[InlineData("une douzaine d’œufs", "œufs", 12, null)]
	[InlineData("farine 1 kg", "farine", 1, InputUnit.Kilogram)]
	[InlineData("75 cl d'huile d'olive", "huile d'olive", 75, InputUnit.Centiliter)]
	public void ParseLine_ReadsAQuantity(string text, string name, double quantity, InputUnit? unit)
	{
		var line = StockLineParser.ParseLine(text)!;

		Assert.Equal(name, line.Name);
		Assert.Equal((decimal)quantity, line.Quantity);
		Assert.Equal(unit, line.Unit);
		Assert.Null(line.PackageCount);
	}

	[Theory]
	[InlineData("2 boîtes de thon", "thon", 2, null, null)]
	[InlineData("2 paquets de 500 g de pâtes", "pâtes", 2, 500.0, InputUnit.Gram)]
	[InlineData("3x125g yaourt nature", "yaourt nature", 3, 125.0, InputUnit.Gram)]
	[InlineData("yaourts 4 x 125 g", "yaourts", 4, 125.0, InputUnit.Gram)]
	[InlineData("2 bouteilles de 1,5 L de lait", "lait", 2, 1.5, InputUnit.Liter)]
	public void ParseLine_ReadsPackages(string text, string name, int count, double? size, InputUnit? unit)
	{
		var line = StockLineParser.ParseLine(text)!;

		Assert.Equal(name, line.Name);
		Assert.Equal(count, line.PackageCount);
		Assert.Equal((decimal?)size, line.PackageSize);
		Assert.Equal(unit, line.Unit);
	}

	[Theory]
	[InlineData("du beurre doux", "beurre doux")]
	[InlineData("l'huile", "huile")]
	[InlineData("pistaches", "pistaches")]
	[InlineData("1 lait", "lait")]
	public void ParseLine_KeepsTheProductName(string text, string name)
	{
		Assert.Equal(name, StockLineParser.ParseLine(text)!.Name);
	}

	[Theory]
	[InlineData("2 kg")]
	[InlineData("  ")]
	[InlineData("- ")]
	public void ParseLine_ReturnsNullWithoutProduct(string text)
	{
		Assert.Null(StockLineParser.ParseLine(text));
	}
}
