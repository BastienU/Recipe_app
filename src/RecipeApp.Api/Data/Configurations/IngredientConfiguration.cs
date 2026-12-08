using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipeApp.Domain.Entities;

namespace RecipeApp.Api.Data.Configurations;

public class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
	public void Configure(EntityTypeBuilder<Ingredient> builder)
	{
		builder.Property(i => i.Code).HasMaxLength(60);
		builder.HasIndex(i => i.Code).IsUnique();
		builder.Property(i => i.Category).HasConversion<string>().HasMaxLength(30);
		builder.Property(i => i.BaseUnit).HasConversion<string>().HasMaxLength(20);
		builder.Property(i => i.UnitWeightGrams).HasPrecision(8, 2);
		builder.Property(i => i.KcalPer100g).HasPrecision(7, 2);

		builder.HasOne(i => i.Parent)
			.WithMany(i => i.Children)
			.HasForeignKey(i => i.ParentId)
			.OnDelete(DeleteBehavior.Restrict);
	}
}

public class IngredientTranslationConfiguration : IEntityTypeConfiguration<IngredientTranslation>
{
	public void Configure(EntityTypeBuilder<IngredientTranslation> builder)
	{
		builder.HasKey(t => new { t.IngredientId, t.Culture });
		builder.Property(t => t.Culture).HasMaxLength(5);
		builder.Property(t => t.Name).HasMaxLength(100);
		builder.Property(t => t.PluralName).HasMaxLength(100);
		builder.HasIndex(t => new { t.Culture, t.Name }).IsUnique();

		builder.HasOne(t => t.Ingredient)
			.WithMany(i => i.Translations)
			.HasForeignKey(t => t.IngredientId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}

public class IngredientAliasConfiguration : IEntityTypeConfiguration<IngredientAlias>
{
	public void Configure(EntityTypeBuilder<IngredientAlias> builder)
	{
		builder.Property(a => a.Culture).HasMaxLength(5);
		builder.Property(a => a.Alias).HasMaxLength(100);
		builder.HasIndex(a => new { a.Culture, a.Alias }).IsUnique();

		builder.HasOne(a => a.Ingredient)
			.WithMany(i => i.Aliases)
			.HasForeignKey(a => a.IngredientId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
