namespace FirmwareKit.DT.Tests.Models;

public class NopOperationTests
{
    [Fact]
    public void NopNode_ShouldSetIsNopTrue()
    {
        var tree = new DeviceTree();
        var node = new DeviceTreeNode("test");
        tree.Root.AddChild(node);

        tree.NopNode(node);

        Assert.True(node.IsNop);
    }

    [Fact]
    public void NopNode_NullNode_ShouldThrow()
    {
        var tree = new DeviceTree();
        Assert.Throws<ArgumentNullException>(() => tree.NopNode(null!));
    }

    [Fact]
    public void NopProperty_ShouldSetIsNopTrue()
    {
        var tree = new DeviceTree();
        var node = new DeviceTreeNode("test");
        tree.Root.AddChild(node);
        node.SetProperty("test-prop", new byte[] { 0x01 });
        var prop = node.Property("test-prop")!;

        tree.NopProperty(prop);

        Assert.True(prop.IsNop);
    }

    [Fact]
    public void NopProperty_NullProperty_ShouldThrow()
    {
        var tree = new DeviceTree();
        Assert.Throws<ArgumentNullException>(() => tree.NopProperty(null!));
    }

    [Fact]
    public void MarkAsNop_ShouldSetIsNopTrue()
    {
        var node = new DeviceTreeNode("test");
        node.MarkAsNop();

        Assert.True(node.IsNop);
    }

    [Fact]
    public void UnmarkNop_ShouldSetIsNopFalse()
    {
        var node = new DeviceTreeNode("test");
        node.MarkAsNop();
        node.UnmarkNop();

        Assert.False(node.IsNop);
    }

    [Fact]
    public void NopNode_DtbRoundTrip_ShouldWriteNopToken()
    {
        var tree = new DeviceTree();
        var node = new DeviceTreeNode("test");
        tree.Root.AddChild(node);
        node.SetPropertyString("compatible", "test-device");

        var dtb1 = tree.ToDtb();
        tree.NopNode(node);
        var dtb2 = tree.ToDtb();

        Assert.NotEqual(dtb1.Length, dtb2.Length);
        Assert.True(dtb2.Length < dtb1.Length);
    }

    [Fact]
    public void NopProperty_DtbRoundTrip_ShouldWriteNopToken()
    {
        var tree = new DeviceTree();
        var node = new DeviceTreeNode("test");
        tree.Root.AddChild(node);
        node.SetPropertyString("compatible", "test-device");
        node.SetPropertyString("status", "okay");
        var prop = node.Property("compatible")!;

        var dtb1 = tree.ToDtb();
        tree.NopProperty(prop);
        var dtb2 = tree.ToDtb();

        Assert.True(dtb2.Length < dtb1.Length);
    }

    [Fact]
    public void PropertyIsNop_DefaultFalse_ShouldNotBeNop()
    {
        var prop = DeviceTreeProperty.CreateString("test", "value");
        Assert.False(prop.IsNop);
    }

    [Fact]
    public void NodeIsNop_DefaultFalse_ShouldNotBeNop()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.IsNop);
    }
}
