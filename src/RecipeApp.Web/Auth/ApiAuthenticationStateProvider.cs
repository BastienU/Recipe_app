using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace RecipeApp.Web.Auth;

public class ApiAuthenticationStateProvider(TokenStore tokens) : AuthenticationStateProvider
{
	private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

	/// <summary>
	/// The user is considered logged in as long as a session is stored.
	/// </summary>
	public override async Task<AuthenticationState> GetAuthenticationStateAsync()
	{
		var session = await tokens.GetAsync();
		if (session is null)
			return Anonymous;

		var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, session.Email)], "bearer");
		return new AuthenticationState(new ClaimsPrincipal(identity));
	}

	/// <summary>
	/// Tells the components (AuthorizeView, routes) that the user logged in or out.
	/// </summary>
	public void NotifyChanged()
	{
		NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
	}
}
