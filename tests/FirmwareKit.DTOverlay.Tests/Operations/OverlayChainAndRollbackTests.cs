namespace FirmwareKit.DTOverlay.Tests.Operations;

public class OverlayChainAndRollbackTests
{
    private static DeviceTree CreateBaseTree()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

        var soc = new DeviceTreeNode("soc", "0");
        soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
        soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

        var serial = new DeviceTreeNode("serial", "10000");
        serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
        serial.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        soc.AddChild(serial);

        tree.Root.AddChild(soc);
        return tree;
    }

    private static DeviceTree CreateOverlayTree(string targetPath, string propertyName, string propertyValue)
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = tree.Root.AddChild("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", targetPath));

        var overlay = fragment.AddChild("__overlay__");
        overlay.AddProperty(DeviceTreeProperty.CreateString(propertyName, propertyValue));

        return tree;
    }

    private static AppliedOverlay LoadAndApply(DeviceTreeOverlayManager manager, DeviceTree overlayTree, string name)
    {
        var applied = manager.LoadDtbo(overlayTree, name);
        manager.Apply(applied);
        return applied;
    }

    private static AppliedOverlay LoadOnly(DeviceTreeOverlayManager manager, DeviceTree overlayTree, string name)
    {
        return manager.LoadDtbo(overlayTree, name);
    }

    [Fact]
    public void ApplyChain_MultipleOverlays_ShouldApplyInOrder()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var results = manager.ApplyChain(new[] { overlay1, overlay2 }, new[] { "ov1", "ov2" });

        Assert.Equal(2, results.Count);
        Assert.Equal("ov1", results[0].Name);
        Assert.Equal("ov2", results[1].Name);
        Assert.True(results[0].IsApplied);
        Assert.True(results[1].IsApplied);

        var serial = baseTree.FindNode("/soc/serial@10000");
        Assert.NotNull(serial);
        Assert.Equal("okay", serial.Property("status")!.AsString());
        Assert.Equal("main-uart", serial.Property("label")!.AsString());
    }

    [Fact]
    public void ApplyChain_NullOverlays_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        Assert.Throws<ArgumentNullException>(() => manager.ApplyChain(null!));
    }

    [Fact]
    public void ApplyChain_WithCustomNames_ShouldUseNames()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");

        var results = manager.ApplyChain(new[] { overlay1 }, new[] { "custom-name" });

        Assert.Single(results);
        Assert.Equal("custom-name", results[0].Name);
    }

    [Fact]
    public void RevertTo_ShouldRevertOverlaysUpToTarget()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");

        Assert.True(applied1.IsApplied);
        Assert.True(applied2.IsApplied);

        manager.RevertTo(applied1);

        Assert.False(applied1.IsApplied);
        Assert.False(applied2.IsApplied);
    }

    [Fact]
    public void RevertTo_NullOverlay_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        Assert.Throws<ArgumentNullException>(() => manager.RevertTo(null!));
    }

    [Fact]
    public void RevertTo_NotManagedOverlay_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var otherTree = CreateBaseTree();
        var fakeOverlay = new AppliedOverlay { Name = "fake", Tree = otherTree, IsApplied = true };

        Assert.Throws<OverlayManagementException>(() => manager.RevertTo(fakeOverlay));
    }

    [Fact]
    public void PartialRollback_MiddleOverlay_ShouldRevertAndReapply()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");
        var overlay3 = CreateOverlayTree("/soc/serial@10000", "bootargs", "console=ttyS0");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");
        var applied3 = LoadAndApply(manager, overlay3, "ov3");

        var result = manager.PartialRollback(applied2, reapplyDependents: true);

        Assert.True(result.Success);
        Assert.False(applied2.IsApplied);
        Assert.True(applied1.IsApplied);
        Assert.True(applied3.IsApplied);
    }

    [Fact]
    public void PartialRollback_WithoutReapplyDependents_ShouldNotReapply()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");
        var overlay3 = CreateOverlayTree("/soc/serial@10000", "bootargs", "console=ttyS0");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");
        var applied3 = LoadAndApply(manager, overlay3, "ov3");

        var result = manager.PartialRollback(applied2, reapplyDependents: false);

        Assert.True(result.Success);
        Assert.False(applied2.IsApplied);
        Assert.False(applied3.IsApplied);
        Assert.True(applied1.IsApplied);
    }

    [Fact]
    public void PartialRollback_NullOverlay_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        Assert.Throws<ArgumentNullException>(() => manager.PartialRollback(null!));
    }

    [Fact]
    public void PartialRollback_NotManagedOverlay_ShouldReturnFailure()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var fakeOverlay = new AppliedOverlay { Name = "fake", Tree = CreateBaseTree(), IsApplied = true };
        var result = manager.PartialRollback(fakeOverlay);

        Assert.False(result.Success);
        Assert.Contains("not managed", result.ErrorMessage);
    }

    [Fact]
    public void PartialRollback_NotAppliedOverlay_ShouldReturnFailure()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = LoadOnly(manager, overlay, "ov1");

        var result = manager.PartialRollback(applied);

        Assert.False(result.Success);
        Assert.Contains("not managed", result.ErrorMessage);
    }

    [Fact]
    public void PartialRollback_RevertedOverlay_ShouldReturnNotAppliedFailure()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = LoadAndApply(manager, overlay, "ov1");
        manager.Revert(applied);

        var result = manager.PartialRollback(applied);

        Assert.False(result.Success);
        Assert.Contains("not currently applied", result.ErrorMessage);
    }

    [Fact]
    public void GetDependents_ShouldReturnOverlaysAppliedAfterTarget()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");
        var overlay3 = CreateOverlayTree("/soc/serial@10000", "bootargs", "console=ttyS0");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");
        var applied3 = LoadAndApply(manager, overlay3, "ov3");

        var dependents = manager.GetDependents(applied1);

        Assert.Equal(2, dependents.Count);
        Assert.Contains(dependents, d => d.Name == "ov2");
        Assert.Contains(dependents, d => d.Name == "ov3");
    }

    [Fact]
    public void GetDependents_LastOverlay_ShouldReturnEmpty()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied1 = LoadAndApply(manager, overlay1, "ov1");

        var dependents = manager.GetDependents(applied1);
        Assert.Empty(dependents);
    }

    [Fact]
    public void GetDependents_NullOverlay_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        Assert.Throws<ArgumentNullException>(() => manager.GetDependents(null!));
    }

    [Fact]
    public void GetDependents_NotManagedOverlay_ShouldReturnEmpty()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var fakeOverlay = new AppliedOverlay { Name = "fake", Tree = CreateBaseTree(), IsApplied = true };
        var dependents = manager.GetDependents(fakeOverlay);

        Assert.Empty(dependents);
    }

    [Fact]
    public void GetApplicationIndex_ShouldReturnCorrectIndex()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");

        Assert.Equal(0, manager.GetApplicationIndex(applied1));
        Assert.Equal(1, manager.GetApplicationIndex(applied2));
    }

    [Fact]
    public void GetApplicationIndex_NullOverlay_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        Assert.Throws<ArgumentNullException>(() => manager.GetApplicationIndex(null!));
    }

    [Fact]
    public void GetApplicationIndex_NotManagedOverlay_ShouldReturnMinusOne()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var fakeOverlay = new AppliedOverlay { Name = "fake", Tree = CreateBaseTree() };
        Assert.Equal(-1, manager.GetApplicationIndex(fakeOverlay));
    }

    [Fact]
    public void PartialRollback_FirstOverlay_WithDependents_ShouldWork()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");

        var result = manager.PartialRollback(applied1, reapplyDependents: true);

        Assert.True(result.Success);
        Assert.False(applied1.IsApplied);
        Assert.True(applied2.IsApplied);
        Assert.Single(result.DependentOverlays);
        Assert.Single(result.ReappliedDependents);
    }

    [Fact]
    public void ApplyChain_EmptySequence_ShouldReturnEmptyList()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var results = manager.ApplyChain(Array.Empty<DeviceTree>());

        Assert.Empty(results);
    }

    [Fact]
    public void RevertTo_OnlyTargetOverlay_ShouldRevertOnlyThatOne()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied1 = LoadAndApply(manager, overlay1, "ov1");

        manager.RevertTo(applied1);

        Assert.False(applied1.IsApplied);
    }
}
