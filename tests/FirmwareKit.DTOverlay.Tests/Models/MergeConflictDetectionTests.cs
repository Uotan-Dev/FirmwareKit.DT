namespace FirmwareKit.DTOverlay.Tests.Models
{
    public class MergeConflictDetectorExtendedTests
    {
        [Fact]
        public void DetectOverlayConflicts_LabelCollision_WithSymbolsNode()
        {
            var baseTree = new DeviceTree();
            var baseNode = new DeviceTreeNode("serial", "10000");
            baseNode.AddLabel("uart0");
            baseTree.Root.AddChild(baseNode);

            var baseSymbols = new DeviceTreeNode("__symbols__");
            baseSymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/serial@10000"));
            baseTree.Root.AddChild(baseSymbols);

            var overlay = new DeviceTree();
            var overlaySymbols = new DeviceTreeNode("__symbols__");
            overlaySymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/other"));
            overlay.Root.AddChild(overlaySymbols);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.LabelCollision);
        }

        [Fact]
        public void DetectOverlayConflicts_PropertyOverwrite_ShouldDetect()
        {
            var baseTree = new DeviceTree();
            var soc = new DeviceTreeNode("soc", "0");
            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            soc.AddChild(serial);
            baseTree.Root.AddChild(soc);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.PropertyOverwrite && c.PropertyName == "status");
        }

        [Fact]
        public void DetectOverlayConflicts_SamePropertyValue_NoConflict()
        {
            var baseTree = new DeviceTree();
            var soc = new DeviceTreeNode("soc", "0");
            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            soc.AddChild(serial);
            baseTree.Root.AddChild(soc);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.PropertyOverwrite);
        }

        [Fact]
        public void DetectOverlayConflicts_NoOverlayNode_NoConflict()
        {
            var baseTree = new DeviceTree();
            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));
            overlay.Root.AddChild(fragment);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Empty(conflicts);
        }

        [Fact]
        public void DetectOverlayConflicts_LabelCollision_WithBaseLabels()
        {
            var baseTree = new DeviceTree();
            var baseNode = new DeviceTreeNode("serial", "10000");
            baseNode.AddLabel("uart0");
            baseTree.Root.AddChild(baseNode);

            var overlay = new DeviceTree();
            var overlaySymbols = new DeviceTreeNode("__symbols__");
            overlaySymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/other"));
            overlay.Root.AddChild(overlaySymbols);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.LabelCollision);
        }

        [Fact]
        public void DetectConflicts_LabelCollision_ShouldDetect()
        {
            var source = new DeviceTree();
            var sourceNode = new DeviceTreeNode("node1");
            sourceNode.AddLabel("mylabel");
            source.Root.AddChild(sourceNode);

            var target = new DeviceTree();
            var targetNode = new DeviceTreeNode("node2");
            targetNode.AddLabel("mylabel");
            target.Root.AddChild(targetNode);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.LabelCollision);
        }

        [Fact]
        public void DetectConflicts_PropertyConflict_NestedNodes()
        {
            var source = new DeviceTree();
            var soc1 = new DeviceTreeNode("soc", "0");
            var serial1 = new DeviceTreeNode("serial", "10000");
            serial1.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            soc1.AddChild(serial1);
            source.Root.AddChild(soc1);

            var target = new DeviceTree();
            var soc2 = new DeviceTreeNode("soc", "0");
            var serial2 = new DeviceTreeNode("serial", "10000");
            serial2.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            soc2.AddChild(serial2);
            target.Root.AddChild(soc2);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.IncompatiblePropertyValue);
        }

        [Fact]
        public void DetectConflicts_PropertyConflict_BinaryValues()
        {
            var source = new DeviceTree();
            source.Root.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000, 0x100));

            var target = new DeviceTree();
            target.Root.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x2000, 0x200));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.IncompatiblePropertyValue);
        }

        [Fact]
        public void DetectOverlayConflicts_TargetByPhandle()
        {
            var baseTree = new DeviceTree();
            var baseNode = new DeviceTreeNode("serial", "10000");
            baseNode.Phandle = 5;
            baseNode.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            baseTree.Root.AddChild(baseNode);

            var overlay = new DeviceTree();
            var provider = new DeviceTreeNode("provider");
            provider.Phandle = 5;
            overlay.Root.AddChild(provider);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.PhandleCollision);
        }

        [Fact]
        public void DetectConflicts_NoOverlap_DifferentMemoryReservations()
        {
            var source = new DeviceTree();
            source.MemoryReservations.Add(new MemoryReservation(0x0000, 0x1000));
            source.MemoryReservations.Add(new MemoryReservation(0x5000, 0x1000));

            var target = new DeviceTree();
            target.MemoryReservations.Add(new MemoryReservation(0x2000, 0x1000));
            target.MemoryReservations.Add(new MemoryReservation(0x8000, 0x1000));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.MemoryReservationOverlap);
        }

        [Fact]
        public void DetectConflicts_AdjacentRanges_NoOverlap()
        {
            var source = new DeviceTree();
            source.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));

            var target = new DeviceTree();
            target.MemoryReservations.Add(new MemoryReservation(0x1100, 0x100));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.MemoryReservationOverlap);
        }
    }

}
