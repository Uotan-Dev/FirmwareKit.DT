namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeBuilderTests
{
    [Fact]
    public void Builder_WithPropertiesAndChildren()
    {
        var tree = new DeviceTreeBuilder()
            .WithVersion(17)
            .Build();

        Assert.Equal(17u, tree.Version);
    }

    [Fact]
    public void Builder_WithChildNode()
    {
        var tree = new DeviceTreeBuilder()
            .AddNode("soc")
                .WithStringProperty("compatible", "simple-bus")
                .EndNode()
            .Build();

        Assert.Single(tree.Root.Children);
        Assert.Equal("soc", tree.Root.Children[0].Name);
        Assert.Equal("simple-bus", tree.Root.Children[0].Property("compatible")?.AsString());
    }
}
