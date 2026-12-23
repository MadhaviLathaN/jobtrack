using JobTrack.Core.Entities;
using JobTrack.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace JobTrack.Tests.Data;

/// <summary>The global query filters: each user sees only their own rows.</summary>
[Collection(ApiCollection.Name)]
public class UserIsolationTests(JobTrackApiFactory factory)
{
    [Fact]
    public async Task Applications_and_their_history_are_visible_only_to_their_owner()
    {
        var alice = await factory.CreateUserAsync(JobTrackApiFactory.UniqueEmail());
        var bob = await factory.CreateUserAsync(JobTrackApiFactory.UniqueEmail());
        await AddApplicationAsync(alice, "Alice Corp");
        await AddApplicationAsync(bob, "Bob Inc");

        await using var asAlice = factory.CreateDbContext(alice);
        var aliceApps = await asAlice.Applications.ToListAsync();
        var aliceHistory = await asAlice.StatusChanges.Include(s => s.Application).ToListAsync();

        var app = Assert.Single(aliceApps);
        Assert.Equal("Alice Corp", app.Company);
        Assert.All(aliceHistory, s => Assert.Equal(alice, s.Application.UserId));
        Assert.Single(aliceHistory);
    }

    [Fact]
    public async Task Nobody_signed_in_sees_no_applications()
    {
        var owner = await factory.CreateUserAsync(JobTrackApiFactory.UniqueEmail());
        await AddApplicationAsync(owner, "Hidden Ltd");

        await using var anonymous = factory.CreateDbContext(userId: null);

        Assert.Empty(await anonymous.Applications.ToListAsync());
        Assert.Empty(await anonymous.StatusChanges.ToListAsync());
    }

    [Fact]
    public async Task Saving_stamps_created_and_updated_times_and_xmin_version()
    {
        var owner = await factory.CreateUserAsync(JobTrackApiFactory.UniqueEmail());
        var id = await AddApplicationAsync(owner, "Stamp Co");

        await using var db = factory.CreateDbContext(owner);
        var app = await db.Applications.SingleAsync(a => a.Id == id);
        var firstVersion = app.Version;
        var created = app.CreatedAt;

        app.Notes = "Recruiter replied";
        await db.SaveChangesAsync();

        Assert.NotEqual(default, created);
        Assert.True(app.UpdatedAt >= created);
        Assert.NotEqual(0u, firstVersion);
        Assert.NotEqual(firstVersion, app.Version);
    }

    private async Task<Guid> AddApplicationAsync(string userId, string company)
    {
        await using var db = factory.CreateDbContext(userId);
        var app = new Application { UserId = userId, Company = company, Role = "Software Engineer" };
        app.StatusChanges.Add(new StatusChange { To = ApplicationStatus.Saved, ChangedAt = DateTimeOffset.UtcNow });
        db.Applications.Add(app);
        await db.SaveChangesAsync();
        return app.Id;
    }
}
