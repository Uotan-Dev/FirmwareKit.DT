namespace FirmwareKit.DT.Tests.Building
{
    public class DeviceTreeInPlaceModifierTests
    {
        [Fact]
        public void Create_NullTree_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DeviceTreeInPlaceModifier.Create(null!));
        }

        [Fact]
        public void Create_WithTree_ShouldReturnModifier()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);
            Assert.Same(tree, modifier.Tree);
            Assert.False(modifier.IsModified);
        }

        [Fact]
        public void Create_WithBuffer_ShouldUseProvidedBuffer()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var buffer = new byte[4096];
            using var modifier = DeviceTreeInPlaceModifier.Create(tree, buffer);
            Assert.Same(tree, modifier.Tree);
        }

        [Fact]
        public void FromDtb_NullData_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DeviceTreeInPlaceModifier.FromDtb(null!));
        }

        [Fact]
        public void FromDtb_ShouldCreateModifier()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtb = tree.ToDtb();

            using var modifier = DeviceTreeInPlaceModifier.FromDtb(dtb);
            Assert.NotNull(modifier.Tree);
            Assert.Equal("test", modifier.Tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void SetPropertyInPlace_ShouldSetProperty()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.SetPropertyInPlace("/", "compatible", DeviceTreeProperty.CreateString("compatible", "modified").AsBytes());
            Assert.True(result);
            Assert.True(modifier.IsModified);
            Assert.Equal("modified", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void SetPropertyInPlace_NodeNotFound_ShouldReturnFalse()
        {
            var tree = new DeviceTree();
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.SetPropertyInPlace("/nonexistent", "prop", new byte[4]);
            Assert.False(result);
        }

        [Fact]
        public void SetStringPropertyInPlace_ShouldSetStringProperty()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.SetStringPropertyInPlace("/", "status", "okay");
            Assert.True(result);
            Assert.Equal("okay", tree.Root.Property("status")?.AsString());
        }

        [Fact]
        public void AddPropertyInPlace_ShouldAddProperty()
        {
            var tree = new DeviceTree();
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.AddPropertyInPlace("/", "newprop", DeviceTreeProperty.CreateString("newprop", "value").AsBytes());
            Assert.True(result);
            Assert.Equal("value", tree.Root.Property("newprop")?.AsString());
        }

        [Fact]
        public void AddPropertyInPlace_ExistingProperty_ShouldReturnFalse()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.AddPropertyInPlace("/", "compatible", new byte[4]);
            Assert.False(result);
        }

        [Fact]
        public void RemovePropertyInPlace_ShouldRemoveProperty()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.RemovePropertyInPlace("/", "compatible");
            Assert.True(result);
            Assert.Null(tree.Root.Property("compatible"));
        }

        [Fact]
        public void RemovePropertyInPlace_NonExistentProperty_ShouldReturnFalse()
        {
            var tree = new DeviceTree();
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.RemovePropertyInPlace("/", "nonexistent");
            Assert.False(result);
        }

        [Fact]
        public void AddNodeInPlace_ShouldAddNode()
        {
            var tree = new DeviceTree();
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var node = modifier.AddNodeInPlace("/", "newnode", "1000");
            Assert.NotNull(node);
            Assert.Equal("newnode", node.Name);
            Assert.Equal("1000", node.UnitAddress);
        }

        [Fact]
        public void AddNodeInPlace_ParentNotFound_ShouldReturnNull()
        {
            var tree = new DeviceTree();
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var node = modifier.AddNodeInPlace("/nonexistent", "child");
            Assert.Null(node);
        }

        [Fact]
        public void RemoveNodeInPlace_ShouldRemoveNode()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.RemoveNodeInPlace("/child");
            Assert.True(result);
            Assert.Null(tree.Root.FindChild("child"));
        }

        [Fact]
        public void RemoveNodeInPlace_RootNode_ShouldReturnFalse()
        {
            var tree = new DeviceTree();
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var result = modifier.RemoveNodeInPlace("/");
            Assert.False(result);
        }

        [Fact]
        public void Revert_ShouldRestoreOriginalState()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "original"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            modifier.SetStringPropertyInPlace("/", "compatible", "modified");
            Assert.Equal("modified", tree.Root.Property("compatible")?.AsString());

            modifier.Revert();
            Assert.Equal("original", tree.Root.Property("compatible")?.AsString());
            Assert.False(modifier.IsModified);
        }

        [Fact]
        public void Revert_NotModified_ShouldDoNothing()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            modifier.Revert();
            Assert.Equal("test", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void Commit_ShouldReturnDtbData()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            modifier.SetStringPropertyInPlace("/", "compatible", "modified");
            var dtb = modifier.Commit();
            Assert.NotEmpty(dtb);
            Assert.False(modifier.IsModified);
        }

        [Fact]
        public void GetStats_ShouldReturnStats()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);

            var stats = modifier.GetStats();
            Assert.Equal(1, stats.NodeCount);
            Assert.True(stats.PropertyCount >= 1);
            Assert.True(stats.WorkingBufferSize > 0);
            Assert.False(stats.IsModified);
        }

        [Fact]
        public void ModificationStats_BufferExpansionRatio_ShouldCalculate()
        {
            var stats = new ModificationStats
            {
                WorkingBufferSize = 200,
                OriginalBufferSize = 100,
                IsModified = true
            };
            Assert.Equal(2.0, stats.BufferExpansionRatio);
        }

        [Fact]
        public void ModificationStats_ZeroOriginalSize_ShouldReturnOne()
        {
            var stats = new ModificationStats
            {
                WorkingBufferSize = 0,
                OriginalBufferSize = 0
            };
            Assert.Equal(1.0, stats.BufferExpansionRatio);
        }
    }

    public class DeviceTreeInPlaceExtensionsTests
    {
        [Fact]
        public void CreateModifier_ShouldReturnModifier()
        {
            var tree = new DeviceTree();
            var modifier = tree.CreateModifier();
            Assert.NotNull(modifier);
            modifier.Dispose();
        }

        [Fact]
        public void ModifyInPlace_ShouldModifyAndReturnDtb()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var dtb = tree.ModifyInPlace(t =>
            {
                t.Root.SetPropertyString("compatible", "modified");
            });

            var result = DeviceTree.FromDtb(dtb);
            Assert.Equal("modified", result.Root.Property("compatible")?.AsString());
        }

    }

}
