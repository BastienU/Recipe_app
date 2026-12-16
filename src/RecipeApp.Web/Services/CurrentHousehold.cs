using RecipeApp.Shared.Households;

namespace RecipeApp.Web.Services;

/// <summary>
/// Household the user is currently in, shown in the header so there is no doubt about it.
/// </summary>
public class CurrentHousehold
{
	public int? Id { get; private set; }
	public string? Name { get; private set; }

	public event Action? Changed;

	/// <summary>
	/// Shows this household in the header; null (not found, not a member) hides it.
	/// </summary>
	public void Show(HouseholdDetailsDto? household)
	{
		Id = household?.Id;
		Name = household?.Name;
		Changed?.Invoke();
	}

	/// <summary>
	/// Hides the household from the header (logout, household left).
	/// </summary>
	public void Clear()
	{
		Show(null);
	}
}
