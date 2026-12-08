using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SparkySparky.Tests;

public sealed class NeedleApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> factory;

    public NeedleApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task ProcessTelemetry_ReturnsValidatedItemsInInputOrder()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/third-eye/telemetry",
            new
            {
                items = new[]
                {
                    new
                    {
                        sourceId = "sensor-1",
                        latitude = 32.0853,
                        longitude = 34.7818,
                        altitudeMeters = 35.0,
                        observedAt = "2026-12-07T08:00:00+00:00"
                    },
                    new
                    {
                        sourceId = "sensor-2",
                        latitude = 40.7128,
                        longitude = -74.0060,
                        altitudeMeters = 10.0,
                        observedAt = "2026-12-07T08:00:01+00:00"
                    }
                }
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = result.RootElement.EnumerateArray().ToArray();
        Assert.Equal(2, items.Length);
        Assert.Equal("sensor-1", items[0].GetProperty("sourceId").GetString());
        Assert.Equal(32.0853, items[0].GetProperty("latitude").GetDouble());
        Assert.Equal("sensor-2", items[1].GetProperty("sourceId").GetString());
    }

    [Fact]
    public async Task ProcessTelemetry_WithOutOfRangeCoordinates_ReturnsBadRequest()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/third-eye/telemetry",
            new
            {
                items = new[]
                {
                    new
                    {
                        sourceId = "sensor-1",
                        latitude = 91,
                        longitude = 34.7818,
                        altitudeMeters = 35.0,
                        observedAt = "2026-12-07T08:00:00+00:00"
                    }
                }
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
