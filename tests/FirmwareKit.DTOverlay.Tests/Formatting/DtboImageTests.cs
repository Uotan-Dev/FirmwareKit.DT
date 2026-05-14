using System.Text;
using SysBinaryPrimitives = System.Buffers.Binary.BinaryPrimitives;

namespace FirmwareKit.DTOverlay.Tests.Formatting;

public class DtboImageTests
{
    [Fact]
    public void Constructor_ShouldCreateEmptyImage()
    {
        var image = new DtboImage();

        Assert.Equal(0, image.Count);
        Assert.Empty(image.Entries);
        Assert.Null(image.Description);
    }

    [Fact]
    public void Description_ShouldGetAndSet()
    {
        var image = new DtboImage { Description = "Test Image" };

        Assert.Equal("Test Image", image.Description);
    }

    [Fact]
    public void AddBaseTree_ShouldAddEntry()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();

        image.AddBaseTree("base", tree, "Base DTB");

        Assert.Equal(1, image.Count);
        var baseTrees = image.GetBaseTrees();
        Assert.Single(baseTrees);
        Assert.Equal("base", baseTrees[0].Name);
        Assert.Equal("Base DTB", baseTrees[0].Description);
        Assert.Equal(DtboImageEntryType.BaseTree, baseTrees[0].Type);
    }

    [Fact]
    public void AddOverlay_ShouldAddEntry()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();

        image.AddOverlay("overlay0", tree);

        Assert.Equal(1, image.Count);
        var overlays = image.GetOverlays();
        Assert.Single(overlays);
        Assert.Equal("overlay0", overlays[0].Name);
        Assert.Null(overlays[0].Description);
        Assert.Equal(DtboImageEntryType.Overlay, overlays[0].Type);
    }

    [Fact]
    public void AddConfig_ShouldAddEntry()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();

        image.AddConfig("conf", tree, "Default config");

        Assert.Equal(1, image.Count);
        var configs = image.GetConfigs();
        Assert.Single(configs);
        Assert.Equal("conf", configs[0].Name);
        Assert.Equal("Default config", configs[0].Description);
        Assert.Equal(DtboImageEntryType.Config, configs[0].Type);
    }

    [Fact]
    public void AddBaseTree_NullName_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();

        Assert.Throws<ArgumentNullException>(() => image.AddBaseTree(null!, tree));
    }

    [Fact]
    public void AddBaseTree_NullTree_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();

        Assert.Throws<ArgumentNullException>(() => image.AddBaseTree("base", null!));
    }

    [Fact]
    public void AddOverlay_NullName_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();

        Assert.Throws<ArgumentNullException>(() => image.AddOverlay(null!, tree));
    }

    [Fact]
    public void AddOverlay_NullTree_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();

        Assert.Throws<ArgumentNullException>(() => image.AddOverlay("overlay", null!));
    }

    [Fact]
    public void AddConfig_NullName_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();

        Assert.Throws<ArgumentNullException>(() => image.AddConfig(null!, tree));
    }

    [Fact]
    public void AddConfig_NullTree_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();

        Assert.Throws<ArgumentNullException>(() => image.AddConfig("config", null!));
    }

    [Fact]
    public void GetBaseTrees_WithMixedEntries_ShouldReturnOnlyBaseTrees()
    {
        var image = CreateMixedImage();

        var baseTrees = image.GetBaseTrees();

        Assert.Single(baseTrees);
        Assert.Equal("base", baseTrees[0].Name);
    }

    [Fact]
    public void GetOverlays_WithMixedEntries_ShouldReturnOnlyOverlays()
    {
        var image = CreateMixedImage();

        var overlays = image.GetOverlays();

        Assert.Equal(2, overlays.Count);
        Assert.Equal("overlay0", overlays[0].Name);
        Assert.Equal("overlay1", overlays[1].Name);
    }

    [Fact]
    public void GetConfigs_WithMixedEntries_ShouldReturnOnlyConfigs()
    {
        var image = CreateMixedImage();

        var configs = image.GetConfigs();

        Assert.Single(configs);
        Assert.Equal("conf", configs[0].Name);
    }

    [Fact]
    public void GetEntry_ExistingName_ShouldReturnEntry()
    {
        var image = CreateMixedImage();

        var entry = image.GetEntry("overlay0");

        Assert.NotNull(entry);
        Assert.Equal("overlay0", entry.Name);
        Assert.Equal(DtboImageEntryType.Overlay, entry.Type);
    }

    [Fact]
    public void GetEntry_NonExistentName_ShouldReturnNull()
    {
        var image = CreateMixedImage();

        var entry = image.GetEntry("nonexistent");

        Assert.Null(entry);
    }

    [Fact]
    public void GetEntry_NullName_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();

        Assert.Throws<ArgumentNullException>(() => image.GetEntry(null!));
    }

    [Fact]
    public void RemoveEntry_ExistingName_ShouldRemoveAndReturnTrue()
    {
        var image = CreateMixedImage();
        Assert.Equal(4, image.Count);

        var result = image.RemoveEntry("overlay0");

        Assert.True(result);
        Assert.Equal(3, image.Count);
        Assert.Null(image.GetEntry("overlay0"));
    }

    [Fact]
    public void RemoveEntry_NonExistentName_ShouldReturnFalse()
    {
        var image = CreateMixedImage();

        var result = image.RemoveEntry("nonexistent");

        Assert.False(result);
        Assert.Equal(4, image.Count);
    }

    [Fact]
    public void RemoveEntry_NullName_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();

        Assert.Throws<ArgumentNullException>(() => image.RemoveEntry(null!));
    }

    [Fact]
    public void Clear_ShouldRemoveAllEntries()
    {
        var image = CreateMixedImage();
        Assert.Equal(4, image.Count);

        image.Clear();

        Assert.Equal(0, image.Count);
        Assert.Empty(image.GetBaseTrees());
        Assert.Empty(image.GetOverlays());
        Assert.Empty(image.GetConfigs());
    }

    [Fact]
    public void ToBytes_EmptyImage_ShouldProduceHeaderOnly()
    {
        var image = new DtboImage();

        var data = image.ToBytes();

        Assert.NotEmpty(data);
        Assert.Equal(12, data.Length);

        var magic = SysBinaryPrimitives.ReadUInt32BigEndian(data.AsSpan());
        var version = SysBinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(4));
        var entryCount = SysBinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(8));

        Assert.Equal(0xD00DFEEDu, magic);
        Assert.Equal(1u, version);
        Assert.Equal(0u, entryCount);
    }

    [Fact]
    public void ToBytes_WithEntries_ShouldProduceValidBinary()
    {
        var image = CreateMixedImage();

        var data = image.ToBytes();

        Assert.NotEmpty(data);

        var magic = SysBinaryPrimitives.ReadUInt32BigEndian(data.AsSpan());
        Assert.Equal(0xD00DFEEDu, magic);
    }

    [Fact]
    public void FromBytes_NullData_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DtboImage.FromBytes(null!));
    }

    [Fact]
    public void FromBytes_InvalidMagic_ShouldThrowInvalidFormatException()
    {
        var data = new byte[12];
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(), 0xDEADBEEF);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4), 1);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8), 0);

        Assert.Throws<InvalidFormatException>(() => DtboImage.FromBytes(data));
    }

    [Fact]
    public void FromBytes_InvalidVersion_ShouldThrowInvalidFormatException()
    {
        var data = new byte[12];
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(), 0xD00DFEED);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4), 99);
        SysBinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8), 0);

        Assert.Throws<InvalidFormatException>(() => DtboImage.FromBytes(data));
    }

    [Fact]
    public void FromBytes_TruncatedData_ShouldThrowInvalidFormatException()
    {
        var image = CreateMixedImage();
        var data = image.ToBytes();

        var truncated = data.AsSpan(0, 8).ToArray();

        Assert.Throws<InvalidFormatException>(() => DtboImage.FromBytes(truncated));
    }

    [Fact]
    public void RoundTrip_EmptyImage_ShouldPreserveStructure()
    {
        var image = new DtboImage();

        var data = image.ToBytes();
        var loaded = DtboImage.FromBytes(data);

        Assert.Equal(0, loaded.Count);
    }

    [Fact]
    public void RoundTrip_SingleBaseTree_ShouldPreserveData()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();
        image.AddBaseTree("base", tree, "Base tree description");

        var data = image.ToBytes();
        var loaded = DtboImage.FromBytes(data);

        Assert.Equal(1, loaded.Count);
        var baseTrees = loaded.GetBaseTrees();
        Assert.Single(baseTrees);
        Assert.Equal("base", baseTrees[0].Name);
        Assert.Equal("Base tree description", baseTrees[0].Description);
        Assert.Equal(DtboImageEntryType.BaseTree, baseTrees[0].Type);
        Assert.Equal("vendor,board", baseTrees[0].Tree.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void RoundTrip_MixedEntries_ShouldPreserveAllData()
    {
        var image = CreateMixedImage();

        var data = image.ToBytes();
        var loaded = DtboImage.FromBytes(data);

        Assert.Equal(4, loaded.Count);

        var baseTrees = loaded.GetBaseTrees();
        Assert.Single(baseTrees);
        Assert.Equal("base", baseTrees[0].Name);
        Assert.Equal("Base DTB", baseTrees[0].Description);

        var overlays = loaded.GetOverlays();
        Assert.Equal(2, overlays.Count);
        Assert.Equal("overlay0", overlays[0].Name);
        Assert.Null(overlays[0].Description);
        Assert.Equal("overlay1", overlays[1].Name);
        Assert.Equal("Second overlay", overlays[1].Description);

        var configs = loaded.GetConfigs();
        Assert.Single(configs);
        Assert.Equal("conf", configs[0].Name);
    }

    [Fact]
    public void RoundTrip_EntryWithNullDescription_ShouldPreserveNull()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();
        image.AddOverlay("no-desc", tree);

        var data = image.ToBytes();
        var loaded = DtboImage.FromBytes(data);

        var entry = loaded.GetEntry("no-desc");
        Assert.NotNull(entry);
        Assert.Null(entry.Description);
    }

    [Fact]
    public void RoundTrip_TreeData_ShouldBePreserved()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();
        image.AddBaseTree("base", tree);

        var data = image.ToBytes();
        var loaded = DtboImage.FromBytes(data);

        var loadedTree = loaded.GetEntry("base")!.Tree;
        Assert.Equal("vendor,board", loadedTree.Root.Property("compatible")?.AsString());
        Assert.Equal("Test Board", loadedTree.Root.Property("model")?.AsString());
    }

    [Fact]
    public void RoundTrip_UnicodeName_ShouldBePreserved()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();
        image.AddBaseTree("基础树", tree, "描述信息");

        var data = image.ToBytes();
        var loaded = DtboImage.FromBytes(data);

        var entry = loaded.GetEntry("基础树");
        Assert.NotNull(entry);
        Assert.Equal("描述信息", entry.Description);
    }

    [Fact]
    public void Save_NullPath_ShouldThrowArgumentNullException()
    {
        var image = new DtboImage();

        Assert.Throws<ArgumentNullException>(() => image.Save(null!));
    }

    [Fact]
    public void Load_NullPath_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DtboImage.Load(null!));
    }

    [Fact]
    public void SaveAndLoad_RoundTrip_ShouldPreserveData()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            var image = CreateMixedImage();
            image.Description = "File test";

            image.Save(tempFile);
            var loaded = DtboImage.Load(tempFile);

            Assert.Equal(4, loaded.Count);
            Assert.Equal("base", loaded.GetBaseTrees()[0].Name);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void Load_InvalidFile_ShouldThrowInvalidFormatException()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(tempFile, new byte[] { 0xDE, 0xAD, 0xBE, 0xEF, 0, 0, 0, 1, 0, 0, 0, 0 });

            Assert.Throws<InvalidFormatException>(() => DtboImage.Load(tempFile));
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void ToString_WithDescription_ShouldIncludeDescription()
    {
        var image = new DtboImage { Description = "My Image" };
        image.AddBaseTree("base", CreateSampleTree());

        var str = image.ToString();

        Assert.Contains("My Image", str);
        Assert.Contains("1 entries", str);
    }

    [Fact]
    public void ToString_WithoutDescription_ShouldNotIncludeDescription()
    {
        var image = new DtboImage();
        image.AddBaseTree("base", CreateSampleTree());

        var str = image.ToString();

        Assert.DoesNotContain(":", str);
        Assert.Contains("1 entries", str);
    }

    [Fact]
    public void DtboImageEntry_ToString_WithDescription_ShouldIncludeDescription()
    {
        var entry = new DtboImageEntry("test", CreateSampleTree(), DtboImageEntryType.BaseTree, "My desc");

        var str = entry.ToString();

        Assert.Contains("[BaseTree]", str);
        Assert.Contains("test", str);
        Assert.Contains("My desc", str);
    }

    [Fact]
    public void DtboImageEntry_ToString_WithoutDescription_ShouldNotIncludeParentheses()
    {
        var entry = new DtboImageEntry("test", CreateSampleTree(), DtboImageEntryType.Overlay);

        var str = entry.ToString();

        Assert.Contains("[Overlay]", str);
        Assert.Contains("test", str);
        Assert.DoesNotContain("(", str);
    }

    [Fact]
    public void DtboImageEntry_NullName_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new DtboImageEntry(null!, CreateSampleTree(), DtboImageEntryType.BaseTree));
    }

    [Fact]
    public void DtboImageEntry_NullTree_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new DtboImageEntry("name", null!, DtboImageEntryType.BaseTree));
    }

    [Fact]
    public void DtboImageEntryType_ShouldHaveExpectedValues()
    {
        Assert.Equal(0u, (uint)DtboImageEntryType.BaseTree);
        Assert.Equal(1u, (uint)DtboImageEntryType.Overlay);
        Assert.Equal(2u, (uint)DtboImageEntryType.Config);
    }

    [Fact]
    public void FromBytes_InvalidEntryType_ShouldThrowInvalidFormatException()
    {
        var builder = new List<byte>();
        WriteBigEndianUInt32(builder, 0xD00DFEED);
        WriteBigEndianUInt32(builder, 1);
        WriteBigEndianUInt32(builder, 1);

        var nameBytes = Encoding.UTF8.GetBytes("test");
        WriteBigEndianUInt32(builder, (uint)nameBytes.Length);
        builder.AddRange(nameBytes);
        WriteBigEndianUInt32(builder, 0);
        WriteBigEndianUInt32(builder, 99);

        var tree = CreateSampleTree();
        var dtbData = DtboFormat.Write(tree);
        WriteBigEndianUInt32(builder, (uint)dtbData.Length);
        builder.AddRange(dtbData);

        Assert.Throws<InvalidFormatException>(() => DtboImage.FromBytes(builder.ToArray()));
    }

    [Fact]
    public void FromBytes_TruncatedEntryData_ShouldThrowInvalidFormatException()
    {
        var image = new DtboImage();
        image.AddBaseTree("base", CreateSampleTree());

        var data = image.ToBytes();
        var truncated = data.AsSpan(0, data.Length - 4).ToArray();

        Assert.Throws<InvalidFormatException>(() => DtboImage.FromBytes(truncated));
    }

    [Fact]
    public void Entries_ShouldReturnSameListAsInternal()
    {
        var image = new DtboImage();
        var tree = CreateSampleTree();

        image.AddBaseTree("base", tree);

        Assert.Single(image.Entries);
        Assert.Equal("base", image.Entries[0].Name);
    }

    [Fact]
    public void MultipleEntriesOfSameType_ShouldAllBeReturned()
    {
        var image = new DtboImage();
        var tree1 = CreateSampleTree();
        var tree2 = CreateSampleTree();
        tree2.Root.AddProperty(DeviceTreeProperty.CreateString("extra", "value"));

        image.AddOverlay("ov0", tree1);
        image.AddOverlay("ov1", tree2);

        var overlays = image.GetOverlays();
        Assert.Equal(2, overlays.Count);
        Assert.Equal("ov0", overlays[0].Name);
        Assert.Equal("ov1", overlays[1].Name);
    }

    [Fact]
    public void RoundTrip_MultipleOverlaysWithDifferentTrees_ShouldPreserveEachTree()
    {
        var image = new DtboImage();

        var baseTree = CreateSampleTree();
        image.AddBaseTree("base", baseTree);

        var overlay1 = CreateSampleTree();
        overlay1.Root.AddProperty(DeviceTreeProperty.CreateString("overlay1-prop", "value1"));
        image.AddOverlay("overlay1", overlay1, "First overlay");

        var overlay2 = CreateSampleTree();
        overlay2.Root.AddProperty(DeviceTreeProperty.CreateString("overlay2-prop", "value2"));
        image.AddOverlay("overlay2", overlay2, "Second overlay");

        var data = image.ToBytes();
        var loaded = DtboImage.FromBytes(data);

        Assert.Equal(3, loaded.Count);

        var loadedOverlay1 = loaded.GetEntry("overlay1");
        Assert.NotNull(loadedOverlay1);
        Assert.Equal("value1", loadedOverlay1.Tree.Root.Property("overlay1-prop")?.AsString());

        var loadedOverlay2 = loaded.GetEntry("overlay2");
        Assert.NotNull(loadedOverlay2);
        Assert.Equal("value2", loadedOverlay2.Tree.Root.Property("overlay2-prop")?.AsString());
    }

    [Fact]
    public void RemoveEntry_FirstEntry_ShouldShiftRemainingEntries()
    {
        var image = new DtboImage();
        image.AddBaseTree("base", CreateSampleTree());
        image.AddOverlay("overlay0", CreateSampleTree());
        image.AddOverlay("overlay1", CreateSampleTree());

        image.RemoveEntry("base");

        Assert.Equal(2, image.Count);
        Assert.Empty(image.GetBaseTrees());
        Assert.Equal(2, image.GetOverlays().Count);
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

    private static DtboImage CreateMixedImage()
    {
        var image = new DtboImage();
        image.AddBaseTree("base", CreateSampleTree(), "Base DTB");
        image.AddOverlay("overlay0", CreateSampleTree());
        image.AddOverlay("overlay1", CreateSampleTree(), "Second overlay");
        image.AddConfig("conf", CreateSampleTree(), "Default configuration");
        return image;
    }

    private static void WriteBigEndianUInt32(List<byte> builder, uint value)
    {
        builder.Add((byte)(value >> 24));
        builder.Add((byte)(value >> 16));
        builder.Add((byte)(value >> 8));
        builder.Add((byte)value);
    }
}
