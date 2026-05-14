namespace FirmwareKit.DT.Tests.Models;

public class DeviceTreePropertyExtendedTests
{
    [Fact]
    public void AsBool_ShouldReturnTrueForAnyProperty()
    {
        var prop = DeviceTreeProperty.CreateEmpty("interrupt-controller");
        Assert.True(prop.AsBool());

        var prop2 = DeviceTreeProperty.CreateCells("phandle", 1);
        Assert.True(prop2.AsBool());

        var prop3 = DeviceTreeProperty.CreateString("status", "okay");
        Assert.True(prop3.AsBool());
    }

    [Fact]
    public void AsByte_ShouldReturnFirstByte()
    {
        var prop = new DeviceTreeProperty("test", new byte[] { 0xAB });
        Assert.Equal(0xAB, prop.AsByte());
    }

    [Fact]
    public void AsByte_ShouldReturnFirstByteOfMultiByteValue()
    {
        var prop = new DeviceTreeProperty("test", new byte[] { 0xAB, 0xCD, 0xEF });
        Assert.Equal(0xAB, prop.AsByte());
    }

    [Fact]
    public void AsByte_ShouldThrowOnEmptyValue()
    {
        var prop = DeviceTreeProperty.CreateEmpty("test");
        Assert.Throws<InvalidFormatException>(() => prop.AsByte());
    }

    [Fact]
    public void AsUInt16_ShouldReturnBigEndianValue()
    {
        var prop = new DeviceTreeProperty("test", new byte[] { 0x12, 0x34 });
        Assert.Equal((ushort)0x1234, prop.AsUInt16());
    }

    [Fact]
    public void AsUInt16_ShouldThrowOnShortData()
    {
        var prop = new DeviceTreeProperty("test", new byte[] { 0x01 });
        Assert.Throws<InvalidFormatException>(() => prop.AsUInt16());
    }

    [Fact]
    public void AsUInt16_ShouldThrowOnEmptyData()
    {
        var prop = DeviceTreeProperty.CreateEmpty("test");
        Assert.Throws<InvalidFormatException>(() => prop.AsUInt16());
    }

    [Fact]
    public void AsReg_SingleEntry1CellEach()
    {
        var prop = DeviceTreeProperty.CreateCells("reg", 0x10000, 0x200);
        var entries = prop.AsReg(1, 1);

        Assert.Single(entries);
        Assert.Equal(0x10000ul, entries[0].Address);
        Assert.Equal(0x200ul, entries[0].Size);
    }

    [Fact]
    public void AsReg_SingleEntry2CellEach()
    {
        var prop = DeviceTreeProperty.CreateCells("reg", 0x0, 0x40000000, 0x0, 0x40000000);
        var entries = prop.AsReg(2, 2);

        Assert.Single(entries);
        Assert.Equal(0x40000000ul, entries[0].Address);
        Assert.Equal(0x40000000ul, entries[0].Size);
    }

    [Fact]
    public void AsReg_MultipleEntries()
    {
        var prop = DeviceTreeProperty.CreateCells("reg", 0x1000, 0x100, 0x2000, 0x200);
        var entries = prop.AsReg(1, 1);

        Assert.Equal(2, entries.Length);
        Assert.Equal(0x1000ul, entries[0].Address);
        Assert.Equal(0x100ul, entries[0].Size);
        Assert.Equal(0x2000ul, entries[1].Address);
        Assert.Equal(0x200ul, entries[1].Size);
    }

    [Fact]
    public void AsReg_ZeroCells_ShouldReturnEmpty()
    {
        var prop = DeviceTreeProperty.CreateEmpty("reg");
        var entries = prop.AsReg(0, 0);
        Assert.Empty(entries);
    }

    [Fact]
    public void AsReg_InvalidLength_ShouldThrow()
    {
        var prop = new DeviceTreeProperty("reg", new byte[] { 0x01, 0x02, 0x03 });
        Assert.Throws<InvalidFormatException>(() => prop.AsReg(1, 1));
    }

    [Fact]
    public void AsRanges_SingleRange()
    {
        var prop = DeviceTreeProperty.CreateCells("ranges", 0x0, 0x10000, 0x100);
        var ranges = prop.AsRanges(1, 1, 1);

        Assert.Single(ranges);
        Assert.Equal(0x0ul, ranges[0].ChildAddress);
        Assert.Equal(0x10000ul, ranges[0].ParentAddress);
        Assert.Equal(0x100ul, ranges[0].Length);
    }

    [Fact]
    public void AsRanges_EmptyRanges()
    {
        var prop = DeviceTreeProperty.CreateEmpty("ranges");
        var ranges = prop.AsRanges(0, 0, 0);
        Assert.Empty(ranges);
    }

    [Fact]
    public void AsRanges_InvalidLength_ShouldThrow()
    {
        var prop = new DeviceTreeProperty("ranges", new byte[] { 0x01, 0x02 });
        Assert.Throws<InvalidFormatException>(() => prop.AsRanges(1, 1, 1));
    }

    [Fact]
    public void ReadCells_SingleCell()
    {
        var prop = DeviceTreeProperty.CreateCells("test", 0xDEADBEEF);
        Assert.Equal(0xDEADBEEFul, prop.ReadCells(0, 1));
    }

