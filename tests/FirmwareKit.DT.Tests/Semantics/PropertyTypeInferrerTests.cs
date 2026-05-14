namespace FirmwareKit.DT.Tests.Semantics;

public class PropertyTypeInferrerTests
{
    [Fact]
    public void InferType_Compatible_ReturnsStringList()
    {
        var prop = DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc");
        Assert.Equal(PropertyType.StringList, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Model_ReturnsString()
    {
        var prop = DeviceTreeProperty.CreateString("model", "Test Board");
        Assert.Equal(PropertyType.String, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Status_ReturnsString()
    {
        var prop = DeviceTreeProperty.CreateString("status", "okay");
        Assert.Equal(PropertyType.String, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_AddressCells_ReturnsUInt32()
    {
        var prop = DeviceTreeProperty.CreateCells("#address-cells", 2);
        Assert.Equal(PropertyType.UInt32, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_SizeCells_ReturnsUInt32()
    {
        var prop = DeviceTreeProperty.CreateCells("#size-cells", 1);
        Assert.Equal(PropertyType.UInt32, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Phandle_ReturnsPhandle()
    {
        var prop = DeviceTreeProperty.CreateCells("phandle", 5);
        Assert.Equal(PropertyType.Phandle, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_InterruptParent_ReturnsPhandleReference()
    {
        var prop = DeviceTreeProperty.CreateCells("interrupt-parent", 3);
        Assert.Equal(PropertyType.PhandleReference, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Clocks_ReturnsPhandleWithArgs()
    {
        var prop = DeviceTreeProperty.CreateCells("clocks", 1, 0);
        Assert.Equal(PropertyType.PhandleWithArgs, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Reg_ReturnsReg()
    {
        var prop = DeviceTreeProperty.CreateCells("reg", 0, 0x1000);
        Assert.Equal(PropertyType.Reg, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Ranges_ReturnsRanges()
    {
        var prop = DeviceTreeProperty.CreateCells("ranges", 0, 0, 0x10000);
        Assert.Equal(PropertyType.Ranges, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Interrupts_ReturnsInterrupts()
    {
        var prop = DeviceTreeProperty.CreateCells("interrupts", 3, 0);
        Assert.Equal(PropertyType.Interrupts, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_DmaCoherent_ReturnsBool()
    {
        var prop = DeviceTreeProperty.CreateEmpty("dma-coherent");
        Assert.Equal(PropertyType.Bool, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_ClockFrequency_ReturnsUInt32()
    {
        var prop = DeviceTreeProperty.CreateCells("clock-frequency", 48000000);
        Assert.Equal(PropertyType.UInt32, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_CustomCellsProperty_ReturnsUInt32()
    {
        var prop = DeviceTreeProperty.CreateCells("#custom-cells", 1);
        Assert.Equal(PropertyType.UInt32, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_CustomPhandleProperty_ReturnsPhandleReference()
    {
        var prop = DeviceTreeProperty.CreateCells("my-phandle", 5);
        Assert.Equal(PropertyType.PhandleReference, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_CustomNamesProperty_ReturnsStringList()
    {
        var prop = DeviceTreeProperty.CreateStringList("clock-names", "apb", "core");
        Assert.Equal(PropertyType.StringList, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_EmptyUnknownProperty_ReturnsBool()
    {
        var prop = DeviceTreeProperty.CreateEmpty("custom-flag");
        Assert.Equal(PropertyType.Bool, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_UnknownStringProperty_ReturnsString()
    {
        var prop = DeviceTreeProperty.CreateString("custom-string", "hello");
        Assert.Equal(PropertyType.String, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Unknown4ByteProperty_ReturnsUInt32()
    {
        var prop = DeviceTreeProperty.CreateCells("custom-value", 42);
        Assert.Equal(PropertyType.UInt32, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_Unknown8ByteProperty_ReturnsUInt64()
    {
        var prop = DeviceTreeProperty.CreateU64("custom-addr", 0x100000000);
        Assert.Equal(PropertyType.UInt64, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_UnknownCellListProperty_ReturnsCellList()
    {
        var prop = DeviceTreeProperty.CreateCells("custom-cells", 1, 2, 3);
        Assert.Equal(PropertyType.CellList, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_UnknownBytestringProperty_ReturnsBytestring()
    {
        var prop = new DeviceTreeProperty("custom-data", new byte[] { 1, 2, 3, 4, 5 });
        Assert.Equal(PropertyType.Bytestring, PropertyTypeInferrer.InferType(prop));
    }

    [Fact]
    public void InferType_NullProperty_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PropertyTypeInferrer.InferType(null!));
    }

    [Fact]
    public void GetTypeDescription_AllTypes_ReturnNonNull()
    {
        foreach (PropertyType type in Enum.GetValues(typeof(PropertyType)))
        {
            var desc = PropertyTypeInferrer.GetTypeDescription(type);
            Assert.NotNull(desc);
            Assert.NotEmpty(desc);
        }
    }

    [Fact]
    public void FormatByType_StringProperty()
    {
        var prop = DeviceTreeProperty.CreateString("model", "Test Board");
        var formatted = PropertyTypeInferrer.FormatByType(prop);
        Assert.Contains("Test Board", formatted);
    }

    [Fact]
    public void FormatByType_UInt32Property()
    {
        var prop = DeviceTreeProperty.CreateCells("#address-cells", 2);
        var formatted = PropertyTypeInferrer.FormatByType(prop);
        Assert.Contains("0x", formatted);
    }

    [Fact]
    public void FormatByType_BoolProperty()
    {
        var prop = DeviceTreeProperty.CreateEmpty("dma-coherent");
        var formatted = PropertyTypeInferrer.FormatByType(prop);
        Assert.Contains("true", formatted);
    }

    [Fact]
    public void FormatByType_StringListProperty()
    {
        var prop = DeviceTreeProperty.CreateStringList("compatible", "vendor,board");
        var formatted = PropertyTypeInferrer.FormatByType(prop);
        Assert.Contains("vendor,board", formatted);
    }

    [Fact]
    public void FormatByType_NullProperty_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PropertyTypeInferrer.FormatByType(null!));
    }
}
