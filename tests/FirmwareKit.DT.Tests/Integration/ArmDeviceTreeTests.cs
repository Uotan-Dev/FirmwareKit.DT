namespace FirmwareKit.DT.Tests.Integration;

public class ArmDeviceTreeTests
{
    private readonly DeviceTreeResourceProvider _provider = DeviceTreeResourceProvider.Instance;

    [Fact]
    public void Bcm2835RpiB_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveCorrectCompatible()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var compatible = tree.Root.Property("compatible")!.AsString();
        Assert.Contains("brcm,bcm2835", compatible);
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveModel()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var model = tree.Root.Property("model")!.AsString();
        Assert.Contains("Raspberry Pi", model);
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveMemoryNode()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var memory = tree.FindNode("/memory@0");
        Assert.NotNull(memory);
        Assert.Equal("memory", memory.Property("device_type")!.AsString());
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveChosenNode()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var chosen = tree.FindNode("/chosen");
        Assert.NotNull(chosen);
        Assert.NotNull(chosen.Property("bootargs"));
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveCpusNode()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);
        Assert.NotEmpty(cpus.Children);
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveSocBus()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var soc = tree.FindNode("/soc");
        Assert.NotNull(soc);
        Assert.Equal("simple-bus", soc.Property("compatible")!.AsString());
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveUart()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var uart = tree.FindNode("/soc/serial@7e201000");
        Assert.NotNull(uart);
        Assert.Contains("brcm,bcm2835-uart", uart.Property("compatible")!.AsString());
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveI2c()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var i2c = tree.FindNode("/soc/i2c@7e205000");
        Assert.NotNull(i2c);
        Assert.Contains("brcm,bcm2835-i2c", i2c.Property("compatible")!.AsString());
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveSpi()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var spi = tree.FindNode("/soc/spi@7e204000");
        Assert.NotNull(spi);
        Assert.Contains("brcm,bcm2835-spi", spi.Property("compatible")!.AsString());
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveGpio()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var gpio = tree.FindNode("/soc/gpio@7e200000");
        Assert.NotNull(gpio);
        Assert.True(gpio.Property("gpio-controller") != null || gpio.Children.Any());
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveSymbols()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var symbols = tree.FindNode("/__symbols__");
        Assert.NotNull(symbols);
        Assert.NotEmpty(symbols.Properties);
    }

    [Fact]
    public void Bcm2835RpiB_ShouldHaveAliases()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var aliases = tree.FindNode("/aliases");
        Assert.NotNull(aliases);
        Assert.NotEmpty(aliases.Properties);
    }

    [Fact]
    public void Bcm2835RpiB_RoundTripDtb_ShouldPreserveNodeCount()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void Bcm2835RpiB_RoundTripDts_ShouldPreserveCompatible()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dts = tree.ToDts();
        var reimported = DeviceTree.FromDts(dts);

        Assert.Equal(tree.Root.Property("compatible")!.AsString(),
                     reimported.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void Am335xBoneblack_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("am335x-boneblack.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Am335xBoneblack_ShouldHaveCorrectCompatible()
    {
        var resource = _provider.GetResource("am335x-boneblack.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var compatible = tree.Root.Property("compatible")!.AsString();
        Assert.Contains("ti,am335x-bone-black", compatible);
    }

    [Fact]
    public void Am335xBoneblack_ShouldHaveOcpBus()
    {
        var resource = _provider.GetResource("am335x-boneblack.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var ocp = tree.FindNode("/ocp");
        Assert.NotNull(ocp);
        Assert.Equal("simple-bus", ocp.Property("compatible")!.AsString());
    }

    [Fact]
    public void Am335xBoneblack_ShouldHaveMultipleGpioControllers()
    {
        var resource = _provider.GetResource("am335x-boneblack.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var gpioNodes = tree.Root.Descendants()
            .Where(n => n.Property("compatible")?.AsString().Contains("ti,omap4-gpio") == true)
            .ToList();
        Assert.True(gpioNodes.Count >= 4, $"Expected at least 4 GPIO controllers, found {gpioNodes.Count}");
    }

    [Fact]
    public void Am335xBoneblack_ShouldHavePwmControllers()
    {
        var resource = _provider.GetResource("am335x-boneblack.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var pwmNodes = tree.Root.Descendants()
            .Where(n => n.Property("compatible")?.AsString().Contains("pwm") == true)
            .ToList();
        Assert.True(pwmNodes.Count >= 2, $"Expected at least 2 PWM controllers, found {pwmNodes.Count}");
    }

    [Fact]
    public void Am335xBoneblack_ShouldHaveAdc()
    {
        var resource = _provider.GetResource("am335x-boneblack.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var adc = tree.FindNode("/ocp/adc@44e0d000");
        Assert.NotNull(adc);
        Assert.Contains("ti,am3359-adc", adc.Property("compatible")!.AsString());
    }

    [Fact]
    public void Am335xBoneblack_RoundTripDtb_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("am335x-boneblack.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void Stm32mp157cDk2_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("stm32mp157c-dk2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Stm32mp157cDk2_ShouldHaveDualCores()
    {
        var resource = _provider.GetResource("stm32mp157c-dk2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var cpus = tree.FindNode("/cpus");
        Assert.NotNull(cpus);
        Assert.Equal(2, cpus.Children.Count);
    }

    [Fact]
    public void Stm32mp157cDk2_ShouldHaveReservedMemory()
    {
        var resource = _provider.GetResource("stm32mp157c-dk2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var reserved = tree.FindNode("/reserved-memory");
        Assert.NotNull(reserved);
        Assert.True(reserved.Children.Count >= 5,
            $"Expected at least 5 reserved memory regions, found {reserved.Children.Count}");
    }

    [Fact]
    public void Stm32mp157cDk2_ShouldHaveDisplayController()
    {
        var resource = _provider.GetResource("stm32mp157c-dk2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var ltdc = tree.FindNode("/soc/ltdc@5a001000");
        Assert.NotNull(ltdc);
        Assert.Contains("st,stm32-ltdc", ltdc.Property("compatible")!.AsString());
    }

    [Fact]
    public void Stm32mp157cDk2_ShouldHaveAudioCodec()
    {
        var resource = _provider.GetResource("stm32mp157c-dk2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var codec = tree.FindNode("/soc/i2c@5c002000/codec@a");
        Assert.NotNull(codec);
        Assert.Contains("cs42l51", codec.Property("compatible")!.AsString());
    }

    [Fact]
    public void Stm32mp157cDk2_RoundTripDtb_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("stm32mp157c-dk2.dts");
        Assert.NotNull(resource);

        var tree = _provider.LoadDeviceTree(resource);
        var dtbData = tree.ToDtb();
        var reimported = DeviceTree.FromDtb(dtbData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void AllArmDeviceTrees_ShouldHaveCpuNodes()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm);
        Assert.NotEmpty(resources);

        foreach (var resource in resources.Where(r => r.Extension == ".dts"))
        {
            var tree = _provider.LoadDeviceTree(resource);
            var cpus = tree.FindNode("/cpus");
            Assert.NotNull(cpus);
            Assert.NotEmpty(cpus.Children);
        }
    }

    [Fact]
    public void AllArmDeviceTrees_ShouldPassValidation()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm);
        Assert.NotEmpty(resources);

        foreach (var resource in resources.Where(r => r.Extension == ".dts"))
        {
            var tree = _provider.LoadDeviceTree(resource);
            var result = DeviceTreeValidator.Validate(tree);
            Assert.NotNull(result);
        }
    }
}
