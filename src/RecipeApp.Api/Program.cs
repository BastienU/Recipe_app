using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Api.Data;
using RecipeApp.Api.Data.Seed;
using RecipeApp.Api.Endpoints;
using RecipeApp.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
	options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Tokens are encrypted with these keys. Render wipes its disk at every restart,
// so keys kept there would log everyone out each time the API wakes up.
builder.Services.AddDataProtection()
	.PersistKeysToDbContext<AppDbContext>()
	.SetApplicationName("RecipeApp");

builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<AppUser>(options =>
	{
		options.User.RequireUniqueEmail = true;
		options.Password.RequiredLength = 8;
		options.Password.RequireDigit = true;
		options.Password.RequireLowercase = true;
		options.Password.RequireUppercase = false;
		options.Password.RequireNonAlphanumeric = false;
	})
	.AddRoles<IdentityRole<int>>()
	.AddEntityFrameworkStores<AppDbContext>();

builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
{
	options.BearerTokenExpiration = TimeSpan.FromHours(1);
	options.RefreshTokenExpiration = TimeSpan.FromDays(30);
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
	policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddScoped<InviteCodeGenerator>();
builder.Services.AddScoped<StockConsumer>();
builder.Services.AddScoped<IngredientSeeder>();
builder.Services.AddScoped<RecipeSeeder>();
builder.Services.AddSingleton<IngredientCatalog>();

var app = builder.Build();

// At each start: brings the database schema up to date, then syncs the shipped ingredients and recipes
using (var scope = app.Services.CreateScope())
{
	await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
	await scope.ServiceProvider.GetRequiredService<IngredientSeeder>().SeedAsync();
	await scope.ServiceProvider.GetRequiredService<RecipeSeeder>().SeedAsync();
}

if (app.Environment.IsDevelopment())
	app.MapOpenApi();

// In production, Render handles HTTPS in front of the API and forwards plain HTTP
if (app.Environment.IsDevelopment())
	app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api/auth").MapIdentityApi<AppUser>();
app.MapMeEndpoints();
app.MapHouseholdEndpoints();
app.MapIngredientEndpoints();
app.MapStockEndpoints();
app.MapRecipeEndpoints();
app.MapSuggestionEndpoints();
app.MapShoppingEndpoints();

// Lets Render (and us) check that the API is up
app.MapGet("/health", () => Results.Ok("OK"));

app.Run();
