namespace FirmwareKit.DT.Tests.Validation
{
    public class PhandleReferenceResolverTests
    {
        private DeviceTree CreateTestTree()
        {
            var tree = new DeviceTree();
            tree.Root.SetPropertyString("compatible", "test-bus");
            tree.Root.SetPropertyCells("#address-cells", 1);
            tree.Root.SetPropertyCells("#size-cells", 1);

            var intc = new DeviceTreeNode("intc");
            intc.Phandle = 1;
            intc.SetPropertyCells("phandle", 1);
            intc.SetPropertyCells("#interrupt-cells", 2);
            tree.Root.AddChild(intc);

            var clock = new DeviceTreeNode("clock-controller");
            clock.Phandle = 2;
            clock.SetPropertyCells("phandle", 2);
            clock.SetPropertyCells("#clock-cells", 1);
            tree.Root.AddChild(clock);

            var serial = new DeviceTreeNode("serial", "10000");
            serial.SetPropertyCells("interrupt-parent", 1);
            serial.SetPropertyCells("interrupts", 3, 0);

            serial.SetPropertyCells("clocks", 2, 0x10);
            serial.SetPropertyString("clock-names", "apb");
            tree.Root.AddChild(serial);

            return tree;
        }

        [Fact]
        public void ResolveAllReferences_FindsAllPhandleReferences()
        {
            var tree = CreateTestTree();
            var references = PhandleReferenceResolver.ResolveAllReferences(tree);

            Assert.NotEmpty(references);
            Assert.Contains(references, r => r.SourceProperty.Name == "interrupt-parent");
            Assert.Contains(references, r => r.SourceProperty.Name == "clocks");
        }

        [Fact]
        public void ResolveAllReferences_InterruptParentResolvesCorrectly()
        {
            var tree = CreateTestTree();
            var references = PhandleReferenceResolver.ResolveAllReferences(tree);

            var intParentRef = references.FirstOrDefault(r => r.SourceProperty.Name == "interrupt-parent");
            Assert.NotNull(intParentRef);
            Assert.Equal(1u, intParentRef.Phandle);
            Assert.Equal("intc", intParentRef.TargetNode.Name);
        }

        [Fact]
        public void ResolveAllReferences_ClocksResolveWithArgs()
        {
            var tree = CreateTestTree();
            var references = PhandleReferenceResolver.ResolveAllReferences(tree);

            var clockRef = references.FirstOrDefault(r => r.SourceProperty.Name == "clocks");
            Assert.NotNull(clockRef);
            Assert.Equal(2u, clockRef.Phandle);
            Assert.Equal("clock-controller", clockRef.TargetNode.Name);
        }

        [Fact]
        public void ResolvePhandle_ReturnsCorrectNode()
        {
            var tree = CreateTestTree();
            var node = PhandleReferenceResolver.ResolvePhandle(tree, 1);
            Assert.NotNull(node);
            Assert.Equal("intc", node.Name);
        }

        [Fact]
        public void ResolvePhandle_ReturnsNullForNonExistent()
        {
            var tree = CreateTestTree();
            var node = PhandleReferenceResolver.ResolvePhandle(tree, 99);
            Assert.Null(node);
        }

        [Fact]
        public void ParsePhandleWithArgs_ParsesClocksCorrectly()
        {
            var tree = CreateTestTree();
            var serial = tree.Root.FindChild("serial")!;

            var clocks = PhandleReferenceResolver.ParsePhandleWithArgs(serial, "clocks", tree, "#clock-cells");

            Assert.Single(clocks);
            Assert.Equal(2u, clocks[0].Phandle);
            Assert.Equal("clock-controller", clocks[0].TargetNode.Name);
            Assert.Single(clocks[0].Args);
            Assert.Equal(0x10u, clocks[0].Args[0]);
        }

        [Fact]
        public void ParsePhandleWithArgs_ThrowsOnMissingProperty()
        {
            var tree = CreateTestTree();
            var serial = tree.Root.FindChild("serial")!;

            Assert.Throws<PropertyNotFoundException>(() =>
                PhandleReferenceResolver.ParsePhandleWithArgs(serial, "nonexistent", tree, "#clock-cells"));
        }

        [Fact]
        public void ParsePhandleWithArgs_ThrowsOnUnresolvablePhandle()
        {
            var tree = CreateTestTree();
            var serial = tree.Root.FindChild("serial")!;

            serial.SetPropertyCells("bad-ref", 99);

            Assert.Throws<PhandleException>(() =>
                PhandleReferenceResolver.ParsePhandleWithArgs(serial, "bad-ref", tree, "#clock-cells"));
        }

        [Fact]
        public void ParseClocks_ExtensionMethod_Works()
        {
            var tree = CreateTestTree();
            var serial = tree.Root.FindChild("serial")!;

            var clocks = serial.ParseClocks(tree);
            Assert.Single(clocks);
        }

