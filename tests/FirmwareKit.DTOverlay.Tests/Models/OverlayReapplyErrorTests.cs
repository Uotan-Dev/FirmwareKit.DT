namespace FirmwareKit.DTOverlay.Tests.Models;

public class OverlayReapplyErrorTests
{
    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        var error = new OverlayReapplyError("test_overlay", "apply failed");

        Assert.Equal("test_overlay", error.OverlayName);
        Assert.Equal("apply failed", error.ErrorMessage);
    }

    [Fact]
    public void Constructor_WithDifferentValues_ShouldSetProperties()
    {
        var error = new OverlayReapplyError("another_overlay", "different error message");

        Assert.Equal("another_overlay", error.OverlayName);
        Assert.Equal("different error message", error.ErrorMessage);
    }

    [Fact]
    public void OverlayName_ShouldBeReadOnly()
    {
        var error = new OverlayReapplyError("overlay", "error");

        Assert.Equal("overlay", error.OverlayName);
    }

    [Fact]
    public void ErrorMessage_ShouldBeReadOnly()
    {
        var error = new OverlayReapplyError("overlay", "error");

        Assert.Equal("error", error.ErrorMessage);
    }
}
