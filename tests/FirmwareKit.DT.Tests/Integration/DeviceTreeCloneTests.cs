namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeCloneTests
{
    [Fact]
    public void Clone_ShouldCreateDeepCopy()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        var child = new DeviceTreeNode("soc");
        child.Phandle = 1;
        child.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        tree.Root.AddChild(child);
        tree.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));

        var cloned = tree.Clone();
        Assert.NotSame(tree, cloned);
        Assert.Equal("test", cloned.Root.Property("compatible")?.AsString());
        var clonedChild = cloned.Root.FindChild("soc");
        Assert.NotNull(clonedChild);
        Assert.Equal("okay", clonedChild.Property("status")?.AsString());
        Assert.Single(cloned.MemoryReservations);
    }

    [Fact]
    public void Clone_ShouldBeIndependent()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

        var cloned = tree.Clone();
        cloned.Root.AddProperty(DeviceTreeProperty.CreateString("model", "board"));

        Assert.Null(tree.Root.Property("model"));
        Assert.Equal("board", cloned.Root.Property("model")?.AsString());
    }

    [Fact]
    public void Clone_NullTree_ShouldThrow()
    {
        DeviceTree? tree = null;
        Assert.Throws<NullReferenceException>(() => tree!.Clone());
    }
}
