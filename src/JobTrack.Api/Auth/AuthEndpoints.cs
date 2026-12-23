using System.Security.Claims;
using JobTrack.Core.Abstractions;
using JobTrack.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace JobTrack.Api.Auth;

public static class AuthEndpoints
{
    public static IServiceCollection AddJobTrackAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.Section));
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddAuthorization();
        services.AddIdentityApiEndpoints<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
            })
            .AddEntityFrameworkStores<AppDbContext>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "jobtrack.auth";
            options.Cookie.HttpOnly = true;                       // not readable from JavaScript
            options.Cookie.SameSite = SameSiteMode.Strict;        // not sent on cross-site requests (CSRF)
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;

            // An API answers with status codes, never a redirect to a login page.
            options.Events = new CookieAuthenticationEvents
            {
                OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; },
                OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; },
            };
        });

        return services;
    }

    /// <summary>
    /// Maps /api/auth: Identity's register and login (use login?useCookies=true), plus me and logout.
    /// </summary>
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Auth");

        // Identity's endpoints live in their own (prefix-less) group so the
        // invite-only filter applies to them and nothing else.
        auth.MapGroup("")
            .AddEndpointFilter<AllowedEmailsFilter>()
            .MapIdentityApi<AppUser>();

        auth.MapGet("/me", (ClaimsPrincipal user) =>
                TypedResults.Ok(new MeResponse(user.FindFirstValue(ClaimTypes.Email) ?? user.Identity?.Name ?? "")))
            .RequireAuthorization();

        auth.MapPost("/logout", async (SignInManager<AppUser> signInManager) =>
            {
                await signInManager.SignOutAsync();
                return TypedResults.NoContent();
            })
            .RequireAuthorization();

        return api;
    }
}

public record MeResponse(string Email);
