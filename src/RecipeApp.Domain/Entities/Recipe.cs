using RecipeApp.Domain.Enums;

namespace RecipeApp.Domain.Entities;

/// <summary>
/// Public recipe, visible to every user. Quantities are given for <see cref="Servings"/> people.
/// </summary>
public class Recipe
{
	public int Id { get; set; }

	// Stable key of the recipes shipped with the app, null for recipes written by users
	public string? Code { get; set; }

	public required string Title { get; set; }
	public string? Description { get; set; }
	public required string Language { get; set; }

	public int Servings { get; set; }
	public int PrepTimeMinutes { get; set; }
	public int CookTimeMinutes { get; set; }
	public Difficulty Difficulty { get; set; }
	public Course Course { get; set; } = Course.Main;

	// Where the recipe comes from ("Adaptée de TheMealDB", "Simplissime, p. 42"), shown under the steps
	public string? Source { get; set; }
	public string? SourceUrl { get; set; }

	// Null for shipped recipes, and if the author deleted their account: the recipe stays available
	public int? AuthorId { get; set; }
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public List<RecipeIngredient> Ingredients { get; set; } = [];
	public List<RecipeStep> Steps { get; set; } = [];
	public List<RecipeUtensil> Utensils { get; set; } = [];
}
