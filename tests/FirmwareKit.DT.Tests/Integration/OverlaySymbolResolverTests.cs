namespace FirmwareKit.DT.Tests.Integration
{
    public class OverlaySymbolResolverTests
    {
        private DeviceTree CreateBaseTree()
        {
            var tree = new DeviceTree();
            tree.Root.SetPropertyString("compatible", "base-board");

            var soc = new DeviceTreeNode("soc", "0");
            soc.AddLabel("soc");
            tree.Root.AddChild(soc);

            var uart0 = new DeviceTreeNode("serial", "10000");
            uart0.AddLabel("uart0");
            uart0.Phandle = 1;
            uart0.SetPropertyCells("phandle", 1);
            soc.AddChild(uart0);

            var i2c0 = new DeviceTreeNode("i2c", "20000");
            i2c0.AddLabel("i2c0");
            i2c0.Phandle = 2;
            i2c0.SetPropertyCells("phandle", 2);
            i2c0.SetPropertyCells("#address-cells", 1);
            i2c0.SetPropertyCells("#size-cells", 0);
            soc.AddChild(i2c0);

            return tree;
        }

        private DeviceTree CreateOverlay()
        {
            var overlay = new DeviceTree();
            overlay.Root.SetPropertyString("compatible", "base-board");

            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.SetPropertyString("target-path", "/soc@0/i2c@20000");
            var overlayNode = new DeviceTreeNode("__overlay__");
            var sensor = new DeviceTreeNode("sensor", "50");
            sensor.SetPropertyString("compatible", "vendor,sensor");
            sensor.SetPropertyCells("reg", 0x50);
            overlayNode.AddChild(sensor);
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            return overlay;
        }

        [Fact]
        public void GenerateSymbols_WithLabels_ReturnsSymbolsNode()
        {
            var tree = CreateBaseTree();
            var symbols = OverlaySymbolResolver.GenerateSymbols(tree);

            Assert.NotNull(symbols);
            Assert.Equal("__symbols__", symbols.Name);
            Assert.NotNull(symbols.Property("soc"));
            Assert.NotNull(symbols.Property("uart0"));
            Assert.NotNull(symbols.Property("i2c0"));
        }

        [Fact]
        public void GenerateSymbols_NoLabels_ReturnsNull()
        {
            var tree = new DeviceTree();
            var symbols = OverlaySymbolResolver.GenerateSymbols(tree);
            Assert.Null(symbols);
        }

        [Fact]
        public void GenerateSymbols_LabelPathsAreCorrect()
        {
            var tree = CreateBaseTree();
            var symbols = OverlaySymbolResolver.GenerateSymbols(tree);

            Assert.Equal("/soc@0", symbols!.Property("soc")?.AsString());
            Assert.Equal("/soc@0/serial@10000", symbols.Property("uart0")?.AsString());
            Assert.Equal("/soc@0/i2c@20000", symbols.Property("i2c0")?.AsString());
        }

        [Fact]
        public void EnsureSymbolsNode_CreatesSymbolsOnTree()
        {
            var tree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(tree);

            var symbols = tree.Root.FindChild("__symbols__");
            Assert.NotNull(symbols);
            Assert.NotNull(symbols.Property("uart0"));
        }

        [Fact]
        public void EnsureSymbolsNode_UpdatesExistingSymbols()
        {
            var tree = CreateBaseTree();

            var newNode = new DeviceTreeNode("new-device");
            newNode.AddLabel("newdev");
            tree.Root.AddChild(newNode);

            OverlaySymbolResolver.EnsureSymbolsNode(tree);

            var symbols = tree.Root.FindChild("__symbols__");
            Assert.NotNull(symbols);
            Assert.NotNull(symbols.Property("newdev"));
        }

        [Fact]
        public void GenerateFixups_NullOverlay_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.GenerateFixups(null!));
        }

        [Fact]
        public void GenerateLocalFixups_NullOverlay_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.GenerateLocalFixups(null!));
        }

        [Fact]
        public void ResolveFixups_NullBaseTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.ResolveFixups(null!, new DeviceTree()));
        }

        [Fact]
        public void ResolveFixups_NullOverlay_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.ResolveFixups(new DeviceTree(), null!));
        }

        [Fact]
        public void ResolveFixups_NoFixupsNode_ReturnsEmpty()
        {
            var baseTree = CreateBaseTree();
            var overlay = new DeviceTree();

            var result = OverlaySymbolResolver.ResolveFixups(baseTree, overlay);
            Assert.Empty(result);
        }

        [Fact]
        public void ResolveFixups_NoSymbolsNode_Throws()
        {
            var baseTree = new DeviceTree();
            var overlay = CreateOverlayWithFixups();

            Assert.Throws<DeviceTreeException>(() => OverlaySymbolResolver.ResolveFixups(baseTree, overlay));
        }

        private DeviceTree CreateOverlayWithFixups()
        {
            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("uart0", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);
            return overlay;
        }

        [Fact]
        public void ValidateOverlay_ValidOverlay_ReturnsNoIssues()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);
            var overlay = CreateOverlay();

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.Empty(issues);
        }

        [Fact]
        public void ValidateOverlay_MissingSymbols_ReturnsIssue()
        {
            var baseTree = CreateBaseTree();
            var overlay = CreateOverlayWithFixups();

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.NotEmpty(issues);
            Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.MissingSymbols);
        }

        [Fact]
        public void ValidateOverlay_NullBaseTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.ValidateOverlay(null!, new DeviceTree()));
        }

        [Fact]
        public void ValidateOverlay_NullOverlay_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.ValidateOverlay(new DeviceTree(), null!));
        }

        [Fact]
        public void MergeOverlaySymbols_MergesNewSymbols()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var overlaySymbols = new DeviceTreeNode("__symbols__");
            overlaySymbols.SetPropertyString("newdev", "/new-device");
            overlay.Root.AddChild(overlaySymbols);

            OverlaySymbolResolver.MergeOverlaySymbols(baseTree, overlay);

            var baseSymbols = baseTree.Root.FindChild("__symbols__");
            Assert.NotNull(baseSymbols);
            Assert.NotNull(baseSymbols.Property("newdev"));
            Assert.Equal("/new-device", baseSymbols.Property("newdev")?.AsString());
        }

        [Fact]
        public void MergeOverlaySymbols_NullBaseTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.MergeOverlaySymbols(null!, new DeviceTree()));
        }

        [Fact]
        public void MergeOverlaySymbols_NullOverlay_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.MergeOverlaySymbols(new DeviceTree(), null!));
        }

        [Fact]
        public void MergeOverlaySymbols_NoOverlaySymbols_NoChange()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);
            var propCountBefore = baseTree.Root.FindChild("__symbols__")!.Properties.Count();

            var overlay = new DeviceTree();
            OverlaySymbolResolver.MergeOverlaySymbols(baseTree, overlay);

            var propCountAfter = baseTree.Root.FindChild("__symbols__")!.Properties.Count();
            Assert.Equal(propCountBefore, propCountAfter);
        }

        [Fact]
        public void ApplyResolvedFixups_NullOverlay_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.ApplyResolvedFixups(null!, new()));
        }

        [Fact]
        public void ApplyResolvedFixups_NullFixups_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.ApplyResolvedFixups(new DeviceTree(), null!));
        }

        [Fact]
        public void OverlayValidationIssue_ToString_ContainsInfo()
        {
            var issue = new OverlayValidationIssue(
                OverlayValidationIssueType.UnresolvedFixup,
                "/test",
                "test description");

            var str = issue.ToString();
            Assert.Contains("UnresolvedFixup", str);
            Assert.Contains("/test", str);
            Assert.Contains("test description", str);
        }

        [Fact]
        public void OverlayValidationIssue_NullPath_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new OverlayValidationIssue(OverlayValidationIssueType.UnresolvedFixup, null!, "desc"));
        }

        [Fact]
        public void OverlayValidationIssue_NullDescription_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new OverlayValidationIssue(OverlayValidationIssueType.UnresolvedFixup, "/test", null!));
        }

        [Fact]
        public void GenerateSymbols_NullTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.GenerateSymbols(null!));
        }

        [Fact]
        public void EnsureSymbolsNode_NullTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.EnsureSymbolsNode(null!));
        }

        [Fact]
        public void ValidateOverlay_FragmentWithTargetPathNotFound_ReturnsIssue()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.SetPropertyString("target-path", "/nonexistent/path");
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddChild("device");
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTargetPath);
        }

        [Fact]
        public void ValidateOverlay_FragmentWithTargetPhandleNotFound_ReturnsIssue()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.SetPropertyCells("target", 99);
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddChild("device");
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTarget);
        }
    }

}
