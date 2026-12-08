namespace RecipeApp.Shared.Households;

public record HouseholdSummaryDto(int Id, string Name, bool IsOwner, int MemberCount);

public record HouseholdMemberDto(string Email, bool IsOwner, DateTime JoinedAt);

public record HouseholdDetailsDto(int Id, string Name, bool IsOwner, string InviteCode, List<HouseholdMemberDto> Members);

public record CreateHouseholdRequest(string Name);

public record JoinHouseholdRequest(string InviteCode);

public record MeDto(string Email, int? LastHouseholdId);

public record SetLastHouseholdRequest(int HouseholdId);