        [Fact]
        public void ParseResets_ExtensionMethod_Works()
        {
            var tree = new DeviceTree();
            var resetCtrl = new DeviceTreeNode("reset-controller");
            resetCtrl.Phandle = 1;
            resetCtrl.SetPropertyCells("phandle", 1);
            resetCtrl.SetPropertyCells("#reset-cells", 1);
            tree.Root.AddChild(resetCtrl);

            var device = new DeviceTreeNode("device");
            device.SetPropertyCells("resets", 1, 5);
            tree.Root.AddChild(device);

            var resets = device.ParseResets(tree);
            Assert.Single(resets);
            Assert.Equal(1u, resets[0].Phandle);
            Assert.Equal(5u, resets[0].Args[0]);
        }

        [Fact]
        public void ParseDmas_ExtensionMethod_Works()
        {
            var tree = new DeviceTree();
            var dmaCtrl = new DeviceTreeNode("dma-controller");
            dmaCtrl.Phandle = 3;
            dmaCtrl.SetPropertyCells("phandle", 3);
            dmaCtrl.SetPropertyCells("#dma-cells", 2);
            tree.Root.AddChild(dmaCtrl);

            var device = new DeviceTreeNode("device");
            device.SetPropertyCells("dmas", 3, 0, 1);
            tree.Root.AddChild(device);

            var dmas = device.ParseDmas(tree);
            Assert.Single(dmas);
            Assert.Equal(3u, dmas[0].Phandle);
            Assert.Equal(2, dmas[0].Args.Length);
        }

        [Fact]
        public void ResolveInterruptParent_FollowsParentChain()
        {
            var tree = new DeviceTree();
            var intc = new DeviceTreeNode("intc");
            intc.Phandle = 5;
            intc.SetPropertyCells("phandle", 5);
            intc.SetPropertyCells("#interrupt-cells", 1);
            tree.Root.AddChild(intc);

            var bus = new DeviceTreeNode("bus");
            bus.SetPropertyCells("interrupt-parent", 5);
            tree.Root.AddChild(bus);

            var device = new DeviceTreeNode("device");
            bus.AddChild(device);

            var resolved = device.ResolveInterruptParent(tree);
            Assert.NotNull(resolved);
            Assert.Equal("intc", resolved.Name);
        }

        [Fact]
        public void ValidatePhandleReferences_NoIssuesForValidTree()
        {
            var tree = new DeviceTree();
            var intc = new DeviceTreeNode("intc");
            intc.Phandle = 1;
            intc.SetPropertyCells("phandle", 1);
            tree.Root.AddChild(intc);

            var device = new DeviceTreeNode("device");
            device.SetPropertyCells("interrupt-parent", 1);
            tree.Root.AddChild(device);

            var issues = PhandleReferenceResolver.ValidatePhandleReferences(tree);
            Assert.Empty(issues);
        }

        [Fact]
        public void ValidatePhandleReferences_DetectsDanglingReferences()
        {
            var tree = new DeviceTree();
            var device = new DeviceTreeNode("device");
            device.SetPropertyCells("interrupt-parent", 99);
            tree.Root.AddChild(device);

            var issues = PhandleReferenceResolver.ValidatePhandleReferences(tree);
            Assert.NotEmpty(issues);
            Assert.Contains(issues, i => i.IssueType == PhandleValidationIssueType.DanglingReference);
        }

        [Fact]
        public void GenerateSymbolsNode_ReturnsNullWhenNoLabels()
        {
            var tree = new DeviceTree();
            var symbols = PhandleReferenceResolver.GenerateSymbolsNode(tree);
            Assert.Null(symbols);
        }

        [Fact]
        public void GenerateSymbolsNode_ReturnsNodeWithLabels()
        {
            var tree = new DeviceTree();
            var node = new DeviceTreeNode("serial", "10000");
            node.AddLabel("uart0");
            tree.Root.AddChild(node);

            var symbols = PhandleReferenceResolver.GenerateSymbolsNode(tree);
            Assert.NotNull(symbols);
            Assert.Equal("__symbols__", symbols.Name);
            var prop = symbols.Property("uart0");
            Assert.NotNull(prop);
            Assert.Equal("/serial@10000", prop.AsString());
        }

        [Fact]
        public void ResolvePhandle_NullTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PhandleReferenceResolver.ResolvePhandle(null!, 1));
        }

        [Fact]
        public void ResolveAllReferences_NullTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PhandleReferenceResolver.ResolveAllReferences(null!));
        }

        [Fact]
        public void ValidatePhandleReferences_NullTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PhandleReferenceResolver.ValidatePhandleReferences(null!));
        }

        [Fact]
        public void ParsePhandleWithArgs_NullNode_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                PhandleReferenceResolver.ParsePhandleWithArgs(null!, "clocks", new DeviceTree(), "#clock-cells"));
        }

        [Fact]
        public void ParsePhandleWithArgs_NullTree_Throws()
        {
            var tree = new DeviceTree();
            var node = new DeviceTreeNode("test");
            tree.Root.AddChild(node);
            Assert.Throws<ArgumentNullException>(() =>
                PhandleReferenceResolver.ParsePhandleWithArgs(node, "clocks", null!, "#clock-cells"));
        }
    }

}
