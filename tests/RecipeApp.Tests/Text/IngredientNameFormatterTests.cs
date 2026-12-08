using RecipeApp.Shared.Text;

namespace RecipeApp.Tests.Text;

public class IngredientNameFormatterTests
{
	[Theory]
	[InlineData("Œuf", "Œufs")]
	[InlineData("Poireau", "Poireaux")]
	[InlineData("Noix de coco", "Noix de coco")]
	[InlineData("Gousse d'ail", "Gousses d'ail")]
	[InlineData("Oignon rouge", "Oignons rouges")]
	[InlineData("Pâte à pizza", "Pâtes à pizza")]
	[InlineData("Radis", "Radis")]
	public void Pluralize_French(string name, string expected)
	{
		Assert.Equal(expected, IngredientNameFormatter.Pluralize(name, null, "fr"));
	}

	[Theory]
	[InlineData("Egg", "Eggs")]
	[InlineData("Garlic clove", "Garlic cloves")]
	[InlineData("Strawberry", "Strawberries")]
	[InlineData("Peach", "Peaches")]
	public void Pluralize_English(string name, string expected)
	{
		Assert.Equal(expected, IngredientNameFormatter.Pluralize(name, null, "en"));
	}

	[Fact]
	public void Pluralize_PrefersStoredException()
	{
		Assert.Equal("Choux", IngredientNameFormatter.Pluralize("Chou", "Choux", "fr"));
	}

	[Theory]
	[InlineData(1, false)]
	[InlineData(1.5, false)]
	[InlineData(2, true)]
	public void UsesPlural_StartsAtTwo(decimal quantity, bool expected)
	{
		Assert.Equal(expected, IngredientNameFormatter.UsesPlural(quantity));
	}

	[Theory]
	[InlineData("  noix   DE coco ", "Noix de coco")]
	[InlineData("œuf", "Œuf")]
	[InlineData("", "")]
	public void Capitalize_CleansTypedNames(string typed, string expected)
	{
		Assert.Equal(expected, IngredientNameFormatter.Capitalize(typed));
	}
}
