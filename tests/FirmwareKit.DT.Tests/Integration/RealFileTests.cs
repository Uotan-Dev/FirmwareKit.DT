namespace FirmwareKit.DT.Tests.Integration;

public class RealFileTests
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
    public void Board1Dts_FromDtsFile_ShouldParseSuccessfully()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);

        var tree = DeviceTree.FromDts(dts);

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
        Assert.Equal("qcom,cape-v2", tree.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void Board2Dts_FromDtsFile_ShouldParseSuccessfully()
    {
        var path = GetTestDataPath("board2.dts");
        var dts = File.ReadAllText(path);

        var tree = DeviceTree.FromDts(dts);

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Board1Dts_RoundTripDtb_ShouldPreserveNodeCount()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);
        var tree = DeviceTree.FromDts(dts);

        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void Board2Dts_RoundTripDtb_ShouldPreserveNodeCount()
    {
        var path = GetTestDataPath("board2.dts");
        var dts = File.ReadAllText(path);
        var tree = DeviceTree.FromDts(dts);

        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void Board1Dts_RoundTripDts_ShouldPreserveCompatible()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);
        var tree = DeviceTree.FromDts(dts);

        var exportedDts = tree.ToDts();
        var reimported = DeviceTree.FromDts(exportedDts);

        Assert.Equal(tree.Root.Property("compatible")!.AsString(),
                     reimported.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void Board1Dts_ChosenNode_ShouldHaveBootargs()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);
        var tree = DeviceTree.FromDts(dts);

        var chosen = tree.FindNode("/chosen");
        Assert.NotNull(chosen);
        Assert.NotNull(chosen.Property("bootargs"));
    }

    [Fact]
    public void Board1Dts_MemoryNode_ShouldExist()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);
        var tree = DeviceTree.FromDts(dts);

        var memory = tree.FindNode("/memory");
        Assert.NotNull(memory);
        Assert.Equal("memory", memory.Property("device_type")!.AsString());
    }

    [Fact]
    public void Board1Dts_ReservedMemory_ShouldHaveChildren()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);
        var tree = DeviceTree.FromDts(dts);

        var reserved = tree.FindNode("/reserved-memory");
        Assert.NotNull(reserved);
        Assert.NotEmpty(reserved.Children);
    }

    [Fact]
    public void Board1Dts_DeepEquals_RoundTrip_ShouldMatch()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree1 = DeviceTree.FromDtb(data);

        var exportedDtb = tree1.ToDtb();
        var tree2 = DeviceTree.FromDtb(exportedDtb);

        Assert.True(tree1.Root.DeepEquals(tree2.Root));
    }

    [Fact]
    public void Board2Dts_DeepEquals_RoundTrip_ShouldMatch()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree1 = DeviceTree.FromDtb(data);

        var exportedDtb = tree1.ToDtb();
        var tree2 = DeviceTree.FromDtb(exportedDtb);

        Assert.True(tree1.Root.DeepEquals(tree2.Root));
    }

    [Fact]
    public void Board1Dtb_StreamingParser_ShouldParse()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);

        using var stream = new MemoryStream(data);
        using var parser = new StreamingDtbParser(stream);
        var tree = parser.Parse();

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Board2Dtb_StreamingParser_ShouldParse()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);

        using var stream = new MemoryStream(data);
        using var parser = new StreamingDtbParser(stream);
        var tree = parser.Parse();

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Board1Dtb_FindNodeByPath_ShouldWork()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var chosen = tree.FindNode("/chosen");
        Assert.NotNull(chosen);
    }

    [Fact]
    public void Board1Dtb_ExtractSubtree_ShouldWork()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var firstChild = tree.Root.Children.FirstOrDefault();
        if (firstChild != null)
        {
            var subtree = tree.ExtractSubtree(firstChild.Path);
            Assert.NotNull(subtree);
            Assert.NotNull(subtree.Root);
        }
    }

    [Fact]
    public void Board1Dtb_TopologicalSort_ShouldWork()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var sorted = tree.Root.TopologicalSort().ToList();
        Assert.True(sorted.Count > 0);
        Assert.Equal(tree.Root, sorted.First());
    }

    [Fact]
    public void Board1Dtb_Validation_ShouldPassOrReportErrors()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var result = DeviceTreeValidator.Validate(tree);
        Assert.NotNull(result);
    }

    [Fact]
    public void Board1Dts_ErrorRecovery_ShouldSucceed()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);

        var result = DtsFormat.ParseWithRecovery(dts);
        Assert.NotNull(result.Tree);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Board1Dts_SaveAndLoadDts_ShouldRoundTrip()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);
        var tree = DeviceTree.FromDts(dts);

        var tempFile = Path.GetTempFileName() + ".dts";
        try
        {
            File.WriteAllText(tempFile, tree.ToDts());
            var loadedDts = File.ReadAllText(tempFile);
            var loadedTree = DeviceTree.FromDts(loadedDts);

            Assert.Equal(tree.Root.Property("compatible")!.AsString(),
                         loadedTree.Root.Property("compatible")!.AsString());
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void Board1Dts_SaveAndLoadDtb_ShouldRoundTrip()
    {
        var path = GetTestDataPath("board1.dts");
        var dts = File.ReadAllText(path);
        var tree = DeviceTree.FromDts(dts);

        var tempFile = Path.GetTempFileName() + ".dtb";
        try
        {
            File.WriteAllBytes(tempFile, tree.ToDtb());
            var loadedData = File.ReadAllBytes(tempFile);
            var loadedTree = DeviceTree.FromDtb(loadedData);

            Assert.Equal(tree.Root.Children.Count, loadedTree.Root.Children.Count);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void Board1Dtb_TransactionScope_Commit_ShouldPreserveChanges()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        using (var scope = ErrorHandling.CreateTransactionScope(tree))
        {
            tree.Root.SetProperty("test-prop", System.Text.Encoding.UTF8.GetBytes("test-value"));
            scope.Commit();
        }

        Assert.NotNull(tree.Root.Property("test-prop"));
    }

    [Fact]
    public void Board1Dtb_TransactionScope_Rollback_ShouldRevertChanges()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var originalCompatible = tree.Root.Property("compatible")!.AsString();

        using (var scope = ErrorHandling.CreateTransactionScope(tree))
        {
            tree.Root.SetProperty("compatible", System.Text.Encoding.UTF8.GetBytes("modified"));
        }

        Assert.Equal(originalCompatible, tree.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void Board1Dtb_QueryExtensions_ShouldWork()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var allDescendants = tree.Root.Descendants().ToList();
        Assert.True(allDescendants.Count > 100);

        var nodesWithPhandle = tree.Root.NodesWithProperty("phandle").ToList();
        Assert.True(nodesWithPhandle.Count > 0);
    }

    [Fact]
    public void Board1Dtb_SearchByName_ShouldWork()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var results = tree.Root.SearchByName("memory").ToList();
        Assert.NotEmpty(results);
    }

    [Fact]
    public void Board1Dtb_SemanticPropertyParsing_ShouldWork()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var memory = tree.FindNode("/memory");
        if (memory != null)
        {
            var regProp = memory.Property("reg");
            Assert.NotNull(regProp);
            Assert.True(regProp.AsCellList().Length >= 4);
        }
    }

    [Fact]
    public void Board2Dtb_FindNodeByPath_ShouldWork()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var chosen = tree.FindNode("/chosen");
        Assert.NotNull(chosen);
    }

    [Fact]
    public void Board2Dtb_QueryExtensions_ShouldWork()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var allDescendants = tree.Root.Descendants().ToList();
        Assert.True(allDescendants.Count > 100);
    }

    [Fact]
    public void Board2Dtb_Validation_ShouldReturnResult()
    {
        var path = GetTestDataPath("board2.dtb");
        var data = File.ReadAllBytes(path);
        var tree = DeviceTree.FromDtb(data);

        var result = DeviceTreeValidator.Validate(tree);
        Assert.NotNull(result);
    }

    [Fact]
    public void Board1Dtb_DtbToDtsToDtb_ShouldPreserveStructure()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);
        var tree1 = DeviceTree.FromDtb(data);

        var dts = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts);
        var dtb2 = tree2.ToDtb();
        var tree3 = DeviceTree.FromDtb(dtb2);

        Assert.Equal(tree1.Root.Children.Count, tree3.Root.Children.Count);
    }

    [Fact]
    public void BothBoards_DtsFromDtb_ShouldMatchDtsFromFile()
    {
        var dtbPath = GetTestDataPath("board1.dtb");
        var dtsPath = GetTestDataPath("board1.dts");

        var dtbData = File.ReadAllBytes(dtbPath);
        var dtsText = File.ReadAllText(dtsPath);

        var treeFromDtb = DeviceTree.FromDtb(dtbData);
        var treeFromDts = DeviceTree.FromDts(dtsText);

        Assert.Equal(treeFromDtb.Root.Property("compatible")!.AsString(),
                     treeFromDts.Root.Property("compatible")!.AsString());
        Assert.True(treeFromDts.Root.Children.Count > 0);
    }
}
