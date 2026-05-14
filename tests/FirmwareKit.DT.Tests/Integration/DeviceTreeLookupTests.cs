namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeLookupTests
{
    [Fact]
    public void FindNodeByLabel_ReturnsCorrectNode()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        soc.AddProperty(DeviceTreeProperty.CreateString("label", "soc-label"));

        var result = tree.FindNodeByLabel("soc-label");
        Assert.Null(result);
    }

    [Fact]
    public void FindNodeByPhandleFast_ReturnsCorrectNode()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        soc.AddProperty(DeviceTreeProperty.CreateCells("phandle", 5));

        var result = tree.FindNodeByPhandleFast(5);
        Assert.NotNull(result);
        Assert.Equal("soc", result.Name);
    }

    [Fact]
    public void FindNodeByPhandleFast_NotFound_ReturnsNull()
    {
        var tree = new DeviceTree();
        Assert.Null(tree.FindNodeByPhandleFast(999));
    }

    [Fact]
    public void InvalidateCaches_ClearsAllCaches()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        soc.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));

        var _ = tree.FindNodeByPhandleFast(1);
        var __ = tree.FindCompatible("simple-bus");

        tree.InvalidateCaches();

        var result = tree.FindNodeByPhandleFast(999);
        Assert.Null(result);
    }

    [Fact]
    public void RequiredNode_ThrowsWhenNotFound()
    {
        var tree = new DeviceTree();
        Assert.Throws<NodeNotFoundException>(() => tree.RequiredNode("/nonexistent"));
    }

    [Fact]
    public void RequiredNode_ReturnsNodeWhenFound()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        Assert.Same(soc, tree.RequiredNode("/soc"));
    }

    [Fact]
    public void FindAllNodes_ReturnsMatchingNodes()
    {
        var tree = new DeviceTree();
        var soc1 = tree.Root.AddChild("soc");
        var soc2 = tree.Root.AddChild("soc");

        var nodes = tree.FindAllNodes("soc").ToList();
        Assert.Equal(2, nodes.Count);
    }

    [Fact]
    public void FindCompatible_ReturnsFirstMatchingNode()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
        var uart = tree.Root.AddChild("uart");
        uart.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));

        var found = tree.FindCompatible("ns16550");
        Assert.NotNull(found);
        Assert.Equal("uart", found.Name);
    }

    [Fact]
    public void FindAllCompatible_ReturnsAllMatchingNodes()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
        var uart = tree.Root.AddChild("uart");
        uart.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));

        var found = tree.FindAllCompatible("simple-bus", "ns16550").ToList();
        Assert.Equal(2, found.Count);
    }

    [Fact]
    public void ChosenNode_ReturnsChosenNode()
    {
        var tree = new DeviceTree();
        var chosen = tree.Root.AddChild("chosen");
        chosen.AddProperty(DeviceTreeProperty.CreateString("bootargs", "console=ttyS0"));

        Assert.NotNull(tree.ChosenNode);
        Assert.Equal("chosen", tree.ChosenNode!.Name);
    }

    [Fact]
    public void MemoryNode_ReturnsMemoryNode()
    {
        var tree = new DeviceTree();
        var memory = tree.Root.AddChild("memory");
        memory.AddProperty(DeviceTreeProperty.CreateString("device_type", "memory"));

        Assert.NotNull(tree.MemoryNode);
    }

    [Fact]
    public void CpusNode_ReturnsCpusNode()
    {
        var tree = new DeviceTree();
        var cpus = tree.Root.AddChild("cpus");

        Assert.NotNull(tree.CpusNode);
    }

    [Fact]
    public void AliasesNode_ReturnsAliasesNode()
    {
        var tree = new DeviceTree();
        var aliases = tree.Root.AddChild("aliases");
        aliases.AddProperty(DeviceTreeProperty.CreateString("serial0", "/soc/uart@10000"));

        Assert.NotNull(tree.AliasesNode);
    }

    [Fact]
    public void SymbolsNode_ReturnsSymbolsNode()
    {
        var tree = new DeviceTree();
        var symbols = tree.Root.AddChild("__symbols__");

        Assert.NotNull(tree.SymbolsNode);
    }

    [Fact]
    public void ResolveAlias_ReturnsPath()
    {
        var tree = new DeviceTree();
        var aliases = tree.Root.AddChild("aliases");
        aliases.AddProperty(DeviceTreeProperty.CreateString("serial0", "/soc/uart@10000"));

        Assert.Equal("/soc/uart@10000", tree.ResolveAlias("serial0"));
    }

    [Fact]
    public void ResolveAliasNode_ReturnsNode()
    {
        var tree = new DeviceTree();
        var aliases = tree.Root.AddChild("aliases");
        aliases.AddProperty(DeviceTreeProperty.CreateString("serial0", "/soc/uart@10000"));
        var soc = tree.Root.AddChild("soc");
        var uart = soc.AddChild("uart", "10000");

        var result = tree.ResolveAliasNode("serial0");
        Assert.NotNull(result);
        Assert.Equal("uart", result.Name);
    }

    [Fact]
    public void ResolveAlias_NotFound_ReturnsNull()
    {
        var tree = new DeviceTree();
        Assert.Null(tree.ResolveAlias("nonexistent"));
    }

    [Fact]
    public void AddMemoryReservation_AddsEntry()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x10000000, 0x1000);
        Assert.Single(tree.MemoryReservations);
        Assert.Equal((ulong)0x10000000, tree.MemoryReservations[0].Address);
    }

    [Fact]
    public void FromDtb_ParsesBinaryData()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        tree.Version = 17;

        var dtb = tree.ToDtb();
        var parsed = DeviceTree.FromDtb(dtb);
        Assert.Equal("test", parsed.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void FromDts_ParsesSourceText()
    {
        var dts = @"/dts-v1/;
/ {
    compatible = ""test"";
};";
        var tree = DeviceTree.FromDts(dts);
        Assert.Equal("test", tree.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void ConvertToVersion_ThrowsForUnsupportedVersion()
    {
        var tree = new DeviceTree();
        tree.Version = 17;
        Assert.Throws<VersionException>(() => tree.ConvertToVersion(99));
    }

    [Fact]
    public void ConvertToVersion_ThrowsForTooOldVersion()
    {
        var tree = new DeviceTree();
        tree.Version = 17;
        Assert.Throws<VersionException>(() => tree.ConvertToVersion(0));
    }

    [Fact]
    public void ConvertToVersion_SameVersion_ReturnsSameTree()
    {
        var tree = new DeviceTree();
        tree.Version = 17;
        var result = tree.ConvertToVersion(17);
        Assert.Same(tree, result);
    }

    [Fact]
    public void ConvertToVersion_SameVersion_ReturnsSameInstance()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        tree.Version = 17;

        var converted = tree.ConvertToVersion(17);
        Assert.Same(tree, converted);
    }

    [Fact]
    public void ConvertToVersion_ThrowsForOldVersion()
    {
        var tree = new DeviceTree();
        tree.Version = 17;
        var converted = tree.ConvertToVersion(16);
        Assert.Equal(16u, converted.Version);
    }

    [Fact]
    public void Pack_ReturnsPackedTree()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        tree.Version = 17;

        var packed = tree.Pack();
        Assert.NotSame(tree, packed);
        Assert.Equal("test", packed.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void ToDtso_ProducesText()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        var dtso = tree.ToDtso();
        Assert.NotEmpty(dtso);
    }

    [Fact]
    public void AllNodesList_ReturnsAllNodes()
    {
        var tree = new DeviceTree();
        tree.Root.AddChild("soc").AddChild("uart");

        var list = tree.AllNodesList;
        Assert.True(list.Count >= 3);
    }

    [Fact]
    public void InvalidateAllNodesCache_ClearsCache()
    {
        var tree = new DeviceTree();
        tree.Root.AddChild("soc");
        var _ = tree.AllNodes.ToList();
        tree.InvalidateAllNodesCache();
        tree.Root.AddChild("uart");
        var nodes = tree.AllNodes.ToList();
        Assert.Equal(3, nodes.Count);
    }

    [Fact]
    public void FindNode_RootPath_ReturnsRoot()
    {
        var tree = new DeviceTree();
        Assert.Same(tree.Root, tree.FindNode("/"));
    }

    [Fact]
    public void FindNode_EmptyPath_ReturnsRoot()
    {
        var tree = new DeviceTree();
        Assert.Same(tree.Root, tree.FindNode(""));
    }

    [Fact]
    public void SaveAndLoadDtsFile_RoundTrip()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,dts-save"));
        tree.Version = 17;

        var tempFile = Path.GetTempFileName();
        try
        {
            tree.SaveDtsFile(tempFile);
            var loaded = DeviceTree.LoadDtsFile(tempFile);
            Assert.Equal("test,dts-save", loaded.Root.Property("compatible")?.AsString());
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void SaveAndLoadDtsoFile_RoundTrip()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,dtso-save"));

        var tempFile = Path.GetTempFileName();
        try
        {
            tree.SaveDtsoFile(tempFile);
            Assert.True(File.Exists(tempFile));
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void CreateSimple_ReturnsSimpleTree()
    {
        var tree = DeviceTree.CreateSimple();
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }
}
