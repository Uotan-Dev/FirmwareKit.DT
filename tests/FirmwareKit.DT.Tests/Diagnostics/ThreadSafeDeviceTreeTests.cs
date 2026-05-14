namespace FirmwareKit.DT.Tests.Diagnostics
{
    public class ThreadSafeDeviceTreeTests
    {
        [Fact]
        public void Constructor_NullTree_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new ThreadSafeDeviceTree(null!));
        }

        [Fact]
        public void Root_ShouldReturnTreeRoot()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var safe = new ThreadSafeDeviceTree(tree);
            Assert.Same(tree.Root, safe.Root);
        }

        [Fact]
        public void FindNode_ShouldFindExistingNode()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("serial", "10000");
            tree.Root.AddChild(child);
            var safe = new ThreadSafeDeviceTree(tree);
            var found = safe.FindNode("/serial@10000");
            Assert.NotNull(found);
            Assert.Equal("serial", found.Name);
        }

        [Fact]
        public void FindNode_NotFound_ShouldReturnNull()
        {
            var tree = new DeviceTree();
            var safe = new ThreadSafeDeviceTree(tree);
            Assert.Null(safe.FindNode("/nonexistent"));
        }

        [Fact]
        public void RequiredNode_NotFound_ShouldThrow()
        {
            var tree = new DeviceTree();
            var safe = new ThreadSafeDeviceTree(tree);
            Assert.Throws<NodeNotFoundException>(() => safe.RequiredNode("/nonexistent"));
        }

        [Fact]
        public void AddProperty_ShouldAddProperty()
        {
            var tree = new DeviceTree();
            tree.Root.AddChild(new DeviceTreeNode("node"));
            var safe = new ThreadSafeDeviceTree(tree);

            safe.AddProperty("/node", DeviceTreeProperty.CreateString("status", "okay"));
            Assert.Equal("okay", tree.Root.FindChild("node")?.Property("status")?.AsString());
        }

        [Fact]
        public void AddProperty_NodeNotFound_ShouldNotThrow()
        {
            var tree = new DeviceTree();
            var safe = new ThreadSafeDeviceTree(tree);
            safe.AddProperty("/nonexistent", DeviceTreeProperty.CreateString("status", "okay"));
        }

        [Fact]
        public void AddChildNode_ShouldAddChild()
        {
            var tree = new DeviceTree();
            var safe = new ThreadSafeDeviceTree(tree);
            safe.AddChildNode("/", "newchild", "1000");
            Assert.NotNull(tree.Root.FindChild("newchild@1000"));
        }

        [Fact]
        public void AddChildNode_ParentNotFound_ShouldNotThrow()
        {
            var tree = new DeviceTree();
            var safe = new ThreadSafeDeviceTree(tree);
            safe.AddChildNode("/nonexistent", "child");
        }

        [Fact]
        public void ToDtb_ShouldReturnDtbData()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var safe = new ThreadSafeDeviceTree(tree);
            var dtb = safe.ToDtb();
            Assert.NotEmpty(dtb);
        }

        [Fact]
        public void ToDts_ShouldReturnDtsString()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var safe = new ThreadSafeDeviceTree(tree);
            var dts = safe.ToDts();
            Assert.Contains("compatible", dts);
        }

        [Fact]
        public void Validate_ShouldReturnResult()
        {
            var tree = new DeviceTree();
            var safe = new ThreadSafeDeviceTree(tree);
            var result = safe.Validate();
            Assert.NotNull(result);
        }

        [Fact]
        public void Clone_ShouldReturnClonedTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var safe = new ThreadSafeDeviceTree(tree);
            var cloned = safe.Clone();
            Assert.NotSame(tree, cloned);
            Assert.Equal("test", cloned.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public async Task ConcurrentAccess_ShouldBeThreadSafe()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var safe = new ThreadSafeDeviceTree(tree);

            var tasks = new System.Threading.Tasks.Task[10];
            for (int i = 0; i < tasks.Length; i++)
            {
                tasks[i] = System.Threading.Tasks.Task.Run(() =>
                {
                    var root = safe.Root;
                    var dtb = safe.ToDtb();
                    var dts = safe.ToDts();
                    var result = safe.Validate();
                }, TestContext.Current.CancellationToken);
            }
            await System.Threading.Tasks.Task.WhenAll(tasks);
        }
    }

    public class DeviceTreeCloneExtensionsTests
    {
        [Fact]
        public void Clone_NullTree_ShouldThrow()
        {
            DeviceTree? tree = null;
            Assert.Throws<NullReferenceException>(() => tree!.Clone());
        }

        [Fact]
        public void Clone_ShouldCreateDeepCopy()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            tree.Root.AddChild(new DeviceTreeNode("child1"));
            tree.BootCpuId = 3;
            tree.Version = 17;

            var cloned = tree.Clone();
            Assert.NotSame(tree, cloned);
            Assert.Equal("test", cloned.Root.Property("compatible")?.AsString());
            Assert.Equal(3u, cloned.BootCpuId);
            Assert.Equal(17u, cloned.Version);
        }

        [Fact]
        public void Clone_ModifyingOriginal_ShouldNotAffectClone()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var cloned = tree.Clone();
            tree.Root.SetPropertyString("compatible", "modified");

            Assert.Equal("test", cloned.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void Clone_WithMemoryReservations_ShouldCloneReservations()
        {
            var tree = new DeviceTree();
            tree.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));
            tree.MemoryReservations.Add(new MemoryReservation(0x2000, 0x200));

            var cloned = tree.Clone();
            Assert.Equal(2, cloned.MemoryReservations.Count);
        }

        [Fact]
        public void Clone_WithNestedNodes_ShouldCloneAllLevels()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            var grandchild = new DeviceTreeNode("grandchild");
            child.AddChild(grandchild);
            grandchild.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            tree.Root.AddChild(child);

            var cloned = tree.Clone();
            var clonedChild = cloned.Root.FindChild("child");
            Assert.NotNull(clonedChild);
            var clonedGrandchild = clonedChild.FindChild("grandchild");
            Assert.NotNull(clonedGrandchild);
            Assert.Equal("okay", clonedGrandchild.Property("status")?.AsString());
        }
    }

    public class DeviceTreeParallelTests
    {
        [Fact]
        public void MergeParallel_NullTrees_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DeviceTreeParallel.MergeParallel(null!));
        }

        [Fact]
        public void MergeParallel_EmptyArray_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DeviceTreeParallel.MergeParallel());
        }

        [Fact]
        public void MergeParallel_SingleTree_ShouldReturnClone()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var result = DeviceTreeParallel.MergeParallel(tree);
            Assert.NotSame(tree, result);
            Assert.Equal("test", result.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void MergeParallel_MultipleTrees_ShouldMerge()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test1"));
            tree1.Root.AddChild(new DeviceTreeNode("node1"));

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test2"));
            tree2.Root.AddChild(new DeviceTreeNode("node2"));

            var result = DeviceTreeParallel.MergeParallel(tree1, tree2);
            Assert.NotNull(result);
            Assert.NotNull(result.Root.FindChild("node1"));
        }

        [Fact]
        public void ValidateParallel_NullTrees_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DeviceTreeParallel.ValidateParallel(null!));
        }

        [Fact]
        public void ValidateParallel_ShouldValidateAllTrees()
        {
            var tree1 = new DeviceTree();
            var tree2 = new DeviceTree();
            DeviceTreeParallel.ValidateParallel(tree1, tree2);
        }
    }

}
