using Microsoft.Extensions.Options;
using SparkySparky.Models;
using TheThirdEye;

namespace SparkySparky.Services;

public sealed class NeedleService : INeedleService
{
    private readonly NeedlePipeline<GeographicalTelemetry, GeographicalTelemetry> pipeline;

    public NeedleService(IOptions<NeedleOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        pipeline = new NeedlePipeline<GeographicalTelemetry, GeographicalTelemetry>(
            (telemetry, cancellationToken) =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                telemetry.EnsureValid();
                return ValueTask.FromResult(telemetry);
            },
            options.Value);
    }

    public IAsyncEnumerable<GeographicalTelemetry> ProcessAsync(
        IAsyncEnumerable<GeographicalTelemetry> telemetry,
        CancellationToken cancellationToken = default)
    {
        return pipeline.ProcessAsync(telemetry, cancellationToken);
    }
}
