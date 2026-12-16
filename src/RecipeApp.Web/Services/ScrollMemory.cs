namespace RecipeApp.Web.Services;

/// <summary>
/// Remembers how far a list was scrolled while the app is open, so that coming back from a recipe
/// shows the list where it was left.
/// </summary>
public class ScrollMemory
{
	private readonly Dictionary<string, double> positions = [];

	/// <summary>
	/// Keeps the vertical position of the page identified by key.
	/// </summary>
	public void Save(string key, double position)
	{
		positions[key] = position;
	}

	/// <summary>
	/// Returns the position kept for this page and forgets it, or null if there is none.
	/// </summary>
	public double? Take(string key)
	{
		return positions.Remove(key, out var position) ? position : null;
	}
}
