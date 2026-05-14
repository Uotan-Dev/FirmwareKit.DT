namespace FirmwareKit.DT.Tests.Models;

public class EvaluationFixTests
{
    [Fact]
    public void AsBool_AlwaysReturnsTrue_WhenPropertyExists()
    {
        var emptyProp = DeviceTreeProperty.CreateEmpty("my-bool");
        Assert.True(emptyProp.AsBool());

        var stringProp = DeviceTreeProperty.CreateString("my-bool", "true");
        Assert.True(stringProp.AsBool());

        var cellsProp = DeviceTreeProperty.CreateCells("my-bool", 1);
        Assert.True(cellsProp.AsBool());
    }

    [Fact]
    public void BooleanPropertySemantics_AbsenceMeansFalse()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.HasProperty("my-bool"));
        Assert.Null(node.Property("my-bool"));

        node.AddProperty(DeviceTreeProperty.CreateEmpty("my-bool"));
        Assert.True(node.HasProperty("my-bool"));
        Assert.NotNull(node.Property("my-bool"));
        Assert.True(node.Property("my-bool")!.AsBool());
    }

    [Fact]
    public void PropertyNameValidation_EmptyName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new DeviceTreeProperty("", new byte[0]));
        Assert.Throws<ArgumentException>(() => new DeviceTreeProperty("", new byte[4], 0, 0));
    }

    [Fact]
    public void PropertyNameValidation_NullName_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new DeviceTreeProperty(null!, new byte[0]));
        Assert.Throws<ArgumentNullException>(() => new DeviceTreeProperty(null!, new byte[4], 0, 0));
    }

    [Fact]
    public void PropertyNameValidation_NullValue_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new DeviceTreeProperty("test", null!));
    }

    [Fact]
    public void ReadCells_SupportsUpTo8Cells()
    {
        var data = new byte[32];
        for (int i = 0; i < 8; i++)
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(i * 4), (uint)(i + 1));

        var prop = new DeviceTreeProperty("test", data);

        Assert.Equal(1u, prop.ReadCells(0, 1));
        Assert.Equal(0x0000000100000002ul, prop.ReadCells(0, 2));
        Assert.Equal(0x0000000100000002ul, prop.ReadCells(0, 2));

        var value3 = prop.ReadCells(0, 3);
        Assert.Equal((1ul << 64) | (2ul << 32) | 3ul, value3);

        var value4 = prop.ReadCells(0, 4);
        Assert.True(value4 > 0);
    }

    [Fact]
    public void ReadCells_ZeroCells_ReturnsZero()
    {
        var prop = DeviceTreeProperty.CreateCells("test", 42);
        Assert.Equal(0ul, prop.ReadCells(0, 0));
    }

    [Fact]
    public void ReadCells_Exceeds8Cells_ThrowsInvalidFormatException()
    {
        var data = new byte[40];
        var prop = new DeviceTreeProperty("test", data);

        Assert.Throws<InvalidFormatException>(() => prop.ReadCells(0, 9));
    }

    [Fact]
    public void WriteCells_SupportsUpTo8Cells()
    {
        var dest = new byte[32];
        DeviceTreeProperty.WriteCells(dest, 0, 1, 42);
        Assert.Equal(42u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(dest));

        Array.Clear(dest);
        DeviceTreeProperty.WriteCells(dest, 0, 2, 0x123456789ABCDEF0ul);
        Assert.Equal(0x123456789ABCDEF0ul, System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(dest));

        Array.Clear(dest);
        DeviceTreeProperty.WriteCells(dest, 0, 3, 0x0000000100000002ul);
        Assert.Equal(0u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(dest.AsSpan(0)));
        Assert.Equal(1u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(dest.AsSpan(4)));
        Assert.Equal(2u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(dest.AsSpan(8)));
    }

    [Fact]
    public void WriteCells_ZeroCells_DoesNothing()
    {
        var dest = new byte[4];
        DeviceTreeProperty.WriteCells(dest, 0, 0, 42);
        Assert.Equal(0, dest[0]);
    }

    [Fact]
    public void WriteCells_Exceeds8Cells_ThrowsArgumentException()
    {
        var dest = new byte[40];
        Assert.Throws<ArgumentException>(() => DeviceTreeProperty.WriteCells(dest, 0, 9, 0));
    }

    [Fact]
    public void FindNodeByPhandle_UsesCachedLookup()
    {
        var tree = new DeviceTree();
        var node1 = new DeviceTreeNode("node1") { Phandle = 1 };
        node1.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        var node2 = new DeviceTreeNode("node2") { Phandle = 42 };
        node2.AddProperty(DeviceTreeProperty.CreateCells("phandle", 42));

        tree.Root.AddChild(node1);
        tree.Root.AddChild(node2);

        Assert.Equal(node2, tree.FindNodeByPhandle(42));
        Assert.Equal(node1, tree.FindNodeByPhandle(1));
        Assert.Null(tree.FindNodeByPhandle(99));
    }

    [Fact]
    public void TryFromDtb_ValidData_ReturnsTrue()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test"));
        var dtb = tree.ToDtb();

        Assert.True(DeviceTree.TryFromDtb(dtb, out var parsed));
        Assert.NotNull(parsed);
        Assert.Equal("Test", parsed!.Root.Property("model")?.AsString());
    }

    [Fact]
    public void TryFromDtb_InvalidData_ReturnsFalse()
    {
        Assert.False(DeviceTree.TryFromDtb(new byte[10], out var parsed));
        Assert.Null(parsed);
    }

    [Fact]
    public void TryFromDtb_InvalidDataWithOutError_ReturnsException()
    {
        Assert.False(DeviceTree.TryFromDtb(new byte[10], out var parsed, out var error));
        Assert.Null(parsed);
        Assert.NotNull(error);
    }

    [Fact]
    public void TryFromDts_ValidText_ReturnsTrue()
    {
        var dts = "/dts-v1/;\n\n/ {\n\tmodel = \"Test\";\n};";
        Assert.True(DeviceTree.TryFromDts(dts, out var parsed));
        Assert.NotNull(parsed);
        Assert.Equal("Test", parsed!.Root.Property("model")?.AsString());
    }

    [Fact]
    public void TryFromDts_InvalidText_ReturnsFalse()
    {
        Assert.False(DeviceTree.TryFromDts("not valid dts", out var parsed));
        Assert.Null(parsed);
    }

    [Fact]
    public void TryFromDts_InvalidTextWithOutError_ReturnsException()
    {
        Assert.False(DeviceTree.TryFromDts("not valid dts", out var parsed, out var error));
        Assert.Null(parsed);
        Assert.NotNull(error);
    }

    [Fact]
    public void IsValidDtb_ValidMagic_ReturnsTrue()
    {
        var tree = new DeviceTree();
        var dtb = tree.ToDtb();
        Assert.True(DeviceTree.IsValidDtb(dtb));
    }

    [Fact]
    public void IsValidDtb_InvalidMagic_ReturnsFalse()
    {
        Assert.False(DeviceTree.IsValidDtb(new byte[40]));
        Assert.False(DeviceTree.IsValidDtb(new byte[4]));
        Assert.False(DeviceTree.IsValidDtb((byte[]?)null!));
    }

    [Fact]
    public void IsValidDtb_TooShort_ReturnsFalse()
    {
        Assert.False(DeviceTree.IsValidDtb(new byte[10]));
    }

    [Fact]
    public void GetDtbTotalSize_ReturnsCorrectSize()
    {
        var tree = new DeviceTree();
        var dtb = tree.ToDtb();
        var size = DeviceTree.GetDtbTotalSize(dtb);
        Assert.Equal((uint)dtb.Length, size);
    }

    [Fact]
    public void GetDtbTotalSize_InvalidData_ReturnsZero()
    {
        Assert.Equal(0u, DeviceTree.GetDtbTotalSize(new byte[10]));
    }

    [Fact]
    public void GetDtbVersion_ReturnsCorrectVersion()
    {
        var tree = new DeviceTree();
        var dtb = tree.ToDtb();
        var version = DeviceTree.GetDtbVersion(dtb);
        Assert.True(version > 0);
    }

    [Fact]
    public void GetDtbVersion_InvalidData_ReturnsZero()
    {
        Assert.Equal(0u, DeviceTree.GetDtbVersion(new byte[10]));
    }

    [Fact]
    public void MemoryReservationCount_ReturnsCorrectCount()
    {
        var tree = new DeviceTree();
        Assert.Equal(0, tree.MemoryReservationCount);

        tree.AddMemoryReservation(0x1000, 0x2000);
        Assert.Equal(1, tree.MemoryReservationCount);

        tree.AddMemoryReservation(0x5000, 0x1000);
        Assert.Equal(2, tree.MemoryReservationCount);
    }

    [Fact]
    public void DeviceTree_Equals_SameTree_ReturnsTrue()
    {
        var tree1 = new DeviceTree();
        tree1.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test"));

        var dtb = tree1.ToDtb();
        var tree2 = DeviceTree.FromDtb(dtb);

        Assert.True(tree1.Equals(tree2));
    }

    [Fact]
    public void DeviceTree_Equals_DifferentTree_ReturnsFalse()
    {
        var tree1 = new DeviceTree();
        tree1.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test1"));

        var tree2 = new DeviceTree();
        tree2.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test2"));

        Assert.False(tree1.Equals(tree2));
    }

    [Fact]
    public void DeviceTree_Equals_Null_ReturnsFalse()
    {
        var tree = new DeviceTree();
        Assert.False(tree.Equals(null));
        Assert.False(tree.Equals((object?)null));
    }

    [Fact]
    public void DeviceTree_GetHashCode_SameTree_SameHash()
    {
        var tree1 = new DeviceTree();
        tree1.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test"));

        var tree2 = new DeviceTree();
        tree2.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test"));

        Assert.Equal(tree1.GetHashCode(), tree2.GetHashCode());
    }

    [Fact]
    public void DeviceTree_ToString_ReturnsExpectedFormat()
    {
        var tree = new DeviceTree();
        var str = tree.ToString();
        Assert.Contains("DeviceTree", str);
        Assert.Contains("nodes", str);
    }

    [Fact]
    public void DeepEquals_SameNodes_ReturnsTrue()
    {
        var node1 = new DeviceTreeNode("test", "1000");
        node1.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        node1.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));

        var node2 = new DeviceTreeNode("test", "1000");
        node2.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        node2.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));

        Assert.True(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_DifferentProperties_ReturnsFalse()
    {
        var node1 = new DeviceTreeNode("test");
        node1.AddProperty(DeviceTreeProperty.CreateString("prop1", "a"));
        node1.AddProperty(DeviceTreeProperty.CreateString("prop2", "b"));
        node1.AddProperty(DeviceTreeProperty.CreateString("prop3", "c"));
        node1.AddProperty(DeviceTreeProperty.CreateString("prop4", "d"));
        node1.AddProperty(DeviceTreeProperty.CreateString("prop5", "e"));

        var node2 = new DeviceTreeNode("test");
        node2.AddProperty(DeviceTreeProperty.CreateString("prop1", "a"));
        node2.AddProperty(DeviceTreeProperty.CreateString("prop2", "b"));
        node2.AddProperty(DeviceTreeProperty.CreateString("prop3", "DIFFERENT"));
        node2.AddProperty(DeviceTreeProperty.CreateString("prop4", "d"));
        node2.AddProperty(DeviceTreeProperty.CreateString("prop5", "e"));

        Assert.False(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_ManyProperties_UsesDictionaryPath()
    {
        var node1 = new DeviceTreeNode("test");
        var node2 = new DeviceTreeNode("test");

        for (int i = 0; i < 20; i++)
        {
            node1.AddProperty(DeviceTreeProperty.CreateCells($"prop{i}", (uint)i));
            node2.AddProperty(DeviceTreeProperty.CreateCells($"prop{i}", (uint)i));
        }

        Assert.True(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_Null_ReturnsFalse()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.DeepEquals(null!));
    }

    [Fact]
    public void DeepEquals_SameReference_ReturnsTrue()
    {
        var node = new DeviceTreeNode("test");
        Assert.True(node.DeepEquals(node));
    }
}
