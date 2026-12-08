using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Auth;
using RecipeApp.Api.Data;
using RecipeApp.Api.Filters;
using RecipeApp.Api.Services;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Shared.Households;

namespace RecipeApp.Api.Endpoints;

public static class HouseholdEndpoints
{
	private const int MaxNameLength = 50;

	/// <summary>
	/// Maps the household routes. Routes with a household id are restricted to its members.
	/// </summary>
	public static void MapHouseholdEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/households").RequireAuthorization();
		group.MapGet("/", GetMyHouseholds);
		group.MapPost("/", CreateHousehold);
		group.MapPost("/join", JoinHousehold);

		var member = group.MapGroup("/{householdId:int}").AddEndpointFilter<HouseholdMemberFilter>();
		member.MapGet("/", GetHousehold);
		member.MapPost("/invite-code", RegenerateInviteCode);
		member.MapDelete("/members/me", LeaveHousehold);
		member.MapPut("/utensils", SetUtensils);
	}

	/// <summary>
	/// Lists the households the user belongs to.
	/// </summary>
	private static async Task<IResult> GetMyHouseholds(ClaimsPrincipal user, AppDbContext db)
	{
		var userId = user.GetUserId();
		var households = await db.HouseholdMembers
			.Where(m => m.UserId == userId)
			.OrderBy(m => m.Household.Name)
			.Select(m => new HouseholdSummaryDto(m.HouseholdId, m.Household.Name, m.Role == HouseholdRole.Owner, m.Household.Members.Count))
			.ToListAsync();
		return Results.Ok(households);
	}

	/// <summary>
	/// Creates a household owned by the user, who switches to it right away.
	/// </summary>
	private static async Task<IResult> CreateHousehold(CreateHouseholdRequest request, ClaimsPrincipal user, AppDbContext db, InviteCodeGenerator codes)
	{
		var name = request.Name?.Trim();
		if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
			return Results.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = [$"The name must be 1 to {MaxNameLength} characters long."] });

		var userId = user.GetUserId();
		var household = new Household { Name = name, InviteCode = await codes.GenerateUniqueAsync() };
		household.Members.Add(new HouseholdMember { UserId = userId, Role = HouseholdRole.Owner });
		// Found in almost every kitchen; the owner adjusts the list in the settings
		household.Utensils.Add(new HouseholdUtensil { Utensil = Utensil.Hob });
		household.Utensils.Add(new HouseholdUtensil { Utensil = Utensil.Oven });
		db.Households.Add(household);
		await db.SaveChangesAsync();

		await SetLastHouseholdAsync(db, userId, household.Id);
		return Results.Created($"/api/households/{household.Id}", new HouseholdSummaryDto(household.Id, household.Name, true, 1));
	}

	/// <summary>
	/// Adds the user to the household matching the invite code.
	/// </summary>
	private static async Task<IResult> JoinHousehold(JoinHouseholdRequest request, ClaimsPrincipal user, AppDbContext db)
	{
		var code = InviteCodeGenerator.Normalize(request.InviteCode ?? "");
		var household = await db.Households.FirstOrDefaultAsync(h => h.InviteCode == code);
		if (household is null)
			return Results.NotFound();

		var userId = user.GetUserId();
		if (await db.HouseholdMembers.AnyAsync(m => m.HouseholdId == household.Id && m.UserId == userId))
			return Results.Conflict();

		db.HouseholdMembers.Add(new HouseholdMember { HouseholdId = household.Id, UserId = userId });
		await db.SaveChangesAsync();

		await SetLastHouseholdAsync(db, userId, household.Id);
		var memberCount = await db.HouseholdMembers.CountAsync(m => m.HouseholdId == household.Id);
		return Results.Ok(new HouseholdSummaryDto(household.Id, household.Name, false, memberCount));
	}

	/// <summary>
	/// Returns the household with its invite code and its members.
	/// </summary>
	private static async Task<IResult> GetHousehold(int householdId, ClaimsPrincipal user, AppDbContext db)
	{
		var userId = user.GetUserId();
		var household = await db.Households.Include(h => h.Utensils).FirstAsync(h => h.Id == householdId);
		var members = await db.HouseholdMembers
			.Where(m => m.HouseholdId == householdId)
			.OrderBy(m => m.JoinedAt)
			.Join(db.Users, m => m.UserId, u => u.Id, (m, u) => new { m.UserId, u.Email, m.Role, m.JoinedAt })
			.ToListAsync();

		var isOwner = members.Any(m => m.UserId == userId && m.Role == HouseholdRole.Owner);
		var memberDtos = members.Select(m => new HouseholdMemberDto(m.Email ?? "", m.Role == HouseholdRole.Owner, m.JoinedAt)).ToList();
		var utensils = household.Utensils.Select(u => u.Utensil.ToString()).OrderBy(u => u).ToList();
		return Results.Ok(new HouseholdDetailsDto(household.Id, household.Name, isOwner, household.InviteCode, memberDtos, utensils));
	}

	/// <summary>
	/// Replaces the invite code, e.g. after it was shared too widely. Owner only.
	/// </summary>
	private static async Task<IResult> RegenerateInviteCode(int householdId, ClaimsPrincipal user, AppDbContext db, InviteCodeGenerator codes)
	{
		var userId = user.GetUserId();
		var isOwner = await db.HouseholdMembers.AnyAsync(m => m.HouseholdId == householdId && m.UserId == userId && m.Role == HouseholdRole.Owner);
		if (!isOwner)
			return Results.Forbid();

		var household = await db.Households.FirstAsync(h => h.Id == householdId);
		household.InviteCode = await codes.GenerateUniqueAsync();
		await db.SaveChangesAsync();
		return Results.Ok(household.InviteCode);
	}

	/// <summary>
	/// Removes the user from the household. The last member leaving deletes the household and its stock;
	/// an owner leaving hands ownership over to the oldest remaining member.
	/// </summary>
	private static async Task<IResult> LeaveHousehold(int householdId, ClaimsPrincipal user, AppDbContext db)
	{
		var userId = user.GetUserId();
		var members = await db.HouseholdMembers
			.Where(m => m.HouseholdId == householdId)
			.OrderBy(m => m.JoinedAt)
			.ToListAsync();
		var me = members.First(m => m.UserId == userId);
		var others = members.Where(m => m.UserId != userId).ToList();

		if (others.Count == 0)
			db.Households.Remove(await db.Households.FirstAsync(h => h.Id == householdId));
		else
		{
			db.HouseholdMembers.Remove(me);
			if (me.Role == HouseholdRole.Owner && !others.Any(o => o.Role == HouseholdRole.Owner))
				others[0].Role = HouseholdRole.Owner;
		}

		var appUser = await db.Users.FirstAsync(u => u.Id == userId);
		if (appUser.LastHouseholdId == householdId)
			appUser.LastHouseholdId = null;

		await db.SaveChangesAsync();
		return Results.NoContent();
	}

	/// <summary>
	/// Replaces the household's utensils. Any member can change them.
	/// </summary>
	private static async Task<IResult> SetUtensils(int householdId, SetUtensilsRequest request, AppDbContext db)
	{
		var wanted = new List<Utensil>();
		foreach (var name in request.Utensils ?? [])
		{
			if (!Enum.TryParse<Utensil>(name, out var utensil) || !Enum.IsDefined(utensil))
				return Results.ValidationProblem(new Dictionary<string, string[]> { ["Utensils"] = [$"Unknown utensil {name}."] });
			wanted.Add(utensil);
		}

		var household = await db.Households.Include(h => h.Utensils).FirstAsync(h => h.Id == householdId);
		household.Utensils.RemoveAll(existing => !wanted.Contains(existing.Utensil));
		foreach (var utensil in wanted.Distinct().Where(w => household.Utensils.All(e => e.Utensil != w)))
			household.Utensils.Add(new HouseholdUtensil { Utensil = utensil });
		await db.SaveChangesAsync();
		return Results.NoContent();
	}

	/// <summary>
	/// Makes the given household the one opened by default for the user.
	/// </summary>
	private static async Task SetLastHouseholdAsync(AppDbContext db, int userId, int householdId)
	{
		var appUser = await db.Users.FirstAsync(u => u.Id == userId);
		appUser.LastHouseholdId = householdId;
		await db.SaveChangesAsync();
	}
}
