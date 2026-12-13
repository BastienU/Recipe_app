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
	[InlineData(2, InputUnit.Tablespoon, "Milliliter", 0, 30)]
	[InlineData(1, InputUnit.Pinch, "Gram", 0, 0.5)]
	public void ToBase_ConvertsSpoonsAndPinches(decimal quantity, InputUnit unit, string baseUnit, int unitWeight, decimal expected)
	{
		Assert.Equal(expected, UnitConverter.ToBase(quantity, unit, baseUnit, ToWeight(unitWeight)));
	}

	[Theory]
	[InlineData(1500, InputUnit.Kilogram, "Gram", 0, 1.5)]
	[InlineData(30, InputUnit.Tablespoon, "Milliliter", 0, 2)]
	[InlineData(450, InputUnit.Piece, "Gram", 150, 3)]
	[InlineData(2, InputUnit.Gram, "Piece", 50, 100)]
	public void FromBase_IsTheInverseOfToBase(decimal baseQuantity, InputUnit unit, string baseUnit, int unitWeight, decimal expected)
	{
		Assert.Equal(expected, UnitConverter.FromBase(baseQuantity, unit, baseUnit, ToWeight(unitWeight)));
	}

	[Fact]
	public void AllowedRecipeUnits_AddsSpoonsOnlyWhereTheyMakeSense()
	{
		Assert.Contains(InputUnit.Pinch, UnitConverter.AllowedRecipeUnits("Gram", null));
		Assert.DoesNotContain(InputUnit.Pinch, UnitConverter.AllowedRecipeUnits("Milliliter", null));
		Assert.DoesNotContain(InputUnit.Tablespoon, UnitConverter.AllowedRecipeUnits("Piece", 50));
		Assert.DoesNotContain(InputUnit.Tablespoon, UnitConverter.AllowedUnits("Gram", null));
	}

	[Fact]
	public void ConvertBetween_GoesThroughGrams()
	{
		// 3 chicken breasts of 150 g = 450 g of chicken, and back
		Assert.Equal(450, UnitConverter.ConvertBetween(3, "Piece", 150, "Gram", null));
		Assert.Equal(3, UnitConverter.ConvertBetween(450, "Gram", null, "Piece", 150));
		Assert.Null(UnitConverter.ConvertBetween(100, "Milliliter", null, "Gram", null));
	}

	[Fact]
	public void RoundForIngredient_RoundsUpWholeOnlyPieces()
	{
		Assert.Equal(2, UnitConverter.RoundForIngredient(1.75m, "Piece", true));
		Assert.Equal(1.75m, UnitConverter.RoundForIngredient(1.75m, "Piece", false));
		Assert.Equal(1.75m, UnitConverter.RoundForIngredient(1.75m, "Gram", true));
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

	[Theory]
	[InlineData("2.00", "2")]
	[InlineData("1.50", "1.5")]
	[InlineData("500.000", "500")]
	public void Trim_DropsTrailingZeros(string value, string expected)
	{
		var trimmed = UnitConverter.Trim(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture));

		Assert.Equal(expected, trimmed.ToString(System.Globalization.CultureInfo.InvariantCulture));
	}
}
