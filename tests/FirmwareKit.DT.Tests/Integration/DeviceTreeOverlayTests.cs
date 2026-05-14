namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeOverlayTests
{
    [Fact]
    public void Apply_ThrowsOnNullBase()
    {
        var overlay = new DeviceTree();
        Assert.Throws<ArgumentNullException>(() => DeviceTreeOverlay.Apply(null!, overlay));
    }

    [Fact]
    public void Apply_ThrowsOnNullOverlay()
    {
        var baseTree = new DeviceTree();
        Assert.Throws<ArgumentNullException>(() => DeviceTreeOverlay.Apply(baseTree, null!));
    }

    [Fact]
    public void Apply_WithDirectOverlay_AddsNewPropertyToRoot()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateString("new-prop", "overlay-value"));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("base", baseTree.Root.Property("compatible")?.AsString());
        Assert.Equal("overlay-value", baseTree.Root.Property("new-prop")?.AsString());
    }

    [Fact]
    public void Apply_WithDirectOverlay_OverridesExistingProperty()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("okay", baseTree.Root.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_AddsNewChildNode()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var newNode = new DeviceTreeNode("new-device");
        newNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "new,device"));
        overlay.Root.AddChild(newNode);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var addedNode = baseTree.Root.FindChild("new-device");
        Assert.NotNull(addedNode);
        Assert.Equal("new,device", addedNode!.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_MergesPropertiesIntoExistingChildNode()
    {
        var baseTree = new DeviceTree();
        var baseNode = new DeviceTreeNode("device");
        baseNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,device"));
        baseNode.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(baseNode);

        var overlay = new DeviceTree();
        var overlayNode = new DeviceTreeNode("device");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlayNode.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
        overlay.Root.AddChild(overlayNode);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var mergedNode = baseTree.Root.FindChild("device");
        Assert.NotNull(mergedNode);
        Assert.Equal("vendor,device", mergedNode!.Property("compatible")?.AsString());
        Assert.Equal("okay", mergedNode.Property("status")?.AsString());
        Assert.Equal(0x1000u, mergedNode.Property("reg")?.AsUInt32());
    }

    [Fact]
    public void Apply_DeepNestedMerge()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc");
        var bus = new DeviceTreeNode("bus");
        var device = new DeviceTreeNode("device");
        device.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        bus.AddChild(device);
        soc.AddChild(bus);
        baseTree.Root.AddChild(soc);

        var overlay = new DeviceTree();
        var overlaySoc = new DeviceTreeNode("soc");
        var overlayBus = new DeviceTreeNode("bus");
        var overlayDevice = new DeviceTreeNode("device");
        overlayDevice.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlayBus.AddChild(overlayDevice);
        overlaySoc.AddChild(overlayBus);
        overlay.Root.AddChild(overlaySoc);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var resultDevice = baseTree.Root.FindNode("/soc/bus/device");
        Assert.NotNull(resultDevice);
        Assert.Equal("okay", resultDevice!.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_WithSymbolsResolvesReferences()
    {
        var baseTree = new DeviceTree();
        var target = new DeviceTreeNode("target-device");
        target.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        baseTree.Root.AddChild(target);

        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("target", "/target-device"));
        baseTree.Root.AddChild(symbols);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/target-device"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("new-prop", "value"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var targetNode = baseTree.Root.FindChild("target-device");
        Assert.NotNull(targetNode);
        Assert.Equal("value", targetNode!.Property("new-prop")?.AsString());
    }

    [Fact]
    public void Apply_WithTargetPathResolvesCorrectly()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc");
        var uart = new DeviceTreeNode("serial", "10000");
        uart.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        soc.AddChild(uart);
        baseTree.Root.AddChild(soc);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc/serial@10000"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var serialNode = baseTree.Root.FindNode("/soc/serial@10000");
        Assert.NotNull(serialNode);
        Assert.Equal("okay", serialNode!.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_MultipleFragments()
    {
        var baseTree = new DeviceTree();
        var dev1 = new DeviceTreeNode("dev1");
        dev1.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(dev1);
        var dev2 = new DeviceTreeNode("dev2");
        dev2.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(dev2);

        var overlay = new DeviceTree();

        var frag0 = new DeviceTreeNode("fragment@0");
        frag0.AddProperty(DeviceTreeProperty.CreateString("target-path", "/dev1"));
        var ovl0 = new DeviceTreeNode("__overlay__");
        ovl0.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        frag0.AddChild(ovl0);
        overlay.Root.AddChild(frag0);

        var frag1 = new DeviceTreeNode("fragment@1");
        frag1.AddProperty(DeviceTreeProperty.CreateString("target-path", "/dev2"));
        var ovl1 = new DeviceTreeNode("__overlay__");
        ovl1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        frag1.AddChild(ovl1);
        overlay.Root.AddChild(frag1);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("okay", baseTree.Root.FindChild("dev1")?.Property("status")?.AsString());
        Assert.Equal("okay", baseTree.Root.FindChild("dev2")?.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_ModifiesBaseTreeInPlace()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("okay", baseTree.Root.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_EmptyOverlay_DoesNotChangeBase()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("base", baseTree.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_WithPhandleReference()
    {
        var baseTree = new DeviceTree();
        var clock = new DeviceTreeNode("clock-controller");
        clock.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        clock.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,clk"));
        baseTree.Root.AddChild(clock);

        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("clk", "/clock-controller"));
        baseTree.Root.AddChild(symbols);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        var newDev = new DeviceTreeNode("new-device");
        newDev.AddProperty(DeviceTreeProperty.CreateCells("clocks", 1, 0));
        newDev.AddProperty(DeviceTreeProperty.CreateString("clock-names", "core"));
        ovl.AddChild(newDev);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var newDeviceNode = baseTree.Root.FindNode("/new-device");
        Assert.NotNull(newDeviceNode);
    }

    [Fact]
    public void Apply_WithLocalFixups()
    {
        var baseTree = new DeviceTree();
        var target = new DeviceTreeNode("target");
        target.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        baseTree.Root.AddChild(target);

        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("target", "/target"));
        baseTree.Root.AddChild(symbols);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/target"));

        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateCells("phandle", 2));
        ovl.AddProperty(DeviceTreeProperty.CreateCells("interrupt-parent", 0xFFFFFFFF));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        var localFixups = new DeviceTreeNode("__local_fixups__");
        var fixupFragment = new DeviceTreeNode("fragment@0");
        var fixupOvl = new DeviceTreeNode("__overlay__");
        var fixupProp = new DeviceTreeProperty("interrupt-parent", BitConverter.GetBytes(0xFFFFFFFF));
        fixupOvl.AddProperty(fixupProp);
        fixupFragment.AddChild(fixupOvl);
        localFixups.AddChild(fixupFragment);
        overlay.Root.AddChild(localFixups);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.NotNull(baseTree);
    }

    [Fact]
    public void Apply_WithFixups()
    {
        var baseTree = new DeviceTree();
        var target = new DeviceTreeNode("target");
        target.AddProperty(DeviceTreeProperty.CreateCells("phandle", 5));
        baseTree.Root.AddChild(target);

        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("target", "/target"));
        baseTree.Root.AddChild(symbols);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/target"));

        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateCells("interrupt-parent", 0));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("target", "/fragment@0/__overlay__:interrupt-parent:0"));
        overlay.Root.AddChild(fixups);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.NotNull(baseTree);
    }

    [Fact]
    public void Apply_PreservesMemoryReservations()
    {
        var baseTree = new DeviceTree();
        baseTree.MemoryReservations.Add(new MemoryReservation(0x10000000, 0x1000));
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Single(baseTree.MemoryReservations);
        Assert.Equal(0x10000000ul, baseTree.MemoryReservations[0].Address);
        Assert.Equal(0x1000ul, baseTree.MemoryReservations[0].Size);
    }

    [Fact]
    public void Apply_WithUnitAddressNodes()
    {
        var baseTree = new DeviceTree();
        var uart0 = new DeviceTreeNode("serial", "10000");
        uart0.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(uart0);

        var overlay = new DeviceTree();
        var frag = new DeviceTreeNode("fragment@0");
        frag.AddProperty(DeviceTreeProperty.CreateString("target-path", "/serial@10000"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        frag.AddChild(ovl);
        overlay.Root.AddChild(frag);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var serialNode = baseTree.Root.FindChildByFullName("serial@10000");
        Assert.NotNull(serialNode);
        Assert.Equal("okay", serialNode!.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_AddsNestedNodesToExistingNode()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc");
        soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        baseTree.Root.AddChild(soc);

        var overlay = new DeviceTree();
        var frag = new DeviceTreeNode("fragment@0");
        frag.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var ovl = new DeviceTreeNode("__overlay__");
        var newChild = new DeviceTreeNode("new-device", "1000");
        newChild.AddProperty(DeviceTreeProperty.CreateString("compatible", "new,dev"));
        ovl.AddChild(newChild);
        frag.AddChild(ovl);
        overlay.Root.AddChild(frag);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var socNode = baseTree.Root.FindChild("soc");
        Assert.NotNull(socNode);
        var addedChild = socNode!.FindChildByFullName("new-device@1000");
        Assert.NotNull(addedChild);
        Assert.Equal("new,dev", addedChild!.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_WithEmptyProperty()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateEmpty("new-flag"));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.NotNull(baseTree.Root.Property("new-flag"));
        Assert.Equal(0, baseTree.Root.Property("new-flag")!.Length);
    }

    [Fact]
    public void Apply_WithByteDataProperty()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        var data = new byte[] { 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 };
        directOverlay.AddProperty(new DeviceTreeProperty("mac-address", data));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var prop = baseTree.Root.Property("mac-address");
        Assert.NotNull(prop);
        Assert.Equal(data, prop!.AsBytes());
    }

    [Fact]
    public void Apply_WithStringListProperty()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "old,board"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "new,board", "new,soc"));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var compat = baseTree.Root.Property("compatible")?.AsStringList().ToList();
        Assert.NotNull(compat);
        Assert.Equal(2, compat!.Count);
        Assert.Equal("new,board", compat[0]);
        Assert.Equal("new,soc", compat[1]);
    }

    [Fact]
    public void Apply_UnresolvedTarget_ThrowsException()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/nonexistent"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        Assert.Throws<DeviceTreeException>(() => DeviceTreeOverlay.Apply(baseTree, overlay));
    }

    [Fact]
    public void Apply_TargetByPhandle()
    {
        var baseTree = new DeviceTree();
        var target = new DeviceTreeNode("target-device");
        target.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        target.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(target);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 1));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("okay", baseTree.Root.FindChild("target-device")?.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_SequentialOverlays_LastOverlayWins()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

        var overlay1 = new DeviceTree();
        var directOverlay1 = new DeviceTreeNode("__overlay__");
        directOverlay1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlay1.Root.AddChild(directOverlay1);

        var overlay2 = new DeviceTree();
        var directOverlay2 = new DeviceTreeNode("__overlay__");
        directOverlay2.AddProperty(DeviceTreeProperty.CreateString("status", "fail"));
        overlay2.Root.AddChild(directOverlay2);

        DeviceTreeOverlay.Apply(baseTree, overlay1);
        DeviceTreeOverlay.Apply(baseTree, overlay2);

        Assert.Equal("fail", baseTree.Root.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_SequentialOverlays_AccumulateProperties()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay1 = new DeviceTree();
        var directOverlay1 = new DeviceTreeNode("__overlay__");
        directOverlay1.AddProperty(DeviceTreeProperty.CreateString("prop1", "value1"));
        overlay1.Root.AddChild(directOverlay1);

        var overlay2 = new DeviceTree();
        var directOverlay2 = new DeviceTreeNode("__overlay__");
        directOverlay2.AddProperty(DeviceTreeProperty.CreateString("prop2", "value2"));
        overlay2.Root.AddChild(directOverlay2);

        DeviceTreeOverlay.Apply(baseTree, overlay1);
        DeviceTreeOverlay.Apply(baseTree, overlay2);

        Assert.Equal("base", baseTree.Root.Property("compatible")?.AsString());
        Assert.Equal("value1", baseTree.Root.Property("prop1")?.AsString());
        Assert.Equal("value2", baseTree.Root.Property("prop2")?.AsString());
    }

    [Fact]
    public void Apply_MultipleOverlaysSameTarget_BothPropertiesPresent()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        dev.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(dev);

        var overlay1 = new DeviceTree();
        var frag1 = new DeviceTreeNode("fragment@0");
        frag1.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl1 = new DeviceTreeNode("__overlay__");
        ovl1.AddProperty(DeviceTreeProperty.CreateString("clock-freq", "1000000"));
        frag1.AddChild(ovl1);
        overlay1.Root.AddChild(frag1);

        var overlay2 = new DeviceTree();
        var frag2 = new DeviceTreeNode("fragment@0");
        frag2.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl2 = new DeviceTreeNode("__overlay__");
        ovl2.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        frag2.AddChild(ovl2);
        overlay2.Root.AddChild(frag2);

        DeviceTreeOverlay.Apply(baseTree, overlay1);
        DeviceTreeOverlay.Apply(baseTree, overlay2);

        var resultDev = baseTree.Root.FindChild("device");
        Assert.NotNull(resultDev);
        Assert.Equal("okay", resultDev!.Property("status")?.AsString());
        Assert.Equal("1000000", resultDev.Property("clock-freq")?.AsString());
    }

    [Fact]
    public void Apply_DeepNestedFragmentTarget()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc", "0");
        var bus = new DeviceTreeNode("bus", "1000");
        var controller = new DeviceTreeNode("controller", "2000");
        controller.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        bus.AddChild(controller);
        soc.AddChild(bus);
        baseTree.Root.AddChild(soc);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/bus@1000/controller@2000"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        ovl.AddProperty(DeviceTreeProperty.CreateCells("clocks", 1, 0));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var ctrl = baseTree.Root.FindNode("/soc@0/bus@1000/controller@2000");
        Assert.NotNull(ctrl);
        Assert.Equal("okay", ctrl!.Property("status")?.AsString());
        Assert.NotNull(ctrl.Property("clocks"));
    }

    [Fact]
    public void Apply_OverlayAddsDeepHierarchy()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc");
        baseTree.Root.AddChild(soc);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var ovl = new DeviceTreeNode("__overlay__");
        var bus = new DeviceTreeNode("bus", "0");
        var dev1 = new DeviceTreeNode("device", "100");
        dev1.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,dev1"));
        var dev2 = new DeviceTreeNode("device", "200");
        dev2.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,dev2"));
        bus.AddChild(dev1);
        bus.AddChild(dev2);
        ovl.AddChild(bus);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var socNode = baseTree.Root.FindChild("soc");
        Assert.NotNull(socNode);
        var busNode = socNode!.FindChildByFullName("bus@0");
        Assert.NotNull(busNode);
        Assert.Equal(2, busNode!.Children.Count());
    }

    [Fact]
    public void Apply_WithModificationTracking_PropertyAdded()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateString("new-prop", "value"));
        overlay.Root.AddChild(directOverlay);

        var modifications = new List<OverlayModification>();
        DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

        Assert.Single(modifications);
        Assert.Equal(OverlayModificationType.PropertyAdded, modifications[0].Type);
        Assert.Equal("new-prop", modifications[0].PropertyName);
    }

    [Fact]
    public void Apply_WithModificationTracking_PropertyModified()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

        var overlay = new DeviceTree();
        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlay.Root.AddChild(directOverlay);

        var modifications = new List<OverlayModification>();
        DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

        Assert.Single(modifications);
        Assert.Equal(OverlayModificationType.PropertyModified, modifications[0].Type);
        Assert.Equal("status", modifications[0].PropertyName);
        Assert.NotNull(modifications[0].OriginalValue);
        Assert.NotNull(modifications[0].NewValue);
    }

    [Fact]
    public void Apply_WithModificationTracking_NodeAdded()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var newNode = new DeviceTreeNode("new-device");
        newNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,dev"));
        overlay.Root.AddChild(newNode);

        var modifications = new List<OverlayModification>();
        DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

        Assert.Contains(modifications, m => m.Type == OverlayModificationType.NodeAdded);
    }

    [Fact]
    public void Apply_WithModificationTracking_MultipleModifications()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("dev");
        dev.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,dev"));
        dev.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/dev"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        ovl.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        var modifications = new List<OverlayModification>();
        DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

        Assert.True(modifications.Count >= 2);
        Assert.Contains(modifications, m => m.Type == OverlayModificationType.PropertyModified && m.PropertyName == "status");
        Assert.Contains(modifications, m => m.Type == OverlayModificationType.PropertyAdded && m.PropertyName == "reg");
    }

    [Fact]
    public void Apply_PhysicalRelocation_AdjustsPhandles()
    {
        var baseTree = new DeviceTree();
        var clk = new DeviceTreeNode("clock-controller");
        clk.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        baseTree.Root.AddChild(clk);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        var newDev = new DeviceTreeNode("new-device");
        newDev.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        newDev.AddProperty(DeviceTreeProperty.CreateCells("clocks", 1, 0));
        ovl.AddChild(newDev);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var newDeviceNode = baseTree.Root.FindChild("new-device");
        Assert.NotNull(newDeviceNode);
        var phandleProp = newDeviceNode!.Property("phandle");
        Assert.NotNull(phandleProp);
        var relocatedPhandle = phandleProp!.AsUInt32();
        Assert.Equal(2u, relocatedPhandle);
    }

    [Fact]
    public void Apply_OverlayWithSymbols_MergesSymbols()
    {
        var baseTree = new DeviceTree();
        var baseSymbols = new DeviceTreeNode("__symbols__");
        baseSymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/soc/serial@10000"));
        baseTree.Root.AddChild(baseSymbols);

        var overlay = new DeviceTree();
        var overlaySymbols = new DeviceTreeNode("__symbols__");
        overlaySymbols.AddProperty(DeviceTreeProperty.CreateString("i2c0", "/soc/i2c@20000"));
        overlay.Root.AddChild(overlaySymbols);

        var directOverlay = new DeviceTreeNode("__overlay__");
        directOverlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        overlay.Root.AddChild(directOverlay);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var symbols = baseTree.Root.FindChild("__symbols__");
        Assert.NotNull(symbols);
        Assert.NotNull(symbols!.Property("uart0"));
        Assert.NotNull(symbols.Property("i2c0"));
    }

    [Fact]
    public void Apply_FragmentWithTargetPath_ToRootChild()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc");
        soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));
        baseTree.Root.AddChild(soc);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var ovl = new DeviceTreeNode("__overlay__");
        var uart = new DeviceTreeNode("serial", "10000");
        uart.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));
        uart.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x10000, 0x100));
        ovl.AddChild(uart);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var socNode = baseTree.Root.FindChild("soc");
        Assert.NotNull(socNode);
        var serialNode = socNode!.FindChildByFullName("serial@10000");
        Assert.NotNull(serialNode);
        Assert.Equal("ns16550", serialNode!.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_MultiplePropertiesInOverlay_AllApplied()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        ovl.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
        ovl.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,dev"));
        ovl.AddProperty(DeviceTreeProperty.CreateCells("clocks", 1, 0));
        ovl.AddProperty(DeviceTreeProperty.CreateString("clock-names", "core"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var devNode = baseTree.Root.FindChild("device");
        Assert.NotNull(devNode);
        Assert.Equal("okay", devNode!.Property("status")?.AsString());
        Assert.Equal("vendor,dev", devNode.Property("compatible")?.AsString());
        Assert.Equal("core", devNode.Property("clock-names")?.AsString());
        Assert.NotNull(devNode.Property("reg"));
        Assert.NotNull(devNode.Property("clocks"));
    }

    [Fact]
    public void Apply_OverlayWithU32ArrayProperty()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000, 0x100));
        ovl.AddProperty(DeviceTreeProperty.CreateCells("interrupts", 0x1, 0x2, 0x3));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var devNode = baseTree.Root.FindChild("device");
        Assert.NotNull(devNode);
        var regList = devNode!.Property("reg")?.AsCellList().ToList();
        Assert.NotNull(regList);
        Assert.Equal(2, regList!.Count);
        Assert.Equal(0x1000u, regList[0]);
        Assert.Equal(0x100u, regList[1]);

        var irqList = devNode.Property("interrupts")?.AsCellList().ToList();
        Assert.NotNull(irqList);
        Assert.Equal(3, irqList!.Count);
    }

    [Fact]
    public void Apply_OverlayMergesIntoExistingChildNode_ViaFragment()
    {
        var baseTree = new DeviceTree();
        var soc = new DeviceTreeNode("soc");
        var i2c = new DeviceTreeNode("i2c", "20000");
        i2c.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        i2c.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 0));
        i2c.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        soc.AddChild(i2c);
        baseTree.Root.AddChild(soc);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc/i2c@20000"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        var sensor = new DeviceTreeNode("sensor", "50");
        sensor.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,sensor"));
        sensor.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x50));
        ovl.AddChild(sensor);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var i2cNode = baseTree.Root.FindNode("/soc/i2c@20000");
        Assert.NotNull(i2cNode);
        Assert.Equal("okay", i2cNode!.Property("status")?.AsString());
        var sensorNode = i2cNode.FindChildByFullName("sensor@50");
        Assert.NotNull(sensorNode);
        Assert.Equal("vendor,sensor", sensorNode!.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_OverlayAddsChildToRootNonFragmentNode()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var newDev = new DeviceTreeNode("new-device");
        newDev.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,new"));
        overlay.Root.AddChild(newDev);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var addedNode = baseTree.Root.FindChild("new-device");
        Assert.NotNull(addedNode);
        Assert.Equal("vendor,new", addedNode!.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_OverlayMergesNonFragmentChildNode()
    {
        var baseTree = new DeviceTree();
        var existing = new DeviceTreeNode("device");
        existing.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(existing);

        var overlay = new DeviceTree();
        var overlayDev = new DeviceTreeNode("device");
        overlayDev.AddProperty(DeviceTreeProperty.CreateString("clock-freq", "1000000"));
        overlay.Root.AddChild(overlayDev);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var merged = baseTree.Root.FindChild("device");
        Assert.NotNull(merged);
        Assert.Equal("disabled", merged!.Property("status")?.AsString());
        Assert.Equal("1000000", merged.Property("clock-freq")?.AsString());
    }

    [Fact]
    public void Apply_EmptyOverlayWithSymbolsOnly_NoCrash()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("dev", "/device"));
        overlay.Root.AddChild(symbols);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("base", baseTree.Root.Property("compatible")?.AsString());
        var baseSymbols = baseTree.Root.FindChild("__symbols__");
        Assert.NotNull(baseSymbols);
        Assert.Equal("/device", baseSymbols!.Property("dev")?.AsString());
    }

    [Fact]
    public void Apply_OverlayWithOnlyFixups_NoFragment_NoCrash()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("label", "/fragment@0/__overlay__:prop:0"));
        overlay.Root.AddChild(fixups);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("base", baseTree.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_OverlayWithOnlyLocalFixups_NoCrash()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var localFixups = new DeviceTreeNode("__local_fixups__");
        overlay.Root.AddChild(localFixups);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("base", baseTree.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_MultipleFragmentsTargetingSameNode()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        dev.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var frag0 = new DeviceTreeNode("fragment@0");
        frag0.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl0 = new DeviceTreeNode("__overlay__");
        ovl0.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        frag0.AddChild(ovl0);
        overlay.Root.AddChild(frag0);

        var frag1 = new DeviceTreeNode("fragment@1");
        frag1.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl1 = new DeviceTreeNode("__overlay__");
        ovl1.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
        frag1.AddChild(ovl1);
        overlay.Root.AddChild(frag1);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var devNode = baseTree.Root.FindChild("device");
        Assert.NotNull(devNode);
        Assert.Equal("okay", devNode!.Property("status")?.AsString());
        Assert.Equal(0x1000u, devNode.Property("reg")?.AsUInt32());
    }

    [Fact]
    public void Apply_FragmentWithoutOverlayNode_SkippedGracefully()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("base", baseTree.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void Apply_OverlayWithPhandleRelocation_MultiplePhandles()
    {
        var baseTree = new DeviceTree();
        var clk1 = new DeviceTreeNode("clk1");
        clk1.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        baseTree.Root.AddChild(clk1);
        var clk2 = new DeviceTreeNode("clk2");
        clk2.AddProperty(DeviceTreeProperty.CreateCells("phandle", 2));
        baseTree.Root.AddChild(clk2);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        var newDev = new DeviceTreeNode("new-device");
        newDev.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        ovl.AddChild(newDev);
        var newDev2 = new DeviceTreeNode("new-device2");
        newDev2.AddProperty(DeviceTreeProperty.CreateCells("phandle", 2));
        ovl.AddChild(newDev2);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var dev1 = baseTree.Root.FindChild("new-device");
        Assert.NotNull(dev1);
        Assert.Equal(3u, dev1!.Property("phandle")?.AsUInt32());

        var dev2 = baseTree.Root.FindChild("new-device2");
        Assert.NotNull(dev2);
        Assert.Equal(4u, dev2!.Property("phandle")?.AsUInt32());
    }

    [Fact]
    public void Apply_OverlayWithLinuxPhandle()
    {
        var baseTree = new DeviceTree();
        var target = new DeviceTreeNode("target");
        target.AddProperty(DeviceTreeProperty.CreateCells("phandle", 10));
        baseTree.Root.AddChild(target);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        var newDev = new DeviceTreeNode("new-dev");
        newDev.AddProperty(DeviceTreeProperty.CreateCells("linux,phandle", 1));
        ovl.AddChild(newDev);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var dev = baseTree.Root.FindChild("new-dev");
        Assert.NotNull(dev);
        var phandle = dev!.Property("linux,phandle")?.AsUInt32();
        Assert.NotNull(phandle);
        Assert.True(phandle > 10);
    }

    [Fact]
    public void Apply_OverlayWithZeroPhandle_NotRelocated()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        var newDev = new DeviceTreeNode("new-dev");
        newDev.AddProperty(DeviceTreeProperty.CreateCells("phandle", 0));
        ovl.AddChild(newDev);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var dev = baseTree.Root.FindChild("new-dev");
        Assert.NotNull(dev);
        Assert.Equal(0u, dev!.Property("phandle")?.AsUInt32());
    }

    [Fact]
    public void Apply_ExternalFixups_ResolvesToBasePhandle()
    {
        var baseTree = new DeviceTree();
        var clk = new DeviceTreeNode("clock-provider");
        clk.AddProperty(DeviceTreeProperty.CreateCells("phandle", 5));
        clk.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,clk"));
        baseTree.Root.AddChild(clk);

        var baseSymbols = new DeviceTreeNode("__symbols__");
        baseSymbols.AddProperty(DeviceTreeProperty.CreateString("clk_provider", "/clock-provider"));
        baseTree.Root.AddChild(baseSymbols);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        var newDev = new DeviceTreeNode("consumer");
        newDev.AddProperty(DeviceTreeProperty.CreateCells("clocks", 0));
        ovl.AddChild(newDev);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("clk_provider", "/fragment@0/__overlay__/consumer:clocks:0"));
        overlay.Root.AddChild(fixups);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var consumer = baseTree.Root.FindChild("consumer");
        Assert.NotNull(consumer);
        var clocksValue = consumer!.Property("clocks")?.AsUInt32();
        Assert.Equal(5u, clocksValue);
    }

    [Fact]
    public void Apply_ExternalFixups_LabelNotFound_Throws()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var baseSymbols = new DeviceTreeNode("__symbols__");
        baseTree.Root.AddChild(baseSymbols);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateCells("clocks", 0));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("nonexistent_label", "/fragment@0/__overlay__:clocks:0"));
        overlay.Root.AddChild(fixups);

        Assert.Throws<DeviceTreeException>(() => DeviceTreeOverlay.Apply(baseTree, overlay));
    }

    [Fact]
    public void Apply_ExternalFixups_MultipleFixupEntries()
    {
        var baseTree = new DeviceTree();
        var clk = new DeviceTreeNode("clk");
        clk.AddProperty(DeviceTreeProperty.CreateCells("phandle", 3));
        baseTree.Root.AddChild(clk);
        var irq = new DeviceTreeNode("intc");
        irq.AddProperty(DeviceTreeProperty.CreateCells("phandle", 4));
        baseTree.Root.AddChild(irq);

        var baseSymbols = new DeviceTreeNode("__symbols__");
        baseSymbols.AddProperty(DeviceTreeProperty.CreateString("clk_ref", "/clk"));
        baseSymbols.AddProperty(DeviceTreeProperty.CreateString("intc_ref", "/intc"));
        baseTree.Root.AddChild(baseSymbols);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        var dev = new DeviceTreeNode("dev");
        dev.AddProperty(DeviceTreeProperty.CreateCells("clocks", 0));
        dev.AddProperty(DeviceTreeProperty.CreateCells("interrupt-parent", 0));
        ovl.AddChild(dev);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("clk_ref", "/fragment@0/__overlay__/dev:clocks:0"));
        fixups.AddProperty(DeviceTreeProperty.CreateString("intc_ref", "/fragment@0/__overlay__/dev:interrupt-parent:0"));
        overlay.Root.AddChild(fixups);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var devNode = baseTree.Root.FindChild("dev");
        Assert.NotNull(devNode);
        Assert.Equal(3u, devNode!.Property("clocks")?.AsUInt32());
        Assert.Equal(4u, devNode.Property("interrupt-parent")?.AsUInt32());
    }

    [Fact]
    public void Apply_LocalFixups_UpdatesInternalPhandleReferences()
    {
        var baseTree = new DeviceTree();
        var existing = new DeviceTreeNode("existing");
        existing.AddProperty(DeviceTreeProperty.CreateCells("phandle", 10));
        baseTree.Root.AddChild(existing);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));
        var ovl = new DeviceTreeNode("__overlay__");
        var newDev = new DeviceTreeNode("overlay-dev");
        newDev.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        var internalRef = BitConverter.GetBytes(1u);
        Array.Reverse(internalRef);
        newDev.AddProperty(new DeviceTreeProperty("interrupt-parent", internalRef));
        ovl.AddChild(newDev);
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        var localFixups = new DeviceTreeNode("__local_fixups__");
        var fixupFragment = new DeviceTreeNode("fragment@0");
        var fixupOvl = new DeviceTreeNode("__overlay__");
        var fixupDev = new DeviceTreeNode("overlay-dev");
        var offsetBytes = BitConverter.GetBytes(0u);
        Array.Reverse(offsetBytes);
        fixupDev.AddProperty(new DeviceTreeProperty("interrupt-parent", offsetBytes));
        fixupOvl.AddChild(fixupDev);
        fixupFragment.AddChild(fixupOvl);
        localFixups.AddChild(fixupFragment);
        overlay.Root.AddChild(localFixups);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var overlayDev = baseTree.Root.FindChild("overlay-dev");
        Assert.NotNull(overlayDev);
        var phandleVal = overlayDev!.Property("phandle")?.AsUInt32();
        Assert.True(phandleVal > 10);
        var intParentVal = overlayDev.Property("interrupt-parent")?.AsUInt32();
        Assert.Equal(phandleVal, intParentVal);
    }

    [Fact]
    public void Apply_TargetByPhandle_NotFound_ThrowsException()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 99));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        Assert.Throws<DeviceTreeException>(() => DeviceTreeOverlay.Apply(baseTree, overlay));
    }

    [Fact]
    public void Apply_OverlayWithBoolProperty()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateEmpty("no-map"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var devNode = baseTree.Root.FindChild("device");
        Assert.NotNull(devNode);
        Assert.NotNull(devNode!.Property("no-map"));
        Assert.Equal(0, devNode.Property("no-map")!.Length);
    }

    [Fact]
    public void Apply_OverlayOverridesEmptyProperty()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        dev.AddProperty(DeviceTreeProperty.CreateEmpty("flag"));
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateCells("flag", 1));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var devNode = baseTree.Root.FindChild("device");
        Assert.NotNull(devNode);
        Assert.Equal(4, devNode!.Property("flag")!.Length);
    }

    [Fact]
    public void Apply_OverlayWithHexDataProperty()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl = new DeviceTreeNode("__overlay__");
        var macData = new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55 };
        ovl.AddProperty(new DeviceTreeProperty("local-mac-address", macData));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var devNode = baseTree.Root.FindChild("device");
        Assert.NotNull(devNode);
        var macProp = devNode!.Property("local-mac-address");
        Assert.NotNull(macProp);
        Assert.Equal(macData, macProp!.AsBytes());
    }

    [Fact]
    public void Apply_OverlayWithU64Property()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateU64("reg", 0x123456789ABCDEF0));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var devNode = baseTree.Root.FindChild("device");
        Assert.NotNull(devNode);
        Assert.Equal(0x123456789ABCDEF0ul, devNode!.Property("reg")?.AsUInt64());
    }

    [Fact]
    public void Apply_ComplexRealWorldOverlay()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));

        var soc = new DeviceTreeNode("soc", "0");
        soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
        soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
        soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));
        soc.AddProperty(DeviceTreeProperty.CreateCells("ranges", 0, 0, 0, 0x10000));

        var i2c = new DeviceTreeNode("i2c", "100000");
        i2c.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,i2c"));
        i2c.AddProperty(DeviceTreeProperty.CreateCells("reg", 0, 0x100000, 0, 0x1000));
        i2c.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        i2c.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 0));
        i2c.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        i2c.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
        soc.AddChild(i2c);

        baseTree.Root.AddChild(soc);

        var baseSymbols = new DeviceTreeNode("__symbols__");
        baseSymbols.AddProperty(DeviceTreeProperty.CreateString("i2c0", "/soc@0/i2c@100000"));
        baseTree.Root.AddChild(baseSymbols);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/i2c@100000"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        var sensor = new DeviceTreeNode("temperature-sensor", "48");
        sensor.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,tmp102"));
        sensor.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x48));
        ovl.AddChild(sensor);

        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        var i2cNode = baseTree.Root.FindNode("/soc@0/i2c@100000");
        Assert.NotNull(i2cNode);
        Assert.Equal("okay", i2cNode!.Property("status")?.AsString());

        var sensorNode = i2cNode.FindChildByFullName("temperature-sensor@48");
        Assert.NotNull(sensorNode);
        Assert.Equal("vendor,tmp102", sensorNode!.Property("compatible")?.AsString());
        Assert.Equal(0x48u, sensorNode.Property("reg")?.AsUInt32());
    }

    [Fact]
    public void Apply_ThreeSequentialOverlays_EachAddsDifferentNode()
    {
        var baseTree = new DeviceTree();
        baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

        for (int i = 0; i < 3; i++)
        {
            var overlay = new DeviceTree();
            var directOverlay = new DeviceTreeNode("__overlay__");
            var child = new DeviceTreeNode($"device{i}");
            child.AddProperty(DeviceTreeProperty.CreateString("id", i.ToString()));
            directOverlay.AddChild(child);
            overlay.Root.AddChild(directOverlay);
            DeviceTreeOverlay.Apply(baseTree, overlay);
        }

        for (int i = 0; i < 3; i++)
        {
            var dev = baseTree.Root.FindChild($"device{i}");
            Assert.NotNull(dev);
            Assert.Equal(i.ToString(), dev!.Property("id")?.AsString());
        }
    }

    [Fact]
    public void Apply_OverlayWithFragmentUnderscoreName()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        dev.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment_0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("okay", baseTree.Root.FindChild("device")?.Property("status")?.AsString());
    }

    [Fact]
    public void Apply_OverlayWithPlainFragmentName()
    {
        var baseTree = new DeviceTree();
        var dev = new DeviceTreeNode("device");
        dev.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        baseTree.Root.AddChild(dev);

        var overlay = new DeviceTree();
        var fragment = new DeviceTreeNode("fragment");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/device"));
        var ovl = new DeviceTreeNode("__overlay__");
        ovl.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(ovl);
        overlay.Root.AddChild(fragment);

        DeviceTreeOverlay.Apply(baseTree, overlay);

        Assert.Equal("okay", baseTree.Root.FindChild("device")?.Property("status")?.AsString());
    }
}
