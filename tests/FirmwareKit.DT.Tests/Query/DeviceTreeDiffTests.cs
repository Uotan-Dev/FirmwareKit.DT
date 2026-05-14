namespace FirmwareKit.DT.Tests.Query
{
    public class DeviceTreeDiffTests
    {
        [Fact]
        public void Compare_IdenticalTrees_ShouldReturnNoDifferences()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var child = new DeviceTreeNode("child");
            child.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
            tree1.Root.AddChild(child);

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var child2 = new DeviceTreeNode("child");
            child2.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
            tree2.Root.AddChild(child2);

            var differences = DeviceTreeDiff.Compare(tree1, tree2);
            Assert.Empty(differences);
        }

        [Fact]
        public void Compare_PropertyAdded_ShouldDetectAddition()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var differences = DeviceTreeDiff.Compare(tree1, tree2);
            Assert.Single(differences);
            Assert.Equal(DifferenceType.PropertyAdded, differences[0].Type);
            Assert.Equal("status", differences[0].PropertyName);
        }

        [Fact]
        public void Compare_PropertyRemoved_ShouldDetectRemoval()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var differences = DeviceTreeDiff.Compare(tree1, tree2);
            Assert.Single(differences);
            Assert.Equal(DifferenceType.PropertyRemoved, differences[0].Type);
            Assert.Equal("status", differences[0].PropertyName);
        }

        [Fact]
        public void Compare_PropertyModified_ShouldDetectModification()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var differences = DeviceTreeDiff.Compare(tree1, tree2);
            Assert.Single(differences);
            Assert.Equal(DifferenceType.PropertyModified, differences[0].Type);
            Assert.Equal("status", differences[0].PropertyName);
        }

        [Fact]
        public void Compare_NodeAdded_ShouldDetectAddition()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            tree2.Root.AddChild(new DeviceTreeNode("newnode"));

            var differences = DeviceTreeDiff.Compare(tree1, tree2);
            Assert.Contains(differences, d => d.Type == DifferenceType.NodeAdded);
        }

        [Fact]
        public void Compare_NodeRemoved_ShouldDetectRemoval()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            tree1.Root.AddChild(new DeviceTreeNode("oldnode"));

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var differences = DeviceTreeDiff.Compare(tree1, tree2);
            Assert.Contains(differences, d => d.Type == DifferenceType.NodeRemoved);
        }

        [Fact]
        public void Compare_NullOriginal_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => DeviceTreeDiff.Compare(null!, tree));
        }

        [Fact]
        public void Compare_NullModified_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => DeviceTreeDiff.Compare(tree, null!));
        }

        [Fact]
        public void GenerateDiffReport_NoDifferences_ShouldReturnNoDifferences()
        {
            var tree1 = new DeviceTree();
            var tree2 = new DeviceTree();

            var report = DeviceTreeDiff.GenerateDiffReport(tree1, tree2);
            Assert.Contains("No differences", report);
        }

        [Fact]
        public void GenerateDiffReport_WithDifferences_ShouldReturnReport()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var report = DeviceTreeDiff.GenerateDiffReport(tree1, tree2);
            Assert.Contains("MODIFIED", report);
        }

        [Fact]
        public void GenerateDtsPatch_WithDifferences_ShouldReturnPatch()
        {
            var tree1 = new DeviceTree();
            tree1.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            var tree2 = new DeviceTree();
            tree2.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var patch = DeviceTreeDiff.GenerateDtsPatch(tree1, tree2);
            Assert.NotEmpty(patch);
            Assert.Contains("status", patch);
        }

        [Fact]
        public void GenerateDtsPatch_NoDifferences_ShouldReturnEmpty()
        {
            var tree1 = new DeviceTree();
            var tree2 = new DeviceTree();

            var patch = DeviceTreeDiff.GenerateDtsPatch(tree1, tree2);
            Assert.Empty(patch);
        }

        [Fact]
        public void DeviceTreeDifference_ToString_PropertyAdded()
        {
            var diff = new DeviceTreeDifference
            {
                Type = DifferenceType.PropertyAdded,
                Path = "/node",
                PropertyName = "status"
            };
            Assert.Contains("ADDED", diff.ToString());
            Assert.Contains("status", diff.ToString());
        }

        [Fact]
        public void DeviceTreeDifference_ToString_PropertyRemoved()
        {
            var diff = new DeviceTreeDifference
            {
                Type = DifferenceType.PropertyRemoved,
                Path = "/node",
                PropertyName = "status"
            };
            Assert.Contains("REMOVED", diff.ToString());
        }

        [Fact]
        public void DeviceTreeDifference_ToString_PropertyModified()
        {
            var diff = new DeviceTreeDifference
            {
                Type = DifferenceType.PropertyModified,
                Path = "/node",
                PropertyName = "status"
            };
            Assert.Contains("MODIFIED", diff.ToString());
        }

        [Fact]
        public void DeviceTreeDifference_ToString_NodeAdded()
        {
            var diff = new DeviceTreeDifference
            {
                Type = DifferenceType.NodeAdded,
                Path = "/newnode"
            };
            Assert.Contains("ADDED", diff.ToString());
            Assert.Contains("node", diff.ToString());
        }

        [Fact]
        public void DeviceTreeDifference_ToString_NodeRemoved()
        {
            var diff = new DeviceTreeDifference
            {
                Type = DifferenceType.NodeRemoved,
                Path = "/oldnode"
            };
            Assert.Contains("REMOVED", diff.ToString());
            Assert.Contains("node", diff.ToString());
        }

        [Fact]
        public void Compare_DeepNodes_ShouldDetectDeepDifferences()
        {
            var tree1 = new DeviceTree();
            var parent1 = new DeviceTreeNode("parent");
            var child1 = new DeviceTreeNode("child");
            child1.AddProperty(DeviceTreeProperty.CreateString("name", "original"));
            parent1.AddChild(child1);
            tree1.Root.AddChild(parent1);

            var tree2 = new DeviceTree();
            var parent2 = new DeviceTreeNode("parent");
            var child2 = new DeviceTreeNode("child");
            child2.AddProperty(DeviceTreeProperty.CreateString("name", "modified"));
            parent2.AddChild(child2);
            tree2.Root.AddChild(parent2);

            var differences = DeviceTreeDiff.Compare(tree1, tree2);
            Assert.Single(differences);
            Assert.Equal(DifferenceType.PropertyModified, differences[0].Type);
            Assert.Equal("name", differences[0].PropertyName);
        }
    }

}
