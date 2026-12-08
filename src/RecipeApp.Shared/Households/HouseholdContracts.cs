namespace RecipeApp.Shared.Households;

public record HouseholdSummaryDto(int Id, string Name, bool IsOwner, int MemberCount);

public record HouseholdMemberDto(string Email, bool IsOwner, DateTime JoinedAt);

// Utensils are enum names ("Oven", "Multicooker"...)
public record HouseholdDetailsDto(int Id, string Name, bool IsOwner, string InviteCode, List<HouseholdMemberDto> Members, List<string> Utensils);

public record CreateHouseholdRequest(string Name);

public record JoinHouseholdRequest(string InviteCode);

public record MeDto(string Email, int? LastHouseholdId);

public record SetLastHouseholdRequest(int HouseholdId);

public record SetUtensilsRequest(List<string> Utensils);
