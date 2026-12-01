namespace DeviceTelemetry.Api.Data;

public class Device
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<Reading> Readings { get; set; } = [];
}

public class Reading
{
    public long Id { get; set; }
    public int DeviceId { get; set; }
    public Device? Device { get; set; }
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; }
}
