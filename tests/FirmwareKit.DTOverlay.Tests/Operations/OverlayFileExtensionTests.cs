namespace FirmwareKit.DTOverlay.Tests.Operations
{
    public class OverlayExtensionsTests
    {
        private static DeviceTree CreateSampleOverlay()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc/serial@10000"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);
            return tree;
        }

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

        [Fact]
        public void ToDtbo_NullTree_Throws()
        {
            DeviceTree tree = null!;
            Assert.Throws<ArgumentNullException>(() => tree.ToDtbo());
        }

        [Fact]
        public void ToDtso_NullTree_Throws()
        {
            DeviceTree tree = null!;
            Assert.Throws<ArgumentNullException>(() => tree.ToDtso());
        }

        [Fact]
        public void SaveDtboFile_NullTree_Throws()
        {
            DeviceTree tree = null!;
            Assert.Throws<ArgumentNullException>(() => tree.SaveDtboFile("test.dtbo"));
        }

        [Fact]
        public void SaveDtsoFile_NullTree_Throws()
        {
            DeviceTree tree = null!;
            Assert.Throws<ArgumentNullException>(() => tree.SaveDtsoFile("test.dtso"));
        }

        [Fact]
        public void FromDtbo_ByteArray_ShouldParse()
        {
            var tree = CreateSampleOverlay();
            var data = tree.ToDtbo();
            var parsed = DeviceTreeOverlayExtensions.FromDtbo(data);
            Assert.NotNull(parsed);
        }

        [Fact]
        public void FromDtso_ShouldCompileAndReturnTree()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/test"";
            __overlay__ {
                my-property = ""test-value"";
            };
        };
    };
    ";
            var tree = DeviceTreeOverlayExtensions.FromDtso(dtsoSource);
            Assert.NotNull(tree);
        }

        [Fact]
        public void LoadDtboFile_ShouldLoadDtboFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSampleOverlay();
                var data = DtboFormat.Write(tree);
                File.WriteAllBytes(tempFile, data);

                var loaded = DeviceTreeOverlayExtensions.LoadDtboFile(tempFile);
                Assert.NotNull(loaded);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void LoadDtsoFile_ShouldLoadAndCompileDtsoFile()
        {
            var dtsoFile = Path.GetTempFileName();
            try
            {
                var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                new-property = ""value"";
            };
        };
    };
    ";
                File.WriteAllText(dtsoFile, dtsoSource);
                var tree = DeviceTreeOverlayExtensions.LoadDtsoFile(dtsoFile);
                Assert.NotNull(tree);
            }
            finally
            {
                if (File.Exists(dtsoFile)) File.Delete(dtsoFile);
            }
        }

        [Fact]
        public async Task LoadDtboFileAsync_ShouldLoadDtboFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSampleOverlay();
                var data = DtboFormat.Write(tree);
                File.WriteAllBytes(tempFile, data);

                var loaded = await DeviceTreeOverlayExtensions.LoadDtboFileAsync(tempFile, TestContext.Current.CancellationToken);
                Assert.NotNull(loaded);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public async Task LoadDtsoFileAsync_ShouldLoadAndCompileDtsoFile()
        {
            var dtsoFile = Path.GetTempFileName();
            try
            {
                var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                new-property = ""value"";
            };
        };
    };
    ";
                File.WriteAllText(dtsoFile, dtsoSource);
                var tree = await DeviceTreeOverlayExtensions.LoadDtsoFileAsync(dtsoFile, TestContext.Current.CancellationToken);
                Assert.NotNull(tree);
            }
            finally
            {
                if (File.Exists(dtsoFile)) File.Delete(dtsoFile);
            }
        }

        [Fact]
        public async Task SaveDtboFileAsync_ShouldSaveDtboFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSampleOverlay();
                await tree.SaveDtboFileAsync(tempFile, TestContext.Current.CancellationToken);

                Assert.True(File.Exists(tempFile));
                var data = File.ReadAllBytes(tempFile);
                Assert.NotEmpty(data);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public async Task SaveDtsoFileAsync_ShouldSaveDtsoFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSampleOverlay();
                await tree.SaveDtsoFileAsync(tempFile, TestContext.Current.CancellationToken);

                Assert.True(File.Exists(tempFile));
                var text = File.ReadAllText(tempFile);
                Assert.Contains("/dts-v1/", text);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void SaveDtboFile_ShouldSaveDtboFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSampleOverlay();
                tree.SaveDtboFile(tempFile);

                Assert.True(File.Exists(tempFile));
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void SaveDtsoFile_ShouldSaveDtsoFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSampleOverlay();
                tree.SaveDtsoFile(tempFile);

                Assert.True(File.Exists(tempFile));
                var text = File.ReadAllText(tempFile);
                Assert.Contains("/dts-v1/", text);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void ApplyOverlayIfValid_ValidOverlay_AppliesOverlay()
        {
            var baseTree = CreateBaseTree();
            var overlay = CreateSampleOverlay();

            var result = baseTree.ApplyOverlayIfValid(overlay);
            Assert.Same(baseTree, result);
        }

        [Fact]
        public void ApplyOverlayIfValid_InvalidOverlay_ReturnsSameTree()
        {
            var baseTree = CreateBaseTree();
            var invalidOverlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/nonexistent"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            invalidOverlay.Root.AddChild(fragment);

            var result = baseTree.ApplyOverlayIfValid(invalidOverlay);
            Assert.Same(baseTree, result);
        }

        [Fact]
        public void TryApplyOverlay_ValidOverlay_ReturnsTrue()
        {
            var baseTree = CreateBaseTree();
            var overlay = CreateSampleOverlay();

            var success = baseTree.TryApplyOverlay(overlay, out var error);
            Assert.True(success);
            Assert.Null(error);
        }

        [Fact]
        public void TryApplyOverlay_InvalidOverlay_ReturnsFalse()
        {
            var baseTree = CreateBaseTree();
            var invalidOverlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/nonexistent"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            invalidOverlay.Root.AddChild(fragment);

            var success = baseTree.TryApplyOverlay(invalidOverlay, out var error);
            Assert.False(success);
            Assert.NotNull(error);
        }

        [Fact]
        public void ApplyOverlaysSequentially_AppliesAllOverlays()
        {
            var baseTree = CreateBaseTree();

            var overlay1 = new DeviceTree();
            var fragment1 = new DeviceTreeNode("fragment", "0");
            fragment1.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));
            var overlayNode1 = new DeviceTreeNode("__overlay__");
            overlayNode1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment1.AddChild(overlayNode1);
            overlay1.Root.AddChild(fragment1);

            var overlay2 = new DeviceTree();
            var fragment2 = new DeviceTreeNode("fragment", "0");
            fragment2.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));
            var overlayNode2 = new DeviceTreeNode("__overlay__");
            overlayNode2.AddProperty(DeviceTreeProperty.CreateString("label", "updated"));
            fragment2.AddChild(overlayNode2);
            overlay2.Root.AddChild(fragment2);

            var result = baseTree.ApplyOverlaysSequentially(overlay1, overlay2);
            Assert.Same(baseTree, result);
        }

        [Fact]
        public void ApplyOverlayWithTracking_ReturnsModifications()
        {
            var baseTree = CreateBaseTree();
            var overlay = CreateSampleOverlay();

            var modifications = baseTree.ApplyOverlayWithTracking(overlay);
            Assert.NotEmpty(modifications);
        }
    }

}
