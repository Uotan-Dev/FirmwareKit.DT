namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeFluentApiTests
{
    [Fact]
    public void WithRootProperty_ShouldAddProperty()
    {
        var tree = new DeviceTree();
        tree.WithRootProperty("test", new byte[] { 1, 2, 3 });

        var prop = tree.Root.Property("test");
        Assert.NotNull(prop);
        Assert.Equal(new byte[] { 1, 2, 3 }, prop!.Value.ToArray());
    }

    [Fact]
    public void WithRootString_ShouldAddString()
    {
        var tree = new DeviceTree();
        tree.WithRootString("test", "hello");

        Assert.Equal("hello", tree.Root.Property("test")!.AsString());
    }

    [Fact]
    public void WithRootCells_ShouldAddCells()
    {
        var tree = new DeviceTree();
        tree.WithRootCells("test", 1, 2, 3);

        var prop = tree.Root.Property("test");
        Assert.NotNull(prop);
        Assert.Equal(12, prop!.Value.Length);
    }

    [Fact]
    public void AddChild_ShouldAddChildNode()
    {
        var parent = new DeviceTreeNode("parent");
        var child = parent.AddChild("child", "0");

        Assert.Equal("child", child.Name);
        Assert.Equal("0", child.UnitAddress);
        Assert.Same(parent, child.Parent);
        Assert.Contains(child, parent.Children);
    }

    [Fact]
    public void WithProperty_ShouldAddProperty()
    {
        var node = new DeviceTreeNode("test");
        node.WithProperty("prop", new byte[] { 1, 2 });

        Assert.NotNull(node.Property("prop"));
    }

    [Fact]
    public void WithString_ShouldAddString()
    {
        var node = new DeviceTreeNode("test");
        node.WithString("prop", "value");

        Assert.Equal("value", node.Property("prop")!.AsString());
    }

    [Fact]
    public void WithStringList_ShouldAddStringList()
    {
        var node = new DeviceTreeNode("test");
        node.WithStringList("prop", "a", "b", "c");

        var list = node.Property("prop")!.AsStringList().ToList();
        Assert.Equal(3, list.Count);
        Assert.Contains("a", list);
        Assert.Contains("b", list);
        Assert.Contains("c", list);
    }

    [Fact]
    public void WithCells_ShouldAddCells()
    {
        var node = new DeviceTreeNode("test");
        node.WithCells("prop", 10, 20);

        var prop = node.Property("prop");
        Assert.NotNull(prop);
        Assert.Equal(8, prop!.Value.Length);
    }

    [Fact]
    public void WithPhandle_ShouldSetPhandle()
    {
        var node = new DeviceTreeNode("test");
        node.WithPhandle(42);

        Assert.Equal(42u, node.Phandle);
        Assert.NotNull(node.Property("phandle"));
    }

    [Fact]
    public void TryApplyOverlay_Success_ShouldReturnTrue()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .WithStringProperty("compatible", "test")
            .EndNode()
            .Build();

        var overlay = new DeviceTreeBuilder()
            .RootNode()
                .WithStringProperty("compatible", "test")
            .EndNode()
            .Build();

        var result = tree.TryApplyOverlay(overlay, out var error);

        Assert.True(result);
        Assert.Null(error);
    }

    [Fact]
    public void ApplyOverlayIfValid_ShouldNotThrow()
    {
        var tree = new DeviceTreeBuilder()
            .RootNode()
                .WithStringProperty("compatible", "test")
            .EndNode()
            .Build();

        var overlay = new DeviceTreeBuilder()
            .RootNode()
                .WithStringProperty("compatible", "test")
            .EndNode()
            .Build();

        var result = tree.ApplyOverlayIfValid(overlay);

        Assert.Same(tree, result);
    }
}
