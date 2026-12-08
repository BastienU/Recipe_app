var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
	app.MapOpenApi();

app.UseHttpsRedirection();

// Lets Render (and us) check that the API is up
app.MapGet("/health", () => Results.Ok("OK"));

app.Run();
