namespace DeviceTelemetry.Api;

public record CreateDeviceRequest(string? Name, string? Location);

public record DeviceResponse(int Id, string Name, string? Location, DateTime CreatedAt);

public record CreateReadingRequest(double Value, string? Unit, DateTimeOffset? RecordedAt);

public record ReadingResponse(long Id, int DeviceId, double Value, string Unit, DateTime RecordedAt);

public record ReadingSummary(int DeviceId, long Count, double? Min, double? Max, double? Average);

public record ErrorResponse(string Error);
