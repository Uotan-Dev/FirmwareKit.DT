namespace FirmwareKit.DTOverlay.Tests.Models
{
    public class DeviceTreeOverlayTests
    {
        private static DeviceTree CreateBaseTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            serial.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
            serial.Phandle = 1;
            soc.AddChild(serial);

            tree.Root.AddChild(soc);

            var symbols = new DeviceTreeNode("__symbols__");
            symbols.AddProperty(DeviceTreeProperty.CreateString("serial0", "/soc@0/serial@10000"));
            tree.Root.AddChild(symbols);

            return tree;
        }

        [Fact]
        public void ApplyOverlay_TargetPath_ShouldMergeProperties()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            var serial = baseTree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serial);
            Assert.Equal("okay", serial.Property("status")?.AsString());
        }

        [Fact]
        public void ApplyOverlay_TargetPath_ShouldAddNewProperties()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateCells("new-prop", 0x1234));
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            var serial = baseTree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serial);
            Assert.Equal(0x1234u, serial.Property("new-prop")?.AsUInt32());
        }

        [Fact]
        public void ApplyOverlay_TargetPath_ShouldAddNewChildNodes()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            var newDevice = new DeviceTreeNode("new-device", "20000");
            newDevice.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,new"));
            overlayNode.AddChild(newDevice);
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            var soc = baseTree.FindNode("soc@0");
            Assert.NotNull(soc);
            var newDev = soc.FindChildByFullName("new-device@20000");
            Assert.NotNull(newDev);
            Assert.Equal("vendor,new", newDev.Property("compatible")?.AsString());
        }

        [Fact]
        public void ApplyOverlay_NullBaseTree_ShouldThrow()
        {
            var overlay = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => DeviceTreeOverlay.Apply(null!, overlay));
        }

        [Fact]
        public void ApplyOverlay_NullOverlay_ShouldThrow()
        {
            var baseTree = CreateBaseTree();
            Assert.Throws<ArgumentNullException>(() => DeviceTreeOverlay.Apply(baseTree, null!));
        }

        [Fact]
        public void ApplyOverlay_MultipleFragments_ShouldApplyAll()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();

            var fragment0 = new DeviceTreeNode("fragment", "0");
            fragment0.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));
            var overlay0 = new DeviceTreeNode("__overlay__");
            overlay0.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment0.AddChild(overlay0);
            overlay.Root.AddChild(fragment0);

            var fragment1 = new DeviceTreeNode("fragment", "1");
            fragment1.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));
            var overlay1 = new DeviceTreeNode("__overlay__");
            overlay1.AddProperty(DeviceTreeProperty.CreateCells("new-prop", 0x5678));
            fragment1.AddChild(overlay1);
            overlay.Root.AddChild(fragment1);

            baseTree.ApplyOverlay(overlay);

            var serial = baseTree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serial);
            Assert.Equal("okay", serial.Property("status")?.AsString());

            var soc = baseTree.FindNode("soc@0");
            Assert.NotNull(soc);
            Assert.Equal(0x5678u, soc.Property("new-prop")?.AsUInt32());
        }

        [Fact]
        public void ApplyOverlay_ExistingProperty_ShouldOverwrite()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart-v2"));
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            var serial = baseTree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serial);
            Assert.Equal("okay", serial.Property("status")?.AsString());
            Assert.Equal("vendor,uart-v2", serial.Property("compatible")?.AsString());
        }

        [Fact]
        public void ApplyOverlay_TargetPathToRoot_ShouldWork()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("model", "Updated Board"));
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            Assert.Equal("Updated Board", baseTree.Root.Property("model")?.AsString());
        }

        [Fact]
        public void ApplyOverlay_DirectOverlayNode_ShouldMergeToRoot()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("model", "Overlay Board"));
            overlay.Root.AddChild(overlayNode);

            baseTree.ApplyOverlay(overlay);

            Assert.Equal("Overlay Board", baseTree.Root.Property("model")?.AsString());
        }

        [Fact]
        public void ApplyOverlay_WithModifications_TracksChanges()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            overlayNode.AddProperty(DeviceTreeProperty.CreateCells("new-prop", 0x1234));
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            var modifications = new List<OverlayModification>();
            DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

            Assert.NotEmpty(modifications);
            Assert.Contains(modifications, m => m.Type == OverlayModificationType.PropertyModified && m.PropertyName == "status");
            Assert.Contains(modifications, m => m.Type == OverlayModificationType.PropertyAdded && m.PropertyName == "new-prop");
        }

        [Fact]
        public void ApplyOverlay_WithNewChildNode_TracksNodeAdded()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            var newDevice = new DeviceTreeNode("new-device", "20000");
            newDevice.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,new"));
            overlayNode.AddChild(newDevice);
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            var modifications = new List<OverlayModification>();
            DeviceTreeOverlay.Apply(baseTree, overlay, modifications);

            Assert.Contains(modifications, m => m.Type == OverlayModificationType.NodeAdded);
        }

        [Fact]
        public void ApplyOverlay_WithPhandleTarget_ResolvesTarget()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 1));

            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            var serial = baseTree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serial);
            Assert.Equal("okay", serial.Property("status")?.AsString());
        }

        [Fact]
        public void ApplyOverlay_WithLocalFixups_RelocatesPhandles()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var localNode = new DeviceTreeNode("provider");
            localNode.Phandle = 1;
            localNode.SetPropertyCells("phandle", 1);
            overlay.Root.AddChild(localNode);

            var consumer = new DeviceTreeNode("consumer");
            consumer.SetPropertyCells("interrupt-parent", 1);
            overlay.Root.AddChild(consumer);

            var localFixups = new DeviceTreeNode("__local_fixups__");
            var consumerFixup = new DeviceTreeNode("consumer");
            consumerFixup.AddProperty(DeviceTreeProperty.CreateCells("interrupt-parent", 0));
            localFixups.AddChild(consumerFixup);
            overlay.Root.AddChild(localFixups);

            baseTree.ApplyOverlay(overlay);

            var providerNode = baseTree.FindNode("provider");
            Assert.NotNull(providerNode);
            Assert.True(providerNode.Phandle > 1);
        }

        [Fact]
        public void ApplyOverlay_UnresolvedTarget_Throws()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/nonexistent/path"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            Assert.Throws<DeviceTreeException>(() => baseTree.ApplyOverlay(overlay));
        }

        [Fact]
        public void ApplyOverlay_DirectChildMerge_MergesToBase()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var extraNode = new DeviceTreeNode("extra");
            extraNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,extra"));
            overlay.Root.AddChild(extraNode);

            baseTree.ApplyOverlay(overlay);

            var extra = baseTree.Root.FindChild("extra");
            Assert.NotNull(extra);
            Assert.Equal("vendor,extra", extra.Property("compatible")?.AsString());
        }

        [Fact]
        public void ApplyOverlay_WithExternalFixups_ResolvesPhandles()
        {
            var baseTree = CreateBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            var device = new DeviceTreeNode("device");
            device.SetPropertyCells("interrupt-parent", 0);
            overlayNode.AddChild(device);
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var fixups = new DeviceTreeNode("__fixups__");
            fixups.AddProperty(DeviceTreeProperty.CreateString("serial0", "/fragment@0/__overlay__/device:interrupt-parent:0"));
            overlay.Root.AddChild(fixups);

            baseTree.ApplyOverlay(overlay);

            var deviceNode = baseTree.FindNode("soc@0/device");
            Assert.NotNull(deviceNode);
            var intParent = deviceNode.Property("interrupt-parent")?.AsUInt32();
            Assert.True(intParent > 0);
        }

        [Fact]
        public void OverlayModification_DefaultValues()
        {
            var mod = new OverlayModification();
            Assert.Equal(OverlayModificationType.PropertyAdded, mod.Type);
            Assert.Equal(string.Empty, mod.NodePath);
            Assert.Null(mod.PropertyName);
            Assert.Null(mod.OriginalValue);
            Assert.Null(mod.NewValue);
            Assert.Null(mod.ParentPath);
        }
    }

}
