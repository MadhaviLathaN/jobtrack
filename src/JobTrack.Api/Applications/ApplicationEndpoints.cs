using Microsoft.AspNetCore.Http.HttpResults;
using static JobTrack.Api.Applications.ApplicationService;

namespace JobTrack.Api.Applications;

public static class ApplicationEndpoints
{
    public static RouteGroupBuilder MapApplicationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/applications")
            .WithTags("Applications")
            .RequireAuthorization();

        group.MapGet("/", async (ApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(await service.GetBoardAsync(ct)));

        group.MapGet("/{id:guid}", async Task<Results<Ok<ApplicationDetail>, NotFound>> (
            Guid id, ApplicationService service, CancellationToken ct) =>
            await service.GetAsync(id, ct) is { } detail ? TypedResults.Ok(detail) : TypedResults.NotFound());

        group.MapPost("/", async (CreateApplicationRequest request, ApplicationService service, CancellationToken ct) =>
        {
            var created = await service.CreateAsync(request, ct);
            return TypedResults.Created($"/api/applications/{created.Id}", created);
        });

        group.MapPut("/{id:guid}", async Task<Results<Ok<ApplicationDetail>, NotFound, ProblemHttpResult>> (
            Guid id, UpdateApplicationRequest request, ApplicationService service, CancellationToken ct) =>
        {
            var (outcome, detail) = await service.UpdateAsync(id, request, ct);
            return outcome switch
            {
                Outcome.Ok => TypedResults.Ok(detail!),
                Outcome.NotFound => TypedResults.NotFound(),
                _ => Conflict(),
            };
        });

        group.MapDelete("/{id:guid}", async Task<Results<NoContent, NotFound, ProblemHttpResult>> (
            Guid id, ApplicationService service, CancellationToken ct) =>
            await service.DeleteAsync(id, ct) switch
            {
                Outcome.Ok => TypedResults.NoContent(),
                Outcome.NotFound => TypedResults.NotFound(),
                _ => Conflict(),
            });

        // Drag and drop. Returns the whole board so the client can reconcile every position.
        group.MapPatch("/{id:guid}/status", async Task<Results<Ok<IReadOnlyList<ApplicationCard>>, NotFound, ProblemHttpResult>> (
            Guid id, MoveRequest request, ApplicationService service, CancellationToken ct) =>
        {
            var (outcome, board) = await service.MoveAsync(id, request, ct);
            return outcome switch
            {
                Outcome.Ok => TypedResults.Ok(board!),
                Outcome.NotFound => TypedResults.NotFound(),
                _ => Conflict(),
            };
        });

        return api;
    }

    private static ProblemHttpResult Conflict() => TypedResults.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "The application was changed by someone else",
        detail: "Reload it and try again.");
}
