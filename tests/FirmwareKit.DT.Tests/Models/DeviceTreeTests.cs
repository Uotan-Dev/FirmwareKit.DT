namespace FirmwareKit.DT.Tests.Models
{
    public class DeviceTreeTests
    {
        private static DeviceTree CreateSampleTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test Board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));

            var cpus = new DeviceTreeNode("cpus");
            cpus.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            cpus.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 0));

            var cpu0 = new DeviceTreeNode("cpu", "0");
            cpu0.AddProperty(DeviceTreeProperty.CreateString("compatible", "arm,cortex-a53"));
            cpu0.AddProperty(DeviceTreeProperty.CreateCells("reg", 0));
            cpus.AddChild(cpu0);

            tree.Root.AddChild(cpus);

            var memory = new DeviceTreeNode("memory", "40000000");
            memory.AddProperty(DeviceTreeProperty.CreateString("device_type", "memory"));
            memory.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x0, 0x40000000, 0x0, 0x40000000));
            tree.Root.AddChild(memory);

            var chosen = new DeviceTreeNode("chosen");
            chosen.AddProperty(DeviceTreeProperty.CreateString("bootargs", "console=ttyS0"));
            tree.Root.AddChild(chosen);

            var aliases = new DeviceTreeNode("aliases");
            aliases.AddProperty(DeviceTreeProperty.CreateString("serial0", "/soc@0/serial@10000"));
            tree.Root.AddChild(aliases);

            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));

            var intc = new DeviceTreeNode("interrupt-controller", "1000");
            intc.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
            intc.Phandle = 1;
            soc.AddChild(intc);

            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            soc.AddChild(serial);

            tree.Root.AddChild(soc);

            return tree;
        }

        [Fact]
        public void FindNode_ShouldFindRoot()
        {
            var tree = CreateSampleTree();
            var root = tree.FindNode("/");

            Assert.NotNull(root);
            Assert.Equal("", root.Name);
        }

        [Fact]
        public void FindNode_ShouldFindDirectChild()
        {
            var tree = CreateSampleTree();
            var cpus = tree.FindNode("cpus");

            Assert.NotNull(cpus);
            Assert.Equal("cpus", cpus.Name);
        }

        [Fact]
        public void FindNode_ShouldFindDeepNode()
        {
            var tree = CreateSampleTree();
            var serial = tree.FindNode("soc@0/serial@10000");

            Assert.NotNull(serial);
            Assert.Equal("vendor,uart", serial.Property("compatible")?.AsString());
        }

        [Fact]
        public void FindNode_NotFound_ShouldReturnNull()
        {
            var tree = CreateSampleTree();
            Assert.Null(tree.FindNode("nonexistent"));
        }

        [Fact]
        public void RequiredNode_NotFound_ShouldThrow()
        {
            var tree = CreateSampleTree();
            Assert.Throws<NodeNotFoundException>(() => tree.RequiredNode("nonexistent"));
        }

        [Fact]
        public void FindAllNodes_ShouldFindAllMatching()
        {
            var tree = CreateSampleTree();
            var cpus = tree.FindAllNodes("cpu").ToList();

            Assert.Single(cpus);
        }

        [Fact]
        public void FindNodeByPhandle_ShouldFindNode()
        {
            var tree = CreateSampleTree();
            var intc = tree.FindNodeByPhandle(1);

            Assert.NotNull(intc);
            Assert.Equal("interrupt-controller", intc.Name);
        }

        [Fact]
        public void FindCompatible_ShouldFindNode()
        {
            var tree = CreateSampleTree();
            var node = tree.FindCompatible("vendor,uart");

            Assert.NotNull(node);
            Assert.Equal("serial", node.Name);
        }

        [Fact]
        public void FindCompatible_NotFound_ShouldReturnNull()
        {
            var tree = CreateSampleTree();
            Assert.Null(tree.FindCompatible("nonexistent"));
        }

        [Fact]
        public void FindAllCompatible_ShouldFindAllMatching()
        {
            var tree = CreateSampleTree();
            var nodes = tree.FindAllCompatible("arm,cortex-a53").ToList();

            Assert.Single(nodes);
        }

        [Fact]
        public void ChosenNode_ShouldReturnChosen()
        {
            var tree = CreateSampleTree();
            Assert.NotNull(tree.ChosenNode);
            Assert.Equal("console=ttyS0", tree.ChosenNode!.Property("bootargs")?.AsString());
        }

        [Fact]
        public void MemoryNode_ShouldReturnMemory()
        {
            var tree = CreateSampleTree();
            Assert.NotNull(tree.MemoryNode);
            Assert.Equal("memory", tree.MemoryNode!.Property("device_type")?.AsString());
        }

        [Fact]
        public void CpusNode_ShouldReturnCpus()
        {
            var tree = CreateSampleTree();
            Assert.NotNull(tree.CpusNode);
        }

        [Fact]
        public void AliasesNode_ShouldReturnAliases()
        {
            var tree = CreateSampleTree();
            Assert.NotNull(tree.AliasesNode);
        }

        [Fact]
        public void CpuNodes_ShouldReturnCpuChildren()
        {
            var tree = CreateSampleTree();
            var cpus = tree.CpuNodes.ToList();
            Assert.Single(cpus);
        }

        [Fact]
        public void ResolveAlias_ShouldResolvePath()
        {
            var tree = CreateSampleTree();
            var path = tree.ResolveAlias("serial0");
            Assert.Equal("/soc@0/serial@10000", path);
        }

        [Fact]
        public void ResolveAliasNode_ShouldResolveToNode()
        {
            var tree = CreateSampleTree();
            var node = tree.ResolveAliasNode("serial0");
            Assert.NotNull(node);
            Assert.Equal("serial", node.Name);
        }

        [Fact]
        public void ResolveAlias_NotFound_ShouldReturnNull()
        {
            var tree = CreateSampleTree();
            Assert.Null(tree.ResolveAlias("nonexistent"));
        }

        [Fact]
        public void AllNodes_ShouldReturnAllNodesInTree()
        {
            var tree = CreateSampleTree();
            var allNodes = tree.AllNodes.ToList();

            Assert.True(allNodes.Count >= 6);
        }

        [Fact]
        public void AddMemoryReservation_ShouldAddEntry()
        {
            var tree = new DeviceTree();
            tree.AddMemoryReservation(0x10000000, 0x1000);

            Assert.Single(tree.MemoryReservations);
            Assert.Equal(0x10000000ul, tree.MemoryReservations[0].Address);
        }

        [Fact]
        public void Constructor_WithRoot_ShouldSetRoot()
        {
            var root = new DeviceTreeNode { Name = "" };
            var tree = new DeviceTree(root);

            Assert.Same(root, tree.Root);
        }

        [Fact]
        public void Constructor_NullRoot_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new DeviceTree(null!));
        }

        [Fact]
        public void FromDtb_ShouldParseDtbData()
        {
            var original = CreateSampleTree();
            var data = original.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            Assert.Equal("Test Board", parsed.Root.Property("model")?.AsString());
        }

        [Fact]
        public void FromDts_ShouldParseDtsText()
        {
            var dts = """
                /dts-v1/;

                / {
                    model = "Test";
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            Assert.Equal("Test", tree.Root.Property("model")?.AsString());
        }

        [Fact]
        public void ToDtb_ToDts_RoundTrip_ShouldPreserveData()
        {
            var tree = CreateSampleTree();

            var dtb = tree.ToDtb();
            var fromDtb = DeviceTree.FromDtb(dtb);

            var dts = fromDtb.ToDts();
            Assert.Contains("Test Board", dts);
            Assert.Contains("vendor,board", dts);
        }

        [Fact]
        public void SymbolsNode_WhenNotPresent_ShouldReturnNull()
        {
            var tree = new DeviceTree();
            Assert.Null(tree.SymbolsNode);
        }

        [Fact]
        public void Version_DefaultShouldBe17()
        {
            var tree = new DeviceTree();
            Assert.Equal(17u, tree.Version);
        }

        [Fact]
        public void BootCpuId_DefaultShouldBe0()
        {
            var tree = new DeviceTree();
            Assert.Equal(0u, tree.BootCpuId);
        }
    }

}
