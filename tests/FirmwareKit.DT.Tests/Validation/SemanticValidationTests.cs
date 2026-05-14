namespace FirmwareKit.DT.Tests.Validation;

public class SemanticValidationTests
{
    [Fact]
    public void ValidateInterrupts_ValidFormat_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .WithCellsProperty("#interrupt-cells", 2)
                .AddChildNode("intc")
                    .WithStringProperty("compatible", "vendor,intc")
                    .WithCellsProperty("#interrupt-cells", 2)
                    .WithCellsProperty("phandle", 1)
                .EndNode()
            .AddNode("device")
                .WithStringProperty("compatible", "vendor,device")
                .WithCellsProperty("interrupt-parent", 1)
                .WithProperty("interrupts", new byte[] { 0, 0, 0, 1, 0, 0, 0, 2 })
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateInterrupts_InvalidLength_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .WithCellsProperty("#interrupt-cells", 2)
                .AddChildNode("device")
                    .WithStringProperty("compatible", "vendor,device")
                    .WithProperty("interrupts", new byte[] { 0, 0, 0, 1, 0, 0 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Category == "Property" && e.Message.Contains("interrupts"));
    }

    [Fact]
    public void ValidateCompatibleFormat_ValidVendorDevice_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateCompatibleFormat_MissingComma_ShouldWarn()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "simple-bus")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
        Assert.True(result.HasWarnings);
        Assert.Contains(result.Errors, e => e.ErrorType == ValidationErrorType.Warning && e.Message.Contains("vendor,device"));
    }

    [Fact]
    public void ValidateCompatibleFormat_EmptyString_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Category == "Property" && e.Message.Contains("compatible"));
    }

    [Fact]
    public void ValidateStatus_ValidValues_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("okay-device")
                    .WithStringProperty("compatible", "vendor,okay")
                    .WithStringProperty("status", "okay")
                .EndNode()
            .AddNode("disabled-device")
                .WithStringProperty("compatible", "vendor,disabled")
                .WithStringProperty("status", "disabled")
            .EndNode()
            .AddNode("fail-device")
                .WithStringProperty("compatible", "vendor,fail")
                .WithStringProperty("status", "fail")
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateStatus_InvalidValue_ShouldWarn()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("bad-device")
                    .WithStringProperty("compatible", "vendor,bad")
                    .WithStringProperty("status", "invalid-status")
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
        Assert.True(result.HasWarnings);
        Assert.Contains(result.Errors, e => e.Category == "Property" && e.Message.Contains("status"));
    }

    [Fact]
    public void ValidateAddressMatch_MatchingAddress_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("device", "1000")
                    .WithStringProperty("compatible", "vendor,device")
                    .WithProperty("reg", new byte[] { 0, 0, 0x10, 0x00, 0, 0, 0, 0x10 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateAddressMatch_MismatchedAddress_ShouldWarn()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("device", "2000")
                    .WithStringProperty("compatible", "vendor,device")
                    .WithProperty("reg", new byte[] { 0, 0, 0x10, 0x00, 0, 0, 0, 0x10 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
        Assert.True(result.HasWarnings);
        Assert.Contains(result.Errors, e => e.Category == "AddressMatch");
    }

    [Fact]
    public void ValidatePhandleReferences_ValidReference_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("provider")
                    .WithStringProperty("compatible", "vendor,provider")
                    .WithCellsProperty("phandle", 1)
                    .WithCellsProperty("#clock-cells", 0)
                .EndNode()
            .AddNode("consumer")
                .WithStringProperty("compatible", "vendor,consumer")
                .WithCellsProperty("clocks", 1)
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidatePhandleReferences_InvalidReference_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("consumer")
                    .WithStringProperty("compatible", "vendor,consumer")
                    .WithCellsProperty("clocks", 99)
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Category == "PhandleReference");
    }

    [Fact]
    public void ValidateLabelReferences_ValidLabel_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("provider")
                    .WithStringProperty("compatible", "vendor,provider")
                .EndNode()
            .AddNode("consumer")
                .WithStringProperty("compatible", "vendor,consumer")
                .WithStringProperty("provider-ref", "&label_provider")
            .EndNode()
            .Build();

        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("label_provider", "/provider"));
        tree.Root.AddChild(symbols);

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateLabelReferences_UndefinedLabel_ShouldWarn()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("consumer")
                    .WithStringProperty("compatible", "vendor,consumer")
                    .WithStringProperty("provider-ref", "&undefined_label")
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.HasWarnings);
        Assert.Contains(result.Errors, e => e.Category == "LabelReference");
    }

    [Fact]
    public void ValidateInfoLevel_ShouldIncludeInfoMessages()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.True(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorType == ValidationErrorType.Info);
    }
}
