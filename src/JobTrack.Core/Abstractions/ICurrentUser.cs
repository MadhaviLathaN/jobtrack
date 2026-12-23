namespace JobTrack.Core.Abstractions;

/// <summary>The signed-in user, or no one (null) for anonymous requests and background work.</summary>
public interface ICurrentUser
{
    string? UserId { get; }
}
