namespace JobTrack.Api.Auth;

/// <summary>Bound from the "Auth" configuration section.</summary>
public class AuthOptions
{
    public const string Section = "Auth";

    /// <summary>
    /// Emails allowed to register (case-insensitive). Registration is invite-only:
    /// an empty list means nobody can register. Set locally with user-secrets, e.g.
    /// dotnet user-secrets set "Auth:AllowedEmails:0" "me@example.com"
    /// </summary>
    public string[] AllowedEmails { get; set; } = [];
}
