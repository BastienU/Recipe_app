namespace RecipeApp.Domain.Entities;

/// <summary>
/// A place with its own stock (home, parents' house...). Several users can share it.
/// </summary>
public class Household
{
	public int Id { get; set; }
	public required string Name { get; set; }
	public required string InviteCode { get; set; }
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public List<HouseholdMember> Members { get; set; } = [];
	public List<StockItem> StockItems { get; set; } = [];
	public List<HouseholdUtensil> Utensils { get; set; } = [];
}
