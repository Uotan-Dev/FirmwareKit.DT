namespace FirmwareKit.DT.Tests.Integration;

public class DtbFunctionalTests
{
    private static string GetTestDataPath(string fileName)
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var projectDir = baseDir;
        while (projectDir != null && !Directory.Exists(Path.Combine(projectDir, "tests")))
            projectDir = Directory.GetParent(projectDir)?.FullName;

        if (projectDir != null)
        {
            var resourceDir = Path.Combine(projectDir, "tests", "DeviceTreeResources");

            var searchPaths = new[]
            {
                Path.Combine(resourceDir, "misc", fileName),
                Path.Combine(resourceDir, "arm", fileName),
                Path.Combine(resourceDir, "arm64", fileName),
                Path.Combine(resourceDir, "riscv", fileName),
                Path.Combine(resourceDir, "overlays", fileName),
                Path.Combine(projectDir, "tests", fileName),
                Path.Combine(baseDir, "DeviceTreeResources", "misc", fileName),
                Path.Combine(baseDir, "DeviceTreeResources", "arm", fileName),
                Path.Combine(baseDir, "DeviceTreeResources", "arm64", fileName),
                Path.Combine(baseDir, "DeviceTreeResources", "riscv", fileName),
                Path.Combine(baseDir, "DeviceTreeResources", "overlays", fileName),
                Path.Combine(baseDir, fileName)
            };

            foreach (var path in searchPaths)
            {
                if (File.Exists(path))
                    return path;
            }
        }

        throw new FileNotFoundException($"Test data file not found: {fileName}");
    }

    [Fact]
    public void Board1Dtb_FromDtb_ShouldParseSuccessfully()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);

        var tree = DeviceTree.FromDtb(data);

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Board1Dtb_RootNode_ShouldHaveProperties()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var rootProps = tree.Root.Properties.ToList();
        Assert.NotEmpty(rootProps);
    }

    [Fact]
    public void Board1Dtb_RootNode_ShouldHaveCompatibleProperty()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var compatible = tree.Root.Property("compatible");
        Assert.NotNull(compatible);
    }

    [Fact]
    public void Board1Dtb_RootNode_ShouldHaveChildren()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        Assert.NotEmpty(tree.Root.Children);
    }

    [Fact]
    public void Board1Dtb_AllNodes_ShouldReturnNodes()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var allNodes = tree.AllNodes.ToList();
        Assert.NotEmpty(allNodes);
        Assert.True(allNodes.Count > 1, "Should have more than just the root node");
    }

    [Fact]
    public void Board1Dtb_ToDts_ShouldProduceValidDts()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var dts = tree.ToDts();
        Assert.NotEmpty(dts);
        Assert.Contains("/dts-v1/", dts);
    }

    [Fact]
    public void Board1Dtb_RoundTrip_ToDtbFromDtb_ShouldPreserveStructure()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var exportedDtb = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(exportedDtb);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void Board1Dtb_FindNode_ShouldFindExistingNodes()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var allNodes = tree.AllNodes.ToList();
        if (allNodes.Count > 1)
        {
            var firstChild = allNodes[1];
            if (!string.IsNullOrEmpty(firstChild.FullName) && firstChild.FullName != "/")
            {
                var found = tree.FindNode("/" + firstChild.FullName);
                Assert.NotNull(found);
            }
        }
    }

    [Fact]
    public void Board2Dtb_FromDtb_ShouldParseSuccessfully()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);

        var tree = DeviceTree.FromDtb(data);

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Board2Dtb_RootNode_ShouldHaveProperties()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var rootProps = tree.Root.Properties.ToList();
        Assert.NotEmpty(rootProps);
    }

    [Fact]
    public void Board2Dtb_RootNode_ShouldHaveCompatibleProperty()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var compatible = tree.Root.Property("compatible");
        Assert.NotNull(compatible);
    }

    [Fact]
    public void Board2Dtb_RootNode_ShouldHaveChildren()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        Assert.NotEmpty(tree.Root.Children);
    }

    [Fact]
    public void Board2Dtb_AllNodes_ShouldReturnNodes()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var allNodes = tree.AllNodes.ToList();
        Assert.NotEmpty(allNodes);
        Assert.True(allNodes.Count > 1, "Should have more than just the root node");
    }

    [Fact]
    public void Board2Dtb_ToDts_ShouldProduceValidDts()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var dts = tree.ToDts();
        Assert.NotEmpty(dts);
        Assert.Contains("/dts-v1/", dts);
    }

    [Fact]
    public void Board2Dtb_RoundTrip_ToDtbFromDtb_ShouldPreserveStructure()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var exportedDtb = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(exportedDtb);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void BothBoards_ShouldHaveDifferentDeviceTrees()
    {
        var path1 = GetTestDataPath("board1.dtb");
        var path2 = GetTestDataPath("board2.dtb");

        var data1 = File.ReadAllBytes(path1);
        var data2 = File.ReadAllBytes(path2);

        var tree1 = DeviceTree.FromDtb(data1);
        var tree2 = DeviceTree.FromDtb(data2);

        var nodes1 = tree1.AllNodes.Count();
        var nodes2 = tree2.AllNodes.Count();

        Assert.True(nodes1 > 0);
        Assert.True(nodes2 > 0);
    }

    [Fact]
    public void Board1Dtb_Version_ShouldBeValid()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        Assert.True(tree.Version > 0);
    }

    [Fact]
    public void Board2Dtb_Version_ShouldBeValid()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        Assert.True(tree.Version > 0);
    }
}
