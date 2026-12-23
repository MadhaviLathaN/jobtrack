using Microsoft.AspNetCore.Identity.Data;
using Microsoft.Extensions.Options;

namespace JobTrack.Api.Auth;

/// <summary>
/// Endpoint filter on the Identity endpoints: a register request is rejected with 403
/// unless its email is on <see cref="AuthOptions.AllowedEmails"/>. Other endpoints pass through.
/// </summary>
public class AllowedEmailsFilter(IOptionsMonitor<AuthOptions> options) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var register = context.Arguments.OfType<RegisterRequest>().FirstOrDefault();
        if (register is not null && !IsAllowed(register.Email))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Registration is invite-only",
                detail: "This email address is not on the list of invited users.");
        }

        return await next(context);
    }

    private bool IsAllowed(string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        options.CurrentValue.AllowedEmails.Any(allowed =>
            string.Equals(allowed.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));
}