    [Fact]
    public void ReadCells_DoubleCell()
    {
        var prop = DeviceTreeProperty.CreateU64("test", 0x123456789ABCDEF0);
        Assert.Equal(0x123456789ABCDEF0ul, prop.ReadCells(0, 2));
    }

    [Fact]
    public void ReadCells_ZeroCells_ShouldReturn0()
    {
        var prop = DeviceTreeProperty.CreateEmpty("test");
        Assert.Equal(0ul, prop.ReadCells(0, 0));
    }

    [Fact]
    public void ReadCells_TooManyCells_ShouldThrow()
    {
        var prop = DeviceTreeProperty.CreateCells("test", 0);
        Assert.Throws<InvalidFormatException>(() => prop.ReadCells(0, 3));
    }

    [Fact]
    public void ReadCells_OffsetOutOfRange_ShouldThrow()
    {
        var prop = DeviceTreeProperty.CreateCells("test", 0);
        Assert.Throws<InvalidFormatException>(() => prop.ReadCells(100, 1));
    }

    [Fact]
    public void CreateUInt16_ShouldCreateBigEndianValue()
    {
        var prop = DeviceTreeProperty.CreateUInt16("test", 0x1234);
        Assert.Equal(2, prop.Length);
        Assert.Equal(0x12, prop.Value[0]);
        Assert.Equal(0x34, prop.Value[1]);
    }

    [Fact]
    public void CreateByte_ShouldCreateSingleByteProperty()
    {
        var prop = DeviceTreeProperty.CreateByte("test", 0xAB);
        Assert.Equal(1, prop.Length);
        Assert.Equal(0xAB, prop.Value[0]);
    }

    [Fact]
    public void CreateReg_SingleEntry()
    {
        var prop = DeviceTreeProperty.CreateReg("reg", 1, 1, (0x10000, 0x200));
        var entries = prop.AsReg(1, 1);

        Assert.Single(entries);
        Assert.Equal(0x10000ul, entries[0].Address);
        Assert.Equal(0x200ul, entries[0].Size);
    }

    [Fact]
    public void CreateReg_MultipleEntries()
    {
        var prop = DeviceTreeProperty.CreateReg("reg", 1, 1,
            (0x1000, 0x100), (0x2000, 0x200));
        var entries = prop.AsReg(1, 1);

        Assert.Equal(2, entries.Length);
        Assert.Equal(0x1000ul, entries[0].Address);
        Assert.Equal(0x100ul, entries[0].Size);
        Assert.Equal(0x2000ul, entries[1].Address);
        Assert.Equal(0x200ul, entries[1].Size);
    }

    [Fact]
    public void CreateReg_2CellAddress1CellSize()
    {
        var prop = DeviceTreeProperty.CreateReg("reg", 2, 1,
            (0x123456789ABCDEF0, 0x100));
        var entries = prop.AsReg(2, 1);

        Assert.Single(entries);
        Assert.Equal(0x123456789ABCDEF0ul, entries[0].Address);
        Assert.Equal(0x100ul, entries[0].Size);
    }

    [Fact]
    public void WriteCells_SingleCell()
    {
        var dest = new byte[4];
        DeviceTreeProperty.WriteCells(dest, 0, 1, 0xDEADBEEF);
        Assert.Equal(0xDEu, dest[0]);
        Assert.Equal(0xADu, dest[1]);
        Assert.Equal(0xBEu, dest[2]);
        Assert.Equal(0xEFu, dest[3]);
    }

    [Fact]
    public void WriteCells_DoubleCell()
    {
        var dest = new byte[8];
        DeviceTreeProperty.WriteCells(dest, 0, 2, 0x123456789ABCDEF0);
        Assert.Equal(0x12u, dest[0]);
        Assert.Equal(0x34u, dest[1]);
        Assert.Equal(0x56u, dest[2]);
        Assert.Equal(0x78u, dest[3]);
        Assert.Equal(0x9Au, dest[4]);
    }

    [Fact]
    public void WriteCells_ZeroCells_ShouldNotWrite()
    {
        var dest = new byte[4];
        DeviceTreeProperty.WriteCells(dest, 0, 0, 0xDEADBEEF);
        Assert.Equal(0u, dest[0]);
    }

    [Fact]
    public void WriteCells_TooManyCells_ShouldThrow()
    {
        var dest = new byte[40];
        Assert.Throws<ArgumentException>(() => DeviceTreeProperty.WriteCells(dest, 0, 9, 0));
    }

    [Fact]
    public void AsReg_RoundTripWithCreateReg()
    {
        var original = new (ulong, ulong)[] { (0x1000, 0x100), (0x2000, 0x200), (0x3000, 0x300) };
        var prop = DeviceTreeProperty.CreateReg("reg", 1, 1, original);
        var parsed = prop.AsReg(1, 1);

        Assert.Equal(original.Length, parsed.Length);
        for (int i = 0; i < original.Length; i++)
        {
            Assert.Equal(original[i].Item1, parsed[i].Address);
            Assert.Equal(original[i].Item2, parsed[i].Size);
        }
    }
}
