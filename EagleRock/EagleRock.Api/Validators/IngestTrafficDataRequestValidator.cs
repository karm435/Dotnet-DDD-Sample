using EagleRock.Api.Contracts;
using FluentValidation;

namespace EagleRock.Api.Validators;

public sealed class IngestTrafficDataRequestValidator : AbstractValidator<IngestTrafficDataRequest>
{
    private static readonly string[] ValidDirections =
    [
        "Northbound", "Southbound", "Eastbound", "Westbound", "Unknown"
    ];

    public IngestTrafficDataRequestValidator()
    {
        RuleFor(x => x.EagleBotId)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90);

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180);

        RuleFor(x => x.TimestampUtc)
            .NotEmpty();

        RuleFor(x => x.RoadName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Direction)
            .NotEmpty()
            .Must(x => ValidDirections.Contains(x, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Direction must be one of: Northbound, Southbound, Eastbound, Westbound, Unknown.");

        RuleFor(x => x.TrafficFlowRate)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.AverageVehicleSpeed)
            .GreaterThanOrEqualTo(0);
    }
}