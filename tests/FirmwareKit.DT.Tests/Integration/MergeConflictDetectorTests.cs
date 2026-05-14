namespace FirmwareKit.DT.Tests.Integration;

public class MergeConflictDetectorTests
{
    [Fact]
    public void DetectConflicts_NoConflicts_ReturnsEmpty()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "base"));

        var overlay = new DeviceTree();
        var fragment = overlay.Root.AddChild("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/nonexistent"));
        var overlayContent = fragment.AddChild("__overlay__");
        overlayContent.AddProperty(DeviceTreeProperty.CreateString("new-prop", "value"));

        var detector = new MergeConflictDetector();
        var conflicts = detector.DetectConflicts(baseTree, overlay);
        Assert.Empty(conflicts);
    }
}
