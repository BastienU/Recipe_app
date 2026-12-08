using RecipeApp.Domain.Enums;

namespace RecipeApp.Domain.Entities;

public class RecipeUtensil
{
	public int RecipeId { get; set; }
	public Recipe Recipe { get; set; } = null!;

	public Utensil Utensil { get; set; }
}
