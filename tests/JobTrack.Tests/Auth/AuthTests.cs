using System.Net;
using System.Net.Http.Json;
using JobTrack.Api.Auth;
using JobTrack.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace JobTrack.Tests.Auth;

[Collection(ApiCollection.Name)]
public class AuthTests(JobTrackApiFactory factory)
{
    private const string Password = JobTrackApiFactory.Password;

    [Fact]
    public async Task Register_with_invited_email_succeeds()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { email = JobTrackApiFactory.InvitedEmail, password = Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Register_matches_invite_list_ignoring_case()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { email = JobTrackApiFactory.InvitedEmailMixedCase.ToLowerInvariant(), password = Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_uninvited_email_returns_403()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { email = JobTrackApiFactory.UniqueEmail(), password = Password });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Registration is invite-only", problem?.Title);
    }

    [Fact]
    public async Task Login_sets_a_strict_http_only_cookie_and_me_returns_the_email()
    {
        var email = JobTrackApiFactory.UniqueEmail();
        await factory.CreateUserAsync(email);
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login?useCookies=true", new { email, password = Password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), c => c.StartsWith("jobtrack.auth="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);

        var me = await client.GetFromJsonAsync<MeResponse>("/api/auth/me");
        Assert.Equal(email, me?.Email);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var email = JobTrackApiFactory.UniqueEmail();
        await factory.CreateUserAsync(email);
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login?useCookies=true", new { email, password = "Wr0ng!pass" });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Me_without_signing_in_returns_401_not_a_redirect()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var (client, _, _) = await factory.CreateSignedInClientAsync();

        var logout = await client.PostAsync("/api/auth/logout", content: null);
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }
}
