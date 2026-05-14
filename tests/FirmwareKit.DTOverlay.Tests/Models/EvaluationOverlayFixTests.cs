namespace FirmwareKit.DTOverlay.Tests.Models;

public class EvaluationOverlayFixTests
{
    [Fact]
    public void Apply_WithSymbols_MergesSymbolsCorrectly()
    {
        var baseTree = new DeviceTree();
        var baseSymbols = new DeviceTreeNode("__symbols__");
        baseSymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/soc/uart@10000"));
        baseTree.Root.AddChild(baseSymbols);
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Base"));

        var overlay = new DeviceTree();
        var overlaySymbols = new DeviceTreeNode("__symbols__");
        overlaySymbols.AddProperty(DeviceTreeProperty.CreateString("newdev", "/soc/newdev@20000"));
        overlay.Root.AddChild(overlaySymbols);

        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("new-prop", "value"));
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var mergedSymbols = baseTree.Root.FindChild("__symbols__");
        Assert.NotNull(mergedSymbols);
        Assert.NotNull(mergedSymbols!.Property("uart0"));
        Assert.NotNull(mergedSymbols.Property("newdev"));
    }

    [Fact]
    public void Apply_WithDuplicateSymbol_OverwritesValue()
    {
        var baseTree = new DeviceTree();
        var baseSymbols = new DeviceTreeNode("__symbols__");
        baseSymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/soc/uart@10000"));
        baseTree.Root.AddChild(baseSymbols);

        var overlay = new DeviceTree();
        var overlaySymbols = new DeviceTreeNode("__symbols__");
        overlaySymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/soc/uart@99999"));
        overlay.Root.AddChild(overlaySymbols);

        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateEmpty("flag"));
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var mergedSymbols = baseTree.Root.FindChild("__symbols__");
        Assert.NotNull(mergedSymbols);
        Assert.Equal("/soc/uart@99999", mergedSymbols!.Property("uart0")?.AsString());
    }

    [Fact]
    public void Apply_TracksModifications()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Original"));

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("model", "Modified"));
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("new-prop", "added"));
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var modifications = new List<OverlayModification>();
        DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

        Assert.NotEmpty(modifications);
        Assert.Contains(modifications, m => m.Type == OverlayModificationType.PropertyModified && m.PropertyName == "model");
        Assert.Contains(modifications, m => m.Type == OverlayModificationType.PropertyAdded && m.PropertyName == "new-prop");
    }

    [Fact]
    public void Rollback_RestoresOriginalState()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Original"));

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("model", "Modified"));
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("new-prop", "added"));
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var modifications = new List<OverlayModification>();
        DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

        Assert.Equal("Modified", baseTree.Root.Property("model")?.AsString());
        Assert.NotNull(baseTree.Root.Property("new-prop"));

        OverlayRollback.Rollback(baseTree, modifications);

        Assert.Equal("Original", baseTree.Root.Property("model")?.AsString());
        Assert.Null(baseTree.Root.Property("new-prop"));
    }

    [Fact]
    public void Rollback_NullTree_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => OverlayRollback.Rollback(null!, new List<OverlayModification>()));
    }

    [Fact]
    public void Rollback_NullModifications_ThrowsArgumentNullException()
    {
        var tree = new DeviceTree();
        Assert.Throws<ArgumentNullException>(() => OverlayRollback.Rollback(tree, null!));
    }

    [Fact]
    public void Rollback_NodeAdded_RemovesNode()
    {
        var baseTree = new DeviceTree();

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        var newChild = new DeviceTreeNode("new-device");
        newChild.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,device"));
        overlayNode.AddChild(newChild);
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        var modifications = new List<OverlayModification>();
        DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

        Assert.NotNull(baseTree.Root.FindChild("new-device"));

        OverlayRollback.Rollback(baseTree, modifications);

        Assert.Null(baseTree.Root.FindChild("new-device"));
    }

    [Fact]
    public void Apply_NullBaseTree_ThrowsArgumentNullException()
    {
        var overlay = new DeviceTree();
        Assert.Throws<ArgumentNullException>(() => DeviceTreeOverlay.Apply(null!, overlay));
    }

    [Fact]
    public void Apply_NullOverlay_ThrowsArgumentNullException()
    {
        var baseTree = new DeviceTree();
        Assert.Throws<ArgumentNullException>(() => DeviceTreeOverlay.Apply(baseTree, null!));
    }

    [Fact]
    public void Apply_DirectOverlayNode_MergesToRoot()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Base"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateString("extra", "value"));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("value", baseTree.Root.Property("extra")?.AsString());
    }

    [Fact]
    public void Apply_TargetByPath_ResolvesCorrectly()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc");
        soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        baseTree.Root.AddChild(soc);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("new-soc-prop", "value"));
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("value", soc.Property("new-soc-prop")?.AsString());
    }

    [Fact]
    public void Apply_UnresolvedTarget_ThrowsDeviceTreeException()
    {
        var baseTree = new DeviceTree();

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 9999u));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("prop", "value"));
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        Assert.Throws<DeviceTreeException>(() => DeviceTreeOverlay.Apply(baseTree, overlay));
    }

    [Fact]
    public void Apply_PhandleRelocation_AdjustsPhandles()
    {
        var baseTree = new DeviceTree();
        var baseNode = new DeviceTreeNode("base-dev");
        baseNode.Phandle = 1;
        baseNode.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        baseTree.Root.AddChild(baseNode);

        var overlay = new DeviceTree();
        var overlayNode = new DeviceTreeNode("overlay-dev");
        overlayNode.Phandle = 1;
        overlayNode.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        overlay.Root.AddChild(overlayNode);

        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var fragOverlay = new DeviceTreeNode("__overlay__");
        fragOverlay.AddProperty(DeviceTreeProperty.CreateEmpty("flag"));
        fragment.AddChild(fragOverlay);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal(1u, baseNode.Phandle);
        Assert.True(overlayNode.Phandle > 1);
    }
}
