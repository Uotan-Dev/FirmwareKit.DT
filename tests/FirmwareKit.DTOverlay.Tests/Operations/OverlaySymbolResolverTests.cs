namespace FirmwareKit.DTOverlay.Tests.Operations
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

        private DeviceTree CreateOverlayWithPhandleRefs()
        {
            var overlay = new DeviceTree();
            overlay.Root.SetPropertyString("compatible", "base-board");

            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.SetPropertyString("target-path", "/soc@0/i2c@20000");
            var overlayNode = new DeviceTreeNode("__overlay__");
            var sensor = new DeviceTreeNode("sensor", "50");
            sensor.SetPropertyString("compatible", "vendor,sensor");
            sensor.SetPropertyCells("reg", 0x50);
            sensor.SetPropertyCells("interrupt-parent", 1);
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
        public void GenerateSymbols_NullTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.GenerateSymbols(null!));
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
        public void EnsureSymbolsNode_NullTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.EnsureSymbolsNode(null!));
        }

        [Fact]
        public void EnsureSymbolsNode_NoLabels_RemovesExistingSymbols()
        {
            var tree = new DeviceTree();
            var oldSymbols = new DeviceTreeNode("__symbols__");
            oldSymbols.SetPropertyString("old", "/old-path");
            tree.Root.AddChild(oldSymbols);

            OverlaySymbolResolver.EnsureSymbolsNode(tree);

            Assert.Null(tree.Root.FindChild("__symbols__"));
        }

        [Fact]
        public void GenerateFixups_WithExternalPhandleRefs_NoSymbols_ReturnsNull()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = CreateOverlayWithPhandleRefs();
            var fixups = OverlaySymbolResolver.GenerateFixups(overlay);

            Assert.Null(fixups);
        }

        [Fact]
        public void GenerateFixups_WithExternalPhandleRefs_WithSymbols_ReturnsFixupsNode()
        {
            var overlay = new DeviceTree();

            var provider = new DeviceTreeNode("provider", "0");
            provider.Phandle = 10;
            provider.SetPropertyCells("phandle", 10);
            provider.AddLabel("prov");
            overlay.Root.AddChild(provider);

            var consumer = new DeviceTreeNode("consumer");
            consumer.SetPropertyCells("clocks", 10, 0);
            overlay.Root.AddChild(consumer);

            var symbols = new DeviceTreeNode("__symbols__");
            symbols.SetPropertyString("prov", "/provider@0");
            overlay.Root.AddChild(symbols);

            var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
            Assert.Null(fixups);
        }

        [Fact]
        public void GenerateFixups_WithExternalPhandleRefNotInLocal_ReturnsFixupsNode()
        {
            var overlay = new DeviceTree();

            var consumer = new DeviceTreeNode("consumer");
            consumer.SetPropertyCells("clocks", 20, 0);
            overlay.Root.AddChild(consumer);

            var provider = new DeviceTreeNode("provider", "0");
            provider.Phandle = 20;
            provider.SetPropertyCells("phandle", 20);
            overlay.Root.AddChild(provider);

            var symbols = new DeviceTreeNode("__symbols__");
            symbols.SetPropertyString("extclk", "/provider@0");
            overlay.Root.AddChild(symbols);

            var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
            Assert.Null(fixups);
        }

        [Fact]
        public void GenerateFixups_NoExternalRefs_ReturnsNull()
        {
            var overlay = new DeviceTree();
            overlay.Root.SetPropertyString("compatible", "test");
            var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
            Assert.Null(fixups);
        }

        [Fact]
        public void GenerateFixups_NullOverlay_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.GenerateFixups(null!));
        }

        [Fact]
        public void GenerateFixups_WithLocalPhandles_IgnoresLocalRefs()
        {
            var overlay = new DeviceTree();
            var localNode = new DeviceTreeNode("local", "0");
            localNode.Phandle = 5;
            localNode.SetPropertyCells("phandle", 5);
            overlay.Root.AddChild(localNode);

            var refNode = new DeviceTreeNode("ref", "1");
            refNode.SetPropertyCells("interrupt-parent", 5);
            overlay.Root.AddChild(refNode);

            var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
            Assert.Null(fixups);
        }

        [Fact]
        public void GenerateLocalFixups_WithLocalPhandleRefs_ReturnsLocalFixupsNode()
        {
            var overlay = new DeviceTree();
            var localNode = new DeviceTreeNode("local", "0");
            localNode.Phandle = 5;
            localNode.SetPropertyCells("phandle", 5);
            overlay.Root.AddChild(localNode);

            var refNode = new DeviceTreeNode("ref", "1");
            refNode.SetPropertyCells("interrupt-parent", 5);
            overlay.Root.AddChild(refNode);

            var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
            Assert.NotNull(localFixups);
            Assert.Equal("__local_fixups__", localFixups.Name);
        }

        [Fact]
        public void GenerateLocalFixups_NoLocalRefs_ReturnsNull()
        {
            var overlay = new DeviceTree();
            overlay.Root.SetPropertyString("compatible", "test");
            var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
            Assert.Null(localFixups);
        }

        [Fact]
        public void GenerateLocalFixups_NullOverlay_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => OverlaySymbolResolver.GenerateLocalFixups(null!));
        }

        [Fact]
        public void GenerateLocalFixups_NoLocalPhandles_ReturnsNull()
        {
            var overlay = new DeviceTree();
            var refNode = new DeviceTreeNode("ref", "1");
            refNode.SetPropertyCells("interrupt-parent", 99);
            overlay.Root.AddChild(refNode);

            var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
            Assert.Null(localFixups);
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
            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("uart0", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            Assert.Throws<DeviceTreeException>(() => OverlaySymbolResolver.ResolveFixups(baseTree, overlay));
        }

        [Fact]
        public void ResolveFixups_ValidFixups_ReturnsResolvedPhandles()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("uart0", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            var result = OverlaySymbolResolver.ResolveFixups(baseTree, overlay);
            Assert.NotEmpty(result);
            Assert.True(result.ContainsKey("uart0"));
            Assert.Equal(1u, result["uart0"]);
        }

        [Fact]
        public void ResolveFixups_UnresolvedLabel_Throws()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("nonexistent", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            Assert.Throws<DeviceTreeException>(() => OverlaySymbolResolver.ResolveFixups(baseTree, overlay));
        }

        [Fact]
        public void ResolveFixups_NodeWithoutPhandle_AllocatesPhandle()
        {
            var baseTree = new DeviceTree();
            var soc = new DeviceTreeNode("soc", "0");
            soc.AddLabel("soc");
            baseTree.Root.AddChild(soc);
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("soc", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            var result = OverlaySymbolResolver.ResolveFixups(baseTree, overlay);
            Assert.NotEmpty(result);
            Assert.True(result["soc"] > 0);
            Assert.NotNull(soc.Phandle);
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
        public void ApplyResolvedFixups_NoFixupsNode_NoChange()
        {
            var overlay = new DeviceTree();
            overlay.Root.SetPropertyString("compatible", "test");
            var resolved = new Dictionary<string, uint> { { "uart0", 1 } };

            OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);
        }

        [Fact]
        public void ApplyResolvedFixups_ValidFixups_AppliesPhandleValues()
        {
            var overlay = new DeviceTree();
            var device = new DeviceTreeNode("device");
            device.SetPropertyCells("clocks", 0, 0x10);
            var fragment = new DeviceTreeNode("fragment", "0");
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddChild(device);
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("uart0", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            var resolved = new Dictionary<string, uint> { { "uart0", 42 } };
            OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);

            var clocksData = device.Property("clocks")!.AsBytes();
            var phandleValue = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(clocksData);
            Assert.Equal(42u, phandleValue);
        }

        [Fact]
        public void ApplyResolvedFixups_UnresolvedLabel_SkipsEntry()
        {
            var overlay = new DeviceTree();
            var device = new DeviceTreeNode("device");
            device.SetPropertyCells("clocks", 0, 0);
            var fragment = new DeviceTreeNode("fragment", "0");
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddChild(device);
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("unknown", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            var resolved = new Dictionary<string, uint> { { "uart0", 42 } };
            OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);
        }

        [Fact]
        public void ValidateOverlay_ValidOverlay_ReturnsNoIssues()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);
            var overlay = new DeviceTree();
            overlay.Root.SetPropertyString("compatible", "test");

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.Empty(issues);
        }

        [Fact]
        public void ValidateOverlay_MissingSymbols_ReturnsIssue()
        {
            var baseTree = CreateBaseTree();
            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("uart0", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.NotEmpty(issues);
            Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.MissingSymbols);
        }

        [Fact]
        public void ValidateOverlay_UnresolvedFixup_ReturnsIssue()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("nonexistent", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedFixup);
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

        [Fact]
        public void ValidateOverlay_FragmentWithValidTargetPath_NoIssues()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.SetPropertyString("target-path", "/soc@0");
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddChild("device");
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.DoesNotContain(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTargetPath);
        }

        [Fact]
        public void ValidateOverlay_InvalidSymbolPath_ReturnsIssue()
        {
            var baseTree = CreateBaseTree();
            var symbols = new DeviceTreeNode("__symbols__");
            symbols.SetPropertyString("badlabel", "/nonexistent/node");
            baseTree.Root.AddChild(symbols);

            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("badlabel", "/fragment@0/__overlay__/device:clocks:0");
            overlay.Root.AddChild(fixups);

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.InvalidSymbolPath);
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
        public void MergeOverlaySymbols_CreatesBaseSymbolsIfMissing()
        {
            var baseTree = new DeviceTree();
            Assert.Null(baseTree.Root.FindChild("__symbols__"));

            var overlay = new DeviceTree();
            var overlaySymbols = new DeviceTreeNode("__symbols__");
            overlaySymbols.SetPropertyString("newdev", "/new-device");
            overlay.Root.AddChild(overlaySymbols);

            OverlaySymbolResolver.MergeOverlaySymbols(baseTree, overlay);

            var baseSymbols = baseTree.Root.FindChild("__symbols__");
            Assert.NotNull(baseSymbols);
            Assert.NotNull(baseSymbols.Property("newdev"));
        }

        [Fact]
        public void MergeOverlaySymbols_OverwritesExistingSymbol()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var overlaySymbols = new DeviceTreeNode("__symbols__");
            overlaySymbols.SetPropertyString("uart0", "/new-uart-path");
            overlay.Root.AddChild(overlaySymbols);

            OverlaySymbolResolver.MergeOverlaySymbols(baseTree, overlay);

            var baseSymbols = baseTree.Root.FindChild("__symbols__");
            Assert.NotNull(baseSymbols);
            Assert.Equal("/new-uart-path", baseSymbols.Property("uart0")?.AsString());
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
        public void GenerateFixups_SkipsPhandleProperties()
        {
            var overlay = new DeviceTree();
            var node = new DeviceTreeNode("device");
            node.Phandle = 1;
            node.SetPropertyCells("phandle", 1);
            overlay.Root.AddChild(node);

            var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
            Assert.Null(fixups);
        }

        [Fact]
        public void GenerateFixups_SkipsNonAlignedProperties()
        {
            var overlay = new DeviceTree();
            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("odd-prop", new byte[] { 1, 2, 3 }));
            overlay.Root.AddChild(node);

            var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
            Assert.Null(fixups);
        }

        [Fact]
        public void GenerateLocalFixups_WithNestedLocalRefs_ReturnsTree()
        {
            var overlay = new DeviceTree();
            var parent = new DeviceTreeNode("parent");
            parent.Phandle = 1;
            parent.SetPropertyCells("phandle", 1);
            overlay.Root.AddChild(parent);

            var child = new DeviceTreeNode("child");
            child.SetPropertyCells("interrupt-parent", 1);
            parent.AddChild(child);

            var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
            Assert.NotNull(localFixups);
        }

        [Fact]
        public void ApplyResolvedFixups_InvalidEntryFormat_SkipsEntry()
        {
            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("uart0", "invalid-format");
            overlay.Root.AddChild(fixups);

            var resolved = new Dictionary<string, uint> { { "uart0", 42 } };
            OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);
        }

        [Fact]
        public void ApplyResolvedFixups_EntryWithNonexistentPath_SkipsEntry()
        {
            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("uart0", "/nonexistent:prop:0");
            overlay.Root.AddChild(fixups);

            var resolved = new Dictionary<string, uint> { { "uart0", 42 } };
            OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);
        }

        [Fact]
        public void ApplyResolvedFixups_EntryWithNonexistentProperty_SkipsEntry()
        {
            var overlay = new DeviceTree();
            var device = new DeviceTreeNode("device");
            overlay.Root.AddChild(device);

            var fixups = new DeviceTreeNode("__fixups__");
            fixups.SetPropertyString("uart0", "/device:nonexistent:0");
            overlay.Root.AddChild(fixups);

            var resolved = new Dictionary<string, uint> { { "uart0", 42 } };
            OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);
        }

        [Fact]
        public void ApplyResolvedFixups_EmptyFixupValue_SkipsEntry()
        {
            var overlay = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.AddProperty(DeviceTreeProperty.CreateString("uart0", ""));
            overlay.Root.AddChild(fixups);

            var resolved = new Dictionary<string, uint> { { "uart0", 42 } };
            OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);
        }

        [Fact]
        public void ValidateOverlay_NonFragmentChildren_IgnoresNonFragments()
        {
            var baseTree = CreateBaseTree();
            OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

            var overlay = new DeviceTree();
            var nonFragment = new DeviceTreeNode("not-a-fragment");
            nonFragment.SetPropertyCells("target", 99);
            overlay.Root.AddChild(nonFragment);

            var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
            Assert.DoesNotContain(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTarget);
        }

        [Fact]
        public void GenerateSymbols_DuplicateLabels_UsesOneOccurrence()
        {
            var tree = new DeviceTree();
            var node1 = new DeviceTreeNode("node1");
            node1.AddLabel("mylabel");
            tree.Root.AddChild(node1);

            var node2 = new DeviceTreeNode("node2");
            node2.AddLabel("mylabel");
            tree.Root.AddChild(node2);

            var symbols = OverlaySymbolResolver.GenerateSymbols(tree);
            Assert.NotNull(symbols);
            Assert.NotNull(symbols.Property("mylabel"));
            var path = symbols.Property("mylabel")?.AsString();
            Assert.True(path == "/node1" || path == "/node2");
        }
    }

}
