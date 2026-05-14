namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeFluentExtensionsTests
{
    [Fact]
    public void AddProperty_Fluent()
    {
        var node = new DeviceTreeNode("test");
        var result = node.AddProperty(DeviceTreeProperty.CreateString("key", "value"));
        Assert.Same(node, result);
        Assert.Equal("value", node.Property("key")?.AsString());
    }

    [Fact]
    public void AddChild_Fluent()
    {
        var node = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");
        var result = node.AddChild(child);
        Assert.Same(node, result);
        Assert.Single(node.Children);
    }
}
