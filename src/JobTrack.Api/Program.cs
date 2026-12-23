var builder = WebApplication.CreateBuilder(args);

// OpenAPI document at /openapi/v1.json (development only).
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// No UseHttpsRedirection: in production Caddy terminates TLS in front of the app,
// and in development the Angular proxy talks to the API over plain HTTP.

var api = app.MapGroup("/api");

api.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithName("Health");

app.Run();

// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program;
