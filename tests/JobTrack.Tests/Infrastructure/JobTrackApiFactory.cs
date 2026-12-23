using System.Net.Http.Json;
using JobTrack.Core.Abstractions;
using JobTrack.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace JobTrack.Tests.Infrastructure;

/// <summary>
/// Runs the real API against a throwaway PostgreSQL + pgvector container.
/// One container is shared by every test in the "api" collection; tests use
/// unique emails so they never collide.
/// </summary>
public class JobTrackApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string InvitedEmail = "invited@example.com";
    public const string InvitedEmailMixedCase = "Second.Invite@Example.com";
    public const string Password = "Passw0rd!x";

    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("pgvector/pgvector:pg17").Build();

    public string ConnectionString => _db.GetConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Auth:AllowedEmails:0", InvitedEmail);
        builder.UseSetting("Auth:AllowedEmails:1", InvitedEmailMixedCase);
    }

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        _ = Server; // start the app now, which applies the migrations once
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }

    /// <summary>Creates a user directly (bypassing the invite list) and returns its id.</summary>
    public async Task<string> CreateUserAsync(string email)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { UserName = email, Email = email };
        var result = await users.CreateAsync(user, Password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        return user.Id;
    }

    /// <summary>An HTTP client holding the auth cookie of a new user.</summary>
    public async Task<(HttpClient Client, string Email, string UserId)> CreateSignedInClientAsync()
    {
        var email = UniqueEmail();
        var userId = await CreateUserAsync(email);
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login?useCookies=true", new { email, password = Password });
        login.EnsureSuccessStatusCode();
        return (client, email, userId);
    }

    /// <summary>A DbContext that sees the data as <paramref name="userId"/> would (null = nobody signed in).</summary>
    public AppDbContext CreateDbContext(string? userId)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.UseVector())
            .Options;
        return new AppDbContext(options, new FixedCurrentUser(userId), TimeProvider.System);
    }

    public static string UniqueEmail() => $"user-{Guid.NewGuid():N}@test.local";

    private sealed record FixedCurrentUser(string? UserId) : ICurrentUser;
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<JobTrackApiFactory>
{
    public const string Name = "api";
}
