using RecipeApp.Shared.Text;

namespace RecipeApp.Tests.Text;

public class IngredientMatcherTests
{
	private const double Threshold = 0.6;

	[Theory]
	[InlineData("noixdecoco", "Noix de coco")]
	[InlineData("noi de koko", "Noix de coco")]
	[InlineData("noix 2 coco", "Noix de coco")]
	[InlineData("parmesant", "Parmesan")]
	[InlineData("spagetti", "Spaghetti")]
	[InlineData("oeufs", "Œuf")]
	[InlineData("tom", "Tomate")]
	public void Score_FindsTyposPluralsAndPrefixes(string typed, string name)
	{
		var score = IngredientMatcher.Score(TextNormalizer.Normalize(typed), TextNormalizer.Normalize(name));
		Assert.True(score >= Threshold, $"{typed} -> {name}: {score}");
	}

	[Fact]
	public void Score_RanksExactMatchFirst()
	{
		var lait = IngredientMatcher.Score("lait", "lait");
		var laitue = IngredientMatcher.Score("lait", "laitue");
		Assert.Equal(1, lait);
		Assert.True(laitue < lait);
	}

	[Theory]
	[InlineData("riz", "Moules")]
	[InlineData("sel", "Chocolat noir")]
	public void Score_RejectsUnrelatedNames(string typed, string name)
	{
		var score = IngredientMatcher.Score(TextNormalizer.Normalize(typed), TextNormalizer.Normalize(name));
		Assert.True(score < Threshold, $"{typed} -> {name}: {score}");
	}
}
