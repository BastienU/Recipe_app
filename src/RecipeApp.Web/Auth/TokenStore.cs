using System.Text.Json;
using Microsoft.JSInterop;
using RecipeApp.Shared.Auth;

namespace RecipeApp.Web.Auth;

public record StoredSession(string Email, string AccessToken, string RefreshToken, DateTime ExpiresAtUtc);

public class TokenStore(IJSRuntime js)
{
	// Prefixed: other sites served from the same address (GitHub Pages) share localStorage
	private const string StorageKey = "recipe-app.session";
	private StoredSession? session;
	private bool loaded;

	/// <summary>
	/// Returns the current session, read from localStorage the first time.
	/// </summary>
	public async Task<StoredSession?> GetAsync()
	{
		if (loaded)
			return session;

		var json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
		try
		{
			session = json is null ? null : JsonSerializer.Deserialize<StoredSession>(json);
		}
		catch (JsonException)
		{
			session = null;
		}
		loaded = true;
		return session;
	}

	/// <summary>
	/// Saves the tokens returned by the API, in memory and in localStorage.
	/// </summary>
	public async Task SaveAsync(string email, AccessTokenResponse tokens)
	{
		session = new StoredSession(email, tokens.AccessToken, tokens.RefreshToken, DateTime.UtcNow.AddSeconds(tokens.ExpiresIn));
		loaded = true;
		await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(session));
	}

	/// <summary>
	/// Forgets the session (logout or expired refresh token).
	/// </summary>
	public async Task ClearAsync()
	{
		session = null;
		loaded = true;
		await js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
	}
}
