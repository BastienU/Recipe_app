using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipeApp.Domain.Entities;

namespace RecipeApp.Api.Data.Configurations;

public class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
	public void Configure(EntityTypeBuilder<StockItem> builder)
	{
		builder.Property(s => s.Quantity).HasPrecision(10, 2);
		builder.Property(s => s.PackageSize).HasPrecision(10, 2);
		builder.Property(s => s.Location).HasConversion<string>().HasMaxLength(20);
		builder.ToTable(t => t.HasCheckConstraint("CK_StockItems_Quantity", "\"Quantity\" > 0"));

		builder.HasOne(s => s.Household)
			.WithMany(h => h.StockItems)
			.HasForeignKey(s => s.HouseholdId)
			.OnDelete(DeleteBehavior.Cascade);

		// An ingredient still in someone's stock can't be deleted from the reference list
		builder.HasOne(s => s.Ingredient)
			.WithMany()
			.HasForeignKey(s => s.IngredientId)
			.OnDelete(DeleteBehavior.Restrict);
	}
}
