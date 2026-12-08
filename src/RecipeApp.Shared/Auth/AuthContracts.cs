namespace RecipeApp.Shared.Auth;

// Same shapes as the ones expected and returned by ASP.NET Core's MapIdentityApi endpoints
public record LoginRequest(string Email, string Password);

public record RegisterRequest(string Email, string Password);

public record RefreshRequest(string RefreshToken);

public record AccessTokenResponse(string TokenType, string AccessToken, long ExpiresIn, string RefreshToken);
