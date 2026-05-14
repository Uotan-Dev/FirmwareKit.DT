namespace FirmwareKit.DT.Tests.Models;

public class FdtHeaderTests
{
    [Fact]
    public void Validate_ValidHeader_ShouldNotThrow()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        var dtb = tree.ToDtb();

        var header = FdtHeader.ReadFrom(dtb);
        Assert.Equal(FdtConstants.FdtMagic, header.Magic);
    }

    [Fact]
    public void ReadFrom_ShouldReadHeaderFields()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        var dtb = tree.ToDtb();

        var header = FdtHeader.ReadFrom(dtb);
        Assert.Equal(FdtConstants.FdtMagic, header.Magic);
        Assert.True(header.TotalSize > 0);
        Assert.True(header.OffsetDtStruct > 0);
        Assert.True(header.OffsetDtStrings > 0);
    }

    [Fact]
    public void Version_ShouldBeValid()
    {
        var tree = new DeviceTree();
        var dtb = tree.ToDtb();
        var header = FdtHeader.ReadFrom(dtb);
        Assert.True(header.Version >= 0x10);
    }

    [Fact]
    public void LastCompVersion_ShouldBeValid()
    {
        var tree = new DeviceTree();
        var dtb = tree.ToDtb();
        var header = FdtHeader.ReadFrom(dtb);
        Assert.True(header.LastCompVersion >= 0x10);
    }

    [Fact]
    public void CreateDefault_ShouldReturnValidHeader()
    {
        var header = FdtHeader.CreateDefault();
        Assert.Equal(FdtConstants.FdtMagic, header.Magic);
        Assert.Equal(FdtConstants.FdtVersion, header.Version);
    }

    [Fact]
    public void IsValidMagic_ShouldReturnTrueForValidHeader()
    {
        var tree = new DeviceTree();
        var dtb = tree.ToDtb();
        var header = FdtHeader.ReadFrom(dtb);
        Assert.True(header.IsValidMagic);
    }

    [Fact]
    public void Validate_ShouldPassForValidDtb()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        var dtb = tree.ToDtb();
        var header = FdtHeader.ReadFrom(dtb);
        header.Validate(dtb.Length);
    }

    [Fact]
    public void WriteTo_ShouldProduceSameHeader()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        var dtb = tree.ToDtb();
        var header = FdtHeader.ReadFrom(dtb);

        var dest = new byte[40];
        header.WriteTo(dest);
        var header2 = FdtHeader.ReadFrom(dest);
        Assert.Equal(header.Magic, header2.Magic);
        Assert.Equal(header.TotalSize, header2.TotalSize);
        Assert.Equal(header.Version, header2.Version);
    }

    [Fact]
    public void GetHeaderSizeForVersion_ShouldReturnCorrectSize()
    {
        Assert.True(FdtHeader.GetHeaderSizeForVersion(17) > 0);
        Assert.True(FdtHeader.GetHeaderSizeForVersion(1) > 0);
        Assert.True(FdtHeader.GetHeaderSizeForVersion(0x11) >= 40);
    }

    [Fact]
    public void ReadFrom_TooSmallData_ShouldThrow()
    {
        byte[] data = new byte[10];
        Assert.Throws<InvalidFormatException>(() => FdtHeader.ReadFrom(data));
    }
}
