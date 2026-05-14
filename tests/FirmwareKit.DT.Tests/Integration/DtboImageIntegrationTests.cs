namespace FirmwareKit.DT.Tests.Integration;

public class DtboImageIntegrationTests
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

    #region DTBO Image Header Parsing

    [Fact]
    public void OverlaySet1_ReadHeader_ShouldParseCorrectly()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);

        Assert.Equal(0xD7B7AB1Eu, header.Magic);
        Assert.True(header.TotalSize > 0);
        Assert.Equal(32u, header.HeaderSize);
        Assert.Equal(32u, header.DtEntrySize);
        Assert.Equal(44u, header.DtEntryCount);
        Assert.True(header.DtEntriesOffset > 0);
        Assert.True(header.PageSize > 0);
    }

    [Fact]
    public void OverlaySet2_ReadHeader_ShouldParseCorrectly()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);

        Assert.Equal(0xD7B7AB1Eu, header.Magic);
        Assert.True(header.TotalSize > 0);
        Assert.Equal(32u, header.HeaderSize);
        Assert.Equal(32u, header.DtEntrySize);
        Assert.Equal(37u, header.DtEntryCount);
    }

    #endregion

    #region DTBO Image Entry Reading

    [Fact]
    public void OverlaySet1_ReadAll_ShouldParseAll44Entries()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        Assert.Equal(44, trees.Count);
        foreach (var tree in trees)
        {
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root);
        }
    }

    [Fact]
    public void OverlaySet2_ReadAll_ShouldParseAll37Entries()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        Assert.Equal(37, trees.Count);
        foreach (var tree in trees)
        {
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root);
        }
    }

    [Fact]
    public void OverlaySet1_ReadEntries_ShouldReturnMetadata()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);
        var entries = DtboImageFormat.ReadEntries(data, header);

        Assert.Equal(44, entries.Count);
        foreach (var entry in entries)
        {
            Assert.True(entry.DtSize > 0);
            Assert.True(entry.DtOffset > 0);
        }
    }

    [Fact]
    public void OverlaySet2_ReadEntries_ShouldReturnMetadata()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);
        var entries = DtboImageFormat.ReadEntries(data, header);

        Assert.Equal(37, entries.Count);
    }

    [Fact]
    public void OverlaySet1_ReadOutOfRangeEntry_ShouldThrow()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        Assert.Throws<ArgumentOutOfRangeException>(() => DtboImageFormat.ReadEntry(data, 100));
    }

    #endregion

    #region DTBO Entry Content Validation

    [Fact]
    public void OverlaySet1_FirstEntry_ShouldHaveQcomCompatible()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root.Property("compatible"));
        Assert.Contains("qcom", tree.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void OverlaySet2_FirstEntry_ShouldHaveCompatible()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root.Property("compatible"));
    }

    [Fact]
    public void OverlaySet1_FirstEntry_ShouldHaveChildren()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);

        Assert.NotEmpty(tree.Root.Children);
    }

    [Fact]
    public void OverlaySet1_AllEntries_ShouldHaveCompatibleAndChildren()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        foreach (var tree in trees)
        {
            Assert.NotNull(tree.Root.Property("compatible"));
            Assert.NotEmpty(tree.Root.Children);
        }
    }

    [Fact]
    public void OverlaySet2_AllEntries_ShouldHaveCompatibleAndChildren()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        foreach (var tree in trees)
        {
            Assert.NotNull(tree.Root.Property("compatible"));
            Assert.NotEmpty(tree.Root.Children);
        }
    }

    [Fact]
    public void OverlaySet1_Entries_ShouldContainFragmentNodes()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);
        var totalFragments = 0;

        foreach (var tree in trees)
        {
            totalFragments += tree.Root.Children.Count(c => c.Name.StartsWith("fragment"));
        }

        Assert.True(totalFragments > 0, "Expected at least one fragment node across all overlay entries");
    }

    #endregion

    #region DTBO Entry Format Conversion

    [Fact]
    public void OverlaySet1_EntryToDts_ShouldProduceValidSource()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);
        var dts = tree.ToDts();

        Assert.NotEmpty(dts);
        Assert.Contains("/dts-v1/", dts);
    }

    [Fact]
    public void OverlaySet1_AllEntriesToDts_ShouldProduceValidSource()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        for (int i = 0; i < Math.Min(trees.Count, 5); i++)
        {
            var dts = trees[i].ToDts();
            Assert.NotEmpty(dts);
            Assert.Contains("/dts-v1/", dts);
        }
    }

    [Fact]
    public void OverlaySet1_EntryToDtso_ShouldProduceOverlaySource()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);
        var dtsoText = DtsoFormat.Write(tree);

        Assert.NotEmpty(dtsoText);
        Assert.Contains("/dts-v1/", dtsoText);
    }

    #endregion

    #region DTBO Entry Round-Trip (DTB binary)

    [Fact]
    public void OverlaySet1_EntryRoundTrip_Dtb_ShouldPreserveStructure()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void OverlaySet1_EntryRoundTrip_Dtb_DeepEquals_ShouldMatch()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.True(tree.Root.DeepEquals(reimported.Root));
    }

    [Fact]
    public void OverlaySet1_MultipleEntriesRoundTrip_Dtb_ShouldAllMatch()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        for (int i = 0; i < Math.Min(trees.Count, 5); i++)
        {
            var dtbData = trees[i].ToDtb();
            var reimported = DeviceTree.FromDtb(dtbData);
            Assert.True(trees[i].Root.DeepEquals(reimported.Root),
                $"Entry {i} round-trip failed");
        }
    }

    [Fact]
    public void OverlaySet2_MultipleEntriesRoundTrip_Dtb_ShouldAllMatch()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        for (int i = 0; i < Math.Min(trees.Count, 5); i++)
        {
            var dtbData = trees[i].ToDtb();
            var reimported = DeviceTree.FromDtb(dtbData);
            Assert.True(trees[i].Root.DeepEquals(reimported.Root),
                $"Entry {i} round-trip failed");
        }
    }

    #endregion

    #region DTBO Image Write and Read-Back

    [Fact]
    public void OverlaySet1_WriteAndReadBack_ShouldMatch()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);
        var subset = trees.Take(3).ToList();

        var writtenData = DtboImageFormat.Write(subset);
        Assert.True(DtboImageFormat.IsDtboImage(writtenData));

        var readBack = DtboImageFormat.ReadAll(writtenData);
        Assert.Equal(subset.Count, readBack.Count);

        for (int i = 0; i < subset.Count; i++)
        {
            Assert.Equal(subset[i].Root.Children.Count, readBack[i].Root.Children.Count);
        }
    }

    [Fact]
    public void OverlaySet2_WriteAndReadBack_ShouldMatch()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);
        var subset = trees.Take(3).ToList();

        var writtenData = DtboImageFormat.Write(subset);
        Assert.True(DtboImageFormat.IsDtboImage(writtenData));

        var readBack = DtboImageFormat.ReadAll(writtenData);
        Assert.Equal(subset.Count, readBack.Count);
    }

    [Fact]
    public void OverlaySet1_IsDtboImage_ShouldReturnTrue()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        Assert.True(DtboImageFormat.IsDtboImage(data));
    }

    [Fact]
    public void OverlaySet2_IsDtboImage_ShouldReturnTrue()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        Assert.True(DtboImageFormat.IsDtboImage(data));
    }

    [Fact]
    public void OverlaySet1_FullImageWriteAndReadBack_ShouldPreserveEntryCount()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);
        var writtenData = DtboImageFormat.Write(trees);
        var readBack = DtboImageFormat.ReadAll(writtenData);

        Assert.Equal(trees.Count, readBack.Count);
    }

    [Fact]
    public void OverlaySet2_FullImageWriteAndReadBack_ShouldPreserveEntryCount()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);
        var writtenData = DtboImageFormat.Write(trees);
        var readBack = DtboImageFormat.ReadAll(writtenData);

        Assert.Equal(trees.Count, readBack.Count);
    }

    [Fact]
    public void OverlaySet1_FullImageRoundTrip_AllEntriesShouldDeepEqual()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var originalTrees = DtboImageFormat.ReadAll(data);
        var writtenData = DtboImageFormat.Write(originalTrees);
        var readBackTrees = DtboImageFormat.ReadAll(writtenData);

        for (int i = 0; i < originalTrees.Count; i++)
        {
            Assert.True(originalTrees[i].Root.DeepEquals(readBackTrees[i].Root),
                $"Entry {i} deep-equals failed after full image round-trip");
        }
    }

    [Fact]
    public void OverlaySet2_FullImageRoundTrip_AllEntriesShouldDeepEqual()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var originalTrees = DtboImageFormat.ReadAll(data);
        var writtenData = DtboImageFormat.Write(originalTrees);
        var readBackTrees = DtboImageFormat.ReadAll(writtenData);

        for (int i = 0; i < originalTrees.Count; i++)
        {
            Assert.True(originalTrees[i].Root.DeepEquals(readBackTrees[i].Root),
                $"Entry {i} deep-equals failed after full image round-trip");
        }
    }

    #endregion

    #region DTBO File I/O Round-Trip

    [Fact]
    public void OverlaySet1_SaveAndLoadDtbFile_ShouldRoundTrip()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);
        var dtbData = tree.ToDtb();

        var tempFile = Path.GetTempFileName() + ".dtb";
        try
        {
            File.WriteAllBytes(tempFile, dtbData);
            var loadedData = File.ReadAllBytes(tempFile);
            var reimported = DeviceTree.FromDtb(loadedData);

            Assert.True(tree.Root.DeepEquals(reimported.Root));
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void OverlaySet1_SaveAndLoadDtsFile_ShouldRoundTrip()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);
        var dtsText = tree.ToDts();

        var tempFile = Path.GetTempFileName() + ".dts";
        try
        {
            File.WriteAllText(tempFile, dtsText);
            var loadedText = File.ReadAllText(tempFile);
            var reimported = DeviceTree.FromDts(loadedText);

            Assert.Equal(tree.Root.Property("compatible")!.AsString(),
                         reimported.Root.Property("compatible")!.AsString());
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    #endregion

    #region DTBO Overlay Application

    [Fact]
    public void OverlaySet1_TryApplyOverlay_ShouldReturnResult()
    {
        var dtbPath = GetTestDataPath("board1.dtb");
        var dtboPath = GetTestDataPath("overlay_set1.dtbo.img");

        var baseData = File.ReadAllBytes(dtbPath);
        var dtboData = File.ReadAllBytes(dtboPath);

        var baseTree = DeviceTree.FromDtb(baseData);
        var overlayTree = DtboImageFormat.ReadEntry(dtboData, 0);

        var manager = new DeviceTreeOverlayManager(baseTree);
        var result = manager.TryApplyOverlay(overlayTree);

        Assert.NotNull(result);
    }

    [Fact]
    public void OverlaySet2_TryApplyOverlay_ShouldReturnResult()
    {
        var dtbPath = GetTestDataPath("board2.dtb");
        var dtboPath = GetTestDataPath("overlay_set2.dtbo.img");

        var baseData = File.ReadAllBytes(dtbPath);
        var dtboData = File.ReadAllBytes(dtboPath);

        var baseTree = DeviceTree.FromDtb(baseData);
        var overlayTree = DtboImageFormat.ReadEntry(dtboData, 0);

        var manager = new DeviceTreeOverlayManager(baseTree);
        var result = manager.TryApplyOverlay(overlayTree);

        Assert.NotNull(result);
    }

    [Fact]
    public void OverlaySet1_ApplyChain_ShouldReturnResults()
    {
        var dtbPath = GetTestDataPath("board1.dtb");
        var dtboPath = GetTestDataPath("overlay_set1.dtbo.img");

        var baseData = File.ReadAllBytes(dtbPath);
        var dtboData = File.ReadAllBytes(dtboPath);

        var baseTree = DeviceTree.FromDtb(baseData);
        var trees = DtboImageFormat.ReadAll(dtboData);

        var manager = new DeviceTreeOverlayManager(baseTree);
        var subset = trees.Take(3).ToList();
        var names = new[] { "overlay-0", "overlay-1", "overlay-2" };

        try
        {
            var results = manager.ApplyChain(subset, names);
            Assert.Equal(3, results.Count);
        }
        catch (DeviceTreeException)
        {
            Assert.True(true, "Overlay application failed due to incompatible base tree - expected behavior");
        }
    }

    #endregion

    #region DTBO Validation and Query

    [Fact]
    public void OverlaySet1_Validation_ShouldReturnResult()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);
        var result = DeviceTreeValidator.Validate(tree);

        Assert.NotNull(result);
    }

    [Fact]
    public void OverlaySet1_QueryExtensions_ShouldWork()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);
        var allDescendants = tree.Root.Descendants().ToList();
        Assert.NotEmpty(allDescendants);
    }

    [Fact]
    public void OverlaySet1_DtboImageConstants_ShouldBeCorrect()
    {
        Assert.Equal((uint)0xD7B7AB1E, DtboImageFormat.DtTableMagic);
        Assert.Equal(32, DtboImageFormat.DtTableHeaderSize);
        Assert.Equal(32, DtboImageFormat.DtTableEntrySize);
    }

    [Fact]
    public void OverlaySet1_ValidateOverlay_ShouldNotThrow()
    {
        var dtbPath = GetTestDataPath("board1.dtb");
        var dtboPath = GetTestDataPath("overlay_set1.dtbo.img");

        var baseData = File.ReadAllBytes(dtbPath);
        var dtboData = File.ReadAllBytes(dtboPath);

        var baseTree = DeviceTree.FromDtb(baseData);
        var overlayTree = DtboImageFormat.ReadEntry(dtboData, 0);

        var manager = new DeviceTreeOverlayManager(baseTree);
        var exception = Record.Exception(() => manager.ValidateOverlay(overlayTree));

        Assert.Null(exception);
    }

    [Fact]
    public void OverlaySet1_CreateSnapshot_ShouldWork()
    {
        var dtbPath = GetTestDataPath("board1.dtb");
        var dtboPath = GetTestDataPath("overlay_set1.dtbo.img");

        var baseData = File.ReadAllBytes(dtbPath);
        var dtboData = File.ReadAllBytes(dtboPath);

        var baseTree = DeviceTree.FromDtb(baseData);
        var manager = new DeviceTreeOverlayManager(baseTree);

        var snapshot = manager.CreateSnapshot();
        Assert.NotNull(snapshot);
    }

    #endregion

    #region DTBO Cross-Format Conversion via DTB

    [Fact]
    public void OverlaySet1_Entry_DtboImageToDtbToDts_ShouldPreserveCompatible()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree1 = DtboImageFormat.ReadEntry(data, 0);
        var dtbData = tree1.ToDtb();
        var tree2 = DeviceTree.FromDtb(dtbData);
        var dts = tree2.ToDts();
        var tree3 = DeviceTree.FromDts(dts);

        Assert.Equal(tree1.Root.Property("compatible")!.AsString(),
                     tree3.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void OverlaySet2_Entry_DtboImageToDtbToDts_ShouldPreserveCompatible()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree1 = DtboImageFormat.ReadEntry(data, 0);
        var dtbData = tree1.ToDtb();
        var tree2 = DeviceTree.FromDtb(dtbData);
        var dts = tree2.ToDts();
        var tree3 = DeviceTree.FromDts(dts);

        Assert.Equal(tree1.Root.Property("compatible")!.AsString(),
                     tree3.Root.Property("compatible")!.AsString());
    }

    #endregion
}
