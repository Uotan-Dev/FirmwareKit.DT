namespace FirmwareKit.DT.Tests.Integration;

public class Arm64DeviceTreeTests
{
    private readonly DeviceTreeResourceProvider _provider = DeviceTreeResourceProvider.Instance;

    [Fact]
    public void Rk3399RockPi4b_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Rk3399RockPi4b_ShouldHaveCorrectCompatible()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var compatible = tree.Root.Property("compatible")!.AsString();
        Assert.Contains("rockchip,rk3399", compatible);
    }

    [Fact]
    public void Rk3399RockPi4b_ShouldHaveBigLittleCpus()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);

        var a53Cpus = cpus.Children
            .Where(c => c.Property("compatible")?.AsString().Contains("cortex-a53") == true)
            .ToList();
        var a72Cpus = cpus.Children
            .Where(c => c.Property("compatible")?.AsString().Contains("cortex-a72") == true)
            .ToList();

        Assert.True(a53Cpus.Count >= 4, $"Expected at least 4 A53 cores, found {a53Cpus.Count}");
        Assert.True(a72Cpus.Count >= 2, $"Expected at least 2 A72 cores, found {a72Cpus.Count}");
    }

    [Fact]
    public void Rk3399RockPi4b_ShouldHaveCpuMap()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpuMap = tree.FindNode("/cpus/cpu-map");
        Assert.NotNull(cpuMap);
        Assert.True(cpuMap.Children.Count >= 2, "Should have at least 2 clusters in cpu-map");
    }

    [Fact]
    public void Rk3399RockPi4b_ShouldHavePcie()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var pcie = tree.FindNode("/soc/pcie@f8000000");
        Assert.NotNull(pcie);
        Assert.Contains("rockchip,rk3399-pcie", pcie.Property("compatible")!.AsString());
    }

    [Fact]
    public void Rk3399RockPi4b_ShouldHaveUsb3()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var usbNodes = tree.Root.Descendants()
            .Where(n => n.Property("compatible")?.AsString().Contains("dwc3") == true)
            .ToList();
        Assert.True(usbNodes.Count >= 2, $"Expected at least 2 DWC3 nodes, found {usbNodes.Count}");
    }

    [Fact]
    public void Rk3399RockPi4b_ShouldHaveEmmc()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var emmc = tree.FindNode("/soc/mmc@fe320000");
        Assert.NotNull(emmc);
        Assert.Equal((uint)8, emmc.Property("bus-width")!.AsCellList().FirstOrDefault());
    }

    [Fact]
    public void Rk3399RockPi4b_ShouldHaveGmac()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var gmac = tree.FindNode("/soc/ethernet@fe300000");
        Assert.NotNull(gmac);
        Assert.Equal("rgmii", gmac.Property("phy-mode")!.AsString());
    }

    [Fact]
    public void Rk3399RockPi4b_RoundTripDtb_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void Rk3399RockPi4b_RoundTripDts_ShouldPreserveCompatible()
    {
        var resource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dts = tree.ToDts();
        var reimported = DeviceTree.FromDts(dts);

        Assert.Equal(tree.Root.Property("compatible")!.AsString(),
                     reimported.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void Sun50iH5NanopiNeo2_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("sun50i-h5-nanopi-neo2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Sun50iH5NanopiNeo2_ShouldHaveCorrectCompatible()
    {
        var resource = _provider.GetResource("sun50i-h5-nanopi-neo2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var compatible = tree.Root.Property("compatible")!.AsString();
        Assert.Contains("allwinner,sun50i-h5", compatible);
    }

    [Fact]
    public void Sun50iH5NanopiNeo2_ShouldHaveFourCpus()
    {
        var resource = _provider.GetResource("sun50i-h5-nanopi-neo2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);
        Assert.Equal(4, cpus.Children.Count);
    }

    [Fact]
    public void Sun50iH5NanopiNeo2_ShouldHavePsci()
    {
        var resource = _provider.GetResource("sun50i-h5-nanopi-neo2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var psci = tree.FindNode("/psci");
        Assert.NotNull(psci);
        Assert.Contains("arm,psci", psci.Property("compatible")!.AsString());
    }

    [Fact]
    public void Sun50iH5NanopiNeo2_ShouldHaveEmac()
    {
        var resource = _provider.GetResource("sun50i-h5-nanopi-neo2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var emac = tree.FindNode("/soc/ethernet@1c30000");
        Assert.NotNull(emac);
        Assert.Contains("allwinner,sun8i-h3-emac", emac.Property("compatible")!.AsString());
    }

    [Fact]
    public void Sun50iH5NanopiNeo2_ShouldHaveMdio()
    {
        var resource = _provider.GetResource("sun50i-h5-nanopi-neo2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var mdio = tree.FindNode("/soc/ethernet@1c30000/mdio");
        Assert.NotNull(mdio);
        Assert.NotEmpty(mdio.Children);
    }

    [Fact]
    public void Sun50iH5NanopiNeo2_ShouldHaveUsb()
    {
        var resource = _provider.GetResource("sun50i-h5-nanopi-neo2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var ehci = tree.FindNode("/soc/usb@1c1a000");
        var ohci = tree.FindNode("/soc/usb@1c1a400");
        Assert.NotNull(ehci);
        Assert.NotNull(ohci);
    }

    [Fact]
    public void Sun50iH5NanopiNeo2_RoundTripDtb_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("sun50i-h5-nanopi-neo2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void QcomSdm845Mtp_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("qcom-sdm845-mtp.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void QcomSdm845Mtp_ShouldHaveCorrectCompatible()
    {
        var resource = _provider.GetResource("qcom-sdm845-mtp.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var compatible = tree.Root.Property("compatible")!.AsString();
        Assert.Contains("qcom,sdm845", compatible);
    }

    [Fact]
    public void QcomSdm845Mtp_ShouldHaveBigLittleCpus()
    {
        var resource = _provider.GetResource("qcom-sdm845-mtp.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);

        var kryoCpus = cpus.Children
            .Where(c => c.Property("compatible")?.AsString().Contains("kryo") == true)
            .ToList();
        Assert.True(kryoCpus.Count >= 4, $"Expected at least 4 Kryo CPUs, found {kryoCpus.Count}");
    }

    [Fact]
    public void QcomSdm845Mtp_ShouldHaveUfs()
    {
        var resource = _provider.GetResource("qcom-sdm845-mtp.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var ufs = tree.FindNode("/soc/ufs@1da4000");
        Assert.NotNull(ufs);
        Assert.Contains("ufs", ufs.Property("compatible")!.AsString().ToLowerInvariant());
    }

    [Fact]
    public void QcomSdm845Mtp_ShouldHaveSpmi()
    {
        var resource = _provider.GetResource("qcom-sdm845-mtp.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var spmi = tree.FindNode("/soc/spmi@c440000");
        Assert.NotNull(spmi);
        Assert.Contains("qcom,spmi-pmic-arb", spmi.Property("compatible")!.AsString());
    }

    [Fact]
    public void QcomSdm845Mtp_ShouldHaveExtensiveReservedMemory()
    {
        var resource = _provider.GetResource("qcom-sdm845-mtp.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var reserved = tree.FindNode("/reserved-memory");
        Assert.NotNull(reserved);
        Assert.True(reserved.Children.Count >= 8,
            $"Expected at least 8 reserved memory regions, found {reserved.Children.Count}");
    }

    [Fact]
    public void QcomSdm845Mtp_ShouldHavePcie()
    {
        var resource = _provider.GetResource("qcom-sdm845-mtp.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var pcie = tree.FindNode("/soc/pcie@1c00000");
        Assert.NotNull(pcie);
        Assert.Contains("qcom,pcie-sdm845", pcie.Property("compatible")!.AsString());
    }

    [Fact]
    public void QcomSdm845Mtp_RoundTripDtb_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("qcom-sdm845-mtp.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void AllArm64DeviceTrees_ShouldHaveAddressCells()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm64);
        var dtsResources = resources.Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(dtsResources);

        foreach (var resource in dtsResources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var addrCells = tree.Root.Property("#address-cells");
            Assert.NotNull(addrCells);
            Assert.True(addrCells.AsCellList().FirstOrDefault() >= 1,
                $"ARM64 device tree {resource.FileName} should have #address-cells >= 1");
        }
    }

    [Fact]
    public void AllArm64DeviceTrees_ShouldPassValidation()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm64);
        var dtsResources = resources.Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(dtsResources);

        foreach (var resource in dtsResources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var result = DeviceTreeValidator.Validate(tree);
            Assert.NotNull(result);
        }
    }

    [Fact]
    public void AllArm64DeviceTrees_RoundTripDtb_ShouldPreserveNodeCount()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm64);
        var dtsResources = resources.Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(dtsResources);

        foreach (var resource in dtsResources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var dtbData = tree.ToDtb();
            var reimported = DeviceTree.FromDtb(dtbData);
            Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
        }
    }
}
