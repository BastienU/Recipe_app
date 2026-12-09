using RecipeApp.Shared.Text;

namespace RecipeApp.Tests.Text;

public class VariantExtractorTests
{
	[Theory]
	[InlineData("Crème dessert au chocolat", "Crème dessert", "chocolat")]
	[InlineData("crèmes desserts café", "Crème dessert", "café")]
	[InlineData("crème chocolat la laitière", "Crème dessert", "chocolat la laitière")]
	[InlineData("Lait", "Lait", null)]
	[InlineData("yaourt à la fraise", "Yaourt aux fruits", "fraise")]
	public void Extract_KeepsWhatTheLabelAdds(string label, string product, string? expected)
	{
		Assert.Equal(expected, VariantExtractor.Extract(label, product));
	}

	[Fact]
	public void Clean_ReturnsNullForBlankText()
	{
		Assert.Null(VariantExtractor.Clean("   "));
		Assert.Equal("pistache", VariantExtractor.Clean(" pistache "));
	}
}
