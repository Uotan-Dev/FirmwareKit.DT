namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeCloneExtensionsTests
{
    [Fact]
    public void Clone_DeepClonesDeviceTree()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        tree.BootCpuId = 42;
        tree.Version = 17;
        tree.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));

        var child = tree.Root.AddChild("soc", "0");
        child.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
        child.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));

        var cloned = DeviceTreeCloneExtensions.Clone(tree);

        Assert.NotSame(tree, cloned);
        Assert.NotSame(tree.Root, cloned.Root);
        Assert.Equal(tree.BootCpuId, cloned.BootCpuId);
        Assert.Equal(tree.Version, cloned.Version);
        Assert.Equal(tree.MemoryReservations.Count, cloned.MemoryReservations.Count);
        Assert.Equal(tree.Root.Property("compatible")?.AsString(), cloned.Root.Property("compatible")?.AsString());
        Assert.Single(cloned.Root.Children);
        Assert.Equal("soc", cloned.Root.Children[0].Name);
        Assert.Equal((uint?)1, cloned.Root.Children[0].Phandle);
    }

    [Fact]
    public void Clone_ModifyingCloneDoesNotAffectOriginal()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "original"));

        var cloned = DeviceTreeCloneExtensions.Clone(tree);
        cloned.Root.SetProperty("model", DeviceTreeProperty.CreateString("model", "modified").Value.ToArray());

        Assert.Equal("original", tree.Root.Property("model")?.AsString());
        Assert.Equal("modified", cloned.Root.Property("model")?.AsString());
    }

    [Fact]
    public void Clone_ThrowsOnNullTree()
    {
        Assert.ThrowsAny<Exception>(() => DeviceTreeCloneExtensions.Clone(null!));
    }

    [Fact]
    public void Clone_PreservesNestedChildren()
    {
        var tree = new DeviceTree();
        var soc = tree.Root.AddChild("soc");
        var uart = soc.AddChild("uart", "10000");
        uart.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));
        uart.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x10000, 0x100));

        var cloned = DeviceTreeCloneExtensions.Clone(tree);
        var clonedSoc = cloned.Root.Children[0];
        var clonedUart = clonedSoc.Children[0];

        Assert.NotSame(soc, clonedSoc);
        Assert.NotSame(uart, clonedUart);
        Assert.Equal("uart", clonedUart.Name);
        Assert.Equal("10000", clonedUart.UnitAddress);
        Assert.Equal("ns16550", clonedUart.Property("compatible")?.AsString());
    }
}
