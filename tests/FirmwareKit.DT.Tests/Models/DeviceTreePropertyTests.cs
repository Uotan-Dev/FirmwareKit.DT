namespace FirmwareKit.DT.Tests.Models;

public class DeviceTreePropertyTests
{
    [Fact]
    public void CreateString_ShouldCreateNullTerminatedString()
    {
        var prop = DeviceTreeProperty.CreateString("model", "Test Board");

        Assert.Equal("model", prop.Name);
        Assert.Equal("Test Board", prop.AsString());
        Assert.True(prop.Length > 0);
        Assert.Equal(0, prop.Value[prop.Length - 1]);
    }

    [Fact]
    public void CreateStringList_ShouldCreateNullSeparatedStrings()
    {
        var prop = DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc");

        Assert.Equal("compatible", prop.Name);
        var strings = prop.AsStringList().ToList();
        Assert.Equal(2, strings.Count);
        Assert.Equal("vendor,board", strings[0]);
        Assert.Equal("vendor,soc", strings[1]);
    }

    [Fact]
    public void CreateCells_ShouldCreateBigEndianCells()
    {
        var prop = DeviceTreeProperty.CreateCells("#address-cells", 2);

        Assert.Equal("#address-cells", prop.Name);
        Assert.Equal(4, prop.Length);
        Assert.Equal(2u, prop.AsUInt32());
    }

    [Fact]
    public void CreateU64_ShouldCreateBigEndianU64()
    {
        var prop = DeviceTreeProperty.CreateU64("reg", 0x123456789ABCDEF0);

        Assert.Equal("reg", prop.Name);
        Assert.Equal(8, prop.Length);
        Assert.Equal(0x123456789ABCDEF0ul, prop.AsUInt64());
    }

    [Fact]
    public void CreateEmpty_ShouldCreateEmptyProperty()
    {
        var prop = DeviceTreeProperty.CreateEmpty("interrupt-controller");

        Assert.Equal("interrupt-controller", prop.Name);
        Assert.Equal(0, prop.Length);
        Assert.True(prop.IsEmpty);
    }

    [Fact]
    public void CreateBytes_ShouldCreateByteProperty()
    {
        var data = new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55 };
        var prop = DeviceTreeProperty.CreateBytes("mac-address", data);

        Assert.Equal("mac-address", prop.Name);
        Assert.Equal(data, prop.AsBytes());
    }

    [Fact]
    public void AsCellList_ShouldParseMultipleCells()
    {
        var prop = DeviceTreeProperty.CreateCells("reg", 0x10000, 0x200, 0x30000, 0x100);

        var cells = prop.AsCellList();
        Assert.Equal(4, cells.Length);
        Assert.Equal(0x10000u, cells[0]);
        Assert.Equal(0x200u, cells[1]);
        Assert.Equal(0x30000u, cells[2]);
        Assert.Equal(0x100u, cells[3]);
    }

    [Fact]
    public void AsUInt32_ShouldThrowOnShortData()
    {
        var prop = new DeviceTreeProperty("test", new byte[] { 0x01, 0x02 });

        Assert.Throws<InvalidFormatException>(() => prop.AsUInt32());
    }

    [Fact]
    public void AsUInt64_ShouldThrowOnShortData()
    {
        var prop = new DeviceTreeProperty("test", new byte[] { 0x01, 0x02, 0x03, 0x04 });

        Assert.Throws<InvalidFormatException>(() => prop.AsUInt64());
    }

    [Fact]
    public void AsCellList_ShouldThrowOnNonMultipleOf4()
    {
        var prop = new DeviceTreeProperty("test", new byte[] { 0x01, 0x02, 0x03, 0x04, 0x05 });

        Assert.Throws<InvalidFormatException>(() => prop.AsCellList());
    }

    [Fact]
    public void SetValue_ShouldUpdateValue()
    {
        var prop = DeviceTreeProperty.CreateString("status", "disabled");
        Assert.Equal("disabled", prop.AsString());

        prop.SetString("okay");
        Assert.Equal("okay", prop.AsString());
    }

    [Fact]
    public void SetCells_ShouldUpdateValue()
    {
        var prop = DeviceTreeProperty.CreateCells("#address-cells", 1);
        Assert.Equal(1u, prop.AsUInt32());

        prop.SetCells(2);
        Assert.Equal(2u, prop.AsUInt32());
    }

    [Fact]
    public void Equals_ShouldCompareProperties()
    {
        var prop1 = DeviceTreeProperty.CreateString("model", "Test");
        var prop2 = DeviceTreeProperty.CreateString("model", "Test");
        var prop3 = DeviceTreeProperty.CreateString("model", "Other");

        Assert.Equal(prop1, prop2);
        Assert.NotEqual(prop1, prop3);
    }

    [Fact]
    public void CreateString_EmptyValue_ShouldCreateNullTerminatedEmpty()
    {
        var prop = DeviceTreeProperty.CreateString("empty", "");
        Assert.Equal("", prop.AsString());
        Assert.Equal(1, prop.Length);
    }

    [Fact]
    public void AsStringList_SingleString_ShouldReturnOneItem()
    {
        var prop = DeviceTreeProperty.CreateString("status", "okay");
        var list = prop.AsStringList().ToList();
        Assert.Single(list);
        Assert.Equal("okay", list[0]);
    }

    [Fact]
    public void CreateBytes_ShouldCloneData()
    {
        var data = new byte[] { 0x01, 0x02, 0x03 };
        var prop = DeviceTreeProperty.CreateBytes("test", data);
        data[0] = 0xFF;
        Assert.Equal(0x01, prop.Value[0]);
    }

    [Fact]
    public void AsBytes_ShouldReturnClone()
    {
        var prop = DeviceTreeProperty.CreateCells("test", 0x12345678);
        var bytes = prop.AsBytes();
        bytes[0] = 0xFF;
        Assert.NotEqual(0xFF, prop.Value[0]);
    }

    [Fact]
    public void ToString_ShouldFormatProperty()
    {
        var prop = DeviceTreeProperty.CreateString("model", "Test Board");
        var str = prop.ToString();
        Assert.Contains("model", str);
    }

    [Fact]
    public void Constructor_WithOffsetAndCount_ShouldCopySlice()
    {
        var data = new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05 };
        var prop = new DeviceTreeProperty("test", data, 2, 3);
        Assert.Equal(3, prop.Length);
        Assert.Equal(0x02, prop.Value[0]);
        Assert.Equal(0x03, prop.Value[1]);
        Assert.Equal(0x04, prop.Value[2]);
    }

    [Fact]
    public void Constructor_NullName_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => new DeviceTreeProperty(null!, new byte[0]));
    }

    [Fact]
    public void Constructor_NullValue_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => new DeviceTreeProperty("test", null!));
    }

    [Fact]
    public void CreateString_NullName_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceTreeProperty.CreateString(null!, "value"));
    }

    [Fact]
    public void CreateString_NullValue_ShouldUseEmptyString()
    {
        var prop = DeviceTreeProperty.CreateString("test", null!);
        Assert.Equal(new byte[] { 0 }, prop.Value);
    }

    [Fact]
    public void CreateStringList_NullName_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceTreeProperty.CreateStringList(null!, "a", "b"));
    }

    [Fact]
    public void CreateStringList_NullValues_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceTreeProperty.CreateStringList("test", null!));
    }

    [Fact]
    public void CreateCells_NullName_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceTreeProperty.CreateCells(null!, 1, 2));
    }

    [Fact]
    public void CreateCells_NullCells_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => DeviceTreeProperty.CreateCells("test", null!));
    }
}
