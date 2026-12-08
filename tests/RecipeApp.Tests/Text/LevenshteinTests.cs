using RecipeApp.Shared.Text;

namespace RecipeApp.Tests.Text;

public class LevenshteinTests
{
	[Theory]
	[InlineData("", "", 0)]
	[InlineData("abc", "", 3)]
	[InlineData("chat", "chat", 0)]
	[InlineData("chat", "chats", 1)]
	[InlineData("kitten", "sitting", 3)]
	public void Distance_CountsEdits(string a, string b, int expected)
	{
		Assert.Equal(expected, Levenshtein.Distance(a, b));
		Assert.Equal(expected, Levenshtein.Distance(b, a));
	}

	[Fact]
	public void Similarity_IsOneForIdenticalTexts()
	{
		Assert.Equal(1, Levenshtein.Similarity("tomate", "tomate"));
	}
}
