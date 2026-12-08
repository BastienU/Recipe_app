using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Auth;
using RecipeApp.Api.Data;

namespace RecipeApp.Api.Filters;

public class HouseholdMemberFilter(AppDbContext db) : IEndpointFilter
{
	/// <summary>
	/// Lets the request through only if the user belongs to the household of the route.
	/// Answers 404 rather than 403 so that the existence of other households isn't revealed.
	/// </summary>
	public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
	{
		var http = context.HttpContext;
		if (!int.TryParse(http.Request.RouteValues["householdId"]?.ToString(), out var householdId))
			return Results.NotFound();

		var userId = http.User.GetUserId();
		var isMember = await db.HouseholdMembers.AnyAsync(m => m.HouseholdId == householdId && m.UserId == userId);
		if (!isMember)
			return Results.NotFound();

		return await next(context);
	}
}
