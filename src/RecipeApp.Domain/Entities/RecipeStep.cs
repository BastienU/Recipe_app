namespace RecipeApp.Domain.Entities;

public class RecipeStep
{
	public int Id { get; set; }
	public int RecipeId { get; set; }
	public Recipe Recipe { get; set; } = null!;

	public int Position { get; set; }
	public required string Text { get; set; }
}
