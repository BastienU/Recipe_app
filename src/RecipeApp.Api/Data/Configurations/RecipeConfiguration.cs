using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Api.Data.Configurations;

public class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
	public void Configure(EntityTypeBuilder<Recipe> builder)
	{
		builder.Property(r => r.Code).HasMaxLength(60);
		builder.HasIndex(r => r.Code).IsUnique();
		builder.Property(r => r.Title).HasMaxLength(150);
		builder.Property(r => r.Description).HasMaxLength(2000);
		builder.Property(r => r.Language).HasMaxLength(5);
		builder.Property(r => r.Source).HasMaxLength(200);
		builder.Property(r => r.SourceUrl).HasMaxLength(500);
		// Recipes written before courses existed become main dishes
		builder.Property(r => r.Course).HasConversion<string>().HasMaxLength(20).HasDefaultValue(Course.Main);
		builder.ToTable(t =>
		{
			t.HasCheckConstraint("CK_Recipes_Servings", "\"Servings\" > 0");
			t.HasCheckConstraint("CK_Recipes_Times", "\"PrepTimeMinutes\" >= 0 AND \"CookTimeMinutes\" >= 0");
		});

		builder.HasOne<AppUser>()
			.WithMany()
			.HasForeignKey(r => r.AuthorId)
			.OnDelete(DeleteBehavior.SetNull);
	}
}

public class RecipeIngredientConfiguration : IEntityTypeConfiguration<RecipeIngredient>
{
	public void Configure(EntityTypeBuilder<RecipeIngredient> builder)
	{
		builder.HasKey(ri => new { ri.RecipeId, ri.IngredientId });
		builder.Property(ri => ri.Quantity).HasPrecision(10, 2);
		builder.Property(ri => ri.DisplayUnit).HasMaxLength(20);

		builder.HasOne(ri => ri.Recipe)
			.WithMany(r => r.Ingredients)
			.HasForeignKey(ri => ri.RecipeId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.HasOne(ri => ri.Ingredient)
			.WithMany()
			.HasForeignKey(ri => ri.IngredientId)
			.OnDelete(DeleteBehavior.Restrict);
	}
}

public class RecipeStepConfiguration : IEntityTypeConfiguration<RecipeStep>
{
	public void Configure(EntityTypeBuilder<RecipeStep> builder)
	{
		builder.Property(s => s.Text).HasMaxLength(1000);
		builder.HasIndex(s => new { s.RecipeId, s.Position }).IsUnique();

		builder.HasOne(s => s.Recipe)
			.WithMany(r => r.Steps)
			.HasForeignKey(s => s.RecipeId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}

public class RecipeUtensilConfiguration : IEntityTypeConfiguration<RecipeUtensil>
{
	public void Configure(EntityTypeBuilder<RecipeUtensil> builder)
	{
		builder.HasKey(u => new { u.RecipeId, u.Utensil });
		builder.Property(u => u.Utensil).HasConversion<string>().HasMaxLength(30);

		builder.HasOne(u => u.Recipe)
			.WithMany(r => r.Utensils)
			.HasForeignKey(u => u.RecipeId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
