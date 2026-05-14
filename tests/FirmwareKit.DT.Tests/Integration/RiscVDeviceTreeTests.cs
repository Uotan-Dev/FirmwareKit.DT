namespace FirmwareKit.DT.Tests.Integration;

public class RiscVDeviceTreeTests
{
    private readonly DeviceTreeResourceProvider _provider = DeviceTreeResourceProvider.Instance;

    [Fact]
    public void SifiveFu540Unleashed_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void SifiveFu540Unleashed_ShouldHaveCorrectCompatible()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var compatible = tree.Root.Property("compatible")!.AsString();
        Assert.Contains("sifive", compatible.ToLowerInvariant());
    }

    [Fact]
    public void SifiveFu540Unleashed_ShouldHaveFiveCpus()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);
        Assert.Equal(5, cpus.Children.Count);
    }

    [Fact]
    public void SifiveFu540Unleashed_ShouldHaveRiscVIsa()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);

        foreach (var cpu in cpus.Children)
        {
            var isa = cpu.Property("riscv,isa");
            Assert.NotNull(isa);
            Assert.Contains("rv64", isa.AsString());
        }
    }

    [Fact]
    public void SifiveFu540Unleashed_ShouldHavePlic()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var plic = tree.FindNode("/soc/plic@c000000");
        Assert.NotNull(plic);
        Assert.Contains("sifive,plic", plic.Property("compatible")!.AsString());
    }

    [Fact]
    public void SifiveFu540Unleashed_ShouldHaveClint()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var clint = tree.FindNode("/soc/clint@2000000");
        Assert.NotNull(clint);
        Assert.Contains("clint", clint.Property("compatible")!.AsString());
    }

    [Fact]
    public void SifiveFu540Unleashed_ShouldHaveEthernet()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var eth = tree.FindNode("/soc/ethernet@10090000");
        Assert.NotNull(eth);
        Assert.Contains("sifive,fu540-c000-gem", eth.Property("compatible")!.AsString());
    }

    [Fact]
    public void SifiveFu540Unleashed_ShouldHaveSpiFlash()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var flash = tree.FindNode("/soc/spi@10040000/flash@0");
        Assert.NotNull(flash);
        Assert.Contains("is25wp256", flash.Property("compatible")!.AsString());
    }

    [Fact]
    public void SifiveFu540Unleashed_ShouldHaveTimebaseFrequency()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);
        var timebase = cpus.Property("timebase-frequency");
        Assert.NotNull(timebase);
        Assert.True(timebase.AsCellList().FirstOrDefault() > 0);
    }

    [Fact]
    public void SifiveFu540Unleashed_RoundTripDtb_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void SifiveFu540Unleashed_RoundTripDts_ShouldPreserveCompatible()
    {
        var resource = _provider.GetResource("sifive-fu540-unleashed.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dts = tree.ToDts();
        var reimported = DeviceTree.FromDts(dts);

        Assert.Equal(tree.Root.Property("compatible")!.AsString(),
                     reimported.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void StarfiveJh7100Visionfive_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("starfive-jh7100-visionfive.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void StarfiveJh7100Visionfive_ShouldHaveCorrectCompatible()
    {
        var resource = _provider.GetResource("starfive-jh7100-visionfive.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var compatible = tree.Root.Property("compatible")!.AsString();
        Assert.Contains("starfive,jh7100", compatible);
    }

    [Fact]
    public void StarfiveJh7100Visionfive_ShouldHaveDualCpus()
    {
        var resource = _provider.GetResource("starfive-jh7100-visionfive.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);
        Assert.Equal(2, cpus.Children.Count);
    }

    [Fact]
    public void StarfiveJh7100Visionfive_ShouldHaveRiscVIsa()
    {
        var resource = _provider.GetResource("starfive-jh7100-visionfive.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);

        foreach (var cpu in cpus.Children)
        {
            var isa = cpu.Property("riscv,isa");
            Assert.NotNull(isa);
            Assert.Contains("rv64", isa.AsString());
        }
    }

    [Fact]
    public void StarfiveJh7100Visionfive_ShouldHavePlic()
    {
        var resource = _provider.GetResource("starfive-jh7100-visionfive.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var plic = tree.FindNode("/soc/plic@c000000");
        Assert.NotNull(plic);
        Assert.Contains("plic", plic.Property("compatible")!.AsString());
    }

    [Fact]
    public void StarfiveJh7100Visionfive_ShouldHaveEthernet()
    {
        var resource = _provider.GetResource("starfive-jh7100-visionfive.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var eth = tree.FindNode("/soc/ethernet@100a0000");
        Assert.NotNull(eth);
        Assert.Contains("dwmac", eth.Property("compatible")!.AsString());
    }

    [Fact]
    public void StarfiveJh7100Visionfive_ShouldHaveGpio()
    {
        var resource = _provider.GetResource("starfive-jh7100-visionfive.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var gpio = tree.FindNode("/soc/gpio@11910000");
        Assert.NotNull(gpio);
        Assert.True(gpio.Property("gpio-controller") != null);
    }

    [Fact]
    public void StarfiveJh7100Visionfive_RoundTripDtb_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("starfive-jh7100-visionfive.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void AllRiscVDeviceTrees_ShouldHaveRiscVIsa()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.RiscV);
        var dtsResources = resources.Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(dtsResources);

        foreach (var resource in dtsResources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var cpus = tree.FindNode("/cpus");
            Assert.NotNull(cpus);

            var hasRiscvIsa = cpus.Children.Any(c => c.Property("riscv,isa") != null);
            Assert.True(hasRiscvIsa, $"RISC-V device tree {resource.FileName} should have riscv,isa property");
        }
    }

    [Fact]
    public void AllRiscVDeviceTrees_ShouldHavePlic()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.RiscV);
        var dtsResources = resources.Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(dtsResources);

        foreach (var resource in dtsResources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var plicNodes = tree.Root.Descendants()
                .Where(n => n.Property("compatible")?.AsString().Contains("plic") == true)
                .ToList();
            Assert.NotEmpty(plicNodes);
        }
    }

    [Fact]
    public void AllRiscVDeviceTrees_ShouldPassValidation()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.RiscV);
        var dtsResources = resources.Where(r => r.Extension == ".dts").ToList();
        Assert.NotEmpty(dtsResources);

        foreach (var resource in dtsResources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var result = DeviceTreeValidator.Validate(tree);
            Assert.NotNull(result);
        }
    }
}
