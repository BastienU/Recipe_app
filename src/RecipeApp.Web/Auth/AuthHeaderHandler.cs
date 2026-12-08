using System.Net;
using System.Net.Http.Headers;

namespace RecipeApp.Web.Auth;

public class AuthHeaderHandler(AuthService auth) : DelegatingHandler
{
	/// <summary>
	/// Adds the bearer token to every API call, and logs out if the API still rejects it.
	/// </summary>
	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var token = await auth.GetValidAccessTokenAsync();
		if (token is not null)
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

		var response = await base.SendAsync(request, cancellationToken);
		if (response.StatusCode == HttpStatusCode.Unauthorized)
			await auth.LogoutAsync();
		return response;
	}
}
