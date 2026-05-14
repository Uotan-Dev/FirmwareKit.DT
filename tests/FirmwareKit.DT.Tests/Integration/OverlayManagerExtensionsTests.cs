namespace FirmwareKit.DT.Tests.Integration;

public class OverlayManagerExtensionsTests
{
    [Fact]
    public void FromFile_CreatesManagerFromDtbFile()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
        tree.Version = 17;

        var tempDir = Path.Combine(Path.GetTempPath(), "dtree_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var dtbPath = Path.Combine(tempDir, "base.dtb");
            tree.SaveDtbFile(dtbPath);

            var manager = DeviceTreeOverlayManagerExtensions.FromFile(dtbPath);
            Assert.NotNull(manager);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void FromFile_WithOverlayDirectory()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
        tree.Version = 17;

        var tempDir = Path.Combine(Path.GetTempPath(), "dtree_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var dtbPath = Path.Combine(tempDir, "base.dtb");
            tree.SaveDtbFile(dtbPath);

            var overlayDir = Path.Combine(tempDir, "overlays");
            Directory.CreateDirectory(overlayDir);

            var manager = DeviceTreeOverlayManagerExtensions.FromFile(dtbPath, overlayDir);
            Assert.NotNull(manager);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void ApplyOverlaySequence_AppliesDtboAndDtso()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
        tree.Version = 17;

        var manager = new DeviceTreeOverlayManager(tree);

        var tempDir = Path.Combine(Path.GetTempPath(), "dtree_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var overlay = new DeviceTree();
            var fragment = overlay.Root.AddChild("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
            var overlayContent = fragment.AddChild("__overlay__");
            overlayContent.AddProperty(DeviceTreeProperty.CreateString("extra", "data"));

            var dtboPath = Path.Combine(tempDir, "overlay.dtbo");
            overlay.SaveDtboFile(dtboPath);

            var dtsoPath = Path.Combine(tempDir, "overlay.dtso");
            overlay.SaveDtsoFile(dtsoPath);

            DeviceTreeOverlayManagerExtensions.ApplyOverlaySequence(manager, new[] { dtboPath });
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }
}
