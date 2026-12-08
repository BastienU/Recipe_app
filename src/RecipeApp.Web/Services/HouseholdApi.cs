using System.Net;
using System.Net.Http.Json;
using RecipeApp.Shared.Households;

namespace RecipeApp.Web.Services;

public record JoinOutcome(HouseholdSummaryDto? Household, string? Error);

public class HouseholdApi(HttpClient http)
{
	/// <summary>
	/// Lists the user's households.
	/// </summary>
	public async Task<List<HouseholdSummaryDto>> GetMineAsync()
	{
		return await http.GetFromJsonAsync<List<HouseholdSummaryDto>>("api/households") ?? [];
	}

	/// <summary>
	/// Returns a household's details, or null if the user isn't a member of it.
	/// </summary>
	public async Task<HouseholdDetailsDto?> GetAsync(int householdId)
	{
		var response = await http.GetAsync($"api/households/{householdId}");
		if (response.StatusCode == HttpStatusCode.NotFound)
			return null;
		response.EnsureSuccessStatusCode();
		return await response.Content.ReadFromJsonAsync<HouseholdDetailsDto>();
	}

	/// <summary>
	/// Creates a household owned by the user.
	/// </summary>
	public async Task<HouseholdSummaryDto> CreateAsync(string name)
	{
		var response = await http.PostAsJsonAsync("api/households", new CreateHouseholdRequest(name));
		response.EnsureSuccessStatusCode();
		return (await response.Content.ReadFromJsonAsync<HouseholdSummaryDto>())!;
	}

	/// <summary>
	/// Joins a household with its invite code.
	/// </summary>
	public async Task<JoinOutcome> JoinAsync(string inviteCode)
	{
		var response = await http.PostAsJsonAsync("api/households/join", new JoinHouseholdRequest(inviteCode));
		if (response.StatusCode == HttpStatusCode.NotFound)
			return new JoinOutcome(null, "Aucun foyer ne correspond à ce code.");
		if (response.StatusCode == HttpStatusCode.Conflict)
			return new JoinOutcome(null, "Vous faites déjà partie de ce foyer.");
		response.EnsureSuccessStatusCode();
		return new JoinOutcome(await response.Content.ReadFromJsonAsync<HouseholdSummaryDto>(), null);
	}

	/// <summary>
	/// Replaces the household's invite code (owner only) and returns the new one.
	/// </summary>
	public async Task<string> RegenerateInviteCodeAsync(int householdId)
	{
		var response = await http.PostAsync($"api/households/{householdId}/invite-code", null);
		response.EnsureSuccessStatusCode();
		return (await response.Content.ReadFromJsonAsync<string>())!;
	}

	/// <summary>
	/// Removes the user from the household.
	/// </summary>
	public async Task LeaveAsync(int householdId)
	{
		var response = await http.DeleteAsync($"api/households/{householdId}/members/me");
		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Returns the user's email and default household.
	/// </summary>
	public async Task<MeDto> GetMeAsync()
	{
		return (await http.GetFromJsonAsync<MeDto>("api/me"))!;
	}

	/// <summary>
	/// Makes this household the one opened by default.
	/// </summary>
	public async Task SetLastHouseholdAsync(int householdId)
	{
		var response = await http.PutAsJsonAsync("api/me/last-household", new SetLastHouseholdRequest(householdId));
		response.EnsureSuccessStatusCode();
	}

	/// <summary>
	/// Replaces the household's utensils.
	/// </summary>
	public async Task SetUtensilsAsync(int householdId, IEnumerable<string> utensils)
	{
		var response = await http.PutAsJsonAsync($"api/households/{householdId}/utensils", new SetUtensilsRequest(utensils.ToList()));
		response.EnsureSuccessStatusCode();
	}
}
