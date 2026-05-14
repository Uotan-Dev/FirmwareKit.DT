namespace FirmwareKit.DTOverlay.Tests.Operations;

public class DeviceTreeOverlayManagerExtendedTests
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

        var i2c = new DeviceTreeNode("i2c", "20000");
        i2c.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,i2c"));
        i2c.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        soc.AddChild(i2c);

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

    [Fact]
    public void RevertTo_NotAppliedOverlay_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied1 = LoadAndApply(manager, overlay1, "ov1");

        manager.Revert(applied1);

        Assert.Throws<OverlayManagementException>(() => manager.RevertTo(applied1));
    }

    [Fact]
    public void RevertTo_MiddleOverlay_ShouldRevertFromEndToTarget()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");
        var overlay3 = CreateOverlayTree("/soc/i2c@20000", "status", "okay");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");
        var applied3 = LoadAndApply(manager, overlay3, "ov3");

        manager.RevertTo(applied2);

        Assert.True(applied1.IsApplied);
        Assert.False(applied2.IsApplied);
        Assert.False(applied3.IsApplied);
    }

    [Fact]
    public void TryRevert_AppliedOverlay_ShouldReturnTrue()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = LoadAndApply(manager, overlay, "ov1");

        var result = manager.TryRevert(applied);
        Assert.True(result);
        Assert.False(applied.IsApplied);
    }

    [Fact]
    public void TryRevert_NotAppliedOverlay_ShouldReturnFalse()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = manager.LoadDtbo(overlay, "ov1");

        var result = manager.TryRevert(applied);
        Assert.False(result);
    }

    [Fact]
    public void LoadDtbo_FromNonExistentFile_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        Assert.Throws<FileNotFoundException>(() => manager.LoadDtbo("/nonexistent/file.dtbo"));
    }

    [Fact]
    public void LoadDtso_FromNonExistentFile_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        Assert.Throws<FileNotFoundException>(() => manager.LoadDtso("/nonexistent/file.dtso"));
    }

    [Fact]
    public void LoadDtso_FromText_WithCustomName_ShouldSetName()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var dtsText = @"/dts-v1/;
/ {
    compatible = ""vendor,board"";
    fragment@0 {
        target-path = ""/soc/serial@10000"";
        __overlay__ {
            status = ""okay"";
        };
    };
};";

        var applied = manager.LoadDtso(dtsText, "custom-dtso-name");
        Assert.Equal("custom-dtso-name", applied.Name);
    }

    [Fact]
    public void LoadDtbo_FromBytes_WithoutName_ShouldAutoName()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlayTree = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var dtboData = DtboFormat.Write(overlayTree);

        var applied = manager.LoadDtbo(dtboData);
        Assert.NotNull(applied.Name);
        Assert.NotEmpty(applied.Name);
    }

    [Fact]
    public void LoadAndApplyDtbo_FromFile_WithCustomName_ShouldSetName()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlayTree = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var dtboData = DtboFormat.Write(overlayTree);

        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(tempFile, dtboData);
            var applied = manager.LoadAndApplyDtbo(tempFile, "custom-name");
            Assert.Equal("custom-name", applied.Name);
            Assert.True(applied.IsApplied);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void LoadAndApplyDtso_FromFile_WithCustomName_ShouldSetName()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var dtsText = @"/dts-v1/;
