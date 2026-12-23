namespace JobTrack.Core.Entities;

/// <summary>Board column of an application. Stored as text in the database.</summary>
public enum ApplicationStatus
{
    Saved,
    Applied,
    Interviewing,
    Offer,
    Rejected,
}
