namespace FirmwareKit.DT.Tests.Query
{
    public class DeviceTreeQueryTests
    {
        private static DeviceTree CreateSampleTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test Board"));

            var cpus = new DeviceTreeNode("cpus");
            cpus.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            cpus.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 0));

            var cpu0 = new DeviceTreeNode("cpu", "0");
            cpu0.AddProperty(DeviceTreeProperty.CreateString("compatible", "arm,cortex-a53"));
            cpu0.AddProperty(DeviceTreeProperty.CreateString("device_type", "cpu"));
            cpu0.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            cpu0.AddProperty(DeviceTreeProperty.CreateCells("reg", 0));
            cpus.AddChild(cpu0);

            var cpu1 = new DeviceTreeNode("cpu", "1");
            cpu1.AddProperty(DeviceTreeProperty.CreateString("compatible", "arm,cortex-a53"));
            cpu1.AddProperty(DeviceTreeProperty.CreateString("device_type", "cpu"));
            cpu1.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            cpu1.AddProperty(DeviceTreeProperty.CreateCells("reg", 1));
            cpus.AddChild(cpu1);

            tree.Root.AddChild(cpus);

            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));

            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            soc.AddChild(serial);

            var i2c = new DeviceTreeNode("i2c", "20000");
            i2c.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,i2c"));
            i2c.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            soc.AddChild(i2c);

            tree.Root.AddChild(soc);

            var memory = new DeviceTreeNode("memory", "40000000");
            memory.AddProperty(DeviceTreeProperty.CreateString("device_type", "memory"));
            memory.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            tree.Root.AddChild(memory);

            return tree;
        }

        [Fact]
        public void SelectNodes_AbsolutePath_ShouldFindNode()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodes("/soc@0/serial@10000").ToList();
            Assert.Single(nodes);
            Assert.Equal("serial", nodes[0].Name);
        }

        [Fact]
        public void SelectNodes_RootPath_ShouldFindRoot()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodes("/").ToList();
            Assert.Single(nodes);
            Assert.Equal("", nodes[0].Name);
        }

        [Fact]
        public void SelectNodes_DoubleSlash_ShouldFindAllMatching()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodes("//serial").ToList();
            Assert.Single(nodes);
            Assert.Equal("serial", nodes[0].Name);
        }

        [Fact]
        public void SelectNodes_DoubleSlashCpu_ShouldFindAllCpus()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodes("//cpu").ToList();
            Assert.Equal(2, nodes.Count);
        }

        [Fact]
        public void SelectNodes_RelativeName_ShouldFindAllMatching()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodes("memory").ToList();
            Assert.Single(nodes);
            Assert.Equal("memory", nodes[0].Name);
        }

        [Fact]
        public void SelectNodes_NonExistentPath_ShouldReturnEmpty()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodes("/nonexistent").ToList();
            Assert.Empty(nodes);
        }

        [Fact]
        public void SelectNodes_NullPath_ShouldThrow()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            Assert.Throws<ArgumentNullException>(() => query.SelectNodes(null!));
        }

        [Fact]
        public void SelectNodes_EmptyPath_ShouldThrow()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            Assert.Throws<InvalidPathException>(() => query.SelectNodes(""));
        }

        [Fact]
        public void SelectSingleNode_ShouldReturnFirstMatch()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var node = query.SelectSingleNode("//cpu");
            Assert.NotNull(node);
            Assert.Equal("cpu", node.Name);
        }

        [Fact]
        public void SelectSingleNode_NotFound_ShouldReturnNull()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var node = query.SelectSingleNode("//nonexistent");
            Assert.Null(node);
        }

        [Fact]
        public void SelectNodesByProperty_ShouldFindNodesWithProperty()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodesByProperty("device_type").ToList();
            Assert.Equal(3, nodes.Count);
        }

        [Fact]
        public void SelectNodesByProperty_WithValue_ShouldMatchPropertyValue()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodesByProperty("device_type", "cpu").ToList();
            Assert.Equal(2, nodes.Count);
        }

        [Fact]
        public void SelectNodesByProperty_WithCompatibleValue_ShouldMatchStringList()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodesByProperty("compatible", "arm,cortex-a53").ToList();
            Assert.Equal(2, nodes.Count);
        }

        [Fact]
        public void SelectNodesByProperty_NullName_ShouldThrow()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            Assert.Throws<ArgumentNullException>(() => query.SelectNodesByProperty(null!));
        }

        [Fact]
        public void SelectNodesByCompatible_ShouldFindMatchingNodes()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodesByCompatible("vendor,uart").ToList();
            Assert.Single(nodes);
            Assert.Equal("serial", nodes[0].Name);
        }

        [Fact]
        public void SelectNodesByCompatible_NullValue_ShouldThrow()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            Assert.Throws<ArgumentNullException>(() => query.SelectNodesByCompatible(null!));
        }

        [Fact]
        public void SelectNodesByStatus_Okay_ShouldFindEnabledNodes()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodesByStatus("okay").ToList();
            Assert.Equal(3, nodes.Count);
        }

        [Fact]
        public void SelectNodesByStatus_Disabled_ShouldFindDisabledNodes()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodesByStatus("disabled").ToList();
            Assert.Equal(2, nodes.Count);
        }

        [Fact]
        public void SelectNodesByStatus_NullValue_ShouldThrow()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            Assert.Throws<ArgumentNullException>(() => query.SelectNodesByStatus(null!));
        }

        [Fact]
        public void Where_ShouldFilterNodes()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.Where(n => n.HasProperty("status") && n.Property("status")?.AsString() == "okay").ToList();
            Assert.Equal(3, nodes.Count);
        }

        [Fact]
        public void Where_NullPredicate_ShouldThrow()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            Assert.Throws<ArgumentNullException>(() => query.Where(null!));
        }

        [Fact]
        public void Count_ShouldReturnMatchingNodeCount()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            Assert.Equal(2, query.Count("//cpu"));
            Assert.Equal(1, query.Count("//serial"));
            Assert.Equal(0, query.Count("//nonexistent"));
        }

        [Fact]
        public void Any_ShouldReturnTrueIfMatchExists()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            Assert.True(query.Any("//cpu"));
            Assert.False(query.Any("//nonexistent"));
        }

        [Fact]
        public void QueryExtension_ShouldCreateQueryObject()
        {
            var tree = CreateSampleTree();
            var query = tree.Query();

            Assert.NotNull(query);
            var nodes = query.SelectNodes("//serial").ToList();
            Assert.Single(nodes);
        }

        [Fact]
        public void SelectNodes_Wildcard_ShouldMatchAllChildren()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodes("/*").ToList();
            Assert.Equal(3, nodes.Count);
        }

        [Fact]
        public void SelectNodes_DeepPath_ShouldFindNestedNode()
        {
            var tree = CreateSampleTree();
            var query = new DeviceTreeQuery(tree);

            var nodes = query.SelectNodes("/soc@0/i2c@20000").ToList();
            Assert.Single(nodes);
            Assert.Equal("i2c", nodes[0].Name);
        }
    }

}
