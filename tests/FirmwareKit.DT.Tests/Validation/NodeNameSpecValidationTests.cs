namespace FirmwareKit.DT.Tests.Validation;

public class NodeNameSpecValidationTests
{
    [Fact]
    public void IsValidNodeName_ValidNames_ShouldReturnTrue()
    {
        Assert.True(PropertyNameValidator.IsValidNodeName("uart"));
        Assert.True(PropertyNameValidator.IsValidNodeName("gpio-controller"));
        Assert.True(PropertyNameValidator.IsValidNodeName("my_node"));
        Assert.True(PropertyNameValidator.IsValidNodeName("node123"));
    }

    [Fact]
    public void IsValidNodeName_StartsWithDigit_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidNodeName("123node"));
    }

    [Fact]
    public void IsValidNodeName_Empty_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidNodeName(""));
    }

    [Fact]
    public void IsValidNodeName_ContainsSpace_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidNodeName("node with space"));
    }

    [Fact]
    public void IsValidNodeName_ContainsSlash_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidNodeName("node/with/slash"));
    }

    [Fact]
    public void IsValidNodeName_Null_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidNodeName(null!));
    }

    [Fact]
    public void IsValidUnitAddress_ValidAddresses_ShouldReturnTrue()
    {
        Assert.True(PropertyNameValidator.IsValidUnitAddress("fe201000"));
        Assert.True(PropertyNameValidator.IsValidUnitAddress("abc123"));
        Assert.True(PropertyNameValidator.IsValidUnitAddress("1a2b"));
    }

    [Fact]
    public void IsValidUnitAddress_Empty_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidUnitAddress(""));
    }

    [Fact]
    public void IsValidUnitAddress_Null_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidUnitAddress(null!));
    }

    [Fact]
    public void IsValidUnitAddress_SpecialChars_DotAndComma_ShouldReturnTrue()
    {
        Assert.True(PropertyNameValidator.IsValidUnitAddress("1.0"));
        Assert.True(PropertyNameValidator.IsValidUnitAddress("1,0"));
    }

    [Fact]
    public void IsValidFullNodeName_WithUnitAddress_ShouldReturnTrue()
    {
        Assert.True(PropertyNameValidator.IsValidFullNodeName("uart@fe201000"));
    }

    [Fact]
    public void IsValidFullNodeName_WithHyphenAndUnitAddress_ShouldReturnTrue()
    {
        Assert.True(PropertyNameValidator.IsValidFullNodeName("gpio-controller@0"));
    }

    [Fact]
    public void IsValidFullNodeName_WithoutUnitAddress_ShouldReturnTrue()
    {
        Assert.True(PropertyNameValidator.IsValidFullNodeName("node"));
    }

    [Fact]
    public void IsValidFullNodeName_InvalidNodeName_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidFullNodeName("123@abc"));
    }

    [Fact]
    public void IsValidFullNodeName_EmptyNodeName_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidFullNodeName("@abc"));
    }

    [Fact]
    public void IsValidFullNodeName_EmptyUnitAddress_ShouldReturnFalse()
    {
        Assert.False(PropertyNameValidator.IsValidFullNodeName("node@"));
    }

    [Fact]
    public void ValidateNodeNameSpecCompliance_ValidName_ShouldNotProduceWarning()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("uart", "fe201000")
                    .WithStringProperty("compatible", "vendor,uart")
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "NodeNameSpec");
    }

    [Fact]
    public void ValidateNodeNameSpecCompliance_NameStartsWithDigit_ShouldProduceWarning()
    {
        var root = new DeviceTreeNode("");
        root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

        var child = new DeviceTreeNode("123node");
        child.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,device"));
        root.AddChild(child);

        var tree = new DeviceTree(root);
        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "NodeNameSpec" && e.ErrorType == ValidationErrorType.Warning);
    }

    [Fact]
    public void ValidateNodeNameSpecCompliance_RootNode_ShouldNotBeValidated()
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
        Assert.DoesNotContain(result.Errors, e => e.Category == "NodeNameSpec" && e.Path == "/");
    }

    [Fact]
    public void ValidateRegRequiresUnitAddress_WithRegAndUnitAddress_ShouldNotProduceWarning()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("uart", "fe201000")
                    .WithStringProperty("compatible", "vendor,uart")
                    .WithProperty("reg", new byte[] { 0, 0, 0, 0x10, 0, 0, 0, 0x20 })
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "RegUnitAddress");
    }

    [Fact]
    public void ValidateRegRequiresUnitAddress_WithRegButNoUnitAddress_ShouldProduceWarning()
    {
        var root = new DeviceTreeNode("");
        root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

        var child = new DeviceTreeNode("uart");
        child.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
        child.AddProperty(new DeviceTreeProperty("reg", new byte[] { 0, 0, 0, 0x10, 0, 0, 0, 0x20 }));
        root.AddChild(child);

        var tree = new DeviceTree(root);
        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "RegUnitAddress" && e.ErrorType == ValidationErrorType.Warning);
    }

    [Fact]
    public void ValidateRegRequiresUnitAddress_WithoutReg_ShouldNotProduceWarning()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("node")
                    .WithStringProperty("compatible", "vendor,device")
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "RegUnitAddress");
    }

    [Fact]
    public void ValidateSiblingNodeNameUniqueness_UniqueNames_ShouldNotProduceWarning()
    {
        var tree = new DeviceTreeBuilder()
            .WithBootCpuId(0)
            .RootNode()
                .WithStringProperty("compatible", "vendor,board")
                .WithCellsProperty("#address-cells", 1)
                .WithCellsProperty("#size-cells", 1)
                .AddChildNode("uart", "1000")
                    .WithStringProperty("compatible", "vendor,uart")
                .EndNode()
                .AddNode("gpio", "2000")
                    .WithStringProperty("compatible", "vendor,gpio")
                .EndNode()
            .Build();

        var result = DeviceTreeValidator.Validate(tree);
        Assert.DoesNotContain(result.Errors, e => e.Category == "SiblingNodeName");
    }

    [Fact]
    public void ValidateSiblingNodeNameUniqueness_DuplicateNames_ShouldProduceWarning()
    {
        var root = new DeviceTreeNode("");
        root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

        var child1 = new DeviceTreeNode("uart", "1000");
        child1.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart1"));
        root.AddChild(child1);

        var child2 = new DeviceTreeNode("uart", "2000");
        child2.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart2"));
        root.AddChild(child2);

        var tree = new DeviceTree(root);
        var result = DeviceTreeValidator.Validate(tree);
        Assert.Contains(result.Errors, e => e.Category == "SiblingNodeName" && e.ErrorType == ValidationErrorType.Warning);
    }
}
