using System.ComponentModel.DataAnnotations;
using JobTrack.Core.Entities;

namespace JobTrack.Api.Applications;

/// <summary>A card on the board.</summary>
public record ApplicationCard(
    Guid Id,
    string Company,
    string Role,
    ApplicationStatus Status,
    int Position,
    DateOnly? FollowUpOn,
    uint Version);

/// <summary>The detail page: every field plus status history, oldest first.</summary>
public record ApplicationDetail(
    Guid Id,
    string Company,
    string Role,
    string? Url,
    ApplicationStatus Status,
    int Position,
    DateOnly? AppliedOn,
    DateOnly? FollowUpOn,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    uint Version,
    IReadOnlyList<StatusChangeDto> History);

public record StatusChangeDto(ApplicationStatus? From, ApplicationStatus To, DateTimeOffset ChangedAt);

/// <summary>Fields the user edits. Status changes go through the move endpoint so history is kept.</summary>
public class ApplicationFields
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Company { get; set; } = "";

    [Required, StringLength(200, MinimumLength = 1)]
    public string Role { get; set; } = "";

    [Url, StringLength(2000)]
    public string? Url { get; set; }

    public DateOnly? AppliedOn { get; set; }
    public DateOnly? FollowUpOn { get; set; }

    [StringLength(10_000)]
    public string? Notes { get; set; }
}

/// <summary>POST body. The new card goes at the end of <see cref="Status"/>'s column.</summary>
public class CreateApplicationRequest : ApplicationFields
{
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Saved;
}

/// <summary>PUT body. <see cref="Version"/> is the one the client last read; a stale one returns 409.</summary>
public class UpdateApplicationRequest : ApplicationFields
{
    [Required]
    public uint? Version { get; set; }
}

/// <summary>PATCH /status body: drop the card in <see cref="Status"/>'s column at <see cref="Position"/>.</summary>
public record MoveRequest(ApplicationStatus Status, [property: Range(0, int.MaxValue)] int Position);

public static class ApplicationMapping
{
    public static ApplicationCard ToCard(this Application a) =>
        new(a.Id, a.Company, a.Role, a.Status, a.Position, a.FollowUpOn, a.Version);

    public static ApplicationDetail ToDetail(this Application a) =>
        new(a.Id, a.Company, a.Role, a.Url, a.Status, a.Position, a.AppliedOn, a.FollowUpOn, a.Notes,
            a.CreatedAt, a.UpdatedAt, a.Version,
            a.StatusChanges
                .OrderBy(s => s.ChangedAt)
                .Select(s => new StatusChangeDto(s.From, s.To, s.ChangedAt))
                .ToList());
}
