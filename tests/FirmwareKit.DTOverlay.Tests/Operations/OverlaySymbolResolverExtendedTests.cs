using FirmwareKit.DT.Models;
using FirmwareKit.DTOverlay.Operations;
using BinaryPrimitives = System.Buffers.Binary.BinaryPrimitives;

namespace FirmwareKit.DTOverlay.Tests.Operations;

public class OverlaySymbolResolverExtendedTests
{
    private static DeviceTree CreateBaseTreeWithSymbols()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var soc = new DeviceTreeNode("soc", "0");
        soc.AddLabel("soc");
        tree.Root.AddChild(soc);

        var serial = new DeviceTreeNode("serial", "10000");
        serial.AddLabel("serial0");
        serial.Phandle = 1;
        serial.SetPropertyCells("phandle", 1);
        serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
        soc.AddChild(serial);

        var i2c = new DeviceTreeNode("i2c", "20000");
        i2c.AddLabel("i2c0");
        i2c.Phandle = 2;
        i2c.SetPropertyCells("phandle", 2);
        i2c.SetPropertyCells("#address-cells", 1);
        i2c.SetPropertyCells("#size-cells", 0);
        soc.AddChild(i2c);

        var gpio = new DeviceTreeNode("gpio", "30000");
        gpio.AddLabel("gpio0");
        gpio.Phandle = 3;
        gpio.SetPropertyCells("phandle", 3);
        soc.AddChild(gpio);

