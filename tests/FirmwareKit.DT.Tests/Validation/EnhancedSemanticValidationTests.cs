namespace FirmwareKit.DT.Tests.Validation;

public class EnhancedSemanticValidationTests
{
    private static DeviceTree CreateBasicTree()
    {
        return new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 2)
                .WithCellsProperty("#size-cells", 1)
            .EndNode()
            .Build();
    }

    [Fact]
    public void ValidateRanges_ValidEntry_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 2)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("bus")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .WithProperty("ranges", new byte[]
                    {
                        0x00, 0x00, 0x10, 0x00,
                        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00,
                        0x00, 0x00, 0x01, 0x00
                    })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("ranges"));
    }

    [Fact]
    public void ValidateRanges_InvalidLength_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 2)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("bus")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .WithProperty("ranges", new byte[] { 0x00, 0x01, 0x02 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("ranges"));
    }

    [Fact]
    public void ValidateRanges_EmptyProperty_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 2)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("bus")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .WithProperty("ranges", Array.Empty<byte>())
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("ranges"));
    }

    [Fact]
    public void ValidateDmaRanges_InvalidLength_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 2)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("bus")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .WithProperty("dma-ranges", new byte[] { 0x00, 0x01 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("dma-ranges"));
    }

    [Fact]
    public void ValidateInterruptParent_ValidPhandle_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("intc")
                    .WithStringProperty("compatible", "vendor,intc")
                    .WithCellsProperty("#interrupt-cells", 2)
                    .WithCellsProperty("phandle", 1)
                    .WithProperty("interrupt-controller", Array.Empty<byte>())
                .EndNode()
                .AddNode("device")
                    .WithStringProperty("compatible", "vendor,device")
                    .WithCellsProperty("interrupt-parent", 1)
                    .WithProperty("interrupts", new byte[] { 0, 0, 0, 1, 0, 0, 0, 2 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupt-parent"));
    }

    [Fact]
    public void ValidateInterruptParent_NonExistentPhandle_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("device")
                    .WithStringProperty("compatible", "vendor,device")
                    .WithCellsProperty("interrupt-parent", 99)
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupt-parent") && e.Message.Contains("non-existent"));
    }

    [Fact]
    public void ValidateInterruptParent_NotInterruptController_ShouldWarn()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("some-node")
                    .WithCellsProperty("phandle", 5)
                .EndNode()
                .AddNode("device")
                    .WithCellsProperty("interrupt-parent", 5)
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupt-controller"));
    }

    [Fact]
    public void ValidateInterruptParent_ZeroPhandle_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .AddChildNode("device")
                    .WithCellsProperty("interrupt-parent", 0)
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupt-parent") && e.Message.Contains("0"));
    }

    [Fact]
    public void ValidateInterruptsExtended_WithBothInterruptsAndExtended_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .AddChildNode("intc")
                    .WithCellsProperty("#interrupt-cells", 1)
                    .WithCellsProperty("phandle", 1)
                    .WithProperty("interrupt-controller", Array.Empty<byte>())
                .EndNode()
                .AddNode("device")
                    .WithProperty("interrupts", new byte[] { 0, 0, 0, 5 })
                    .WithProperty("interrupts-extended", new byte[] { 0, 0, 0, 1, 0, 0, 0, 5 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupts") && e.Message.Contains("interrupts-extended"));
    }

    [Fact]
    public void ValidateInterruptsExtended_NonExistentPhandle_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .AddChildNode("device")
                    .WithProperty("interrupts-extended", new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0, 0, 0, 1 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupts-extended") && e.Message.Contains("non-existent"));
    }

    [Fact]
    public void ValidateStringProperties_NotNullTerminated_ShouldFail()
    {
        var tree = new DeviceTree();
        var notNullTerm = System.Text.Encoding.UTF8.GetBytes("test");
        tree.Root.AddProperty(new DeviceTreeProperty("compatible", notNullTerm));

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("not null-terminated"));
    }

    [Fact]
    public void ValidateStringProperties_NullTerminated_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithStringProperty("model", "Test Board")
                .WithStringProperty("status", "okay")
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("not null-terminated"));
    }

    [Fact]
    public void ValidateCellProperties_CorrectSize_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .WithCellsProperty("#address-cells", 2)
                .WithCellsProperty("#size-cells", 1)
                .WithCellsProperty("#interrupt-cells", 3)
                .WithCellsProperty("#clock-cells", 1)
                .WithCellsProperty("#gpio-cells", 2)
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("must be exactly"));
    }

    [Fact]
    public void ValidateCellProperties_WrongSize_ShouldFail()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(new DeviceTreeProperty("#address-cells", new byte[] { 0x00, 0x02 }));

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("#address-cells") && e.Message.Contains("must be exactly"));
    }

    [Fact]
    public void ValidateCellProperties_UnusuallyLargeValue_ShouldWarn()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .WithCellsProperty("#address-cells", 100)
            .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("unusually large"));
    }

    [Fact]
    public void ValidateController_InterruptControllerMissingCells_ShouldWarn()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .AddChildNode("intc")
                    .WithProperty("interrupt-controller", Array.Empty<byte>())
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Controller" && e.Message.Contains("interrupt-controller") && e.Message.Contains("#interrupt-cells"));
    }

    [Fact]
    public void ValidateController_GpioControllerMissingCells_ShouldWarn()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .AddChildNode("gpio")
                    .WithProperty("gpio-controller", Array.Empty<byte>())
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Controller" && e.Message.Contains("gpio-controller") && e.Message.Contains("#gpio-cells"));
    }

    [Fact]
    public void ValidateController_InterruptControllerWithCells_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .AddChildNode("intc")
                    .WithProperty("interrupt-controller", Array.Empty<byte>())
                    .WithCellsProperty("#interrupt-cells", 2)
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "Controller" && e.Message.Contains("interrupt-controller"));
    }

    [Fact]
    public void ValidateNameCountConsistency_RegAndRegNamesMismatch_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("device")
                    .WithProperty("reg", new byte[] { 0, 0, 0, 1, 0, 0, 0, 0x10, 0, 0, 0, 2, 0, 0, 0, 0x20 })
                    .WithStringProperty("reg-names", "mem")
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "NameCountConsistency" && e.Message.Contains("reg"));
    }

    [Fact]
    public void ValidateNameCountConsistency_RegAndRegNamesMatch_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("device")
                    .WithProperty("reg", new byte[] { 0, 0, 0, 1, 0, 0, 0, 0x10 })
                    .WithStringProperty("reg-names", "mem")
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "NameCountConsistency");
    }

    [Fact]
    public void ValidateInterruptParent_WrongByteSize_ShouldFail()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(new DeviceTreeProperty("interrupt-parent", new byte[] { 0x00, 0x01 }));

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupt-parent") && e.Message.Contains("4-byte"));
    }

    [Fact]
    public void ValidateInterruptsExtended_TruncatedSpecifier_ShouldFail()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .AddChildNode("intc")
                    .WithCellsProperty("#interrupt-cells", 3)
                    .WithCellsProperty("phandle", 1)
                    .WithProperty("interrupt-controller", Array.Empty<byte>())
                .EndNode()
                .AddNode("device")
                    .WithProperty("interrupts-extended", new byte[] { 0, 0, 0, 1, 0, 0, 0, 5 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupts-extended") && e.Message.Contains("exceeds"));
    }

    [Fact]
    public void ValidateInterruptsExtended_ValidSpecifier_ShouldPass()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .AddChildNode("intc")
                    .WithCellsProperty("#interrupt-cells", 1)
                    .WithCellsProperty("phandle", 1)
                    .WithProperty("interrupt-controller", Array.Empty<byte>())
                .EndNode()
                .AddNode("device")
                    .WithProperty("interrupts-extended", new byte[] { 0, 0, 0, 1, 0, 0, 0, 5 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "Semantic" && e.Message.Contains("interrupts-extended"));
    }
}
