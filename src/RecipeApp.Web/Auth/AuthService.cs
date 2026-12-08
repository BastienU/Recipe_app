using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RecipeApp.Shared.Auth;

namespace RecipeApp.Web.Auth;

/// <summary>
/// Talks to the API's /api/auth routes. Uses its own HttpClient, without the auth handler,
/// so that refreshing a token never triggers another refresh.
/// </summary>
public class AuthService(HttpClient http, TokenStore tokens, ApiAuthenticationStateProvider state)
{
	private static readonly TimeSpan RefreshMargin = TimeSpan.FromSeconds(30);
	private static readonly Dictionary<string, string> IdentityErrors = new()
	{
		["DuplicateUserName"] = "Cette adresse e-mail est déjà utilisée.",
		["DuplicateEmail"] = "Cette adresse e-mail est déjà utilisée.",
		["InvalidEmail"] = "L'adresse e-mail n'est pas valide.",
		["InvalidUserName"] = "L'adresse e-mail n'est pas valide.",
		["PasswordTooShort"] = "Le mot de passe doit contenir au moins 8 caractères.",
		["PasswordRequiresDigit"] = "Le mot de passe doit contenir au moins un chiffre.",
		["PasswordRequiresLower"] = "Le mot de passe doit contenir au moins une lettre minuscule."
	};

	private readonly SemaphoreSlim refreshLock = new(1, 1);

	/// <summary>
	/// Logs the user in. Returns an error message, or null on success.
	/// </summary>
	public async Task<string?> LoginAsync(string email, string password)
	{
		var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password));
		if (response.StatusCode == HttpStatusCode.Unauthorized)
			return "Adresse e-mail ou mot de passe incorrect.";
		if (!response.IsSuccessStatusCode)
			return "La connexion a échoué, réessayez dans un instant.";

		var tokenResponse = await response.Content.ReadFromJsonAsync<AccessTokenResponse>();
		await tokens.SaveAsync(email, tokenResponse!);
		state.NotifyChanged();
		return null;
	}

	/// <summary>
	/// Creates the account then logs the user in. Returns the error messages, empty on success.
	/// </summary>
	public async Task<List<string>> RegisterAsync(string email, string password)
	{
		var response = await http.PostAsJsonAsync("api/auth/register", new RegisterRequest(email, password));
		if (!response.IsSuccessStatusCode)
			return await ReadIdentityErrorsAsync(response);

		var loginError = await LoginAsync(email, password);
		return loginError is null ? [] : [loginError];
	}

	/// <summary>
	/// Forgets the tokens. Bearer tokens can't be revoked server-side, they just expire.
	/// </summary>
	public async Task LogoutAsync()
	{
		await tokens.ClearAsync();
		state.NotifyChanged();
	}

	/// <summary>
	/// Returns an access token still valid for a while, refreshing it if needed.
	/// Returns null (and logs out) when the session can't be refreshed anymore.
	/// </summary>
	public async Task<string?> GetValidAccessTokenAsync()
	{
		await refreshLock.WaitAsync();
		try
		{
			var session = await tokens.GetAsync();
			if (session is null)
				return null;
			if (session.ExpiresAtUtc - RefreshMargin > DateTime.UtcNow)
				return session.AccessToken;

			var response = await http.PostAsJsonAsync("api/auth/refresh", new RefreshRequest(session.RefreshToken));
			if (!response.IsSuccessStatusCode)
			{
				await LogoutAsync();
				return null;
			}

			var tokenResponse = await response.Content.ReadFromJsonAsync<AccessTokenResponse>();
			await tokens.SaveAsync(session.Email, tokenResponse!);
			return tokenResponse!.AccessToken;
		}
		finally
		{
			refreshLock.Release();
		}
	}

	/// <summary>
	/// Turns the Identity validation problem (error codes) into French messages.
	/// </summary>
	private static async Task<List<string>> ReadIdentityErrorsAsync(HttpResponseMessage response)
	{
		var messages = new List<string>();
		try
		{
			using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
			if (document.RootElement.TryGetProperty("errors", out var errors))
				foreach (var error in errors.EnumerateObject())
					messages.Add(IdentityErrors.TryGetValue(error.Name, out var message) ? message : error.Value[0].GetString() ?? error.Name);
		}
		catch (JsonException)
		{
		}

		if (messages.Count == 0)
			messages.Add("L'inscription a échoué, réessayez dans un instant.");
		return messages.Distinct().ToList();
	}
}
