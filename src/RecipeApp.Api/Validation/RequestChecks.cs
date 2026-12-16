namespace RecipeApp.Api.Validation;

public static class RequestChecks
{
	/// <summary>
	/// 400 answer carrying a single message for one field.
	/// </summary>
	public static IResult Invalid(string field, string message)
	{
		return Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
	}

	/// <summary>
	/// Reads an enum sent by name ("Fridge"), refusing names and numbers that match no value.
	/// </summary>
	public static bool TryParseEnum<T>(string? value, out T result, bool ignoreCase = false) where T : struct, Enum
	{
		return Enum.TryParse(value, ignoreCase, out result) && Enum.IsDefined(result);
	}
}
