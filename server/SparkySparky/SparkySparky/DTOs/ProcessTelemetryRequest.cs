using System.ComponentModel.DataAnnotations;
using SparkySparky.Models;

namespace SparkySparky.DTOs;

public sealed class ProcessTelemetryRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(10000)]
    public IReadOnlyList<GeographicalTelemetry> Items { get; init; } = [];
}
