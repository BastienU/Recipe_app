using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using RecipeApp.Web;
using RecipeApp.Web.Auth;
using RecipeApp.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
var apiBaseAddress = new Uri(string.IsNullOrEmpty(apiBaseUrl) ? builder.HostEnvironment.BaseAddress : apiBaseUrl);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<TokenStore>();
builder.Services.AddScoped<ApiAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<ApiAuthenticationStateProvider>());

// Two HttpClients: a plain one for login/refresh, and one that adds the bearer token for everything else
builder.Services.AddScoped(sp => new AuthService(
	new HttpClient { BaseAddress = apiBaseAddress },
	sp.GetRequiredService<TokenStore>(),
	sp.GetRequiredService<ApiAuthenticationStateProvider>()));
builder.Services.AddScoped(sp => new HttpClient(new AuthHeaderHandler(sp.GetRequiredService<AuthService>()) { InnerHandler = new HttpClientHandler() })
{
	BaseAddress = apiBaseAddress
});

builder.Services.AddScoped<HouseholdApi>();
builder.Services.AddScoped<IngredientApi>();
builder.Services.AddScoped<StockApi>();
builder.Services.AddScoped<RecipeApi>();
builder.Services.AddScoped<SuggestionApi>();
builder.Services.AddScoped<SuggestionFilterState>();
builder.Services.AddScoped<ScrollMemory>();
builder.Services.AddScoped<ShoppingApi>();
builder.Services.AddScoped<CurrentHousehold>();

await builder.Build().RunAsync();
