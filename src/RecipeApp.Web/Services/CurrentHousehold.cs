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
	/// Switches the displayed household (null to clear it, e.g. on logout).
	/// </summary>
	public void Set(int? id, string? name)
	{
		Id = id;
		Name = name;
		Changed?.Invoke();
	}
}
