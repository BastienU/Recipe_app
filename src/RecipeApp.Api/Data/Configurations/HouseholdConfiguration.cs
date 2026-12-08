using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipeApp.Domain.Entities;

namespace RecipeApp.Api.Data.Configurations;

public class HouseholdConfiguration : IEntityTypeConfiguration<Household>
{
	public void Configure(EntityTypeBuilder<Household> builder)
	{
		builder.Property(h => h.Name).HasMaxLength(50);
		builder.Property(h => h.InviteCode).HasMaxLength(12);
		builder.HasIndex(h => h.InviteCode).IsUnique();
	}
}

public class HouseholdMemberConfiguration : IEntityTypeConfiguration<HouseholdMember>
{
	public void Configure(EntityTypeBuilder<HouseholdMember> builder)
	{
		builder.HasKey(m => new { m.HouseholdId, m.UserId });
		builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);

		builder.HasOne(m => m.Household)
			.WithMany(h => h.Members)
			.HasForeignKey(m => m.HouseholdId)
			.OnDelete(DeleteBehavior.Cascade);

		// No navigation property: the domain doesn't know about Identity
		builder.HasOne<AppUser>()
			.WithMany()
			.HasForeignKey(m => m.UserId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}

public class HouseholdUtensilConfiguration : IEntityTypeConfiguration<HouseholdUtensil>
{
	public void Configure(EntityTypeBuilder<HouseholdUtensil> builder)
	{
		builder.HasKey(u => new { u.HouseholdId, u.Utensil });
		builder.Property(u => u.Utensil).HasConversion<string>().HasMaxLength(30);

		builder.HasOne(u => u.Household)
			.WithMany(h => h.Utensils)
			.HasForeignKey(u => u.HouseholdId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
