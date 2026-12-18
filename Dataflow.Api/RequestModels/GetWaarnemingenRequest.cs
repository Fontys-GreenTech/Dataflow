using System;
using FluentValidation;

namespace Dataflow.Api.RequestModels;

public sealed record GetWaarnemingenRequest
{
    public required double MinLat { get; set; }
    public required double MaxLat { get; set; }

    public required double MinLong { get; set; }
    public required double MaxLong { get; set; }

    public required DateOnly From { get; set; }
    public required DateOnly To { get; set; }
}

internal sealed class GetWaarnemingenRequestValidator : AbstractValidator<GetWaarnemingenRequest>
{
    public GetWaarnemingenRequestValidator()
    {
        RuleFor(x => x.From).NotNull().GreaterThanOrEqualTo(DateOnly.MinValue).LessThanOrEqualTo(x => x.To);
        RuleFor(x => x.To).NotNull().LessThanOrEqualTo(DateOnly.MaxValue).GreaterThanOrEqualTo(x => x.From);

        RuleFor(x => x.MinLat).NotNull().InclusiveBetween(-90, 90).LessThanOrEqualTo(x => x.MaxLat);
        RuleFor(x => x.MinLong).NotNull().InclusiveBetween(-180, 180).LessThanOrEqualTo(x => x.MaxLong);

        RuleFor(x => x.MaxLat).NotNull().InclusiveBetween(-90, 90).GreaterThanOrEqualTo(x => x.MinLat);
        RuleFor(x => x.MaxLong).NotNull().InclusiveBetween(-180, 180).GreaterThanOrEqualTo(x => x.MinLong);
    }
}
