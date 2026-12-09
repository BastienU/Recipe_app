using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipeApp.Domain.Entities;

namespace RecipeApp.Api.Data.Configurations;

public class ShoppingItemConfiguration : IEntityTypeConfiguration<ShoppingItem>
{
	public void Configure(EntityTypeBuilder<ShoppingItem> builder)
	{
		builder.Property(s => s.Label).HasMaxLength(100);
		builder.HasIndex(s => s.HouseholdId);
		builder.Property(s => s.Quantity).HasDefaultValue(1);
		builder.ToTable(t => t.HasCheckConstraint("CK_ShoppingItems_Quantity", "\"Quantity\" > 0"));

		builder.HasOne(s => s.Household)
			.WithMany()
			.HasForeignKey(s => s.HouseholdId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.HasOne(s => s.AddedStockItem)
			.WithMany()
			.HasForeignKey(s => s.AddedStockItemId)
			.OnDelete(DeleteBehavior.SetNull);

		// The line keeps its label if the ingredient disappears from the reference
		builder.HasOne(s => s.Ingredient)
			.WithMany()
			.HasForeignKey(s => s.IngredientId)
			.OnDelete(DeleteBehavior.SetNull);
	}
}
