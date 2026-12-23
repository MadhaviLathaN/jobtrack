namespace JobTrack.Core.Entities;

/// <summary>One move of an application between board columns.</summary>
public class StatusChange
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ApplicationId { get; set; }
    public Application Application { get; set; } = null!;

    /// <summary>Null for the first entry, when the application was created.</summary>
    public ApplicationStatus? From { get; set; }
    public ApplicationStatus To { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
}
