namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeSnapshotTests
{
    [Fact]
    public void Snapshot_CapturesTreeState()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "original"));
        tree.Version = 17;

        var dtb = tree.ToDtb();
        var snapshot = new DeviceTreeSnapshot
        {
            BaseTreeData = dtb,
            SnapshotTime = DateTime.UtcNow
        };

        var restored = snapshot.RestoreBaseTree();
        Assert.Equal("original", restored.Root.Property("model")?.AsString());
    }

    [Fact]
    public void Snapshot_WithOverlayData()
    {
        var snapshot = new DeviceTreeSnapshot
        {
            BaseTreeData = Array.Empty<byte>(),
            OverlayNames = new List<string> { "overlay1" },
            SnapshotTime = DateTime.UtcNow
        };

        Assert.Single(snapshot.OverlayNames);
        Assert.Equal("overlay1", snapshot.OverlayNames[0]);
    }
}
