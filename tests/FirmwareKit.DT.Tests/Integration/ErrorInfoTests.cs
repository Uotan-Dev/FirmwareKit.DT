namespace FirmwareKit.DT.Tests.Integration;

public class ErrorInfoTests
{
    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        var info = new ErrorHandling.ErrorInfo(FdtErrorCode.NotFound, "not found", "/soc", "reg", 100);
        Assert.Equal(FdtErrorCode.NotFound, info.ErrorCode);
        Assert.Equal("not found", info.Message);
        Assert.Equal("/soc", info.NodePath);
        Assert.Equal("reg", info.PropertyName);
        Assert.Equal(100, info.Offset);
    }

    [Fact]
    public void Constructor_WithoutOptionalParams_ShouldSetDefaults()
    {
        var info = new ErrorHandling.ErrorInfo(FdtErrorCode.BadValue, "bad value");
        Assert.Equal(FdtErrorCode.BadValue, info.ErrorCode);
        Assert.Null(info.NodePath);
        Assert.Null(info.PropertyName);
        Assert.Null(info.Offset);
        Assert.Empty(info.AdditionalInfo);
    }

    [Fact]
    public void FromException_DeviceTreeException_ShouldExtractInfo()
    {
        var ex = new NodeNotFoundException("/soc/uart");
        var info = ErrorHandling.ErrorInfo.FromException(ex);
        Assert.Equal(FdtErrorCode.NotFound, info.ErrorCode);
        Assert.Equal("/soc/uart", info.NodePath);
    }

    [Fact]
    public void FromException_GenericException_ShouldReturnUnknown()
    {
        var ex = new InvalidOperationException("test");
        var info = ErrorHandling.ErrorInfo.FromException(ex);
        Assert.Equal(FdtErrorCode.Unknown, info.ErrorCode);
    }

    [Fact]
    public void ToString_ShouldIncludeAllInfo()
    {
        var info = new ErrorHandling.ErrorInfo(FdtErrorCode.BadValue, "bad value", "/soc", "reg");
        var str = info.ToString();
        Assert.Contains("BadValue", str);
        Assert.Contains("bad value", str);
        Assert.Contains("/soc", str);
        Assert.Contains("reg", str);
    }

    [Fact]
    public void ToString_WithoutOptionalInfo_ShouldBeMinimal()
    {
        var info = new ErrorHandling.ErrorInfo(FdtErrorCode.Ok, "ok");
        var str = info.ToString();
        Assert.Contains("Ok", str);
        Assert.DoesNotContain("NodePath", str);
    }
}
