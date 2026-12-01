namespace DeviceTelemetry.Api;

/// <summary>Input validation kept separate from the endpoints so it can be unit tested on its own.</summary>
public static class RequestValidator
{
    public static string? Validate(CreateDeviceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return "Device name is required.";
        if (request.Name.Trim().Length > 100)
            return "Device name must be at most 100 characters.";
        if (request.Location is { Length: > 200 })
            return "Location must be at most 200 characters.";
        return null;
    }

    public static string? Validate(CreateReadingRequest request)
    {
        if (double.IsNaN(request.Value) || double.IsInfinity(request.Value))
            return "Value must be a finite number.";
        if (string.IsNullOrWhiteSpace(request.Unit))
            return "Unit is required.";
        if (request.Unit.Trim().Length > 16)
            return "Unit must be at most 16 characters.";
        if (request.RecordedAt is { } recordedAt && recordedAt > DateTimeOffset.UtcNow.AddMinutes(5))
            return "RecordedAt cannot be in the future.";
        return null;
    }
}
