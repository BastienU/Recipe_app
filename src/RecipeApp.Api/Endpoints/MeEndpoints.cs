using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Auth;
using RecipeApp.Api.Data;
using RecipeApp.Shared.Households;

namespace RecipeApp.Api.Endpoints;

public static class MeEndpoints
{
	/// <summary>
	/// Maps the routes about the logged-in user.
	/// </summary>
	public static void MapMeEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/me").RequireAuthorization();
		group.MapGet("/", GetMe);
		group.MapPut("/last-household", SetLastHousehold);
	}

	/// <summary>
	/// Returns the user's email and the household to open by default, if they still belong to it.
	/// </summary>
	private static async Task<IResult> GetMe(ClaimsPrincipal user, AppDbContext db)
	{
		var userId = user.GetUserId();
		var appUser = await db.Users.FirstAsync(u => u.Id == userId);

		var lastHouseholdId = appUser.LastHouseholdId;
		if (lastHouseholdId is not null && !await db.HouseholdMembers.AnyAsync(m => m.HouseholdId == lastHouseholdId && m.UserId == userId))
			lastHouseholdId = null;

		return Results.Ok(new MeDto(appUser.Email ?? "", lastHouseholdId));
	}

	/// <summary>
	/// Remembers the household the user switched to, so it opens by default next time.
	/// </summary>
	private static async Task<IResult> SetLastHousehold(SetLastHouseholdRequest request, ClaimsPrincipal user, AppDbContext db)
	{
		var userId = user.GetUserId();
		if (!await db.HouseholdMembers.AnyAsync(m => m.HouseholdId == request.HouseholdId && m.UserId == userId))
			return Results.NotFound();

		var appUser = await db.Users.FirstAsync(u => u.Id == userId);
		appUser.LastHouseholdId = request.HouseholdId;
		await db.SaveChangesAsync();
		return Results.NoContent();
	}
}
