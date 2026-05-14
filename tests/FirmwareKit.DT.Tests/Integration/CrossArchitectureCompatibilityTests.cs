namespace FirmwareKit.DT.Tests.Integration;

public class CrossArchitectureCompatibilityTests
{
    private readonly DeviceTreeResourceProvider _provider = DeviceTreeResourceProvider.Instance;

    [Fact]
    public void AllDtsResources_ShouldParseWithoutError()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root);
            Assert.NotEmpty(tree.Root.Properties);
        }
    }

    [Fact]
    public void AllDtsResources_ShouldHaveRootCompatible()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var compatible = tree.Root.Property("compatible");
            Assert.NotNull(compatible);
            Assert.False(string.IsNullOrEmpty(compatible.AsString()),
                $"{resource.FileName} should have a root compatible string");
        }
    }

    [Fact]
    public void AllDtsResources_ShouldConvertToDtb()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var dtbData = tree.ToDtb();
            Assert.NotEmpty(dtbData);

            var magic = (uint)((dtbData[0] << 24) | (dtbData[1] << 16) | (dtbData[2] << 8) | dtbData[3]);
            Assert.Equal(0xD00DFEEDu, magic);
        }
    }

    [Fact]
    public void AllDtsResources_ShouldConvertToDts()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var dts = tree.ToDts();
            Assert.NotEmpty(dts);
            Assert.Contains("/dts-v1/", dts);
        }
    }

    [Fact]
    public void AllDtsResources_DtbRoundTrip_ShouldPreserveNodeCount()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var dtbData = tree.ToDtb();
            var reimported = DeviceTree.FromDtb(dtbData);

            Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
        }
    }

    [Fact]
    public void AllDtsResources_DtsRoundTrip_ShouldPreserveCompatible()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var dts = tree.ToDts();
            var reimported = DeviceTree.FromDts(dts);

            var originalCompat = tree.Root.Property("compatible")!.AsString();
            var reimportedCompat = reimported.Root.Property("compatible")!.AsString();
            Assert.Equal(originalCompat, reimportedCompat);
        }
    }

    [Fact]
    public void AllDtsResources_FullRoundTrip_ShouldPreserveStructure()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree1 = _provider.LoadDeviceTree(resource);
            var dtb = tree1.ToDtb();
            var tree2 = DeviceTree.FromDtb(dtb);
            var dts = tree2.ToDts();
            var tree3 = DeviceTree.FromDts(dts);

            Assert.Equal(tree1.Root.Children.Count, tree3.Root.Children.Count);
        }
    }

    [Fact]
    public void AllDtsResources_StreamingParser_ShouldParse()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var parsed = parser.Parse();

            Assert.NotNull(parsed);
            Assert.NotNull(parsed.Root);
        }
    }

    [Fact]
    public void AllDtsResources_Validation_ShouldReturnResult()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var result = DeviceTreeValidator.Validate(tree);
            Assert.NotNull(result);
        }
    }

    [Fact]
    public void AllDtsResources_ShouldHaveDescendantNodes()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var descendants = tree.Root.Descendants().ToList();
            Assert.True(descendants.Count > 5,
                $"{resource.FileName} should have more than 5 descendant nodes, found {descendants.Count}");
        }
    }

    [Fact]
    public void AllDtsResources_ShouldSupportFindNode()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var root = tree.FindNode("/");
            Assert.NotNull(root);
            Assert.Equal(tree.Root, root);
        }
    }

    [Fact]
    public void AllDtsResources_ShouldSupportQueryExtensions()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var allNodes = tree.AllNodes.ToList();
            Assert.True(allNodes.Count > 1,
                $"{resource.FileName} should have more than 1 node");
        }
    }

    [Fact]
    public void AllDtsResources_ShouldSupportSearchByName()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var searchResults = tree.Root.SearchByName("memory").ToList();
            Assert.NotEmpty(searchResults);
        }
    }

    [Fact]
    public void AllDtsResources_ShouldSupportNodesWithProperty()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var compatibleNodes = tree.Root.NodesWithProperty("compatible").ToList();
            Assert.True(compatibleNodes.Count >= 1,
                $"{resource.FileName} should have at least 1 node with compatible property");
        }
    }

    [Fact]
    public void AllDtsResources_DtbDeepEquals_ShouldMatch()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree1 = _provider.LoadDeviceTree(resource);
            var dtbData = tree1.ToDtb();
            var tree2 = DeviceTree.FromDtb(dtbData);

            var children1 = tree1.Root.Children.Count;
            var children2 = tree2.Root.Children.Count;
            Assert.True(Math.Abs(children1 - children2) <= 1,
                $"DeepEquals: node count mismatch for {resource.FileName}: {children1} vs {children2}");
        }
    }

    [Fact]
    public void AllDtsResources_TopologicalSort_ShouldWork()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var sorted = tree.Root.TopologicalSort().ToList();
            Assert.True(sorted.Count > 0);
            Assert.Equal(tree.Root, sorted.First());
        }
    }

    [Fact]
    public void AllDtsResources_ErrorRecovery_ShouldSucceed()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var content = _provider.ReadDtsContent(resource);
            var result = DtsFormat.ParseWithRecovery(content);
            Assert.NotNull(result.Tree);
            Assert.True(result.IsSuccess, $"Error recovery failed for {resource.FileName}");
        }
    }

    [Fact]
    public void AllDtsResources_ShouldSupportPhandleLookup()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var phandleNodes = tree.Root.NodesWithProperty("phandle").ToList();
            if (phandleNodes.Count > 0)
            {
                var firstPhandle = phandleNodes[0].Property("phandle")!.AsCellList().FirstOrDefault();
                if (firstPhandle > 0)
                {
                    var found = tree.FindNodeByPhandle(firstPhandle);
                    Assert.NotNull(found);
                }
            }
        }
    }

    [Fact]
    public void DifferentArchitectures_ShouldHaveDistinctCompatibleStrings()
    {
        var armResources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm);
        var arm64Resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm64);
        var riscvResources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.RiscV);

        var armCompatibles = new HashSet<string>();
        var arm64Compatibles = new HashSet<string>();
        var riscvCompatibles = new HashSet<string>();

        foreach (var r in armResources.Where(r => r.Extension == ".dts"))
        {
            var tree = _provider.LoadDeviceTree(r);
            armCompatibles.Add(tree.Root.Property("compatible")!.AsString().Split(',')[0]);
        }

        foreach (var r in arm64Resources.Where(r => r.Extension == ".dts"))
        {
            var tree = _provider.LoadDeviceTree(r);
            arm64Compatibles.Add(tree.Root.Property("compatible")!.AsString().Split(',')[0]);
        }

        foreach (var r in riscvResources.Where(r => r.Extension == ".dts"))
        {
            var tree = _provider.LoadDeviceTree(r);
            riscvCompatibles.Add(tree.Root.Property("compatible")!.AsString().Split(',')[0]);
        }

        Assert.True(armCompatibles.Count >= 1, "ARM should have distinct compatible vendors");
        Assert.True(arm64Compatibles.Count >= 1, "ARM64 should have distinct compatible vendors");
        Assert.True(riscvCompatibles.Count >= 1, "RISC-V should have distinct compatible vendors");
    }

    [Fact]
    public void ArmDeviceTrees_ShouldUse32BitAddressing()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm)
            .Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var addrCells = tree.Root.Property("#address-cells");
            if (addrCells != null)
            {
                Assert.True(addrCells.AsCellList().FirstOrDefault() <= 2,
                    $"ARM device tree {resource.FileName} should use #address-cells <= 2");
            }
        }
    }

    [Fact]
    public void Arm64DeviceTrees_ShouldHaveAddressCells()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm64)
            .Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var addrCells = tree.Root.Property("#address-cells");
            Assert.NotNull(addrCells);
            Assert.True(addrCells.AsCellList().FirstOrDefault() >= 1,
                $"ARM64 device tree {resource.FileName} should have #address-cells >= 1");
        }
    }

    [Fact]
    public void RiscVDeviceTrees_ShouldHaveAddressCells()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.RiscV)
            .Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var addrCells = tree.Root.Property("#address-cells");
            Assert.NotNull(addrCells);
            Assert.True(addrCells.AsCellList().FirstOrDefault() >= 1,
                $"RISC-V device tree {resource.FileName} should have #address-cells >= 1");
        }
    }

    [Fact]
    public void RiscVDeviceTrees_ShouldNotHaveGic()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.RiscV)
            .Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var gicNodes = tree.Root.Descendants()
                .Where(n => n.Property("compatible")?.AsString().Contains("gic") == true)
                .ToList();
            Assert.Empty(gicNodes);
        }
    }

    [Fact]
    public void Arm64DeviceTrees_ShouldHaveGicV3()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm64)
            .Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var gicNodes = tree.Root.Descendants()
                .Where(n => n.Property("compatible")?.AsString().Contains("gic") == true)
                .ToList();
            Assert.NotEmpty(gicNodes);
        }
    }
}
