namespace FirmwareKit.DTOverlay.Tests.Operations
{
    public class OverlayManagerExtensionsTests
    {
        private static DeviceTree CreateBaseTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            tree.Root.AddChild(soc);
            return tree;
        }

        [Fact]
        public void FromFile_ShouldCreateManagerFromDtbFile()
        {
            var baseTree = CreateBaseTree();
            var dtbData = DtbFormat.Write(baseTree);
            var tempFile = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(tempFile, dtbData);

                var manager = DeviceTreeOverlayManagerExtensions.FromFile(tempFile);
                Assert.NotNull(manager);
                Assert.NotNull(manager.BaseTree);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void FromFile_WithOverlayDirectory_ShouldApplyDtboFiles()
        {
            var baseTree = CreateBaseTree();
            var dtbData = DtbFormat.Write(baseTree);
            var baseFile = Path.GetTempFileName();
            var overlayDir = Path.Combine(Path.GetTempPath(), "overlays_" + Guid.NewGuid());
            try
            {
                File.WriteAllBytes(baseFile, dtbData);
                Directory.CreateDirectory(overlayDir);

                var overlayTree = new DeviceTree();
                var fragment = new DeviceTreeNode("fragment", "0");
                fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));
                var overlayNode = new DeviceTreeNode("__overlay__");
                overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
                fragment.AddChild(overlayNode);
                overlayTree.Root.AddChild(fragment);

                var dtboData = DtboFormat.Write(overlayTree);
                File.WriteAllBytes(Path.Combine(overlayDir, "test.dtbo"), dtboData);

                var manager = DeviceTreeOverlayManagerExtensions.FromFile(baseFile, overlayDir);
                Assert.NotNull(manager);
            }
            finally
            {
                if (File.Exists(baseFile)) File.Delete(baseFile);
                if (Directory.Exists(overlayDir)) Directory.Delete(overlayDir, true);
            }
        }

        [Fact]
        public void ApplyOverlaySequence_WithDtboFiles_ShouldApply()
        {
            var baseTree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(baseTree);

            var tempDir = Path.Combine(Path.GetTempPath(), "overlay_seq_" + Guid.NewGuid());
            Directory.CreateDirectory(tempDir);
            try
            {
                var overlayTree = new DeviceTree();
                var fragment = new DeviceTreeNode("fragment", "0");
                fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));
                var overlayNode = new DeviceTreeNode("__overlay__");
                overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
                fragment.AddChild(overlayNode);
                overlayTree.Root.AddChild(fragment);

                var dtboData = DtboFormat.Write(overlayTree);
                var dtboFile = Path.Combine(tempDir, "test.dtbo");
                File.WriteAllBytes(dtboFile, dtboData);

                var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc@0"";
            __overlay__ {
                label = ""test"";
            };
        };
    };
    ";
                var dtsoFile = Path.Combine(tempDir, "test.dtso");
                File.WriteAllText(dtsoFile, dtsoSource);

                manager.ApplyOverlaySequence(new[] { dtboFile, dtsoFile });
                Assert.Equal(2, manager.AppliedOverlays.Count);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }

}
