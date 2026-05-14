namespace FirmwareKit.DTOverlay.Tests.Operations
{
    public class NodeMergeStrategyTests
    {
        [Fact]
        public void MergeNodes_OverwriteStrategy_ShouldOverwriteProperty()
        {
            var target = new DeviceTreeNode("target");
            target.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            target.AddProperty(DeviceTreeProperty.CreateString("compatible", "old"));

            var source = new DeviceTreeNode("source");
            source.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var options = new MergeOptions { PropertyStrategy = MergeStrategy.Overwrite };
            var resolutions = ConfigurableNodeMerger.MergeNodes(source, target, options);

            Assert.Equal("okay", target.Property("status")?.AsString());
            Assert.Equal("old", target.Property("compatible")?.AsString());
            Assert.NotEmpty(resolutions);
        }

        [Fact]
        public void MergeNodes_PreserveExistingStrategy_ShouldNotOverwrite()
        {
            var target = new DeviceTreeNode("target");
            target.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            var source = new DeviceTreeNode("source");
            source.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            source.AddProperty(DeviceTreeProperty.CreateString("clock-frequency", "1000000"));

            var options = new MergeOptions { PropertyStrategy = MergeStrategy.PreserveExisting };
            var resolutions = ConfigurableNodeMerger.MergeNodes(source, target, options);

            Assert.Equal("disabled", target.Property("status")?.AsString());
            Assert.Equal("1000000", target.Property("clock-frequency")?.AsString());
        }

        [Fact]
        public void MergeNodes_MergeStringListsStrategy_ShouldMergeCompatible()
        {
            var target = new DeviceTreeNode("target");
            target.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board"));

            var source = new DeviceTreeNode("source");
            source.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,soc"));

            var options = new MergeOptions { PropertyStrategy = MergeStrategy.MergeStringLists };
            var resolutions = ConfigurableNodeMerger.MergeNodes(source, target, options);

            var merged = target.Property("compatible")?.AsStringList().ToList();
            Assert.NotNull(merged);
            Assert.Equal(2, merged!.Count);
            Assert.Contains("vendor,board", merged);
            Assert.Contains("vendor,soc", merged);
        }

        [Fact]
        public void MergeNodes_FailOnConflictStrategy_ShouldThrowOnConflict()
        {
            var target = new DeviceTreeNode("target");
            target.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            var source = new DeviceTreeNode("source");
            source.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var options = new MergeOptions { PropertyStrategy = MergeStrategy.FailOnConflict };

            Assert.Throws<OverlayException>(() =>
                ConfigurableNodeMerger.MergeNodes(source, target, options));
        }

        [Fact]
        public void MergeOptions_Default_ShouldHaveOverwriteStrategy()
        {
            var options = MergeOptions.Default;

            Assert.Equal(MergeStrategy.Overwrite, options.PropertyStrategy);
            Assert.Equal(MergeStrategy.Overwrite, options.NodeStrategy);
        }

        [Fact]
        public void MergeOptions_PreserveAll_ShouldHavePreserveExistingStrategy()
        {
            var options = MergeOptions.PreserveAll;

            Assert.Equal(MergeStrategy.PreserveExisting, options.PropertyStrategy);
            Assert.Equal(MergeStrategy.PreserveExisting, options.NodeStrategy);
        }

        [Fact]
        public void MergeOptions_Strict_ShouldHaveFailOnConflictStrategy()
        {
            var options = MergeOptions.Strict;

            Assert.Equal(MergeStrategy.FailOnConflict, options.PropertyStrategy);
            Assert.Equal(MergeStrategy.FailOnConflict, options.NodeStrategy);
        }

        [Fact]
        public void MergeConflictResolution_ShouldRecordConflicts()
        {
            var target = new DeviceTreeNode("target");
            target.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            var source = new DeviceTreeNode("source");
            source.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var options = new MergeOptions { PropertyStrategy = MergeStrategy.Overwrite };
            var resolutions = ConfigurableNodeMerger.MergeNodes(source, target, options);

            Assert.NotEmpty(resolutions);
            var conflict = resolutions.Find(r => r.PropertyName == "status");
            Assert.NotNull(conflict);
            Assert.Equal("status", conflict!.PropertyName);
            Assert.Equal(MergeStrategy.Overwrite, conflict.AppliedStrategy);
            Assert.True(conflict.WasResolved);
        }

        [Fact]
        public void ApplyOverlay_WithDefaultOptions_ShouldApplyOverlay()
        {
            var baseTree = new DeviceTree();
            baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            soc.AddChild(serial);
            baseTree.Root.AddChild(soc);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc/serial@10000"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var resolutions = ConfigurableNodeMerger.ApplyOverlay(baseTree, overlay, MergeOptions.Default);

            Assert.Equal("okay", serial.Property("status")?.AsString());
            Assert.NotEmpty(resolutions);
        }

        [Fact]
        public void ApplyOverlay_WithPreserveExisting_ShouldNotOverwriteBaseProperties()
        {
            var baseTree = new DeviceTree();
            baseTree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            soc.AddChild(serial);
            baseTree.Root.AddChild(soc);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc/serial@10000"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("new-prop", "value"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var resolutions = ConfigurableNodeMerger.ApplyOverlay(baseTree, overlay, MergeOptions.PreserveAll);

            Assert.Equal("disabled", serial.Property("status")?.AsString());
            Assert.Equal("value", serial.Property("new-prop")?.AsString());
        }

        [Fact]
        public void MergeOptions_PreserveProperties_ShouldNotOverwriteListedProperties()
        {
            var target = new DeviceTreeNode("target");
            target.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            target.AddProperty(DeviceTreeProperty.CreateString("compatible", "old"));

            var source = new DeviceTreeNode("source");
            source.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            source.AddProperty(DeviceTreeProperty.CreateString("compatible", "new"));

            var options = new MergeOptions { PropertyStrategy = MergeStrategy.Overwrite };
            options.PreserveProperties.Add("status");

            var resolutions = ConfigurableNodeMerger.MergeNodes(source, target, options);

            Assert.Equal("disabled", target.Property("status")?.AsString());
            Assert.Equal("new", target.Property("compatible")?.AsString());
        }

        [Fact]
        public void MergeOptions_SkipProperties_ShouldSkipListedProperties()
        {
            var target = new DeviceTreeNode("target");
            target.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            var source = new DeviceTreeNode("source");
            source.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            source.AddProperty(DeviceTreeProperty.CreateString("compatible", "new"));

            var options = new MergeOptions { PropertyStrategy = MergeStrategy.Overwrite };
            options.SkipProperties.Add("status");

            var resolutions = ConfigurableNodeMerger.MergeNodes(source, target, options);

            Assert.Equal("disabled", target.Property("status")?.AsString());
            Assert.Equal("new", target.Property("compatible")?.AsString());
        }
    }
}
