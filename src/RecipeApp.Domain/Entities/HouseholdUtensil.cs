using RecipeApp.Domain.Enums;

namespace RecipeApp.Domain.Entities;

public class HouseholdUtensil
{
	public int HouseholdId { get; set; }
	public Household Household { get; set; } = null!;

	public Utensil Utensil { get; set; }
}
