namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeMoreTests
{
    [Fact]
    public void Descendants_ShouldReturnAllDescendants()
    {
        var root = new DeviceTreeNode("root");
        var child1 = new DeviceTreeNode("child1");
        var child2 = new DeviceTreeNode("child2");
        var grandchild = new DeviceTreeNode("grandchild");
        child1.AddChild(grandchild);
        root.AddChild(child1);
        root.AddChild(child2);

        var descendants = root.Descendants().ToList();
        Assert.Equal(3, descendants.Count);
        Assert.Contains(descendants, d => d.Name == "child1");
        Assert.Contains(descendants, d => d.Name == "child2");
        Assert.Contains(descendants, d => d.Name == "grandchild");
    }

    [Fact]
    public void Ancestors_ShouldReturnAllAncestors()
    {
        var root = new DeviceTreeNode("root");
        var child = new DeviceTreeNode("child");
        var grandchild = new DeviceTreeNode("grandchild");
        root.AddChild(child);
        child.AddChild(grandchild);

        var ancestors = grandchild.Ancestors().ToList();
        Assert.Equal(2, ancestors.Count);
        Assert.Equal("child", ancestors[0].Name);
        Assert.Equal("root", ancestors[1].Name);
    }

    [Fact]
    public void SelfAndDescendants_ShouldIncludeSelf()
    {
        var root = new DeviceTreeNode("root");
        var child = new DeviceTreeNode("child");
        root.AddChild(child);

        var result = root.SelfAndDescendants().ToList();
        Assert.Equal(2, result.Count);
        Assert.Equal("root", result[0].Name);
    }

    [Fact]
    public void SelfAndAncestors_ShouldIncludeSelf()
    {
        var root = new DeviceTreeNode("root");
        var child = new DeviceTreeNode("child");
        root.AddChild(child);

        var result = child.SelfAndAncestors().ToList();
        Assert.Equal(2, result.Count);
        Assert.Equal("child", result[0].Name);
    }

    [Fact]
    public void PropertiesWithPrefix_ShouldFilter()
    {
        var node = new DeviceTreeNode("test");
        node.AddProperty(DeviceTreeProperty.CreateString("clock-names", "clk"));
        node.AddProperty(DeviceTreeProperty.CreateString("clock-frequency", "1000"));
        node.AddProperty(DeviceTreeProperty.CreateString("reg", "0x1000"));

        var result = node.PropertiesWithPrefix("clock").ToList();
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void NodesWithProperty_ShouldFindNodes()
    {
        var root = new DeviceTreeNode("root");
        root.AddProperty(DeviceTreeProperty.CreateString("compatible", "root-compat"));
        var child1 = new DeviceTreeNode("child1");
        child1.AddProperty(DeviceTreeProperty.CreateString("compatible", "child1-compat"));
        var child2 = new DeviceTreeNode("child2");
        root.AddChild(child1);
        root.AddChild(child2);

        var result = root.NodesWithProperty("compatible").ToList();
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void NodesWithCompatible_ShouldFindNodes()
    {
        var root = new DeviceTreeNode("root");
        root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        var child = new DeviceTreeNode("child");
        child.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
        root.AddChild(child);

        var result = root.NodesWithCompatible("vendor,uart").ToList();
        Assert.Single(result);
        Assert.Equal("child", result[0].Name);
    }

    [Fact]
    public void NodesWithPhandle_ShouldFindNodes()
    {
        var root = new DeviceTreeNode("root");
        var child1 = new DeviceTreeNode("child1");
        child1.Phandle = 1;
        var child2 = new DeviceTreeNode("child2");
        child2.Phandle = 2;
        root.AddChild(child1);
        root.AddChild(child2);

        var result = root.NodesWithPhandle(2).ToList();
        Assert.Single(result);
        Assert.Equal("child2", result[0].Name);
    }

    [Fact]
    public void ReservationsInRange_ShouldFilter()
    {
        var tree = new DeviceTree();
        tree.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));
        tree.MemoryReservations.Add(new MemoryReservation(0x2000, 0x100));
        tree.MemoryReservations.Add(new MemoryReservation(0x5000, 0x100));

        var result = tree.ReservationsInRange(0x1000, 0x3000).ToList();
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void FindCommonAncestor_ShouldFindCommon()
    {
        var root = new DeviceTreeNode("root");
        var child1 = new DeviceTreeNode("child1");
        var child2 = new DeviceTreeNode("child2");
        var grandchild1 = new DeviceTreeNode("gc1");
        var grandchild2 = new DeviceTreeNode("gc2");
        child1.AddChild(grandchild1);
        child2.AddChild(grandchild2);
        root.AddChild(child1);
        root.AddChild(child2);

        var result = grandchild1.FindCommonAncestor(grandchild2);
        Assert.NotNull(result);
        Assert.Equal("root", result.Name);
    }

    [Fact]
    public void GetDepth_ShouldReturnCorrectDepth()
    {
        var root = new DeviceTreeNode("root");
        var child = new DeviceTreeNode("child");
        var grandchild = new DeviceTreeNode("grandchild");
        root.AddChild(child);
        child.AddChild(grandchild);

        Assert.Equal(0, root.GetDepth());
        Assert.Equal(1, child.GetDepth());
        Assert.Equal(2, grandchild.GetDepth());
    }

    [Fact]
    public void GetSiblings_ShouldReturnOtherChildren()
    {
        var root = new DeviceTreeNode("root");
        var child1 = new DeviceTreeNode("child1");
        var child2 = new DeviceTreeNode("child2");
        var child3 = new DeviceTreeNode("child3");
        root.AddChild(child1);
        root.AddChild(child2);
        root.AddChild(child3);

        var siblings = child1.GetSiblings().ToList();
        Assert.Equal(2, siblings.Count);
    }

    [Fact]
    public void IsAncestorOf_ShouldReturnTrue()
    {
        var root = new DeviceTreeNode("root");
        var child = new DeviceTreeNode("child");
        root.AddChild(child);

        Assert.True(root.IsAncestorOf(child));
        Assert.False(child.IsAncestorOf(root));
    }

    [Fact]
    public void IsDescendantOf_ShouldReturnTrue()
    {
        var root = new DeviceTreeNode("root");
        var child = new DeviceTreeNode("child");
        root.AddChild(child);

        Assert.True(child.IsDescendantOf(root));
        Assert.False(root.IsDescendantOf(child));
    }

    [Fact]
    public void ExtractSubtree_ShouldExtract()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));
        var soc = new DeviceTreeNode("soc");
        soc.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        var uart = new DeviceTreeNode("uart");
        uart.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));
        soc.AddChild(uart);
        tree.Root.AddChild(soc);

        var subtree = tree.ExtractSubtree("/soc");
        Assert.NotNull(subtree);
        Assert.Equal("soc", subtree.Root.Name);
    }

    [Fact]
    public void TopologicalSort_ShouldSortCorrectly()
    {
        var root = new DeviceTreeNode("root");
        var child1 = new DeviceTreeNode("child1");
        var child2 = new DeviceTreeNode("child2");
        root.AddChild(child1);
        root.AddChild(child2);

        var sorted = root.TopologicalSort().ToList();
        Assert.Equal(3, sorted.Count);
        Assert.Equal("root", sorted[0].Name);
    }

    [Fact]
    public void NodesWithPaths_ShouldReturnPathPairs()
    {
        var root = new DeviceTreeNode("");
        var child = new DeviceTreeNode("soc");
        root.AddChild(child);

        var result = root.NodesWithPaths().ToList();
        Assert.Equal(2, result.Count);
    }
}
