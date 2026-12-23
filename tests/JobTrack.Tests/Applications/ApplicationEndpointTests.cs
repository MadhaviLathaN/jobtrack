using System.Net;
using System.Net.Http.Json;
using JobTrack.Api.Applications;
using JobTrack.Core.Entities;
using JobTrack.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace JobTrack.Tests.Applications;

[Collection(ApiCollection.Name)]
public class ApplicationEndpointTests(JobTrackApiFactory factory)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    // ---------- create ----------

    [Fact]
    public async Task Create_returns_201_with_location_and_a_first_history_entry()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/applications",
            new { company = "  Contoso ", role = "Backend Engineer", url = "https://contoso.example/jobs/1" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await Read<ApplicationDetail>(response);
        Assert.Equal($"/api/applications/{created.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal("Contoso", created.Company);                    // trimmed
        Assert.Equal(ApplicationStatus.Saved, created.Status);
        Assert.Equal(0, created.Position);
        var first = Assert.Single(created.History);
        Assert.Null(first.From);
        Assert.Equal(ApplicationStatus.Saved, first.To);
    }

    [Fact]
    public async Task New_cards_go_to_the_end_of_their_column_and_Applied_sets_the_applied_date()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();

        var first = await CreateAsync(client, "First", ApplicationStatus.Applied);
        var second = await CreateAsync(client, "Second", ApplicationStatus.Applied);

        Assert.Equal(0, first.Position);
        Assert.Equal(1, second.Position);
        Assert.Equal(Today, second.AppliedOn);
    }

    [Fact]
    public async Task Create_with_invalid_fields_returns_400_with_the_field_errors()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/applications",
            new { company = "", role = "Engineer", url = "not a url" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(problem!.Errors.Keys, k => k.Equals("Company", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(problem.Errors.Keys, k => k.Equals("Url", StringComparison.OrdinalIgnoreCase));
    }

    // ---------- read ----------

    [Fact]
    public async Task Board_lists_only_my_cards_in_column_then_position_order()
    {
        var (me, _, _) = await factory.CreateSignedInClientAsync();
        var (someoneElse, _, _) = await factory.CreateSignedInClientAsync();
        await CreateAsync(me, "Offer Co", ApplicationStatus.Offer);
        await CreateAsync(me, "Saved 1");
        await CreateAsync(me, "Saved 2");
        await CreateAsync(someoneElse, "Not mine");

        var board = await me.GetFromJsonAsync<List<ApplicationCard>>("/api/applications", Json.Options);

        Assert.Equal(["Saved 1", "Saved 2", "Offer Co"], board!.Select(c => c.Company));
    }

    [Fact]
    public async Task Someone_elses_application_is_404_for_every_operation()
    {
        var (owner, _, _) = await factory.CreateSignedInClientAsync();
        var (other, _, _) = await factory.CreateSignedInClientAsync();
        var app = await CreateAsync(owner, "Private Co");
        var url = $"/api/applications/{app.Id}";

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PutAsJsonAsync(url, UpdateBody(app, "Hijacked"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PatchAsJsonAsync($"{url}/status", new { status = "Offer", position = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(url)).StatusCode);

        var stillThere = await owner.GetFromJsonAsync<ApplicationDetail>(url, Json.Options);
        Assert.Equal("Private Co", stillThere!.Company);
    }

    [Fact]
    public async Task Endpoints_require_signing_in()
    {
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/applications")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("/api/applications", new { company = "X", role = "Y" })).StatusCode);
    }

    // ---------- update ----------

    [Fact]
    public async Task Update_changes_the_fields_and_returns_a_new_version()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();
        var app = await CreateAsync(client, "Old Name");

        var response = await client.PutAsJsonAsync($"/api/applications/{app.Id}", UpdateBody(app, "New Name") with
        {
            FollowUpOn = Today.AddDays(3),
            Notes = "Recruiter call on Friday",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await Read<ApplicationDetail>(response);
        Assert.Equal("New Name", updated.Company);
        Assert.Equal(Today.AddDays(3), updated.FollowUpOn);
        Assert.Equal("Recruiter call on Friday", updated.Notes);
        Assert.NotEqual(app.Version, updated.Version);
        Assert.True(updated.UpdatedAt >= app.UpdatedAt);
    }

    [Fact]
    public async Task Update_with_a_stale_version_returns_409()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();
        var app = await CreateAsync(client, "Contested");
        var url = $"/api/applications/{app.Id}";
        (await client.PutAsJsonAsync(url, UpdateBody(app, "First edit"))).EnsureSuccessStatusCode();

        var stale = await client.PutAsJsonAsync(url, UpdateBody(app, "Second edit from an old tab"));

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var current = await client.GetFromJsonAsync<ApplicationDetail>(url, Json.Options);
        Assert.Equal("First edit", current!.Company);
    }

    [Fact]
    public async Task Update_without_a_version_returns_400()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();
        var app = await CreateAsync(client, "No Version");

        var response = await client.PutAsJsonAsync($"/api/applications/{app.Id}", new { company = "X", role = "Y" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- move ----------

    [Fact]
    public async Task Moving_to_another_column_writes_one_history_entry_and_renumbers_both_columns()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();
        await CreateAsync(client, "A");
        var b = await CreateAsync(client, "B");
        await CreateAsync(client, "C");

        var response = await client.PatchAsJsonAsync($"/api/applications/{b.Id}/status", new { status = "Applied", position = 0 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var board = await Read<List<ApplicationCard>>(response);
        Assert.Equal(["A:Saved:0", "C:Saved:1", "B:Applied:0"], board.Select(x => $"{x.Company}:{x.Status}:{x.Position}"));

        var detail = await client.GetFromJsonAsync<ApplicationDetail>($"/api/applications/{b.Id}", Json.Options);
        Assert.Equal(2, detail!.History.Count);
        Assert.Equal(ApplicationStatus.Saved, detail.History[1].From);
        Assert.Equal(ApplicationStatus.Applied, detail.History[1].To);
        Assert.Equal(Today, detail.AppliedOn);
    }

    [Fact]
    public async Task Reordering_within_a_column_does_not_add_history()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();
        await CreateAsync(client, "A");
        await CreateAsync(client, "B");
        var c = await CreateAsync(client, "C");

        var response = await client.PatchAsJsonAsync($"/api/applications/{c.Id}/status", new { status = "Saved", position = 0 });

        var board = await Read<List<ApplicationCard>>(response);
        Assert.Equal(["C0", "A1", "B2"], board.Select(x => $"{x.Company}{x.Position}"));
        var detail = await client.GetFromJsonAsync<ApplicationDetail>($"/api/applications/{c.Id}", Json.Options);
        Assert.Single(detail!.History);
    }

    [Fact]
    public async Task Move_with_a_negative_position_returns_400()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();
        var app = await CreateAsync(client, "A");

        var response = await client.PatchAsJsonAsync($"/api/applications/{app.Id}/status", new { status = "Applied", position = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- delete ----------

    [Fact]
    public async Task Delete_returns_204_and_closes_the_gap_in_the_column()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();
        var a = await CreateAsync(client, "A");
        await CreateAsync(client, "B");
        await CreateAsync(client, "C");

        var response = await client.DeleteAsync($"/api/applications/{a.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var board = await client.GetFromJsonAsync<List<ApplicationCard>>("/api/applications", Json.Options);
        Assert.Equal(["B0", "C1"], board!.Select(x => $"{x.Company}{x.Position}"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/applications/{a.Id}")).StatusCode);
    }

    // ---------- helpers ----------

    private static async Task<ApplicationDetail> CreateAsync(HttpClient client, string company,
        ApplicationStatus status = ApplicationStatus.Saved)
    {
        var response = await client.PostAsJsonAsync("/api/applications",
            new { company, role = "Software Engineer", status = status.ToString() });
        response.EnsureSuccessStatusCode();
        return await Read<ApplicationDetail>(response);
    }

    private static UpdateBody UpdateBody(ApplicationDetail app, string company) =>
        new(company, app.Role, app.Url, app.AppliedOn, app.FollowUpOn, app.Notes, app.Version);

    private static async Task<T> Read<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json.Options))!;
}

public record UpdateBody(
    string Company, string Role, string? Url, DateOnly? AppliedOn, DateOnly? FollowUpOn, string? Notes, uint Version);
