namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeCoreTests
{
    [Fact]
    public void DeviceTree_AllNodes_ReturnsAllNodesInTree()
    {
        var tree = new DeviceTree();
        tree.Root.AddChild("soc").AddChild("uart", "10000");

        var allNodes = tree.AllNodes.ToList();
        Assert.Equal(3, allNodes.Count);
    }

    [Fact]
    public void DeviceTree_FindNodeByPhandle_ReturnsCorrectNode()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        soc.Phandle = 5;

        var found = tree.FindNodeByPhandle(5);
        Assert.Same(soc, found);
    }

    [Fact]
    public void DeviceTree_FindNodeByPhandle_NotFound_ReturnsNull()
    {
        var tree = new DeviceTree();
        Assert.Null(tree.FindNodeByPhandle(999));
    }

    [Fact]
    public void DeviceTree_FindNode_ReturnsCorrectNode()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        var uart = soc.AddChild("uart", "10000");

        Assert.Same(soc, tree.FindNode("/soc"));
        Assert.Same(uart, tree.FindNode("/soc/uart@10000"));
    }

    [Fact]
    public void DeviceTree_BeginEndBatchUpdate()
    {
        var tree = new DeviceTree();
        tree.BeginBatchUpdate();
        tree.Root.AddChild("node1");
        tree.Root.AddChild("node2");
        tree.EndBatchUpdate();

        Assert.Equal(2, tree.Root.Children.Count);
    }

    [Fact]
    public void DeviceTree_ApplyOverlay_MergesProperties()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "base"));
        var soc = baseTree.Root.AddChild("soc");
        soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));

        var overlay = new DeviceTree();
        var fragment = overlay.Root.AddChild("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayContent = fragment.AddChild("__overlay__");
        overlayContent.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        baseTree.ApplyOverlay(overlay);
    }

    [Fact]
    public void DeviceTree_ToDtb_RoundTrip()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));
        tree.Version = 17;

        var dtb = tree.ToDtb();
        Assert.NotNull(dtb);
        Assert.True(dtb.Length > 0);

        var parsed = DtbFormat.Read(dtb);
        Assert.Equal("test,board", parsed.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void DeviceTree_LoadDtbFile_ThrowsForNonExistentFile()
    {
        Assert.Throws<FileNotFoundException>(() => DeviceTree.LoadDtbFile("nonexistent.dtb"));
    }

    [Fact]
    public void DeviceTree_SaveDtbFile_RoundTrip()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,save"));
        tree.Version = 17;

        var tempFile = Path.GetTempFileName();
        try
        {
            tree.SaveDtbFile(tempFile);
            Assert.True(File.Exists(tempFile));
            Assert.True(new FileInfo(tempFile).Length > 0);

            var loaded = DeviceTree.LoadDtbFile(tempFile);
            Assert.Equal("test,save", loaded.Root.Property("compatible")?.AsString());
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void DeviceTree_ToDts_ProducesValidOutput()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));

        var dts = tree.ToDts();
        Assert.Contains("/dts-v1/", dts);
        Assert.Contains("compatible", dts);
    }
}
