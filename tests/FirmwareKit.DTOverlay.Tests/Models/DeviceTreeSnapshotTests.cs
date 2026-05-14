namespace FirmwareKit.DTOverlay.Tests.Models;

public class DeviceTreeSnapshotTests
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

    [Fact]
    public void DeviceTreeSnapshot_DefaultProperties_HaveDefaults()
    {
        var snapshot = new DeviceTreeSnapshot();
        Assert.Empty(snapshot.BaseTreeData);
        Assert.Empty(snapshot.AppliedOverlayData);
        Assert.Empty(snapshot.OverlayNames);
        Assert.Equal(default, snapshot.SnapshotTime);
    }

    [Fact]
    public void DeviceTreeSnapshot_RestoreBaseTree_ReturnsValidTree()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);
        var snapshot = manager.CreateSnapshot();

        var restored = snapshot.RestoreBaseTree();
        Assert.NotNull(restored);
        Assert.Equal("vendor,board", restored.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void DeviceTreeSnapshot_RestoreBaseTree_PreservesNodeStructure()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);
        var snapshot = manager.CreateSnapshot();

        var restored = snapshot.RestoreBaseTree();
        var soc = restored.FindNode("/soc@0");
        Assert.NotNull(soc);
        var serial = restored.FindNode("/soc@0/serial@10000");
        Assert.NotNull(serial);
        Assert.Equal("disabled", serial.Property("status")?.AsString());
    }

    [Fact]
    public void DeviceTreeSnapshot_RestoreOverlays_WithNoOverlays_ReturnsEmpty()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);
        var snapshot = manager.CreateSnapshot();

        var overlays = snapshot.RestoreOverlays();
        Assert.Empty(overlays);
    }

    [Fact]
    public void DeviceTreeSnapshot_RestoreOverlays_WithOverlays_ReturnsOverlayTrees()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied1 = manager.LoadDtbo(overlay1, "ov1");
        manager.Apply(applied1);

        var snapshot = manager.CreateSnapshot();
        var overlays = snapshot.RestoreOverlays();

        Assert.Single(overlays);
    }

    [Fact]
    public void DeviceTreeSnapshot_RestoreOverlays_WithMultipleOverlays_ReturnsAll()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var applied1 = manager.LoadDtbo(overlay1, "ov1");
        var applied2 = manager.LoadDtbo(overlay2, "ov2");
        manager.Apply(applied1);
        manager.Apply(applied2);

        var snapshot = manager.CreateSnapshot();
        var overlays = snapshot.RestoreOverlays();

        Assert.Equal(2, overlays.Count);
    }

    [Fact]
    public void DeviceTreeSnapshot_SaveAndLoad_RoundTripsBaseTreeData()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);
        var snapshot = manager.CreateSnapshot();

        var tempFile = Path.GetTempFileName();
        try
        {
            snapshot.Save(tempFile);
            var loaded = DeviceTreeSnapshot.Load(tempFile);

            Assert.Equal(snapshot.BaseTreeData.Length, loaded.BaseTreeData.Length);
            Assert.Equal(snapshot.BaseTreeData, loaded.BaseTreeData);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void DeviceTreeSnapshot_SaveAndLoad_RoundTripsOverlayData()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = manager.LoadDtbo(overlay, "test-overlay");
        manager.Apply(applied);

        var snapshot = manager.CreateSnapshot();

        var tempFile = Path.GetTempFileName();
        try
        {
            snapshot.Save(tempFile);
            var loaded = DeviceTreeSnapshot.Load(tempFile);

            Assert.Equal(snapshot.AppliedOverlayData.Count, loaded.AppliedOverlayData.Count);
            for (int i = 0; i < snapshot.AppliedOverlayData.Count; i++)
            {
                Assert.Equal(snapshot.AppliedOverlayData[i], loaded.AppliedOverlayData[i]);
            }
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void DeviceTreeSnapshot_SaveAndLoad_RoundTripsOverlayNames()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay1 = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var overlay2 = CreateOverlayTree("/soc/serial@10000", "label", "main-uart");

        var applied1 = manager.LoadDtbo(overlay1, "first-overlay");
        var applied2 = manager.LoadDtbo(overlay2, "second-overlay");
        manager.Apply(applied1);
        manager.Apply(applied2);

        var snapshot = manager.CreateSnapshot();

        var tempFile = Path.GetTempFileName();
        try
        {
            snapshot.Save(tempFile);
            var loaded = DeviceTreeSnapshot.Load(tempFile);

            Assert.Equal(2, loaded.OverlayNames.Count);
            Assert.Equal("first-overlay", loaded.OverlayNames[0]);
            Assert.Equal("second-overlay", loaded.OverlayNames[1]);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void DeviceTreeSnapshot_SaveAndLoad_RoundTripsSnapshotTime()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);
        var snapshot = manager.CreateSnapshot();

        var tempFile = Path.GetTempFileName();
        try
        {
            snapshot.Save(tempFile);
            var loaded = DeviceTreeSnapshot.Load(tempFile);

            Assert.Equal(snapshot.SnapshotTime, loaded.SnapshotTime);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void DeviceTreeSnapshot_SaveAndLoad_FullRoundTrip()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = manager.LoadDtbo(overlay, "test-overlay");
        manager.Apply(applied);

        var snapshot = manager.CreateSnapshot();

        var tempFile = Path.GetTempFileName();
        try
        {
            snapshot.Save(tempFile);
            var loaded = DeviceTreeSnapshot.Load(tempFile);

            var restoredBase = loaded.RestoreBaseTree();
            Assert.Equal("vendor,board", restoredBase.Root.Property("compatible")?.AsString());

            var restoredOverlays = loaded.RestoreOverlays();
            Assert.Single(restoredOverlays);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void DeviceTreeSnapshot_BaseTreeData_CanBeSet()
    {
        var snapshot = new DeviceTreeSnapshot();
        var data = new byte[] { 1, 2, 3, 4 };
        snapshot.BaseTreeData = data;

        Assert.Equal(data, snapshot.BaseTreeData);
    }

    [Fact]
    public void DeviceTreeSnapshot_AppliedOverlayData_CanBeModified()
    {
        var snapshot = new DeviceTreeSnapshot();
        snapshot.AppliedOverlayData.Add(new byte[] { 1, 2, 3 });
        snapshot.AppliedOverlayData.Add(new byte[] { 4, 5, 6 });

        Assert.Equal(2, snapshot.AppliedOverlayData.Count);
    }

    [Fact]
    public void DeviceTreeSnapshot_OverlayNames_CanBeModified()
    {
        var snapshot = new DeviceTreeSnapshot();
        snapshot.OverlayNames.Add("overlay1");
        snapshot.OverlayNames.Add("overlay2");

        Assert.Equal(2, snapshot.OverlayNames.Count);
        Assert.Equal("overlay1", snapshot.OverlayNames[0]);
    }

    [Fact]
    public void DeviceTreeSnapshot_SnapshotTime_CanBeSet()
    {
        var snapshot = new DeviceTreeSnapshot();
        var time = new DateTime(2025, 1, 15, 10, 30, 0, DateTimeKind.Utc);
        snapshot.SnapshotTime = time;

        Assert.Equal(time, snapshot.SnapshotTime);
    }

    [Fact]
    public void DeviceTreeSnapshot_SaveAndLoad_WithNoOverlays_RoundTrips()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);
        var snapshot = manager.CreateSnapshot();

        var tempFile = Path.GetTempFileName();
        try
        {
            snapshot.Save(tempFile);
            var loaded = DeviceTreeSnapshot.Load(tempFile);

            Assert.Empty(loaded.AppliedOverlayData);
            Assert.Empty(loaded.OverlayNames);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void DeviceTreeSnapshot_RestoreOverlays_OverlaysHaveCorrectStructure()
    {
        var baseTree = CreateBaseTree();
        var manager = new DeviceTreeOverlayManager(baseTree);

        var overlay = CreateOverlayTree("/soc/serial@10000", "status", "okay");
        var applied = manager.LoadDtbo(overlay, "test-overlay");
        manager.Apply(applied);

        var snapshot = manager.CreateSnapshot();
        var overlays = snapshot.RestoreOverlays();

        Assert.Single(overlays);
        var restoredOverlay = overlays[0];
        Assert.NotNull(restoredOverlay);
        Assert.True(restoredOverlay.Root.Children.Count > 0);
    }
}
