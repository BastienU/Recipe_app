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
		builder.Property(s => s.Variant).HasMaxLength(60);
		builder.Property(s => s.DisplayUnit).HasMaxLength(20);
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

public class ConsumptionLogConfiguration : IEntityTypeConfiguration<ConsumptionLog>
{
	public void Configure(EntityTypeBuilder<ConsumptionLog> builder)
	{
		builder.Property(c => c.Quantity).HasPrecision(10, 2);
		builder.Property(c => c.Variant).HasMaxLength(60);
		builder.HasIndex(c => new { c.HouseholdId, c.ConsumedAt });

		builder.HasOne(c => c.Household)
			.WithMany()
			.HasForeignKey(c => c.HouseholdId)
			.OnDelete(DeleteBehavior.Cascade);

		// Deleting an ingredient deletes its history rather than being refused
		builder.HasOne(c => c.Ingredient)
			.WithMany()
			.HasForeignKey(c => c.IngredientId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
