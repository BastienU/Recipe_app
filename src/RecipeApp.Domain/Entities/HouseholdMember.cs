using RecipeApp.Domain.Enums;

namespace RecipeApp.Domain.Entities;

public class HouseholdMember
{
	public int HouseholdId { get; set; }
	public Household Household { get; set; } = null!;

	public int UserId { get; set; }
	public HouseholdRole Role { get; set; } = HouseholdRole.Member;
	public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
