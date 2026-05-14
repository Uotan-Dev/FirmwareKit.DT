namespace FirmwareKit.DT.Tests.Integration;

public class OverlayResourceTests
{
    private readonly DeviceTreeResourceProvider _provider = DeviceTreeResourceProvider.Instance;

    [Fact]
    public void Spi0Overlay_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Spi0Overlay_ShouldHavePluginDirective()
    {
        var resource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        Assert.Contains("/plugin/", content);
    }

    [Fact]
    public void Spi0Overlay_ShouldHaveCompatible()
    {
        var resource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var compatible = tree.Root.Property("compatible");
        Assert.NotNull(compatible);
        Assert.Contains("brcm,bcm2835", compatible.AsString());
    }

    [Fact]
    public void Spi0Overlay_ShouldHaveFragments()
    {
        var resource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var fragments = tree.Root.Children
            .Where(c => c.Name.StartsWith("fragment") || c.Name.Contains("fragment"))
            .ToList();
        Assert.True(fragments.Count >= 1, $"Expected at least 1 fragment, found {fragments.Count}");
    }

    [Fact]
    public void Spi0Overlay_ShouldHaveOverlayNodes()
    {
        var resource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var overlayNodes = tree.Root.Descendants()
            .Where(n => n.Name == "__overlay__")
            .ToList();
        Assert.NotEmpty(overlayNodes);
    }

    [Fact]
    public void Spi0Overlay_ShouldHaveOverlayContent()
    {
        var resource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var allDescendants = tree.Root.Descendants().ToList();
        Assert.True(allDescendants.Count >= 2,
            $"Expected at least 2 descendant nodes, found {allDescendants.Count}");
    }

