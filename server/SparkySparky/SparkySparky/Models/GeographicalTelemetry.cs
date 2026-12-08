using System.ComponentModel.DataAnnotations;

namespace SparkySparky.Models;

public sealed record GeographicalTelemetry : IValidatableObject
{
    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string SourceId { get; init; } = string.Empty;

    [Range(-90, 90)]
    public double Latitude { get; init; }

    [Range(-180, 180)]
    public double Longitude { get; init; }

    public double AltitudeMeters { get; init; }

    public DateTimeOffset ObservedAt { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(SourceId))
        {
            yield return new ValidationResult(
                "SourceId is required.",
                [nameof(SourceId)]);
        }

        if (!double.IsFinite(Latitude) || Latitude < -90 || Latitude > 90)
        {
            yield return new ValidationResult(
                "Latitude must be finite and between -90 and 90 degrees.",
                [nameof(Latitude)]);
        }

        if (!double.IsFinite(Longitude) || Longitude < -180 || Longitude > 180)
        {
            yield return new ValidationResult(
                "Longitude must be finite and between -180 and 180 degrees.",
                [nameof(Longitude)]);
        }

        if (!double.IsFinite(AltitudeMeters))
        {
            yield return new ValidationResult(
                "AltitudeMeters must be a finite number.",
                [nameof(AltitudeMeters)]);
        }

        if (ObservedAt == default)
        {
            yield return new ValidationResult(
                "ObservedAt must be specified.",
                [nameof(ObservedAt)]);
        }
    }

    public void EnsureValid()
    {
        var validationResults = new List<ValidationResult>();
        Validator.TryValidateObject(
            this,
            new ValidationContext(this),
            validationResults,
            validateAllProperties: true);
        if (validationResults.Count > 0)
        {
            throw new ArgumentException(
                string.Join(" ", validationResults.Select(result => result.ErrorMessage)),
                nameof(GeographicalTelemetry));
        }
    }
}
