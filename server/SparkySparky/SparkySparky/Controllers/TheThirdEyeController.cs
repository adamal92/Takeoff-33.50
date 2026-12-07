using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Mvc;
using SparkySparky.DTOs;
using SparkySparky.Models;
using SparkySparky.Services;

namespace SparkySparky.Controllers;

[Route("api/[controller]")]
[ApiController]
[Route("thired-eye")]
[Route("third-eye")]
public sealed class TheThirdEyeController : ControllerBase
{
    private readonly INeedleService needleService;

    public TheThirdEyeController(INeedleService needleService)
    {
        this.needleService = needleService;
    }

    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            message = "The Third Eye is watching you!",
            timestamp = DateTime.UtcNow
        });
    }

    [HttpPost("telemetry")]
    [ProducesResponseType(typeof(IReadOnlyList<GeographicalTelemetry>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<GeographicalTelemetry>>> ProcessTelemetry(
        [FromBody] ProcessTelemetryRequest request,
        CancellationToken cancellationToken)
    {
        var processedTelemetry = new List<GeographicalTelemetry>(request.Items.Count);
        await foreach (var item in needleService.ProcessAsync(
            ReadItemsAsync(request.Items, cancellationToken),
            cancellationToken))
        {
            processedTelemetry.Add(item);
        }

        return Ok(processedTelemetry);
    }

    private static async IAsyncEnumerable<GeographicalTelemetry> ReadItemsAsync(
        IReadOnlyList<GeographicalTelemetry> items,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return item;
        }
    }
}