    [Fact]
    public void Spi0Overlay_RoundTripDtso_ShouldPreserveCompatible()
    {
        var resource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var dtsoText = DtsoFormat.Write(tree);
        var reimported = DtsoFormat.Parse(dtsoText);

        Assert.Equal(tree.Root.Property("compatible")!.AsString(),
                     reimported.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void Spi0Overlay_RoundTripDtbo_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var dtboData = tree.ToDtbo();
        var reimported = DeviceTree.FromDtb(dtboData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void I2c1Overlay_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("i2c1-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void I2c1Overlay_ShouldHaveOverlayContent()
    {
        var resource = _provider.GetResource("i2c1-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var allDescendants = tree.Root.Descendants().ToList();
        Assert.True(allDescendants.Count >= 2,
            $"Expected at least 2 descendant nodes, found {allDescendants.Count}");
    }

    [Fact]
    public void I2c1Overlay_ShouldHaveChildNodes()
    {
        var resource = _provider.GetResource("i2c1-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var allDescendants = tree.Root.Descendants().ToList();
        Assert.True(allDescendants.Count >= 2,
            $"Expected at least 2 descendant nodes, found {allDescendants.Count}");
    }

    [Fact]
    public void I2c1Overlay_ShouldHaveProperties()
    {
        var resource = _provider.GetResource("i2c1-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var allProps = tree.Root.Descendants()
            .SelectMany(n => n.Properties)
            .ToList();
        Assert.True(allProps.Count >= 1,
            $"Expected at least 1 property across all nodes, found {allProps.Count}");
    }

    [Fact]
    public void I2c1Overlay_RoundTripDtso_ShouldPreserveCompatible()
    {
        var resource = _provider.GetResource("i2c1-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var dtsoText = DtsoFormat.Write(tree);
        var reimported = DtsoFormat.Parse(dtsoText);

        Assert.Equal(tree.Root.Property("compatible")!.AsString(),
                     reimported.Root.Property("compatible")!.AsString());
    }

    [Fact]
    public void I2c1Overlay_RoundTripDtbo_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("i2c1-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var dtboData = tree.ToDtbo();
        var reimported = DeviceTree.FromDtb(dtboData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void Rk3399SdmmcOverlay_ShouldParseSuccessfully()
    {
        var resource = _provider.GetResource("rk3399-sdmmc-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root);
    }

    [Fact]
    public void Rk3399SdmmcOverlay_ShouldHaveRockchipCompatible()
    {
        var resource = _provider.GetResource("rk3399-sdmmc-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var compatible = tree.Root.Property("compatible");
        Assert.NotNull(compatible);
        Assert.Contains("rockchip,rk3399", compatible.AsString());
    }

    [Fact]
    public void Rk3399SdmmcOverlay_ShouldHaveRegulatorFragment()
    {
        var resource = _provider.GetResource("rk3399-sdmmc-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var regulators = tree.Root.Descendants()
            .Where(n => n.Property("compatible")?.AsString().Contains("regulator") == true)
            .ToList();
        Assert.NotEmpty(regulators);
    }

    [Fact]
    public void Rk3399SdmmcOverlay_RoundTripDtbo_ShouldPreserveStructure()
    {
        var resource = _provider.GetResource("rk3399-sdmmc-overlay.dtso");
        Assert.NotNull(resource);

        var content = _provider.ReadDtsContent(resource);
        var tree = DtsoFormat.Parse(content);
        var dtboData = tree.ToDtbo();
        var reimported = DeviceTree.FromDtb(dtboData);

        Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
    }

    [Fact]
    public void AllDtsoOverlays_ShouldBeParseable()
    {
        var resources = _provider.GetDtsoResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var content = _provider.ReadDtsContent(resource);
            var tree = DtsoFormat.Parse(content);
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root);
        }
    }

    [Fact]
    public void AllDtsoOverlays_ShouldHaveCompatible()
    {
        var resources = _provider.GetDtsoResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var content = _provider.ReadDtsContent(resource);
            var tree = DtsoFormat.Parse(content);
            var compatible = tree.Root.Property("compatible");
            Assert.NotNull(compatible);
            Assert.False(string.IsNullOrEmpty(compatible.AsString()),
                $"Overlay {resource.FileName} should have a compatible string");
        }
    }

    [Fact]
    public void AllDtsoOverlays_ShouldHaveFragments()
    {
        var resources = _provider.GetDtsoResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var content = _provider.ReadDtsContent(resource);
            var tree = DtsoFormat.Parse(content);
            var fragments = tree.Root.Children.Where(c => c.Name.StartsWith("fragment")).ToList();
            Assert.True(fragments.Count >= 1,
                $"Overlay {resource.FileName} should have at least 1 fragment");
        }
    }

    [Fact]
    public void AllDtsoOverlays_RoundTripDtbo_ShouldPreserveStructure()
    {
        var resources = _provider.GetDtsoResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var content = _provider.ReadDtsContent(resource);
            var tree = DtsoFormat.Parse(content);
            var dtboData = tree.ToDtbo();
            var reimported = DeviceTree.FromDtb(dtboData);

            Assert.Equal(tree.Root.Children.Count, reimported.Root.Children.Count);
        }
    }

    [Fact]
    public void Spi0Overlay_ApplyToBcm2835_ShouldNotThrow()
    {
        var baseResource = _provider.GetResource("bcm2835-rpi-b.dts");
        var overlayResource = _provider.GetResource("spi0-overlay.dtso");
        Assert.NotNull(baseResource);
        Assert.NotNull(overlayResource);

        var baseTree = _provider.LoadDeviceTree(baseResource);
        var overlayContent = _provider.ReadDtsContent(overlayResource);
        var overlayTree = DtsoFormat.Parse(overlayContent);

        var manager = new DeviceTreeOverlayManager(baseTree);
        var exception = Record.Exception(() => manager.TryApplyOverlay(overlayTree, "spi0-overlay"));
        Assert.Null(exception);
    }

    [Fact]
    public void I2c1Overlay_ApplyToBcm2835_ShouldNotThrow()
    {
        var baseResource = _provider.GetResource("bcm2835-rpi-b.dts");
        var overlayResource = _provider.GetResource("i2c1-overlay.dtso");
        Assert.NotNull(baseResource);
        Assert.NotNull(overlayResource);

        var baseTree = _provider.LoadDeviceTree(baseResource);
        var overlayContent = _provider.ReadDtsContent(overlayResource);
        var overlayTree = DtsoFormat.Parse(overlayContent);

        var manager = new DeviceTreeOverlayManager(baseTree);
        var exception = Record.Exception(() => manager.TryApplyOverlay(overlayTree, "i2c1-overlay"));
        Assert.Null(exception);
    }

    [Fact]
    public void Rk3399SdmmcOverlay_ApplyToRk3399_ShouldNotThrow()
    {
        var baseResource = _provider.GetResource("rk3399-rock-pi-4b.dts");
        var overlayResource = _provider.GetResource("rk3399-sdmmc-overlay.dtso");
        Assert.NotNull(baseResource);
        Assert.NotNull(overlayResource);

        var baseTree = _provider.LoadDeviceTree(baseResource);
        var overlayContent = _provider.ReadDtsContent(overlayResource);
        var overlayTree = DtsoFormat.Parse(overlayContent);

        var manager = new DeviceTreeOverlayManager(baseTree);
        var exception = Record.Exception(() => manager.TryApplyOverlay(overlayTree, "sdmmc-overlay"));
        Assert.Null(exception);
    }
}
