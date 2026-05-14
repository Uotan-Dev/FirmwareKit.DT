using System.Text;

namespace FirmwareKit.DT.Tests.Query
{
    public class DeviceTreeComparerTests
    {
        [Fact]
        public void DeviceTreePropertyComparer_EqualProperties_ShouldReturnTrue()
        {
            var comparer = DeviceTreePropertyComparer.Default;
            var prop1 = new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test\0"));
            var prop2 = new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test\0"));

            Assert.True(comparer.Equals(prop1, prop2));
        }

        [Fact]
        public void DeviceTreePropertyComparer_DifferentNames_ShouldReturnFalse()
        {
            var comparer = DeviceTreePropertyComparer.Default;
            var prop1 = new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test\0"));
            var prop2 = new DeviceTreeProperty("model", Encoding.UTF8.GetBytes("test\0"));

            Assert.False(comparer.Equals(prop1, prop2));
        }

        [Fact]
        public void DeviceTreePropertyComparer_DifferentValues_ShouldReturnFalse()
        {
            var comparer = DeviceTreePropertyComparer.Default;
            var prop1 = new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test1\0"));
            var prop2 = new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test2\0"));

            Assert.False(comparer.Equals(prop1, prop2));
        }

        [Fact]
        public void DeviceTreePropertyComparer_SameValues_ShouldHaveSameHashCode()
        {
            var comparer = DeviceTreePropertyComparer.Default;
            var prop1 = new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test\0"));
            var prop2 = new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test\0"));

            Assert.Equal(comparer.GetHashCode(prop1), comparer.GetHashCode(prop2));
        }

