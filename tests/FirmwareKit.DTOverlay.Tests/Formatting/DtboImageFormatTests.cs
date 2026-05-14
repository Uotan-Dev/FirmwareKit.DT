using SysBinaryPrimitives = System.Buffers.Binary.BinaryPrimitives;

namespace FirmwareKit.DTOverlay.Tests.Formatting;

public class DtboImageFormatTests
{
    [Fact]
    public void ReadHeader_ValidData_ShouldParseCorrectly()
    {
        var tree = CreateSampleTree();
        var dtbData = tree.ToDtb();
        var imageData = BuildDtboImage(dtbData);

        var header = DtboImageFormat.ReadHeader(imageData);

        Assert.Equal(DtboImageFormat.DtTableMagic, header.Magic);
        Assert.Equal((uint)DtboImageFormat.DtTableHeaderSize, header.HeaderSize);
        Assert.Equal((uint)DtboImageFormat.DtTableEntrySize, header.DtEntrySize);
        Assert.Equal(1u, header.DtEntryCount);
        Assert.Equal((uint)DtboImageFormat.DtTableHeaderSize, header.DtEntriesOffset);
        Assert.True(header.IsValidMagic);
    }

    [Fact]
    public void ReadHeader_InvalidMagic_ShouldThrowInvalidFormatException()
    {
        var data = new byte[DtboImageFormat.DtTableHeaderSize];
        SysBinaryPrimitives.WriteUInt32BigEndian(data, 0xDEADBEEF);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4), 0);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8), (uint)DtboImageFormat.DtTableHeaderSize);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(12), (uint)DtboImageFormat.DtTableEntrySize);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(16), 0);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(20), (uint)DtboImageFormat.DtTableHeaderSize);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(24), 2048);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(28), 0);

        Assert.Throws<InvalidFormatException>(() => DtboImageFormat.ReadHeader(data));
    }

    [Fact]
    public void ReadHeader_DataTooSmall_ShouldThrowInvalidFormatException()
    {
        var smallData = new byte[16];

        Assert.Throws<InvalidFormatException>(() => DtboImageFormat.ReadHeader(smallData));
    }

    [Fact]
    public void ReadHeader_EmptyData_ShouldThrowInvalidFormatException()
    {
        var emptyData = Array.Empty<byte>();

        Assert.Throws<InvalidFormatException>(() => DtboImageFormat.ReadHeader(emptyData));
    }

    [Fact]
    public void ReadAll_ValidDataWithOneEntry_ShouldReturnOneTree()
    {
        var tree = CreateSampleTree();
        var dtbData = tree.ToDtb();
        var imageData = BuildDtboImage(dtbData);

        var trees = DtboImageFormat.ReadAll(imageData);

        Assert.Single(trees);
        Assert.Equal("vendor,board", trees[0].Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void ReadAll_InvalidMagic_ShouldThrowInvalidFormatException()
    {
        var data = new byte[DtboImageFormat.DtTableHeaderSize];
        SysBinaryPrimitives.WriteUInt32BigEndian(data, 0xDEADBEEF);

        Assert.Throws<InvalidFormatException>(() => DtboImageFormat.ReadAll(data));
    }

    [Fact]
    public void ReadAll_EntryExceedsDataLength_ShouldThrowInvalidFormatException()
    {
        var tree = CreateSampleTree();
        var dtbData = tree.ToDtb();
        var imageData = BuildDtboImage(dtbData);

        var truncatedData = imageData.AsSpan(0, DtboImageFormat.DtTableHeaderSize + DtboImageFormat.DtTableEntrySize + 4).ToArray();

        Assert.Throws<InvalidFormatException>(() => DtboImageFormat.ReadAll(truncatedData));
    }

    [Fact]
    public void Write_SingleTree_ShouldProduceValidDtboImage()
    {
        var tree = CreateSampleTree();
        var trees = new List<DeviceTree> { tree };

        var imageData = DtboImageFormat.Write(trees);

        Assert.NotEmpty(imageData);
        Assert.True(imageData.Length >= DtboImageFormat.DtTableHeaderSize);

        var header = DtboImageFormat.ReadHeader(imageData);
        Assert.Equal(DtboImageFormat.DtTableMagic, header.Magic);
        Assert.Equal(1u, header.DtEntryCount);
        Assert.Equal((uint)DtboImageFormat.DtTableHeaderSize, header.HeaderSize);
        Assert.Equal((uint)DtboImageFormat.DtTableEntrySize, header.DtEntrySize);
    }

    [Fact]
    public void Write_MultipleTrees_ShouldProduceImageWithMultipleEntries()
    {
        var tree1 = CreateSampleTree();
        var tree2 = CreateSampleTree();
        tree2.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Board2"));
        var trees = new List<DeviceTree> { tree1, tree2 };

        var imageData = DtboImageFormat.Write(trees);

        var header = DtboImageFormat.ReadHeader(imageData);
        Assert.Equal(2u, header.DtEntryCount);

        var readTrees = DtboImageFormat.ReadAll(imageData);
        Assert.Equal(2, readTrees.Count);
    }

    [Fact]
    public void Write_NullTrees_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DtboImageFormat.Write(null!));
    }

    [Fact]
    public void Write_EmptyTrees_ShouldThrowArgumentException()
    {
        var emptyList = new List<DeviceTree>();

        Assert.Throws<ArgumentException>(() => DtboImageFormat.Write(emptyList));
    }

    [Fact]
    public void RoundTrip_WriteThenRead_ShouldPreserveData()
    {
        var tree = CreateSampleTree();
        var trees = new List<DeviceTree> { tree };

        var imageData = DtboImageFormat.Write(trees);
        var readTrees = DtboImageFormat.ReadAll(imageData);

        Assert.Single(readTrees);
        Assert.Equal("vendor,board", readTrees[0].Root.Property("compatible")?.AsString());
        Assert.Equal("Test Board", readTrees[0].Root.Property("model")?.AsString());
    }

    [Fact]
    public void RoundTrip_MultipleTrees_ShouldPreserveAllData()
    {
        var tree1 = CreateSampleTree();
        var tree2 = CreateSampleTree();
        tree2.Root.AddProperty(DeviceTreeProperty.CreateString("extra", "value"));
        var trees = new List<DeviceTree> { tree1, tree2 };

        var imageData = DtboImageFormat.Write(trees);
        var readTrees = DtboImageFormat.ReadAll(imageData);

        Assert.Equal(2, readTrees.Count);
        Assert.Equal("vendor,board", readTrees[0].Root.Property("compatible")?.AsString());
        Assert.Equal("vendor,board", readTrees[1].Root.Property("compatible")?.AsString());
        Assert.Equal("value", readTrees[1].Root.Property("extra")?.AsString());
    }

    [Fact]
    public void Constants_ShouldHaveExpectedValues()
    {
        Assert.Equal(0xD7B7AB1Eu, DtboImageFormat.DtTableMagic);
        Assert.Equal(32, DtboImageFormat.DtTableHeaderSize);
        Assert.Equal(32, DtboImageFormat.DtTableEntrySize);
    }

    [Fact]
    public void IsDtboImage_ValidData_ShouldReturnTrue()
    {
        var tree = CreateSampleTree();
        var dtbData = tree.ToDtb();
        var imageData = BuildDtboImage(dtbData);

        Assert.True(DtboImageFormat.IsDtboImage(imageData));
    }

    [Fact]
    public void IsDtboImage_InvalidMagic_ShouldReturnFalse()
    {
        var data = new byte[32];
        SysBinaryPrimitives.WriteUInt32BigEndian(data, 0xDEADBEEF);

        Assert.False(DtboImageFormat.IsDtboImage(data));
    }

    [Fact]
    public void IsDtboImage_NullData_ShouldReturnFalse()
    {
        Assert.False(DtboImageFormat.IsDtboImage((byte[]?)null!));
    }

    [Fact]
    public void IsDtboImage_TooSmallData_ShouldReturnFalse()
    {
        Assert.False(DtboImageFormat.IsDtboImage(new byte[3]));
    }

    [Fact]
    public void ReadEntry_ValidIndex_ShouldReturnTree()
    {
        var tree1 = CreateSampleTree();
        var tree2 = CreateSampleTree();
        tree2.Root.AddProperty(DeviceTreeProperty.CreateString("extra", "value"));
        var trees = new List<DeviceTree> { tree1, tree2 };

        var imageData = DtboImageFormat.Write(trees);
        var entry0 = DtboImageFormat.ReadEntry(imageData, 0);
        var entry1 = DtboImageFormat.ReadEntry(imageData, 1);

        Assert.Equal("vendor,board", entry0.Root.Property("compatible")?.AsString());
        Assert.Equal("value", entry1.Root.Property("extra")?.AsString());
    }

    [Fact]
    public void ReadEntry_OutOfRange_ShouldThrowArgumentOutOfRangeException()
    {
        var tree = CreateSampleTree();
        var trees = new List<DeviceTree> { tree };

        var imageData = DtboImageFormat.Write(trees);

        Assert.Throws<ArgumentOutOfRangeException>(() => DtboImageFormat.ReadEntry(imageData, 5));
    }

    [Fact]
    public void ReadEntries_ValidHeader_ShouldReturnCorrectEntries()
    {
        var tree = CreateSampleTree();
        var dtbData = tree.ToDtb();
        var imageData = BuildDtboImage(dtbData);

        var header = DtboImageFormat.ReadHeader(imageData);
        var entries = DtboImageFormat.ReadEntries(imageData, header);

        Assert.Single(entries);
        Assert.Equal((uint)dtbData.Length, entries[0].DtSize);
    }

    [Fact]
    public void ReadHeader_ReadOnlySpanOverload_ShouldWork()
    {
        var tree = CreateSampleTree();
        var dtbData = tree.ToDtb();
        var imageData = BuildDtboImage(dtbData);

        ReadOnlySpan<byte> span = imageData.AsSpan();
        var header = DtboImageFormat.ReadHeader(span);

        Assert.Equal(DtboImageFormat.DtTableMagic, header.Magic);
    }

    [Fact]
    public void ReadAll_ReadOnlySpanOverload_ShouldWork()
    {
        var tree = CreateSampleTree();
        var dtbData = tree.ToDtb();
        var imageData = BuildDtboImage(dtbData);

        ReadOnlySpan<byte> span = imageData.AsSpan();
        var trees = DtboImageFormat.ReadAll(span);

        Assert.Single(trees);
    }

    private static DeviceTree CreateSampleTree()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board"));
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test Board"));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

        var soc = new DeviceTreeNode("soc", "0");
        soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
        tree.Root.AddChild(soc);

        return tree;
    }

    private static byte[] BuildDtboImage(byte[] dtbData)
    {
        var headerSize = DtboImageFormat.DtTableHeaderSize;
        var entrySize = DtboImageFormat.DtTableEntrySize;
        var dtOffset = headerSize + entrySize;
        var totalSize = (uint)(dtOffset + dtbData.Length);

        using var ms = new MemoryStream();

        var header = new byte[headerSize];
        SysBinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0), DtboImageFormat.DtTableMagic);
        SysBinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), totalSize);
        SysBinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(8), (uint)headerSize);
        SysBinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(12), (uint)entrySize);
        SysBinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(16), 1);
        SysBinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(20), (uint)headerSize);
        SysBinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(24), 2048);
        SysBinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(28), 0);
        ms.Write(header);

        var entry = new byte[entrySize];
        SysBinaryPrimitives.WriteUInt32BigEndian(entry.AsSpan(0), (uint)dtbData.Length);
        SysBinaryPrimitives.WriteUInt32BigEndian(entry.AsSpan(4), (uint)dtOffset);
        ms.Write(entry);

        ms.Write(dtbData);

        return ms.ToArray();
    }
}
