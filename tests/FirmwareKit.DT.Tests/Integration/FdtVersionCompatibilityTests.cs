namespace FirmwareKit.DT.Tests.Integration;

public class FdtVersionCompatibilityTests
{
    [Fact]
    public void IsVersionSupported_ReturnsTrueForV17()
    {
        Assert.True(FdtVersionCompatibility.IsVersionSupported(17));
    }

    [Fact]
    public void IsVersionSupported_ReturnsFalseForUnsupported()
    {
        Assert.False(FdtVersionCompatibility.IsVersionSupported(99));
    }

    [Fact]
    public void GetSupportedVersions_ReturnsList()
    {
        Assert.True(FdtVersionCompatibility.IsVersionSupported(17));
        Assert.False(FdtVersionCompatibility.IsVersionSupported(99));
    }

    [Fact]
    public void ValidateVersion_ThrowsForUnsupported()
    {
        var header = new FdtHeader { Version = 99 };
        Assert.Throws<InvalidFormatException>(() => FdtVersionCompatibility.ValidateHeader(header));
    }

    [Fact]
    public void ValidateVersion_DoesNotThrowForSupported()
    {
        var header = new FdtHeader { Version = 17, LastCompVersion = 2 };
        FdtVersionCompatibility.ValidateHeader(header);
    }
}
