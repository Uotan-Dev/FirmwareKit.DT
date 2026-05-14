namespace FirmwareKit.DTOverlay.Tests.Operations
{
    public class DeviceTreeOverlayManagerTests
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

        private static DeviceTree CreateOverlayTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

            var fragment = tree.Root.AddChild("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc/serial@10000"));

            var overlay = fragment.AddChild("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            return tree;
        }

        [Fact]
        public void Constructor_NullBaseTree_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new DeviceTreeOverlayManager(null!));
        }

        [Fact]
        public void Constructor_ValidBaseTree_ShouldCreateManager()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            Assert.NotNull(manager);
            Assert.Same(tree, manager.BaseTree);
        }

        [Fact]
        public void LoadDtbo_FromBytes_ShouldLoadOverlay()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);

            var applied = manager.LoadDtbo(dtboData, "test-overlay");
            Assert.NotNull(applied);
            Assert.Equal("test-overlay", applied.Name);
            Assert.False(applied.IsApplied);
        }

        [Fact]
        public void LoadDtso_FromText_ShouldLoadOverlay()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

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

            var applied = manager.LoadDtso(dtsText, "dts-overlay");
            Assert.NotNull(applied);
            Assert.Equal("dts-overlay", applied.Name);
        }

        [Fact]
        public void Apply_ValidOverlay_ShouldSucceed()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            Assert.True(applied.IsApplied);
            Assert.NotNull(applied.AppliedAt);
        }

        [Fact]
        public void Apply_NullOverlay_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            Assert.Throws<ArgumentNullException>(() => manager.Apply(null!));
        }

        [Fact]
        public void Apply_AlreadyAppliedOverlay_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);

            Assert.Throws<OverlayManagementException>(() => manager.Apply(applied));
        }

        [Fact]
        public void Revert_AppliedOverlay_ShouldRevert()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            Assert.True(applied.IsApplied);

            manager.Revert(applied);
            Assert.False(applied.IsApplied);
        }

        [Fact]
        public void Revert_NotAppliedOverlay_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            Assert.Throws<OverlayManagementException>(() => manager.Revert(applied));
        }

        [Fact]
        public void Revert_NullOverlay_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            Assert.Throws<ArgumentNullException>(() => manager.Revert(null!));
        }

        [Fact]
        public void RevertAll_ShouldRevertAllOverlays()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);

            var applied1 = manager.LoadDtbo(dtboData, "overlay1");
            var applied2 = manager.LoadDtbo(dtboData, "overlay2");

            manager.Apply(applied1);
            manager.Apply(applied2);

            manager.RevertAll();

            Assert.False(applied1.IsApplied);
            Assert.False(applied2.IsApplied);
        }

        [Fact]
        public void AppliedOverlays_ShouldReturnAppliedOnly()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);

            var applied1 = manager.LoadDtbo(dtboData, "overlay1");
            var applied2 = manager.LoadDtbo(dtboData, "overlay2");

            manager.Apply(applied1);

            Assert.Single(manager.AppliedOverlays);
            Assert.Equal("overlay1", manager.AppliedOverlays[0].Name);
        }

        [Fact]
        public void TryApply_ValidOverlay_ShouldReturnTrue()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            var result = manager.TryApply(applied);
            Assert.True(result);
            Assert.True(applied.IsApplied);
        }

        [Fact]
        public void TryApply_AlreadyApplied_ShouldReturnFalse()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            var result = manager.TryApply(applied);
            Assert.False(result);
        }

        [Fact]
        public void TryApplyOverlay_ValidOverlay_ShouldReturnSuccess()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();

            var result = manager.TryApplyOverlay(overlayTree, "test-overlay");
            Assert.True(result.Success);
            Assert.NotNull(result.AppliedOverlay);
            Assert.Equal("test-overlay", result.AppliedOverlay.Name);
        }

        [Fact]
        public void TryApplyOverlay_InvalidOverlay_ShouldReturnFailure()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var invalidOverlay = new DeviceTree();
            invalidOverlay.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "no-fragments"));

            var result = manager.TryApplyOverlay(invalidOverlay, "invalid");
            Assert.False(result.Success);
            Assert.NotNull(result.ErrorMessage);
            Assert.Equal(OverlayErrorType.ValidationError, result.ErrorType);
        }

        [Fact]
        public void Remove_AppliedOverlay_ShouldRevertAndRemove()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            manager.Remove(applied);

            Assert.False(applied.IsApplied);
            Assert.Empty(manager.AppliedOverlays);
        }

        [Fact]
        public void Remove_NullOverlay_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            Assert.Throws<ArgumentNullException>(() => manager.Remove(null!));
        }

        [Fact]
        public void Clear_ShouldRemoveAllOverlays()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "overlay1");
            manager.Apply(applied);

            manager.Clear();
            Assert.Empty(manager.AppliedOverlays);
        }

        [Fact]
        public void GetOverlay_ShouldFindByName()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");
            manager.Apply(applied);

            var found = manager.GetOverlay("test-overlay");
            Assert.NotNull(found);
            Assert.Equal("test-overlay", found.Name);
        }

        [Fact]
        public void GetOverlay_NotFound_ShouldReturnNull()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var found = manager.GetOverlay("nonexistent");
            Assert.Null(found);
        }

        [Fact]
        public void HasOverlay_ExistingOverlay_ShouldReturnTrue()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");
            manager.Apply(applied);

            Assert.True(manager.HasOverlay("test-overlay"));
        }

        [Fact]
        public void HasOverlay_NonExistingOverlay_ShouldReturnFalse()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            Assert.False(manager.HasOverlay("nonexistent"));
        }

        [Fact]
        public void CreateSnapshot_ShouldCaptureCurrentState()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var snapshot = manager.CreateSnapshot();
            Assert.NotNull(snapshot);
            Assert.True(snapshot.BaseTreeData.Length > 0);
            Assert.True(snapshot.SnapshotTime <= DateTime.UtcNow);
        }

        [Fact]
        public void ValidateOverlay_ValidOverlay_ShouldNotThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            manager.ValidateOverlay(overlayTree);
        }

        [Fact]
        public void ValidateOverlay_InvalidOverlay_NoFragments_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var invalidOverlay = new DeviceTree();
            invalidOverlay.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "no-fragments"));

            Assert.Throws<OverlayValidationException>(() => manager.ValidateOverlay(invalidOverlay));
        }

        [Fact]
        public void AppliedOverlay_Properties_ShouldBeSet()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            Assert.Equal("test-overlay", applied.Name);
            Assert.NotNull(applied.Tree);
            Assert.False(applied.IsApplied);
            Assert.Null(applied.AppliedAt);
        }

        [Fact]
        public void OverlayManagementException_ShouldStoreMessage()
        {
            var ex = new OverlayManagementException("test error");
            Assert.Equal("test error", ex.Message);
        }

        [Fact]
        public void OverlayManagementException_WithInnerException_ShouldPreserveInner()
        {
            var inner = new InvalidOperationException("inner");
            var ex = new OverlayManagementException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Equal(inner, ex.InnerException);
        }

        [Fact]
        public void OverlayValidationException_ShouldStoreMessage()
        {
            var ex = new OverlayValidationException("validation error");
            Assert.Equal("validation error", ex.Message);
        }

        [Fact]
        public void OverlayValidationException_WithInnerException_ShouldPreserveInner()
        {
            var inner = new InvalidOperationException("inner");
            var ex = new OverlayValidationException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Equal(inner, ex.InnerException);
        }

        [Fact]
        public void DeviceTreeSnapshot_RestoreBaseTree_ShouldReturnValidTree()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var snapshot = manager.CreateSnapshot();

            var restored = snapshot.RestoreBaseTree();
            Assert.NotNull(restored);
            Assert.Equal("vendor,board", restored.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void DeviceTreeSnapshot_RestoreOverlays_ShouldReturnEmptyWhenNoOverlays()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var snapshot = manager.CreateSnapshot();

            var overlays = snapshot.RestoreOverlays();
            Assert.Empty(overlays);
        }

        [Fact]
        public void DeviceTreeSnapshot_SaveAndLoad_ShouldRoundTrip()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var snapshot = manager.CreateSnapshot();

            var tempFile = Path.GetTempFileName();
            try
            {
                snapshot.Save(tempFile);
                Assert.True(File.Exists(tempFile));

                var loaded = DeviceTreeSnapshot.Load(tempFile);
                Assert.Equal(snapshot.BaseTreeData.Length, loaded.BaseTreeData.Length);
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }

        [Fact]
        public void OverlayApplyResult_Success_ShouldHaveCorrectProperties()
        {
            var result = new OverlayApplyResult
            {
                Success = true,
                ErrorType = OverlayErrorType.None
            };
            Assert.True(result.Success);
            Assert.Equal(OverlayErrorType.None, result.ErrorType);
        }

        [Fact]
        public void OverlayApplyResult_Failure_ShouldHaveErrorMessage()
        {
            var result = new OverlayApplyResult
            {
                Success = false,
                ErrorMessage = "test error",
                ErrorType = OverlayErrorType.ApplyError
            };
            Assert.False(result.Success);
            Assert.Equal("test error", result.ErrorMessage);
            Assert.Equal(OverlayErrorType.ApplyError, result.ErrorType);
        }

        [Fact]
        public void GetOverlaysByName_ShouldFindMatchingOverlays()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);

            var applied1 = manager.LoadDtbo(dtboData, "uart-overlay");
            var applied2 = manager.LoadDtbo(dtboData, "i2c-overlay");

            manager.Apply(applied1);
            manager.Apply(applied2);

            var found = manager.GetOverlaysByName("overlay").ToList();
            Assert.Equal(2, found.Count);
        }

        [Fact]
        public void Export_ShouldWriteDtbFile()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var tempFile = Path.GetTempFileName();
            try
            {
                manager.Export(tempFile);
                Assert.True(File.Exists(tempFile));
                Assert.True(new FileInfo(tempFile).Length > 0);

                var exported = DeviceTree.FromDtb(File.ReadAllBytes(tempFile));
                Assert.Equal("vendor,board", exported.Root.Property("compatible")?.AsString());
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }
    }

}
