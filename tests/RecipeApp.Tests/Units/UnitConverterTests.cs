using RecipeApp.Shared.Units;

namespace RecipeApp.Tests.Units;

public class UnitConverterTests
{
	[Theory]
	[InlineData(1.5, InputUnit.Kilogram, "Gram", null, 1500)]
	[InlineData(75, InputUnit.Centiliter, "Milliliter", null, 750)]
	[InlineData(3, InputUnit.Piece, "Gram", 150, 450)]
	[InlineData(100, InputUnit.Gram, "Piece", 50, 2)]
	[InlineData(6, InputUnit.Piece, "Piece", 50, 6)]
	public void ToBase_ConvertsToBaseUnit(decimal quantity, InputUnit unit, string baseUnit, double? unitWeight, decimal expected)
	{
		Assert.Equal(expected, UnitConverter.ToBase(quantity, unit, baseUnit, (decimal?)unitWeight));
	}

	[Theory]
	[InlineData(InputUnit.Liter, "Gram", null)]
	[InlineData(InputUnit.Piece, "Gram", null)]
	[InlineData(InputUnit.Gram, "Milliliter", null)]
	public void ToBase_RejectsUnitsThatDontFit(InputUnit unit, string baseUnit, double? unitWeight)
	{
		Assert.Null(UnitConverter.ToBase(1, unit, baseUnit, (decimal?)unitWeight));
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
}
