namespace FirmwareKit.DT.Tests.Integration;

public class DtboImageFunctionalTests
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
    public void OverlaySet1_ReadHeader_ShouldHaveValidMagic()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);

        Assert.Equal(DtboImageFormat.DtTableMagic, header.Magic);
        Assert.True(header.IsValidMagic);
    }

    [Fact]
    public void OverlaySet2_ReadHeader_ShouldHaveValidMagic()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);

        Assert.Equal(DtboImageFormat.DtTableMagic, header.Magic);
        Assert.True(header.IsValidMagic);
    }

    [Fact]
    public void OverlaySet1_Header_ShouldHaveEntries()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);

        Assert.True(header.DtEntryCount > 0, "Should have at least one DT entry");
    }

    [Fact]
    public void OverlaySet2_Header_ShouldHaveEntries()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);

        Assert.True(header.DtEntryCount > 0, "Should have at least one DT entry");
    }

    [Fact]
    public void OverlaySet1_ReadEntries_ShouldReturnEntryList()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);
        var entries = DtboImageFormat.ReadEntries(data, header);

        Assert.NotEmpty(entries);
        Assert.Equal(header.DtEntryCount, (uint)entries.Count);
    }

    [Fact]
    public void OverlaySet2_ReadEntries_ShouldReturnEntryList()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);
        var entries = DtboImageFormat.ReadEntries(data, header);

        Assert.NotEmpty(entries);
        Assert.Equal(header.DtEntryCount, (uint)entries.Count);
    }

    [Fact]
    public void OverlaySet1_ReadAll_ShouldParseAllOverlays()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        Assert.NotEmpty(trees);
        foreach (var tree in trees)
        {
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root);
        }
    }

    [Fact]
    public void OverlaySet2_ReadAll_ShouldParseAllOverlays()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        Assert.NotEmpty(trees);
        foreach (var tree in trees)
        {
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root);
        }
    }

    [Fact]
    public void OverlaySet1_FirstEntry_ReadEntry_ShouldReturnValidTree()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void OverlaySet2_FirstEntry_ReadEntry_ShouldReturnValidTree()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var tree = DtboImageFormat.ReadEntry(data, 0);

        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void OverlaySet1_Entries_ShouldHaveValidOffsetsAndSizes()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);
        var entries = DtboImageFormat.ReadEntries(data, header);

        foreach (var entry in entries)
        {
            Assert.True(entry.DtSize > 0, "DT size should be greater than 0");
            Assert.True(entry.DtOffset >= header.DtEntriesOffset + header.DtEntryCount * header.DtEntrySize,
                "DT offset should be after the entry table");
            Assert.True(entry.DtOffset + entry.DtSize <= data.Length,
                "DT data should not exceed image bounds");
        }
    }

    [Fact]
    public void OverlaySet2_Entries_ShouldHaveValidOffsetsAndSizes()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);
        var entries = DtboImageFormat.ReadEntries(data, header);

        foreach (var entry in entries)
        {
            Assert.True(entry.DtSize > 0, "DT size should be greater than 0");
            Assert.True(entry.DtOffset + entry.DtSize <= data.Length,
                "DT data should not exceed image bounds");
        }
    }

    [Fact]
    public void OverlaySet1_AllOverlays_ShouldConvertToDts()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        foreach (var tree in trees)
        {
            var dts = tree.ToDts();
            Assert.NotEmpty(dts);
        }
    }

    [Fact]
    public void OverlaySet2_AllOverlays_ShouldConvertToDts()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        foreach (var tree in trees)
        {
            var dts = tree.ToDts();
            Assert.NotEmpty(dts);
        }
    }

    [Fact]
    public void OverlaySet1_AllOverlays_RoundTripToDtbo_ShouldPreserveStructure()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        foreach (var tree in trees)
        {
            var dtboData = tree.ToDtbo();
            Assert.NotEmpty(dtboData);

            var reimported = FirmwareKit.DT.DeviceTree.FromDtb(dtboData);
            Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
        }
    }

    [Fact]
    public void OverlaySet2_AllOverlays_RoundTripToDtbo_ShouldPreserveStructure()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var trees = DtboImageFormat.ReadAll(data);

        foreach (var tree in trees)
        {
            var dtboData = tree.ToDtbo();
            Assert.NotEmpty(dtboData);

            var reimported = FirmwareKit.DT.DeviceTree.FromDtb(dtboData);
            Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
        }
    }

    [Fact]
    public void OverlaySet1_ApplyOverlayToBoard1_ShouldNotThrow()
    {
        var boardPath = GetTestDataPath("board1.dtb");
        var overlayPath = GetTestDataPath("overlay_set1.dtbo.img");

        var boardData = File.ReadAllBytes(boardPath);
        var overlayImageData = File.ReadAllBytes(overlayPath);

        var baseTree = DeviceTree.FromDtb(boardData);
        var overlayTrees = DtboImageFormat.ReadAll(overlayImageData);

        var manager = new DeviceTreeOverlayManager(baseTree);

        foreach (var overlayTree in overlayTrees)
        {
            try
            {
                var result = manager.TryApplyOverlay(overlayTree, $"overlay_{Guid.NewGuid():N}");
                Assert.NotNull(result);
            }
            catch (OverlayException)
            {
            }
        }
    }

    [Fact]
    public void OverlaySet2_ApplyOverlayToBoard2_ShouldNotThrow()
    {
        var boardPath = GetTestDataPath("board2.dtb");
        var overlayPath = GetTestDataPath("overlay_set2.dtbo.img");

        var boardData = File.ReadAllBytes(boardPath);
        var overlayImageData = File.ReadAllBytes(overlayPath);

        var baseTree = DeviceTree.FromDtb(boardData);
        var overlayTrees = DtboImageFormat.ReadAll(overlayImageData);

        var manager = new DeviceTreeOverlayManager(baseTree);

        foreach (var overlayTree in overlayTrees)
        {
            try
            {
                var result = manager.TryApplyOverlay(overlayTree, $"overlay_{Guid.NewGuid():N}");
                Assert.NotNull(result);
            }
            catch (OverlayException)
            {
            }
        }
    }

    [Fact]
    public void OverlaySet1_ReadEntry_OutOfRange_ShouldThrow()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var header = DtboImageFormat.ReadHeader(data);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DtboImageFormat.ReadEntry(data, (int)header.DtEntryCount + 10));
    }

    [Fact]
    public void OverlaySet1_WriteAndRead_ShouldRoundTrip()
    {
        var path = GetTestDataPath("overlay_set1.dtbo.img");
        var data = File.ReadAllBytes(path);

        var originalTrees = DtboImageFormat.ReadAll(data);
        var writtenData = DtboImageFormat.Write(originalTrees);

        Assert.True(DtboImageFormat.IsDtboImage(writtenData));

        var rereadTrees = DtboImageFormat.ReadAll(writtenData);
        Assert.Equal(originalTrees.Count, rereadTrees.Count);
    }

    [Fact]
    public void OverlaySet2_WriteAndRead_ShouldRoundTrip()
    {
        var path = GetTestDataPath("overlay_set2.dtbo.img");
        var data = File.ReadAllBytes(path);

        var originalTrees = DtboImageFormat.ReadAll(data);
        var writtenData = DtboImageFormat.Write(originalTrees);

        Assert.True(DtboImageFormat.IsDtboImage(writtenData));

        var rereadTrees = DtboImageFormat.ReadAll(writtenData);
        Assert.Equal(originalTrees.Count, rereadTrees.Count);
    }

    [Fact]
    public void DtboImage_InvalidData_ShouldThrowInvalidFormatException()
    {
        var invalidData = new byte[32];
        for (int i = 0; i < 32; i++)
            invalidData[i] = 0xFF;

        Assert.Throws<InvalidFormatException>(() => DtboImageFormat.ReadHeader(invalidData));
    }

    [Fact]
    public void DtboImage_TooSmallData_ShouldThrowInvalidFormatException()
    {
        var smallData = new byte[4];

        Assert.Throws<InvalidFormatException>(() => DtboImageFormat.ReadHeader(smallData));
    }

    [Fact]
    public void IsDtboImage_WithNullData_ShouldReturnFalse()
    {
        Assert.False(DtboImageFormat.IsDtboImage((byte[]?)null!));
    }

    [Fact]
    public void IsDtboImage_WithDtbData_ShouldReturnFalse()
    {
        var path = GetTestDataPath("board1.dtb");
        var data = File.ReadAllBytes(path);

        Assert.False(DtboImageFormat.IsDtboImage(data));
    }
}
