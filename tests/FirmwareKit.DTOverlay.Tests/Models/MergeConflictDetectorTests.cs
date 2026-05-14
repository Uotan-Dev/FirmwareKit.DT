namespace FirmwareKit.DTOverlay.Tests.Models
{
    public class MergeConflictDetectorTests
    {
        [Fact]
        public void DetectConflicts_NoConflicts_ShouldReturnEmpty()
        {
            var source = new DeviceTree();
            source.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "source"));

            var target = new DeviceTree();
            target.Root.AddProperty(DeviceTreeProperty.CreateString("model", "target"));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Empty(conflicts);
        }

        [Fact]
        public void DetectConflicts_PropertyConflict_ShouldDetect()
        {
            var source = new DeviceTree();
            source.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "source"));

            var target = new DeviceTree();
            target.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "target"));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.NotEmpty(conflicts);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.IncompatiblePropertyValue);
        }

        [Fact]
        public void DetectConflicts_PhandleCollision_ShouldDetect()
        {
            var source = new DeviceTree();
            var sourceNode = new DeviceTreeNode("node1");
            sourceNode.Phandle = 1;
            source.Root.AddChild(sourceNode);

            var target = new DeviceTree();
            var targetNode = new DeviceTreeNode("node2");
            targetNode.Phandle = 1;
            target.Root.AddChild(targetNode);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.PhandleCollision);
        }

        [Fact]
        public void DetectConflicts_MemoryReservationOverlap_ShouldDetect()
        {
            var source = new DeviceTree();
            source.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));

            var target = new DeviceTree();
            target.MemoryReservations.Add(new MemoryReservation(0x1050, 0x100));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.MemoryReservationOverlap);
        }

        [Fact]
        public void DetectConflicts_NoMemoryOverlap_ShouldNotDetect()
        {
            var source = new DeviceTree();
            source.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));

            var target = new DeviceTree();
            target.MemoryReservations.Add(new MemoryReservation(0x2000, 0x100));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.MemoryReservationOverlap);
        }

        [Fact]
        public void DetectOverlayConflicts_NoConflicts_ShouldReturnEmpty()
        {
            var overlay = new DeviceTree();
            var baseTree = new DeviceTree();
            baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Empty(conflicts);
        }

        [Fact]
        public void DetectOverlayConflicts_PhandleCollision_ShouldDetect()
        {
            var overlay = new DeviceTree();
            var overlayNode = new DeviceTreeNode("node1");
            overlayNode.Phandle = 1;
            overlay.Root.AddChild(overlayNode);

            var baseTree = new DeviceTree();
            var baseNode = new DeviceTreeNode("node2");
            baseNode.Phandle = 1;
            baseTree.Root.AddChild(baseNode);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.PhandleCollision);
        }

        [Fact]
        public void MergeConflict_ToString_PropertyOverwrite()
        {
            var conflict = new MergeConflict(MergeConflictType.PropertyOverwrite, "/node", "compatible");
            var str = conflict.ToString();
            Assert.Contains("Property overwrite", str);
            Assert.Contains("compatible", str);
        }

        [Fact]
        public void MergeConflict_ToString_NodeOverwrite()
        {
            var conflict = new MergeConflict(MergeConflictType.NodeOverwrite, "/node");
            var str = conflict.ToString();
            Assert.Contains("Node overwrite", str);
        }

        [Fact]
        public void MergeConflict_ToString_PhandleCollision()
        {
            var conflict = new MergeConflict(MergeConflictType.PhandleCollision, "/node",
                sourceDescription: "source", targetDescription: "target");
            var str = conflict.ToString();
            Assert.Contains("Phandle collision", str);
        }

        [Fact]
        public void MergeConflict_ToString_LabelCollision()
        {
            var conflict = new MergeConflict(MergeConflictType.LabelCollision, "/node",
                sourceValue: "mylabel");
            var str = conflict.ToString();
            Assert.Contains("Label collision", str);
            Assert.Contains("mylabel", str);
        }

        [Fact]
        public void MergeConflict_ToString_MemoryReservationOverlap()
        {
            var conflict = new MergeConflict(MergeConflictType.MemoryReservationOverlap, "/",
                sourceValue: 0x1000UL);
            var str = conflict.ToString();
            Assert.Contains("Memory reservation overlap", str);
        }

        [Fact]
        public void MergeConflict_ToString_IncompatiblePropertyValue()
        {
            var conflict = new MergeConflict(MergeConflictType.IncompatiblePropertyValue, "/node",
                "compatible", sourceValue: "a", targetValue: "b");
            var str = conflict.ToString();
            Assert.Contains("Incompatible property value", str);
        }

        [Fact]
        public void MergeConflict_Properties_ShouldBeSet()
        {
            var conflict = new MergeConflict(
                MergeConflictType.PropertyOverwrite,
                "/test/path",
                "compatible",
                "source desc",
                "target desc",
                "source val",
                "target val");

            Assert.Equal(MergeConflictType.PropertyOverwrite, conflict.Type);
            Assert.Equal("/test/path", conflict.Path);
            Assert.Equal("compatible", conflict.PropertyName);
            Assert.Equal("source desc", conflict.SourceDescription);
            Assert.Equal("target desc", conflict.TargetDescription);
            Assert.Equal("source val", conflict.SourceValue);
            Assert.Equal("target val", conflict.TargetValue);
        }

        [Fact]
        public void DetectConflicts_SamePropertyValue_ShouldNotConflict()
        {
            var source = new DeviceTree();
            source.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "same"));

            var target = new DeviceTree();
            target.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "same"));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.IncompatiblePropertyValue && c.PropertyName == "compatible");
        }
    }

}
