using System.Text.Json.Serialization;
using JobTrack.Api.Applications;
using JobTrack.Api.Auth;
using JobTrack.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));   // "Applied", not 1
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddValidation();   // .NET 10 minimal-API validation of DataAnnotations → 400

builder.Services.AddJobTrackData();
builder.Services.AddJobTrackAuth(builder.Configuration);
builder.Services.AddScoped<ApplicationService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Development and tests only (appsettings.Development.json). Production runs a
// migration bundle as a deploy step, so a bad migration stops the deploy, not the app.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

// No UseHttpsRedirection: in production Caddy terminates TLS in front of the app,
// and in development the Angular proxy talks to the API over plain HTTP.

app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api");

api.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithName("Health");

api.MapAuthEndpoints();
api.MapApplicationEndpoints();

app.Run();

// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program;
