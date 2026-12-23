using JobTrack.Core.Abstractions;
using JobTrack.Core.Board;
using JobTrack.Core.Entities;
using JobTrack.Data;
using Microsoft.EntityFrameworkCore;

namespace JobTrack.Api.Applications;

/// <summary>
/// Board and detail operations for the signed-in user. The DbContext's query filter
/// already limits every query to that user, so "not found" also covers "not yours".
/// </summary>
public class ApplicationService(AppDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public enum Outcome { Ok, NotFound, Conflict }

    public async Task<IReadOnlyList<ApplicationCard>> GetBoardAsync(CancellationToken ct)
    {
        var apps = await db.Applications.AsNoTracking().ToListAsync(ct);
        return apps
            .OrderBy(a => a.Status)      // enum order = column order (sorted here, not as text in SQL)
            .ThenBy(a => a.Position)
            .Select(a => a.ToCard())
            .ToList();
    }

    public async Task<ApplicationDetail?> GetAsync(Guid id, CancellationToken ct)
    {
        var app = await db.Applications.AsNoTracking()
            .Include(a => a.StatusChanges)
            .SingleOrDefaultAsync(a => a.Id == id, ct);
        return app?.ToDetail();
    }

    public async Task<ApplicationDetail> CreateAsync(CreateApplicationRequest request, CancellationToken ct)
    {
        var column = await ColumnAsync(request.Status, ct);
        var app = new Application
        {
            UserId = currentUser.UserId ?? throw new InvalidOperationException("No signed-in user."),
            Status = request.Status,
            Position = BoardOrdering.NextPosition(column),
        };
        Apply(request, app);
        if (app.Status == ApplicationStatus.Applied)
            app.AppliedOn ??= Today();

        app.StatusChanges.Add(new StatusChange { From = null, To = app.Status, ChangedAt = time.GetUtcNow() });
        db.Applications.Add(app);
        await db.SaveChangesAsync(ct);
        return app.ToDetail();
    }

    public async Task<(Outcome, ApplicationDetail?)> UpdateAsync(Guid id, UpdateApplicationRequest request, CancellationToken ct)
    {
        var app = await db.Applications.Include(a => a.StatusChanges).SingleOrDefaultAsync(a => a.Id == id, ct);
        if (app is null)
            return (Outcome.NotFound, null);

        // Compare against the version the client read, not the one just loaded.
        db.Entry(app).Property(a => a.Version).OriginalValue = request.Version!.Value;
        Apply(request, app);

        return await SaveOrConflictAsync(ct) ? (Outcome.Ok, app.ToDetail()) : (Outcome.Conflict, null);
    }

    public async Task<Outcome> DeleteAsync(Guid id, CancellationToken ct)
    {
        var app = await db.Applications.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (app is null)
            return Outcome.NotFound;

        BoardOrdering.Remove(app, await ColumnAsync(app.Status, ct));
        db.Applications.Remove(app);
        return await SaveOrConflictAsync(ct) ? Outcome.Ok : Outcome.Conflict;
    }

    /// <summary>
    /// Moves a card and renumbers the columns involved. A StatusChange is written only when the
    /// column changes. Everything is saved in one SaveChanges, so it is one transaction.
    /// </summary>
    public async Task<(Outcome, IReadOnlyList<ApplicationCard>?)> MoveAsync(Guid id, MoveRequest request, CancellationToken ct)
    {
        var app = await db.Applications.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (app is null)
            return (Outcome.NotFound, null);

        var from = app.Status;
        var source = await ColumnAsync(from, ct);
        var target = request.Status == from ? source : await ColumnAsync(request.Status, ct);

        BoardOrdering.Move(app, source, target, request.Status, request.Position);

        if (from != request.Status)
        {
            db.StatusChanges.Add(new StatusChange
            {
                ApplicationId = app.Id, From = from, To = request.Status, ChangedAt = time.GetUtcNow(),
            });
            if (request.Status == ApplicationStatus.Applied)
                app.AppliedOn ??= Today();
        }

        return await SaveOrConflictAsync(ct)
            ? (Outcome.Ok, await GetBoardAsync(ct))
            : (Outcome.Conflict, null);
    }

    private Task<List<Application>> ColumnAsync(ApplicationStatus status, CancellationToken ct) =>
        db.Applications.Where(a => a.Status == status).ToListAsync(ct);

    private async Task<bool> SaveOrConflictAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private DateOnly Today() => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

    private static void Apply(ApplicationFields fields, Application app)
    {
        app.Company = fields.Company.Trim();
        app.Role = fields.Role.Trim();
        app.Url = string.IsNullOrWhiteSpace(fields.Url) ? null : fields.Url.Trim();
        app.AppliedOn = fields.AppliedOn;
        app.FollowUpOn = fields.FollowUpOn;
        app.Notes = string.IsNullOrWhiteSpace(fields.Notes) ? null : fields.Notes;
    }
}
