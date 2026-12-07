using Microsoft.Extensions.Options;
using SparkySparky.Models;
using SparkySparky.Services;
using TheThirdEye;

namespace SparkySparky.Tests;

public sealed class NeedleServiceTests
{
    [Fact]
    public async Task ProcessAsync_ProcessesTelemetryAndPreservesOrder()
    {
        var service = CreateService();
        var first = CreateTelemetry("sensor-1", latitude: 32.1);
        var second = CreateTelemetry("sensor-2", latitude: 33.2);

        var processed = await CollectAsync(service.ProcessAsync(AsAsyncEnumerable([first, second])));

        Assert.Equal([first, second], processed);
    }

    [Fact]
    public async Task ProcessAsync_RejectsInvalidCoordinates()
    {
        var service = CreateService();
        var invalidTelemetry = CreateTelemetry("sensor-1", latitude: 91);

        var exception = await Assert.ThrowsAsync<ArgumentException>(async () =>
            await CollectAsync(service.ProcessAsync(AsAsyncEnumerable([invalidTelemetry]))));

        Assert.Contains("Latitude", exception.Message);
    }

    private static NeedleService CreateService()
    {
        return new NeedleService(Options.Create(new NeedleOptions
        {
            WorkerCount = 2,
            BufferCapacity = 2
        }));
    }

    private static GeographicalTelemetry CreateTelemetry(string sourceId, double latitude)
    {
        return new GeographicalTelemetry
        {
            SourceId = sourceId,
            Latitude = latitude,
            Longitude = 34.8,
            AltitudeMeters = 35,
            ObservedAt = DateTimeOffset.Parse("2026-12-07T08:00:00Z")
        };
    }

    private static async Task<List<T>> CollectAsync<T>(IAsyncEnumerable<T> stream)
    {
        var results = new List<T>();
        await foreach (var item in stream)
        {
            results.Add(item);
        }

        return results;
    }

    private static async IAsyncEnumerable<T> AsAsyncEnumerable<T>(IEnumerable<T> values)
    {
        foreach (var value in values)
        {
            yield return value;
            await Task.Yield();
        }
    }
}
