namespace FirmwareKit.DTOverlay.Tests.Operations
{
    public class OverlayPreviewTests
    {
        private static DeviceTree BuildBaseTree()
        {
            var root = new DeviceTreeNode("");
            root.AddProperty(new DeviceTreeProperty("compatible", "test,vendor\0"u8.ToArray()));
            root.AddProperty(new DeviceTreeProperty("#address-cells", new byte[] { 0, 0, 0, 1 }));
            root.AddProperty(new DeviceTreeProperty("#size-cells", new byte[] { 0, 0, 0, 1 }));

            var serial = new DeviceTreeNode("serial@10000");
            serial.AddProperty(new DeviceTreeProperty("status", "okay\0"u8.ToArray()));
            root.AddChild(serial);

            return new DeviceTree(root);
        }

        private static DeviceTree BuildOverlayTree()
        {
            var root = new DeviceTreeNode("");
            root.AddProperty(new DeviceTreeProperty("compatible", "test,vendor\0"u8.ToArray()));

            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(new DeviceTreeProperty("target-path", "/\0"u8.ToArray()));

            var overlay = new DeviceTreeNode("__overlay__");
            var newDevice = new DeviceTreeNode("new-device");
            newDevice.AddProperty(new DeviceTreeProperty("compatible", "test,new-device\0"u8.ToArray()));
            overlay.AddChild(newDevice);
            fragment.AddChild(overlay);
            root.AddChild(fragment);

            return new DeviceTree(root);
        }

        [Fact]
        public void PreviewOverlay_WithValidOverlay_ShouldReturnPreviewResult()
        {
            var baseTree = BuildBaseTree();
            var overlay = BuildOverlayTree();
            var manager = new DeviceTreeOverlayManager(baseTree);

            var result = manager.PreviewOverlay(overlay);

            Assert.NotNull(result);
        }

        [Fact]
        public void PreviewOverlay_ShouldReturnChangesAndConflicts()
        {
            var baseTree = BuildBaseTree();
            var overlay = BuildOverlayTree();
            var manager = new DeviceTreeOverlayManager(baseTree);

            var result = manager.PreviewOverlay(overlay);

            Assert.NotNull(result.Changes);
            Assert.NotNull(result.Conflicts);
        }

        [Fact]
        public void TryPreviewOverlay_WithValidOverlay_ShouldReturnSuccessfulResult()
        {
            var baseTree = BuildBaseTree();
            var overlay = BuildOverlayTree();
            var manager = new DeviceTreeOverlayManager(baseTree);

            var result = manager.TryPreviewOverlay(overlay);

            Assert.NotNull(result);
            Assert.True(result.CanApply);
        }

        [Fact]
        public void TryPreviewOverlay_WithNullOverlay_ShouldReturnFailureResult()
        {
            var baseTree = BuildBaseTree();
            var manager = new DeviceTreeOverlayManager(baseTree);

            var result = manager.TryPreviewOverlay(null!);

            Assert.NotNull(result);
            Assert.False(result.CanApply);
            Assert.NotNull(result.ErrorMessage);
        }

        [Fact]
        public void PreviewOverlay_WithNullOverlay_ShouldThrowArgumentNullException()
        {
            var baseTree = BuildBaseTree();
            var manager = new DeviceTreeOverlayManager(baseTree);

            Assert.Throws<ArgumentNullException>(() => manager.PreviewOverlay(null!));
        }

        [Fact]
        public void PreviewOverlay_ShouldNotModifyBaseTree()
        {
            var baseTree = BuildBaseTree();
            var originalCompatible = baseTree.Root.Property("compatible")!.AsBytes().ToArray();
            var overlay = BuildOverlayTree();
            var manager = new DeviceTreeOverlayManager(baseTree);

            manager.PreviewOverlay(overlay);

            var currentCompatible = baseTree.Root.Property("compatible")!.AsBytes().ToArray();
            Assert.Equal(originalCompatible, currentCompatible);
        }

        [Fact]
        public void OverlayChangeType_ShouldHaveExpectedValues()
        {
            Assert.True(Enum.IsDefined(typeof(OverlayChangeType), OverlayChangeType.NodeAdded));
            Assert.True(Enum.IsDefined(typeof(OverlayChangeType), OverlayChangeType.NodeRemoved));
            Assert.True(Enum.IsDefined(typeof(OverlayChangeType), OverlayChangeType.PropertyAdded));
            Assert.True(Enum.IsDefined(typeof(OverlayChangeType), OverlayChangeType.PropertyModified));
            Assert.True(Enum.IsDefined(typeof(OverlayChangeType), OverlayChangeType.PropertyRemoved));
        }

