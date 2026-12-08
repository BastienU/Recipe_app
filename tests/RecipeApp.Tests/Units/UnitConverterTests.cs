using RecipeApp.Shared.Units;

namespace RecipeApp.Tests.Units;

public class UnitConverterTests
{
	[Theory]
	[InlineData(1.5, InputUnit.Kilogram, "Gram", 0, 1500)]
	[InlineData(75, InputUnit.Centiliter, "Milliliter", 0, 750)]
	[InlineData(3, InputUnit.Piece, "Gram", 150, 450)]
	[InlineData(100, InputUnit.Gram, "Piece", 50, 2)]
	[InlineData(6, InputUnit.Piece, "Piece", 50, 6)]
	public void ToBase_ConvertsToBaseUnit(decimal quantity, InputUnit unit, string baseUnit, int unitWeight, decimal expected)
	{
		Assert.Equal(expected, UnitConverter.ToBase(quantity, unit, baseUnit, ToWeight(unitWeight)));
	}

	[Theory]
	[InlineData(InputUnit.Liter, "Gram", 0)]
	[InlineData(InputUnit.Piece, "Gram", 0)]
	[InlineData(InputUnit.Gram, "Milliliter", 0)]
	public void ToBase_RejectsUnitsThatDontFit(InputUnit unit, string baseUnit, int unitWeight)
	{
		Assert.Null(UnitConverter.ToBase(1, unit, baseUnit, ToWeight(unitWeight)));
	}

	[Theory]
	[InlineData(250, "Gram", "250 g")]
	[InlineData(1500, "Gram", "1,5 kg")]
	[InlineData(750, "Milliliter", "750 ml")]
	[InlineData(2000, "Milliliter", "2 L")]
	[InlineData(6, "Piece", "6")]
	public void Format_PicksReadableUnit(decimal quantity, string baseUnit, string expected)
	{
		Assert.Equal(expected, UnitConverter.Format(quantity, baseUnit, "fr"));
	}

	[Theory]
	[InlineData(300, 100, "3 × 100 g")]
	[InlineData(700, 500, "1 × 500 g + 200 g")]
	[InlineData(200, 500, "200 g (sur 500 g)")]
	[InlineData(300, 0, "300 g")]
	public void FormatStock_ShowsPackages(decimal quantity, decimal packageSize, string expected)
	{
		Assert.Equal(expected, UnitConverter.FormatStock(quantity, packageSize == 0 ? null : packageSize, "Gram", "fr"));
	}

	/// <summary>
	/// InlineData can't hold a nullable decimal: 0 stands for "piece weight unknown".
	/// </summary>
	private static decimal? ToWeight(int unitWeight)
	{
		return unitWeight == 0 ? null : unitWeight;
	}
}
