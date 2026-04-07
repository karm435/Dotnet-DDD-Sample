using EagleRock.Api.Contracts;
using EagleRock.Application.Commands;
using EagleRock.Application.Queries;
using FluentValidation;

namespace EagleRock.Api.Endpoints;

public static class TelemetryEndpoints
{
    public static IEndpointRouteBuilder MapTelemetryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1");

        group.MapPost("/telemetry", async (
            IngestTrafficDataRequest request,
            IValidator<IngestTrafficDataRequest> validator,
            IngestTrafficDataHandler handler,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);

            if (!validationResult.IsValid)
            {
                var errors = validationResult.Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(x => x.ErrorMessage).ToArray());

                return Results.ValidationProblem(errors);
            }

            var command = new IngestTrafficDataCommand(
                request.EagleBotId,
                request.Latitude,
                request.Longitude,
                request.TimestampUtc,
                request.RoadName,
                request.Direction,
                request.TrafficFlowRate,
                request.AverageVehicleSpeed);

            await handler.HandleAsync(command, ct);
            return Results.Accepted();
        });

        group.MapGet("/eaglebots/active", async (
            GetActiveEagleBotsHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(ct);
            return Results.Ok(result);
        });

        return app;
    }
}