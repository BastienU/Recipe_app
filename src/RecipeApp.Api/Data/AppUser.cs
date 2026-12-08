using Microsoft.AspNetCore.Identity;

namespace RecipeApp.Api.Data;

public class AppUser : IdentityUser<int>
{
	// Household opened by default at login
	public int? LastHouseholdId { get; set; }
}
