using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace RecipeApp.Api.Data.Configurations;

public class DatabaseStateConfiguration : IEntityTypeConfiguration<DatabaseState>
{
	/// <summary>
	/// The id is always the same one, never generated.
	/// </summary>
	public void Configure(EntityTypeBuilder<DatabaseState> builder)
	{
		builder.Property(s => s.Id).ValueGeneratedNever();
		builder.Property(s => s.BuildFingerprint).HasMaxLength(200);
	}
}
