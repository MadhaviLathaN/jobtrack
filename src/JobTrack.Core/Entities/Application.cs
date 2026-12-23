namespace JobTrack.Core.Entities;

/// <summary>One job application: a card on the board.</summary>
public class Application
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary>Owner (Identity user id). Every query is filtered on it.</summary>
    public string UserId { get; set; } = "";

    public string Company { get; set; } = "";
    public string Role { get; set; } = "";
    public string? Url { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Saved;

    /// <summary>Order of the card within its board column, starting at 0.</summary>
    public int Position { get; set; }

    public DateOnly? AppliedOn { get; set; }
    public DateOnly? FollowUpOn { get; set; }
    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Concurrency token, mapped to PostgreSQL's xmin system column.</summary>
    public uint Version { get; set; }

    public List<StatusChange> StatusChanges { get; set; } = [];
}
