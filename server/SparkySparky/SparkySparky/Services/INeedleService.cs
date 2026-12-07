using SparkySparky.Models;

namespace SparkySparky.Services;

public interface INeedleService
{
    IAsyncEnumerable<GeographicalTelemetry> ProcessAsync(
        IAsyncEnumerable<GeographicalTelemetry> telemetry,
        CancellationToken cancellationToken = default);
}
