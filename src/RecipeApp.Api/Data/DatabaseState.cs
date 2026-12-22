namespace RecipeApp.Api.Data;

// Single row telling which build of the API last prepared the database
public class DatabaseState
{
	public const int SingleId = 1;

	public int Id { get; set; } = SingleId;
	public required string BuildFingerprint { get; set; }
}
