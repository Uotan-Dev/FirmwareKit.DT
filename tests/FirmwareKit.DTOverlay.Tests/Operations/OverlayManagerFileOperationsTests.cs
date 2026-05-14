namespace FirmwareKit.DTOverlay.Tests.Operations
{
    public class OverlayManagerExtendedTests
    {
        private static DeviceTree CreateBaseTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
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
            var fragment = tree.Root.AddChild("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));
            var overlay = fragment.AddChild("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            return tree;
        }

        [Fact]
        public void LoadDtbo_FromFile_ShouldLoad()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var overlayTree = CreateOverlayTree();
                var dtboData = DtboFormat.Write(overlayTree);
                File.WriteAllBytes(tempFile, dtboData);

                var tree = CreateBaseTree();
                var manager = new DeviceTreeOverlayManager(tree);
                var applied = manager.LoadDtbo(tempFile);

                Assert.NotNull(applied);
                Assert.False(applied.IsApplied);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void LoadDtbo_FileNotFound_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            Assert.Throws<FileNotFoundException>(() => manager.LoadDtbo("/nonexistent/file.dtbo"));
        }

        [Fact]
        public void LoadDtso_FromFile_ShouldLoad()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc@0/serial@10000"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
                File.WriteAllText(tempFile, dtsoSource);

                var tree = CreateBaseTree();
                var manager = new DeviceTreeOverlayManager(tree);
                var applied = manager.LoadDtso(tempFile);

                Assert.NotNull(applied);
                Assert.False(applied.IsApplied);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void LoadDtso_FileNotFound_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            Assert.Throws<FileNotFoundException>(() => manager.LoadDtso("/nonexistent/file.dtso"));
        }

        [Fact]
        public void LoadAndApplyDtbo_ShouldLoadAndApply()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var overlayTree = CreateOverlayTree();
                var dtboData = DtboFormat.Write(overlayTree);
                File.WriteAllBytes(tempFile, dtboData);

                var tree = CreateBaseTree();
                var manager = new DeviceTreeOverlayManager(tree);
                var applied = manager.LoadAndApplyDtbo(tempFile);

                Assert.NotNull(applied);
                Assert.True(applied.IsApplied);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void LoadAndApplyDtso_ShouldLoadAndApply()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc@0/serial@10000"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
                File.WriteAllText(tempFile, dtsoSource);

                var tree = CreateBaseTree();
                var manager = new DeviceTreeOverlayManager(tree);
                var applied = manager.LoadAndApplyDtso(tempFile);

                Assert.NotNull(applied);
                Assert.True(applied.IsApplied);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void LoadAndApplyDtbo_WithCustomName_ShouldUseName()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var overlayTree = CreateOverlayTree();
                var dtboData = DtboFormat.Write(overlayTree);
                File.WriteAllBytes(tempFile, dtboData);

                var tree = CreateBaseTree();
                var manager = new DeviceTreeOverlayManager(tree);
                var applied = manager.LoadAndApplyDtbo(tempFile, "custom-name");

                Assert.Equal("custom-name", applied.Name);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void TryRevert_AppliedOverlay_ShouldReturnTrue()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test");
            manager.Apply(applied);

            var result = manager.TryRevert(applied);
            Assert.True(result);
            Assert.False(applied.IsApplied);
        }

        [Fact]
        public void TryRevert_NotAppliedOverlay_ShouldReturnFalse()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test");

            var result = manager.TryRevert(applied);
            Assert.False(result);
        }

        [Fact]
        public void Revert_OverlayWithModifications_ShouldRestoreProperties()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test");
            manager.Apply(applied);

            var serialNode = tree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serialNode);
            Assert.Equal("okay", serialNode.Property("status")?.AsString());

            manager.Revert(applied);

            var serialNodeAfter = tree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serialNodeAfter);
            Assert.Equal("disabled", serialNodeAfter.Property("status")?.AsString());
        }

        [Fact]
        public void CreateSnapshot_WithAppliedOverlay_ShouldCaptureOverlayData()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test");
            manager.Apply(applied);

            var snapshot = manager.CreateSnapshot();
            Assert.Single(snapshot.AppliedOverlayData);
            Assert.Single(snapshot.OverlayNames);
            Assert.Equal("test", snapshot.OverlayNames[0]);
        }

        [Fact]
        public void Snapshot_RestoreOverlays_WithAppliedOverlay_ShouldRestore()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test");
            manager.Apply(applied);

            var snapshot = manager.CreateSnapshot();
            var restoredOverlays = snapshot.RestoreOverlays();

            Assert.Single(restoredOverlays);
        }

        [Fact]
        public void Snapshot_SaveAndLoad_WithOverlay_ShouldRoundTrip()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");
            manager.Apply(applied);

            var snapshot = manager.CreateSnapshot();
            var tempFile = Path.GetTempFileName();
            try
            {
                snapshot.Save(tempFile);
                var loaded = DeviceTreeSnapshot.Load(tempFile);

                Assert.Equal(snapshot.BaseTreeData.Length, loaded.BaseTreeData.Length);
                Assert.Single(loaded.OverlayNames);
                Assert.Equal("test-overlay", loaded.OverlayNames[0]);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void ValidateOverlay_FragmentWithoutTarget_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            var overlayNode = new DeviceTreeNode("__overlay__");
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            Assert.Throws<OverlayValidationException>(() => manager.ValidateOverlay(overlay));
        }

        [Fact]
        public void ValidateOverlay_FragmentWithoutOverlayNode_ShouldThrow()
        {
            var tree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));
            overlay.Root.AddChild(fragment);

            Assert.Throws<OverlayValidationException>(() => manager.ValidateOverlay(overlay));
        }

        [Fact]
        public void OverlayException_WithMessage_ShouldWork()
        {
            var ex = new OverlayException("test message");
            Assert.Equal("test message", ex.Message);
        }

        [Fact]
        public void OverlayException_WithMessage_ShouldStoreMessage()
        {
            var ex = new OverlayException("test message");
            Assert.Equal("test message", ex.Message);
        }

        [Fact]
        public void OverlayException_WithMessageAndInner_ShouldPreserveInner()
        {
            var inner = new Exception("inner");
            var ex = new OverlayException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Equal(inner, ex.InnerException);
        }

        [Fact]
        public void OverlayCompilationException_WithMessage_ShouldWork()
        {
            var ex = new OverlayCompilationException("compile error");
            Assert.Equal("compile error", ex.Message);
        }

        [Fact]
        public void OverlayCompilationException_WithMessage_ShouldStoreMessage()
        {
            var ex = new OverlayCompilationException("compile error");
            Assert.Equal("compile error", ex.Message);
        }

        [Fact]
        public void OverlayCompilationException_WithMessageAndInner_ShouldPreserveInner()
        {
            var inner = new Exception("inner");
            var ex = new OverlayCompilationException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Equal(inner, ex.InnerException);
        }
    }

}
