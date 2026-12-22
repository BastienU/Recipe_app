using Microsoft.EntityFrameworkCore;
using Npgsql;
using RecipeApp.Api.Data.Seed;
using RecipeApp.Domain.Entities;
using RecipeApp.Shared.Units;

namespace RecipeApp.Api.Data;

public class DatabaseInitializer(AppDbContext db, IngredientSeeder ingredientSeeder, RecipeSeeder recipeSeeder, ILogger<DatabaseInitializer> logger)
{
	// Changes as soon as the code, a migration or a seed file changes: they are all inside these assemblies
	private static readonly string BuildFingerprint = string.Join('/',
		new[] { typeof(DatabaseInitializer), typeof(UnitConverter), typeof(Recipe) }.Select(t => t.Assembly.ManifestModule.ModuleVersionId));

	/// <summary>
	/// Brings the schema, the shipped ingredients and the shipped recipes up to date. Does nothing when
	/// this very build already did it, so that waking up the API stays quick.
	/// </summary>
	public async Task InitializeAsync()
	{
		if (await GetPreparedFingerprintAsync() == BuildFingerprint)
		{
			logger.LogInformation("Database already prepared by this build");
			return;
		}

		await db.Database.MigrateAsync();
		await ingredientSeeder.SeedAsync();
		await recipeSeeder.SeedAsync();

		// Written last: an interrupted start does everything again next time
		var state = await db.DatabaseStates.FindAsync(DatabaseState.SingleId);
		if (state is null)
			db.DatabaseStates.Add(new DatabaseState { BuildFingerprint = BuildFingerprint });
		else
			state.BuildFingerprint = BuildFingerprint;
		await db.SaveChangesAsync();
	}

	/// <summary>
	/// Fingerprint of the last build that prepared the database, or null when the database or the table doesn't exist yet.
	/// </summary>
	private async Task<string?> GetPreparedFingerprintAsync()
	{
		try
		{
			return await db.DatabaseStates.AsNoTracking().Select(s => s.BuildFingerprint).FirstOrDefaultAsync();
		}
		catch (PostgresException e) when (e.SqlState is PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.InvalidCatalogName)
		{
			return null;
		}
	}
}