        [Fact]
        public void OverlayConflictType_ShouldHaveExpectedValues()
        {
            Assert.True(Enum.IsDefined(typeof(OverlayConflictType), OverlayConflictType.PropertyConflict));
            Assert.True(Enum.IsDefined(typeof(OverlayConflictType), OverlayConflictType.NodeConflict));
            Assert.True(Enum.IsDefined(typeof(OverlayConflictType), OverlayConflictType.PhandleConflict));
        }

        [Fact]
        public void OverlayChange_ToString_NodeAdded_ShouldFormat()
        {
            var change = new OverlayChange
            {
                ChangeType = OverlayChangeType.NodeAdded,
                NodePath = "/soc/new-device"
            };

            var str = change.ToString();
            Assert.Contains("NodeAdded", str);
            Assert.Contains("/soc/new-device", str);
        }

        [Fact]
        public void OverlayChange_ToString_PropertyModified_ShouldFormat()
        {
            var change = new OverlayChange
            {
                ChangeType = OverlayChangeType.PropertyModified,
                NodePath = "/soc/serial",
                PropertyName = "status"
            };

            var str = change.ToString();
            Assert.Contains("PropertyModified", str);
            Assert.Contains("status", str);
        }

        [Fact]
        public void OverlayConflict_ToString_ShouldFormat()
        {
            var conflict = new OverlayConflict
            {
                ConflictType = OverlayConflictType.PropertyConflict,
                NodePath = "/soc/serial",
                PropertyName = "status",
                Description = "Property value conflict"
            };

            var str = conflict.ToString();
            Assert.Contains("PropertyConflict", str);
            Assert.Contains("Property value conflict", str);
        }

        [Fact]
        public void OverlayPreviewResult_CanApplyTrue_ShouldFormatToString()
        {
            var result = new OverlayPreviewResult
            {
                CanApply = true,
                Changes = new List<OverlayChange>().AsReadOnly(),
                Conflicts = new List<OverlayConflict>().AsReadOnly()
            };

            var str = result.ToString();
            Assert.Contains("CanApply: true", str);
        }

        [Fact]
        public void OverlayPreviewResult_CanApplyFalse_ShouldFormatToString()
        {
            var result = new OverlayPreviewResult
            {
                CanApply = false,
                ErrorMessage = "Test error"
            };

            var str = result.ToString();
            Assert.Contains("CanApply: false", str);
            Assert.Contains("Test error", str);
        }

        [Fact]
        public void OverlayChange_Properties_ShouldBeSettable()
        {
            var change = new OverlayChange
            {
                ChangeType = OverlayChangeType.PropertyAdded,
                NodePath = "/test",
                PropertyName = "new-prop",
                OldValue = null,
                NewValue = new byte[] { 1, 2, 3 }
            };

            Assert.Equal(OverlayChangeType.PropertyAdded, change.ChangeType);
            Assert.Equal("/test", change.NodePath);
            Assert.Equal("new-prop", change.PropertyName);
            Assert.Null(change.OldValue);
            Assert.Equal(new byte[] { 1, 2, 3 }, change.NewValue);
        }

        [Fact]
        public void OverlayConflict_Properties_ShouldBeSettable()
        {
            var conflict = new OverlayConflict
            {
                ConflictType = OverlayConflictType.PhandleConflict,
                NodePath = "/soc",
                PropertyName = "phandle",
                Description = "Duplicate phandle",
                ExistingValue = new byte[] { 0, 0, 0, 1 },
                OverlayValue = new byte[] { 0, 0, 0, 1 }
            };

            Assert.Equal(OverlayConflictType.PhandleConflict, conflict.ConflictType);
            Assert.Equal("/soc", conflict.NodePath);
            Assert.Equal("phandle", conflict.PropertyName);
            Assert.Equal("Duplicate phandle", conflict.Description);
        }

        [Fact]
        public void OverlayChange_ToString_PropertyAdded_ShouldFormat()
        {
            var change = new OverlayChange
            {
                ChangeType = OverlayChangeType.PropertyAdded,
                NodePath = "/device",
                PropertyName = "clocks"
            };

            Assert.Contains("PropertyAdded", change.ToString());
        }

        [Fact]
        public void OverlayChange_ToString_PropertyRemoved_ShouldFormat()
        {
            var change = new OverlayChange
            {
                ChangeType = OverlayChangeType.PropertyRemoved,
                NodePath = "/device",
                PropertyName = "old-prop"
            };

            Assert.Contains("PropertyRemoved", change.ToString());
        }

        [Fact]
        public void OverlayChange_ToString_NodeRemoved_ShouldFormat()
        {
            var change = new OverlayChange
            {
                ChangeType = OverlayChangeType.NodeRemoved,
                NodePath = "/old-node"
            };

            Assert.Contains("NodeRemoved", change.ToString());
        }
    }
}
