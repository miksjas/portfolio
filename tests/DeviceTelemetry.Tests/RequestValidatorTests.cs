using DeviceTelemetry.Api;

namespace DeviceTelemetry.Tests;

public class RequestValidatorTests
{
    [Fact]
    public void ValidDevice_HasNoError() =>
        Assert.Null(RequestValidator.Validate(new CreateDeviceRequest("press-01", "Hall A")));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Device_WithoutName_IsRejected(string? name) =>
        Assert.NotNull(RequestValidator.Validate(new CreateDeviceRequest(name, null)));

    [Fact]
    public void Device_WithTooLongName_IsRejected() =>
        Assert.NotNull(RequestValidator.Validate(new CreateDeviceRequest(new string('x', 101), null)));

    [Fact]
    public void ValidReading_HasNoError() =>
        Assert.Null(RequestValidator.Validate(new CreateReadingRequest(21.5, "C", null)));

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Reading_WithNonFiniteValue_IsRejected(double value) =>
        Assert.NotNull(RequestValidator.Validate(new CreateReadingRequest(value, "C", null)));

    [Fact]
    public void Reading_WithoutUnit_IsRejected() =>
        Assert.NotNull(RequestValidator.Validate(new CreateReadingRequest(1.0, " ", null)));

    [Fact]
    public void Reading_FromTheFuture_IsRejected() =>
        Assert.NotNull(RequestValidator.Validate(
            new CreateReadingRequest(1.0, "C", DateTimeOffset.UtcNow.AddHours(1))));
}