        [Fact]
        public void DeviceTreeNodeComparer_EqualNodes_ShouldReturnTrue()
        {
            var comparer = DeviceTreeNodeComparer.Default;
            var node1 = new DeviceTreeNode("serial", "10000");
            node1.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("ns16550\0")));
            var node2 = new DeviceTreeNode("serial", "10000");
            node2.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("ns16550\0")));

            Assert.True(comparer.Equals(node1, node2));
        }

        [Fact]
        public void DeviceTreeNodeComparer_DifferentNames_ShouldReturnFalse()
        {
            var comparer = DeviceTreeNodeComparer.Default;
            var node1 = new DeviceTreeNode("serial", "10000");
            var node2 = new DeviceTreeNode("uart", "10000");

            Assert.False(comparer.Equals(node1, node2));
        }

        [Fact]
        public void DeviceTreeNodeComparer_DifferentProperties_ShouldReturnFalse()
        {
            var comparer = DeviceTreeNodeComparer.Default;
            var node1 = new DeviceTreeNode("serial", "10000");
            node1.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("ns16550\0")));
            var node2 = new DeviceTreeNode("serial", "10000");
            node2.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("ns16650\0")));

            Assert.False(comparer.Equals(node1, node2));
        }

        [Fact]
        public void DeviceTreeNodeComparer_DifferentChildren_ShouldReturnFalse()
        {
            var comparer = DeviceTreeNodeComparer.Default;
            var node1 = new DeviceTreeNode("soc", "0");
            node1.AddChild(new DeviceTreeNode("serial", "10000"));
            var node2 = new DeviceTreeNode("soc", "0");
            node2.AddChild(new DeviceTreeNode("uart", "10000"));

            Assert.False(comparer.Equals(node1, node2));
        }

        [Fact]
        public void DeviceTreeNodeComparer_IgnoreOrder_SamePropertiesDifferentOrder_ShouldReturnTrue()
        {
            var comparer = new DeviceTreeNodeComparer(ignoreOrder: true);
            var node1 = new DeviceTreeNode("serial", "10000");
            node1.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("ns16550\0")));
            node1.AddProperty(new DeviceTreeProperty("status", Encoding.UTF8.GetBytes("okay\0")));
            var node2 = new DeviceTreeNode("serial", "10000");
            node2.AddProperty(new DeviceTreeProperty("status", Encoding.UTF8.GetBytes("okay\0")));
            node2.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("ns16550\0")));

            Assert.True(comparer.Equals(node1, node2));
        }

        [Fact]
        public void DeviceTreeComparer_EqualTrees_ShouldReturnTrue()
        {
            var comparer = DeviceTreeComparer.Default;
            var tree1 = new DeviceTree(new DeviceTreeNode(""));
            tree1.Root.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test\0")));
            tree1.Root.AddChild(new DeviceTreeNode("child@0"));
            var tree2 = new DeviceTree(new DeviceTreeNode(""));
            tree2.Root.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("test\0")));
            tree2.Root.AddChild(new DeviceTreeNode("child@0"));

            Assert.True(comparer.Equals(tree1, tree2));
        }

        [Fact]
        public void DeviceTreeComparer_DifferentRoots_ShouldReturnFalse()
        {
            var comparer = DeviceTreeComparer.Default;
            var tree1 = new DeviceTree(new DeviceTreeNode(""));
            tree1.Root.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("bus-a\0")));
            var tree2 = new DeviceTree(new DeviceTreeNode(""));
            tree2.Root.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("bus-b\0")));

            Assert.False(comparer.Equals(tree1, tree2));
        }

        [Fact]
        public void DeviceTreeComparer_DifferentMemoryReservations_ShouldReturnFalse()
        {
            var comparer = DeviceTreeComparer.Default;
            var tree1 = new DeviceTree(new DeviceTreeNode(""));
            tree1.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));
            var tree2 = new DeviceTree(new DeviceTreeNode(""));
            tree2.MemoryReservations.Add(new MemoryReservation(0x2000, 0x200));

            Assert.False(comparer.Equals(tree1, tree2));
        }

        [Fact]
        public void DeviceTreeComparer_IgnoreOrder_DifferentReservationOrder_ShouldReturnTrue()
        {
            var comparer = DeviceTreeComparer.OrderInsensitive;
            var tree1 = new DeviceTree(new DeviceTreeNode(""));
            tree1.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));
            tree1.MemoryReservations.Add(new MemoryReservation(0x2000, 0x200));
            var tree2 = new DeviceTree(new DeviceTreeNode(""));
            tree2.MemoryReservations.Add(new MemoryReservation(0x2000, 0x200));
            tree2.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));

            Assert.True(comparer.Equals(tree1, tree2));
        }

        [Fact]
        public void DeviceTreeStructuralComparer_SameStructure_ShouldReturnTrue()
        {
            var comparer = DeviceTreeStructuralComparer.Default;
            var node1 = new DeviceTreeNode("soc", "0");
            node1.AddChild(new DeviceTreeNode("serial", "10000"));
            node1.AddChild(new DeviceTreeNode("i2c", "20000"));
            var node2 = new DeviceTreeNode("soc", "0");
            node2.AddChild(new DeviceTreeNode("serial", "10000"));
            node2.AddChild(new DeviceTreeNode("i2c", "20000"));

            Assert.True(comparer.Equals(node1, node2));
        }

        [Fact]
        public void DeviceTreeStructuralComparer_DifferentStructure_ShouldReturnFalse()
        {
            var comparer = DeviceTreeStructuralComparer.Default;
            var node1 = new DeviceTreeNode("soc", "0");
            node1.AddChild(new DeviceTreeNode("serial", "10000"));
            var node2 = new DeviceTreeNode("soc", "0");
            node2.AddChild(new DeviceTreeNode("i2c", "20000"));

            Assert.False(comparer.Equals(node1, node2));
        }

        [Fact]
        public void DeviceTreeStructuralComparer_SameStructureDifferentProperties_ShouldReturnTrue()
        {
            var comparer = DeviceTreeStructuralComparer.Default;
            var node1 = new DeviceTreeNode("soc", "0");
            node1.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("bus-a\0")));
            node1.AddChild(new DeviceTreeNode("serial", "10000"));
            var node2 = new DeviceTreeNode("soc", "0");
            node2.AddProperty(new DeviceTreeProperty("compatible", Encoding.UTF8.GetBytes("bus-b\0")));
            node2.AddChild(new DeviceTreeNode("serial", "10000"));

            Assert.True(comparer.Equals(node1, node2));
        }

        [Fact]
        public void DefaultInstances_ShouldNotBeNull()
        {
            Assert.NotNull(DeviceTreePropertyComparer.Default);
            Assert.NotNull(DeviceTreeNodeComparer.Default);
            Assert.NotNull(DeviceTreeComparer.Default);
            Assert.NotNull(DeviceTreeComparer.OrderInsensitive);
            Assert.NotNull(DeviceTreeStructuralComparer.Default);
        }
    }
}
