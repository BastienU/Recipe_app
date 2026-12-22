using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Domain.Entities;

namespace RecipeApp.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
	: IdentityDbContext<AppUser, IdentityRole<int>, int>(options), IDataProtectionKeyContext
{
	public DbSet<Household> Households => Set<Household>();
	public DbSet<HouseholdMember> HouseholdMembers => Set<HouseholdMember>();
	public DbSet<Ingredient> Ingredients => Set<Ingredient>();
	public DbSet<IngredientTranslation> IngredientTranslations => Set<IngredientTranslation>();
	public DbSet<IngredientAlias> IngredientAliases => Set<IngredientAlias>();
	public DbSet<StockItem> StockItems => Set<StockItem>();
	public DbSet<ConsumptionLog> ConsumptionLogs => Set<ConsumptionLog>();
	public DbSet<ShoppingItem> ShoppingItems => Set<ShoppingItem>();
	public DbSet<Recipe> Recipes => Set<Recipe>();
	public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
	public DbSet<RecipeStep> RecipeSteps => Set<RecipeStep>();
	public DbSet<HouseholdUtensil> HouseholdUtensils => Set<HouseholdUtensil>();
	public DbSet<RecipeUtensil> RecipeUtensils => Set<RecipeUtensil>();
	public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
	public DbSet<DatabaseState> DatabaseStates => Set<DatabaseState>();

	/// <summary>
	/// Applies the Identity mapping, then every IEntityTypeConfiguration of this assembly.
	/// </summary>
	protected override void OnModelCreating(ModelBuilder builder)
	{
		base.OnModelCreating(builder);
		builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
	}
}