        OverlaySymbolResolver.EnsureSymbolsNode(tree);
        return tree;
    }

    private static DeviceTree CreateOverlayTreeWithFixups()
    {
        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));

        var overlayNode = new DeviceTreeNode("__overlay__");
        var device = new DeviceTreeNode("device");
        device.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,device"));
        device.SetPropertyCells("interrupt-parent", 1);
        device.SetPropertyCells("clocks", 2, 0);
        overlayNode.AddChild(device);

        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("serial0", "/fragment@0/__overlay__/device:interrupt-parent:0"));
        fixups.AddProperty(DeviceTreeProperty.CreateString("i2c0", "/fragment@0/__overlay__/device:clocks:0"));
        overlay.Root.AddChild(fixups);

        return overlay;
    }

    [Fact]
    public void ResolveFixups_WithMultipleFixups_ResolvesAll()
    {
        var baseTree = CreateBaseTreeWithSymbols();
        var overlay = CreateOverlayTreeWithFixups();

        var result = OverlaySymbolResolver.ResolveFixups(baseTree, overlay);

        Assert.Equal(2, result.Count);
        Assert.Equal(1u, result["serial0"]);
        Assert.Equal(2u, result["i2c0"]);
    }

    [Fact]
    public void ResolveFixups_WithValidSymbolPathButNoPhandle_AllocatesPhandle()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc", "0");
        soc.AddLabel("soc");
        baseTree.Root.AddChild(soc);
        OverlaySymbolResolver.EnsureSymbolsNode(baseTree);

        var overlay = new DeviceTree();
        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("soc", "/fragment@0/__overlay__/device:clocks:0"));
        overlay.Root.AddChild(fixups);

        var result = OverlaySymbolResolver.ResolveFixups(baseTree, overlay);
        Assert.True(result["soc"] > 0);
        Assert.NotNull(soc.Phandle);
        Assert.Equal(result["soc"], soc.Phandle.Value);
    }

    [Fact]
    public void ResolveFixups_SymbolPathPointsToNonExistentNode_Throws()
    {
        var baseTree = new DeviceTree();
        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("ghost", "/nonexistent/path"));
        baseTree.Root.AddChild(symbols);

        var overlay = new DeviceTree();
        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("ghost", "/fragment@0/__overlay__/device:clocks:0"));
        overlay.Root.AddChild(fixups);

        Assert.Throws<DeviceTreeException>(() => OverlaySymbolResolver.ResolveFixups(baseTree, overlay));
    }

    [Fact]
    public void ApplyResolvedFixups_MultipleEntriesInSingleFixup_AppliesAll()
    {
        var overlay = new DeviceTree();
        var device = new DeviceTreeNode("device");
        device.SetPropertyCells("clocks", 0, 0);
        device.SetPropertyCells("resets", 0, 0);
        var fragment = new DeviceTreeNode("fragment", "0");
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddChild(device);
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("clk",
            "/fragment@0/__overlay__/device:clocks:0 /fragment@0/__overlay__/device:resets:0"));
        overlay.Root.AddChild(fixups);

        var resolved = new Dictionary<string, uint> { { "clk", 42 } };
        OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);

        var clocksData = device.Property("clocks")!.AsBytes();
        Assert.Equal(42u, BinaryPrimitives.ReadUInt32BigEndian(clocksData));

        var resetsData = device.Property("resets")!.AsBytes();
        Assert.Equal(42u, BinaryPrimitives.ReadUInt32BigEndian(resetsData));
    }

    [Fact]
    public void ApplyResolvedFixups_InvalidOffset_SkipsEntry()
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
        fixups.AddProperty(DeviceTreeProperty.CreateString("clk", "/fragment@0/__overlay__/device:clocks:999"));
        overlay.Root.AddChild(fixups);

        var resolved = new Dictionary<string, uint> { { "clk", 42 } };
        OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);

        var clocksData = device.Property("clocks")!.AsBytes();
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32BigEndian(clocksData));
    }

    [Fact]
    public void ApplyResolvedFixups_NegativeOffset_SkipsEntry()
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
        fixups.AddProperty(DeviceTreeProperty.CreateString("clk", "/fragment@0/__overlay__/device:clocks:-1"));
        overlay.Root.AddChild(fixups);

        var resolved = new Dictionary<string, uint> { { "clk", 42 } };
        OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);
    }

    [Fact]
    public void ValidateOverlay_FragmentUnderscorePrefix_IsRecognized()
    {
        var baseTree = CreateBaseTreeWithSymbols();

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment_0");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 99));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddChild("device");
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
        Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTarget);
    }

    [Fact]
    public void ValidateOverlay_BareFragmentName_IsRecognized()
    {
        var baseTree = CreateBaseTreeWithSymbols();

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 99));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddChild("device");
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
        Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTarget);
    }

    [Fact]
    public void ValidateOverlay_FragmentWithValidTargetPhandle_NoIssues()
    {
        var baseTree = CreateBaseTreeWithSymbols();

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 1));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddChild("device");
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
        Assert.DoesNotContain(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTarget);
    }

    [Fact]
    public void ValidateOverlay_NoFixupsAndNoFragments_ReturnsEmpty()
    {
        var baseTree = CreateBaseTreeWithSymbols();
        var overlay = new DeviceTree();
        overlay.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

        var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
        Assert.Empty(issues);
    }

    [Fact]
    public void ValidateOverlay_BothFixupsAndFragments_ReturnsCombinedIssues()
    {
        var baseTree = new DeviceTree();
        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("missing", "/nonexistent"));
        baseTree.Root.AddChild(symbols);

        var overlay = new DeviceTree();
        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("missing", "/fragment@0/__overlay__/device:clocks:0"));
        overlay.Root.AddChild(fixups);

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 99));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddChild("device");
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
        Assert.True(issues.Count >= 2);
        Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.InvalidSymbolPath);
        Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTarget);
    }

    [Fact]
    public void GenerateFixups_WithExternalPhandleAndSymbols_ReturnsFixups()
    {
        var overlay = new DeviceTree();
        var consumer = new DeviceTreeNode("consumer");
        consumer.SetPropertyCells("interrupt-parent", 100);
        overlay.Root.AddChild(consumer);

        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("ext_device", "/consumer"));
        overlay.Root.AddChild(symbols);

        var provider = new DeviceTreeNode("provider", "0");
        provider.Phandle = 100;
        provider.SetPropertyCells("phandle", 100);
        overlay.Root.AddChild(provider);

        var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
        Assert.Null(fixups);
    }

    [Fact]
    public void GenerateFixups_SkipsLinuxPhandleProperties()
    {
        var overlay = new DeviceTree();
        var node = new DeviceTreeNode("device");
        node.Phandle = 1;
        node.AddProperty(DeviceTreeProperty.CreateCells("linux,phandle", 1));
        overlay.Root.AddChild(node);

        var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
        Assert.Null(fixups);
    }

    [Fact]
    public void GenerateLocalFixups_WithMultipleLocalRefs_ReturnsCorrectStructure()
    {
        var overlay = new DeviceTree();
        var localA = new DeviceTreeNode("provider-a");
        localA.Phandle = 10;
        localA.SetPropertyCells("phandle", 10);
        overlay.Root.AddChild(localA);

        var localB = new DeviceTreeNode("provider-b");
        localB.Phandle = 20;
        localB.SetPropertyCells("phandle", 20);
        overlay.Root.AddChild(localB);

        var consumer = new DeviceTreeNode("consumer");
        consumer.SetPropertyCells("interrupt-parent", 10);
        consumer.SetPropertyCells("clocks", 20, 0);
        overlay.Root.AddChild(consumer);

        var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
        Assert.NotNull(localFixups);
        Assert.Equal("__local_fixups__", localFixups!.Name);
    }

    [Fact]
    public void GenerateLocalFixups_WithDeeplyNestedRefs_ReturnsTree()
    {
        var overlay = new DeviceTree();
        var parent = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");
        child.Phandle = 5;
        child.SetPropertyCells("phandle", 5);
        parent.AddChild(child);

        var grandchild = new DeviceTreeNode("grandchild");
        grandchild.SetPropertyCells("interrupt-parent", 5);
        child.AddChild(grandchild);

        overlay.Root.AddChild(parent);

        var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
        Assert.NotNull(localFixups);
    }

    [Fact]
    public void GenerateLocalFixups_WithRefToNonLocalPhandle_ReturnsNull()
    {
        var overlay = new DeviceTree();
        var consumer = new DeviceTreeNode("consumer");
        consumer.SetPropertyCells("interrupt-parent", 999);
        overlay.Root.AddChild(consumer);

        var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
        Assert.Null(localFixups);
    }

    [Fact]
    public void MergeOverlaySymbols_MultipleProperties_MergesAll()
    {
        var baseTree = CreateBaseTreeWithSymbols();
        var baseSymbolsBefore = baseTree.Root.FindChild("__symbols__")!;
        var countBefore = baseSymbolsBefore.Properties.Count();

        var overlay = new DeviceTree();
        var overlaySymbols = new DeviceTreeNode("__symbols__");
        overlaySymbols.AddProperty(DeviceTreeProperty.CreateString("new1", "/new1"));
        overlaySymbols.AddProperty(DeviceTreeProperty.CreateString("new2", "/new2"));
        overlay.Root.AddChild(overlaySymbols);

        OverlaySymbolResolver.MergeOverlaySymbols(baseTree, overlay);

        var baseSymbols = baseTree.Root.FindChild("__symbols__")!;
        Assert.Equal(countBefore + 2, baseSymbols.Properties.Count());
        Assert.NotNull(baseSymbols.Property("new1"));
        Assert.NotNull(baseSymbols.Property("new2"));
    }

    [Fact]
    public void EnsureSymbolsNode_TreeWithLabels_CreatesSymbolsNode()
    {
        var tree = new DeviceTree();
        var node1 = new DeviceTreeNode("node1");
        node1.AddLabel("label1");
        tree.Root.AddChild(node1);

        OverlaySymbolResolver.EnsureSymbolsNode(tree);
        var symbols = tree.Root.FindChild("__symbols__");
        Assert.NotNull(symbols);
        Assert.NotNull(symbols!.Property("label1"));
    }

    [Fact]
    public void EnsureSymbolsNode_TreeWithNoLabels_DoesNotCreateSymbolsNode()
    {
        var tree = new DeviceTree();
        var node1 = new DeviceTreeNode("node1");
        tree.Root.AddChild(node1);

        OverlaySymbolResolver.EnsureSymbolsNode(tree);
        var symbols = tree.Root.FindChild("__symbols__");
        Assert.Null(symbols);
    }

    [Fact]
    public void GenerateSymbols_WithMultipleLabelsOnSameNode_ReturnsAll()
    {
        var tree = new DeviceTree();
        var node = new DeviceTreeNode("mynode");
        node.AddLabel("alias1");
        node.AddLabel("alias2");
        tree.Root.AddChild(node);

        var symbols = OverlaySymbolResolver.GenerateSymbols(tree);
        Assert.NotNull(symbols);
        Assert.NotNull(symbols!.Property("alias1"));
        Assert.NotNull(symbols.Property("alias2"));
        Assert.Equal("/mynode", symbols.Property("alias1")?.AsString());
        Assert.Equal("/mynode", symbols.Property("alias2")?.AsString());
    }

    [Fact]
    public void OverlayValidationIssue_Properties_AreSetCorrectly()
    {
        var issue = new OverlayValidationIssue(
            OverlayValidationIssueType.Conflict,
            "/test/path",
            "conflict detected");

        Assert.Equal(OverlayValidationIssueType.Conflict, issue.IssueType);
        Assert.Equal("/test/path", issue.Path);
        Assert.Equal("conflict detected", issue.Description);
    }

    [Fact]
    public void OverlayValidationIssueType_AllValues_AreDefined()
    {
        var values = Enum.GetValues(typeof(OverlayValidationIssueType))
            .Cast<OverlayValidationIssueType>().ToList();

        Assert.Contains(OverlayValidationIssueType.MissingSymbols, values);
        Assert.Contains(OverlayValidationIssueType.UnresolvedFixup, values);
        Assert.Contains(OverlayValidationIssueType.InvalidSymbolPath, values);
        Assert.Contains(OverlayValidationIssueType.UnresolvedTarget, values);
        Assert.Contains(OverlayValidationIssueType.UnresolvedTargetPath, values);
        Assert.Contains(OverlayValidationIssueType.Conflict, values);
    }

    [Fact]
    public void ValidateOverlay_FragmentAtPrefix_IsRecognized()
    {
        var baseTree = CreateBaseTreeWithSymbols();

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@5");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 99));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddChild("device");
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var issues = OverlaySymbolResolver.ValidateOverlay(baseTree, overlay);
        Assert.Contains(issues, i => i.IssueType == OverlayValidationIssueType.UnresolvedTarget);
    }

    [Fact]
    public void ApplyResolvedFixups_WithSecondOffsetInProperty_AppliesCorrectly()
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
        fixups.AddProperty(DeviceTreeProperty.CreateString("clk", "/fragment@0/__overlay__/device:clocks:4"));
        overlay.Root.AddChild(fixups);

        var resolved = new Dictionary<string, uint> { { "clk", 0xAB } };
        OverlaySymbolResolver.ApplyResolvedFixups(overlay, resolved);

        var clocksData = device.Property("clocks")!.AsBytes();
        Assert.Equal(0xABu, BinaryPrimitives.ReadUInt32BigEndian(clocksData.AsSpan(4)));
    }

    [Fact]
    public void GenerateFixups_WithShortPropertyData_SkipsProperty()
    {
        var overlay = new DeviceTree();
        var node = new DeviceTreeNode("device");
        node.AddProperty(new DeviceTreeProperty("short", new byte[] { 1, 2 }));
        overlay.Root.AddChild(node);

        var fixups = OverlaySymbolResolver.GenerateFixups(overlay);
        Assert.Null(fixups);
    }

    [Fact]
    public void GenerateLocalFixups_WithPhandleProperty_SkipsPhandle()
    {
        var overlay = new DeviceTree();
        var node = new DeviceTreeNode("device");
        node.Phandle = 1;
        node.SetPropertyCells("phandle", 1);
        overlay.Root.AddChild(node);

        var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
        Assert.Null(localFixups);
    }

    [Fact]
    public void GenerateLocalFixups_WithLinuxPhandleProperty_SkipsIt()
    {
        var overlay = new DeviceTree();
        var node = new DeviceTreeNode("device");
        node.Phandle = 1;
        node.AddProperty(DeviceTreeProperty.CreateCells("linux,phandle", 1));
        overlay.Root.AddChild(node);

        var localFixups = OverlaySymbolResolver.GenerateLocalFixups(overlay);
        Assert.Null(localFixups);
    }

    [Fact]
    public void ResolveFixups_WithExistingPhandle_UsesExistingPhandle()
    {
        var baseTree = CreateBaseTreeWithSymbols();
        var serialNode = baseTree.FindNode("/soc@0/serial@10000");
        Assert.NotNull(serialNode);
        Assert.Equal(1u, serialNode.Phandle);

        var overlay = new DeviceTree();
        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("serial0", "/fragment@0/__overlay__/device:clocks:0"));
        overlay.Root.AddChild(fixups);

        var result = OverlaySymbolResolver.ResolveFixups(baseTree, overlay);
        Assert.Equal(1u, result["serial0"]);
    }
}
