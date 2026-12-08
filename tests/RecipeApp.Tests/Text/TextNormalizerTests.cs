using RecipeApp.Shared.Text;

namespace RecipeApp.Tests.Text;

public class TextNormalizerTests
{
	[Theory]
	[InlineData("Noix de coco", "noixdecoco")]
	[InlineData("noix-de-coco", "noixdecoco")]
	[InlineData("Œuf", "oeuf")]
	[InlineData("Échalote", "echalote")]
	[InlineData("  Gousse d'ail ", "goussedail")]
	public void Normalize_RemovesCaseAccentsAndPunctuation(string input, string expected)
	{
		Assert.Equal(expected, TextNormalizer.Normalize(input));
	}
}