/ {
    compatible = ""vendor,board"";
    fragment@0 {
        target-path = ""/soc/serial@10000"";
        __overlay__ {
            status = ""okay"";
        };
    };
};";

        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, dtsText);
            var applied = manager.LoadAndApplyDtso(tempFile, "custom-dtso");
            Assert.Equal("custom-dtso", applied.Name);
            Assert.True(applied.IsApplied);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void ApplyChain_WithFewerNamesThanOverlays_ShouldAutoName()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var results = manager.ApplyChain(new[] { overlay1, overlay2 }, new[] { "named" });

        Assert.Equal(2, results.Count);
        Assert.Equal("named", results[0].Name);
        Assert.NotEqual("named", results[1].Name);
    }

    [Fact]
    public void ApplyChain_WithNoNames_ShouldAutoNameAll()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var results = manager.ApplyChain(new[] { overlay1 });

        Assert.Single(results);
        Assert.NotEmpty(results[0].Name);
    }

    [Fact]
    public void GetDependents_WithRevertedOverlay_ReturnsOnlyApplied()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");
        var overlay3 = CreateOverlayTree("/soc/i2c@20000", "status", "okay");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");
        var applied3 = LoadAndApply(manager, overlay3, "ov3");

        manager.Revert(applied2);

        var dependents = manager.GetDependents(applied1);
        Assert.Single(dependents);
        Assert.Equal("ov3", dependents[0].Name);
    }

    [Fact]
    public void GetApplicationIndex_AfterRemove_ShouldReturnMinusOne()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied1 = LoadAndApply(manager, overlay1, "ov1");

        Assert.Equal(0, manager.GetApplicationIndex(applied1));
        manager.Remove(applied1);
        Assert.Equal(-1, manager.GetApplicationIndex(applied1));
    }

    [Fact]
    public void Revert_OverlayWithNoModifications_Throws()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = new AppliedOverlay
        {
            Name = "fake",
            Tree = CreateOverlayTree("/soc/serial@10000", "status", "okay"),
            IsApplied = true,
            Modifications = new List<OverlayModification>()
        };

        Assert.Throws<OverlayManagementException>(() => manager.Revert(overlay));
    }

    [Fact]
    public void Revert_OverlayWithNullModifications_Throws()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = new AppliedOverlay
        {
            Name = "fake",
            Tree = CreateOverlayTree("/soc/serial@10000", "status", "okay"),
            IsApplied = true,
            Modifications = null
        };

        Assert.Throws<OverlayManagementException>(() => manager.Revert(overlay));
    }

    [Fact]
    public void ValidateOverlay_FragmentWithoutTarget_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment", "0");
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        overlay.Root.AddChild(fragment);

        Assert.Throws<OverlayValidationException>(() => manager.ValidateOverlay(overlay));
    }

    [Fact]
    public void ValidateOverlay_FragmentWithoutOverlayNode_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        overlay.Root.AddChild(fragment);

        Assert.Throws<OverlayValidationException>(() => manager.ValidateOverlay(overlay));
    }

    [Fact]
    public void ValidateOverlay_WithFixupsNode_ShouldPass()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = new DeviceTree();
        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("test", "/path:prop:0"));
        overlay.Root.AddChild(fixups);

        manager.ValidateOverlay(overlay);
    }

    [Fact]
    public void ValidateOverlay_WithLocalFixupsNode_ShouldPass()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = new DeviceTree();
        var localFixups = new DeviceTreeNode("__local_fixups__");
        overlay.Root.AddChild(localFixups);

        manager.ValidateOverlay(overlay);
    }

    [Fact]
    public void ValidateOverlay_WithOverlayNode_ShouldPass()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = new DeviceTree();
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlay.Root.AddChild(overlayNode);

        manager.ValidateOverlay(overlay);
    }

    [Fact]
    public void TryApplyOverlay_WithValidationError_ReturnsValidationErrorType()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var invalidOverlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment", "0");
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        invalidOverlay.Root.AddChild(fragment);

        var result = manager.TryApplyOverlay(invalidOverlay, "invalid");
        Assert.False(result.Success);
        Assert.Equal(OverlayErrorType.ValidationError, result.ErrorType);
    }

    [Fact]
    public void TryApplyOverlay_WithCustomName_SetsName()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlayTree = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var result = manager.TryApplyOverlay(overlayTree, "my-overlay");

        Assert.True(result.Success);
        Assert.Equal("my-overlay", result.AppliedOverlay?.Name);
    }

    [Fact]
    public void TryApplyOverlay_WithoutName_AutoNames()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlayTree = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var result = manager.TryApplyOverlay(overlayTree);

        Assert.True(result.Success);
        Assert.NotEmpty(result.AppliedOverlay!.Name);
    }

    [Fact]
    public void PartialRollback_LastOverlay_NoDependents_ShouldSucceed()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied1 = LoadAndApply(manager, overlay1, "ov1");

        var result = manager.PartialRollback(applied1);
        Assert.True(result.Success);
        Assert.False(applied1.IsApplied);
        Assert.Empty(result.DependentOverlays);
        Assert.Empty(result.RevertedDependents);
        Assert.Empty(result.ReappliedDependents);
    }

    [Fact]
    public void PartialRollback_ResultProperties_AreCorrect()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");

        var result = manager.PartialRollback(applied1, reapplyDependents: true);

        Assert.True(result.Success);
        Assert.Same(applied1, result.TargetOverlay);
        Assert.Single(result.DependentOverlays);
        Assert.Single(result.RevertedDependents);
        Assert.Single(result.ReappliedDependents);
        Assert.Empty(result.ReapplyErrors);
    }

    [Fact]
    public void Remove_NotAppliedOverlay_ShouldJustRemove()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = manager.LoadDtbo(overlay, "ov1");

        manager.Remove(applied);
        Assert.Empty(manager.AppliedOverlays);
    }

    [Fact]
    public void RevertAll_WithMixedAppliedState_ShouldRevertOnlyApplied()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var applied1 = LoadAndApply(manager, overlay1, "ov1");
        var applied2 = LoadAndApply(manager, overlay2, "ov2");

        manager.Revert(applied1);
        Assert.False(applied1.IsApplied);
        Assert.True(applied2.IsApplied);

        manager.RevertAll();
        Assert.False(applied2.IsApplied);
    }

    [Fact]
    public void GetOverlaysByName_CaseInsensitive_ShouldMatch()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var dtboData = DtboFormat.Write(overlay);

        var applied = manager.LoadDtbo(dtboData, "UART-Overlay");
        manager.Apply(applied);

        var found = manager.GetOverlaysByName("uart").ToList();
        Assert.Single(found);
    }

    [Fact]
    public void GetOverlaysByName_NoMatch_ShouldReturnEmpty()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var dtboData = DtboFormat.Write(overlay);

        var applied = manager.LoadDtbo(dtboData, "test-overlay");
        manager.Apply(applied);

        var found = manager.GetOverlaysByName("nonexistent").ToList();
        Assert.Empty(found);
    }

    [Fact]
    public void CreateSnapshot_WithAppliedOverlay_CapturesOverlayData()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = LoadAndApply(manager, overlay, "test-overlay");

        var snapshot = manager.CreateSnapshot();
        Assert.Single(snapshot.AppliedOverlayData);
        Assert.Single(snapshot.OverlayNames);
        Assert.Equal("test-overlay", snapshot.OverlayNames[0]);
    }

    [Fact]
    public void CreateSnapshot_WithMultipleOverlays_CapturesAll()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/i2c@20000", "status", "okay");

        LoadAndApply(manager, overlay1, "ov1");
        LoadAndApply(manager, overlay2, "ov2");

        var snapshot = manager.CreateSnapshot();
        Assert.Equal(2, snapshot.AppliedOverlayData.Count);
        Assert.Equal(2, snapshot.OverlayNames.Count);
    }

    [Fact]
    public void LoadDtbo_FromTree_WithInvalidOverlay_ShouldThrow()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var invalidOverlay = new DeviceTree();
        invalidOverlay.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "no-fragments"));

        Assert.Throws<OverlayValidationException>(() => manager.LoadDtbo(invalidOverlay, "invalid"));
    }

    [Fact]
    public void BaseTree_Property_ReturnsOriginalTree()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        Assert.Same(baseTree, manager.BaseTree);
    }

    [Fact]
    public void AppliedOverlays_AfterApplyAndRevert_StillInList()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = LoadAndApply(manager, overlay, "ov1");

        manager.Revert(applied);
        Assert.Single(manager.AppliedOverlays);
        Assert.False(manager.AppliedOverlays[0].IsApplied);
    }
}
