using System.Security.Claims;

namespace RecipeApp.Api.Auth;

public static class ClaimsPrincipalExtensions
{
	/// <summary>
	/// Returns the id of the logged-in user, read from the bearer token.
	/// </summary>
	public static int GetUserId(this ClaimsPrincipal user)
	{
		return int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
	}
}
