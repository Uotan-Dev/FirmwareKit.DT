namespace FirmwareKit.DTOverlay.Tests
{
    /// <summary>
    /// Tests for raw DTB overlay application (fdt_overlay_apply equivalent).
    /// <para>原始DTB叠加层应用测试（fdt_overlay_apply等效）。</para>
    /// </summary>
    public class RawDtboOverlayTests
    {
        [Fact]
        public void ApplyOverlay_ValidBaseAndOverlay_ReturnsMergedDtb()
        {
            var baseTree = FirmwareKit.DT.DeviceTree.Create();
            baseTree.Root.SetPropertyString("compatible", "test-board");
            var target = baseTree.Root.AddChild("target");
            target.Phandle = 1;
            target.SetPropertyCells("phandle", 1u);

            var overlayTree = new FirmwareKit.DT.DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(new DeviceTreeProperty("target-path", System.Text.Encoding.UTF8.GetBytes("/\0")));
            var overlayContent = new DeviceTreeNode("__overlay__");
            overlayContent.AddProperty(new DeviceTreeProperty("new-prop", System.Text.Encoding.UTF8.GetBytes("overlay-value\0")));
            fragment.AddChild(overlayContent);
            overlayTree.Root.AddChild(fragment);

            var baseDtb = DtbFormat.Write(baseTree);
            var overlayDtbo = DtboFormat.Write(overlayTree);

            var result = DtboFormat.ApplyOverlay(baseDtb, overlayDtbo);

            Assert.NotNull(result);
            Assert.True(result.Length > 0);

            var mergedTree = FirmwareKit.DT.DeviceTree.FromDtb(result);
            var newProp = mergedTree.Root.Property("new-prop");
            Assert.NotNull(newProp);
        }

        [Fact]
        public void ApplyOverlay_NullBase_ThrowsArgumentNullException()
        {
            var overlay = new byte[] { 0xD0, 0x0D, 0xFE, 0xED };
            Assert.Throws<ArgumentNullException>(() => DtboFormat.ApplyOverlay(null!, overlay));
        }

        [Fact]
        public void ApplyOverlay_NullOverlay_ThrowsArgumentNullException()
        {
            var baseDtb = new byte[] { 0xD0, 0x0D, 0xFE, 0xED };
            Assert.Throws<ArgumentNullException>(() => DtboFormat.ApplyOverlay(baseDtb, null!));
        }

        [Fact]
        public void ApplyOverlays_MultipleOverlays_AppliesAllInSequence()
        {
            var baseTree = FirmwareKit.DT.DeviceTree.Create();
            baseTree.Root.SetPropertyString("compatible", "test-board");

            var overlay1 = new FirmwareKit.DT.DeviceTree();
            var frag1 = new DeviceTreeNode("fragment@0");
            frag1.AddProperty(new DeviceTreeProperty("target-path", System.Text.Encoding.UTF8.GetBytes("/\0")));
            var oc1 = new DeviceTreeNode("__overlay__");
            oc1.AddProperty(new DeviceTreeProperty("prop1", System.Text.Encoding.UTF8.GetBytes("value1\0")));
            frag1.AddChild(oc1);
            overlay1.Root.AddChild(frag1);

            var overlay2 = new FirmwareKit.DT.DeviceTree();
            var frag2 = new DeviceTreeNode("fragment@1");
            frag2.AddProperty(new DeviceTreeProperty("target-path", System.Text.Encoding.UTF8.GetBytes("/\0")));
            var oc2 = new DeviceTreeNode("__overlay__");
            oc2.AddProperty(new DeviceTreeProperty("prop2", System.Text.Encoding.UTF8.GetBytes("value2\0")));
            frag2.AddChild(oc2);
            overlay2.Root.AddChild(frag2);

            var baseDtb = DtbFormat.Write(baseTree);
            var overlay1Dtbo = DtboFormat.Write(overlay1);
            var overlay2Dtbo = DtboFormat.Write(overlay2);

            var result = DtboFormat.ApplyOverlays(baseDtb, new[] { overlay1Dtbo, overlay2Dtbo });

            Assert.NotNull(result);
            var mergedTree = FirmwareKit.DT.DeviceTree.FromDtb(result);
            Assert.NotNull(mergedTree.Root.Property("prop1"));
            Assert.NotNull(mergedTree.Root.Property("prop2"));
        }

        [Fact]
        public void ApplyOverlays_NullBase_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => DtboFormat.ApplyOverlays(null!, Array.Empty<byte[]>()));
        }

        [Fact]
        public void ApplyOverlays_NullOverlays_ThrowsArgumentNullException()
        {
            var baseDtb = new byte[40];
            Assert.Throws<ArgumentNullException>(() => DtboFormat.ApplyOverlays(baseDtb, null!));
        }

        [Fact]
        public void IsValidDtbo_ValidData_ReturnsTrue()
        {
            var tree = FirmwareKit.DT.DeviceTree.Create();
            var dtbData = DtboFormat.Write(tree);
            Assert.True(DtboFormat.IsValidDtbo(dtbData));
        }

        [Fact]
        public void IsValidDtbo_InvalidMagic_ReturnsFalse()
        {
            var data = new byte[40];
            Assert.False(DtboFormat.IsValidDtbo(data));
        }

        [Fact]
        public void IsValidDtbo_NullData_ReturnsFalse()
        {
            Assert.False(DtboFormat.IsValidDtbo(null!));
        }

        [Fact]
        public void IsValidDtbo_TooSmall_ReturnsFalse()
        {
            var data = new byte[10];
            Assert.False(DtboFormat.IsValidDtbo(data));
        }

        [Fact]
        public void ApplyOverlay_PropertyModification_OverwritesExistingProperty()
        {
            var baseTree = FirmwareKit.DT.DeviceTree.Create();
            baseTree.Root.SetPropertyString("status", "disabled");

            var overlayTree = new FirmwareKit.DT.DeviceTree();
            var frag = new DeviceTreeNode("fragment@0");
            frag.AddProperty(new DeviceTreeProperty("target-path", System.Text.Encoding.UTF8.GetBytes("/\0")));
            var oc = new DeviceTreeNode("__overlay__");
            oc.AddProperty(new DeviceTreeProperty("status", System.Text.Encoding.UTF8.GetBytes("okay\0")));
            frag.AddChild(oc);
            overlayTree.Root.AddChild(frag);

            var baseDtb = DtbFormat.Write(baseTree);
            var overlayDtbo = DtboFormat.Write(overlayTree);

            var result = DtboFormat.ApplyOverlay(baseDtb, overlayDtbo);
            var mergedTree = FirmwareKit.DT.DeviceTree.FromDtb(result);

            var statusProp = mergedTree.Root.Property("status");
            Assert.NotNull(statusProp);
            Assert.Equal("okay", statusProp.AsString());
        }

        [Fact]
        public void ApplyOverlay_AddsChildNode_ToTargetPath()
        {
            var baseTree = FirmwareKit.DT.DeviceTree.Create();
            baseTree.Root.AddChild("existing");

            var overlayTree = new FirmwareKit.DT.DeviceTree();
            var frag = new DeviceTreeNode("fragment@0");
            frag.AddProperty(new DeviceTreeProperty("target-path", System.Text.Encoding.UTF8.GetBytes("/\0")));
            var oc = new DeviceTreeNode("__overlay__");
            var newNode = new DeviceTreeNode("added-by-overlay");
            newNode.AddProperty(new DeviceTreeProperty("test", System.Text.Encoding.UTF8.GetBytes("value\0")));
            oc.AddChild(newNode);
            frag.AddChild(oc);
            overlayTree.Root.AddChild(frag);

            var baseDtb = DtbFormat.Write(baseTree);
            var overlayDtbo = DtboFormat.Write(overlayTree);

            var result = DtboFormat.ApplyOverlay(baseDtb, overlayDtbo);
            var mergedTree = FirmwareKit.DT.DeviceTree.FromDtb(result);

            var addedNode = mergedTree.Root.FindChild("added-by-overlay");
            Assert.NotNull(addedNode);
        }

        [Fact]
        public void ApplyOverlays_SkipsNullEntries()
        {
            var baseTree = FirmwareKit.DT.DeviceTree.Create();
            baseTree.Root.SetPropertyString("compatible", "test");
            var baseDtb = DtbFormat.Write(baseTree);

            var result = DtboFormat.ApplyOverlays(baseDtb, new byte[][] { null! });
            Assert.NotNull(result);
        }
    }
}
