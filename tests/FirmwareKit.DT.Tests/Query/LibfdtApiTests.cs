namespace FirmwareKit.DT.Tests.Query
{
    public class LibfdtApiTests
    {
        [Fact]
        public void GetAddressCells_NodeHasProperty_ReturnsValue()
        {
            var node = new DeviceTreeNode("bus");
            node.SetPropertyCells("#address-cells", 2);

            Assert.Equal(2u, node.GetAddressCells());
        }

        [Fact]
        public void GetAddressCells_NodeMissing_InheritsFromParent()
        {
            var parent = new DeviceTreeNode("parent");
            parent.SetPropertyCells("#address-cells", 1);

            var child = new DeviceTreeNode("child") { Parent = parent };

            Assert.Equal(1u, child.GetAddressCells());
        }

        [Fact]
        public void GetAddressCells_NoPropertyAnywhere_DefaultsToTwo()
        {
            var node = new DeviceTreeNode("leaf");

            Assert.Equal(2u, node.GetAddressCells());
        }

        [Fact]
        public void GetAddressCells_GrandchildInheritsFromGrandparent()
        {
            var root = new DeviceTreeNode("root");
            root.SetPropertyCells("#address-cells", 3);

            var child = new DeviceTreeNode("child") { Parent = root };
            var grandchild = new DeviceTreeNode("grandchild") { Parent = child };

            Assert.Equal(3u, grandchild.GetAddressCells());
        }

        [Fact]
        public void GetSizeCells_NodeHasProperty_ReturnsValue()
        {
            var node = new DeviceTreeNode("bus");
            node.SetPropertyCells("#size-cells", 2);

            Assert.Equal(2u, node.GetSizeCells());
        }

        [Fact]
        public void GetSizeCells_NodeMissing_InheritsFromParent()
        {
            var parent = new DeviceTreeNode("parent");
            parent.SetPropertyCells("#size-cells", 0);

            var child = new DeviceTreeNode("child") { Parent = parent };

            Assert.Equal(0u, child.GetSizeCells());
        }

        [Fact]
        public void GetSizeCells_NoPropertyAnywhere_DefaultsToOne()
        {
            var node = new DeviceTreeNode("leaf");

            Assert.Equal(1u, node.GetSizeCells());
        }

        [Fact]
        public void SetName_SimpleName_UpdatesNameOnly()
        {
            var node = new DeviceTreeNode("oldname");

            node.SetName("newname");

            Assert.Equal("newname", node.Name);
            Assert.Null(node.UnitAddress);
            Assert.Equal("newname", node.FullName);
        }

        [Fact]
        public void SetName_WithUnitAddress_SplitsCorrectly()
        {
            var node = new DeviceTreeNode("old");

            node.SetName("serial@10000");

            Assert.Equal("serial", node.Name);
            Assert.Equal("10000", node.UnitAddress);
            Assert.Equal("serial@10000", node.FullName);
        }

        [Fact]
        public void SetName_NullOrEmpty_ThrowsException()
        {
            var node = new DeviceTreeNode("test");

            Assert.Throws<ArgumentNullException>(() => node.SetName(null!));
            Assert.Throws<ArgumentNullException>(() => node.SetName(string.Empty));
        }

        [Fact]
        public void SetName_InvalidatesPathCache()
        {
            var root = new DeviceTreeNode("root");
            var child = root.AddChild("oldchild");

            var pathBefore = child.Path;
            child.SetName("newchild");

            Assert.NotEqual(pathBefore, child.Path);
            Assert.EndsWith("/newchild", child.Path);
        }

        [Fact]
        public void IsCompatible_ExactMatch_ReturnsTrue()
        {
            var node = new DeviceTreeNode("device");
            node.SetPropertyString("compatible", "vendor,device-v1");

            Assert.True(node.IsCompatible("vendor,device-v1"));
        }

        [Fact]
        public void IsCompatible_CaseInsensitiveMatch_ReturnsTrue()
        {
            var node = new DeviceTreeNode("device");
            node.SetPropertyString("compatible", "Vendor,Device");

            Assert.True(node.IsCompatible("vendor,device"));
        }

        [Fact]
        public void IsCompatible_MultipleCompatibles_MatchesAny()
        {
            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,dev-a", "vendor,dev-b", "generic-dev"));

            Assert.True(node.IsCompatible("vendor,dev-b"));
            Assert.True(node.IsCompatible("generic-dev"));
        }

        [Fact]
        public void IsCompatible_NoMatch_ReturnsFalse()
        {
            var node = new DeviceTreeNode("device");
            node.SetPropertyString("compatible", "vendor,device-v1");

            Assert.False(node.IsCompatible("other,device"));
        }

        [Fact]
        public void IsCompatible_NoCompatibleProperty_ReturnsFalse()
        {
            var node = new DeviceTreeNode("device");

            Assert.False(node.IsCompatible("anything"));
        }

        [Fact]
        public void IsCompatible_NullOrEmpty_ReturnsFalse()
        {
            var node = new DeviceTreeNode("device");
            node.SetPropertyString("compatible", "vendor,dev");

            Assert.False(node.IsCompatible(null!));
            Assert.False(node.IsCompatible(string.Empty));
        }

        [Fact]
        public void RemoveMemoryReservation_ValidIndex_RemovesAndReturnsTrue()
        {
            var tree = new DeviceTree();
            tree.AddMemoryReservation(0x1000, 0x100);
            tree.AddMemoryReservation(0x2000, 0x200);

            var result = tree.RemoveMemoryReservation(0);

            Assert.True(result);
            Assert.Single(tree.MemoryReservations);
            Assert.Equal(0x2000ul, tree.MemoryReservations[0].Address);
        }

        [Fact]
        public void RemoveMemoryReservation_InvalidIndex_ReturnsFalse()
        {
            var tree = new DeviceTree();
            tree.AddMemoryReservation(0x1000, 0x100);

            Assert.False(tree.RemoveMemoryReservation(-1));
            Assert.False(tree.RemoveMemoryReservation(1));
            Assert.Single(tree.MemoryReservations);
        }

        [Fact]
        public void NopProperty_ExistingProperty_MarksAsNop()
        {
            var tree = new DeviceTree();
            tree.Root.SetPropertyString("status", "okay");

            using var modifier = DeviceTreeInPlaceModifier.Create(tree);
            var result = modifier.NopProperty("/", "status");

            Assert.True(result);
            Assert.True(modifier.IsModified);

            var prop = modifier.Tree.Root.Property("status");
            Assert.NotNull(prop);
            Assert.Equal(0, prop!.Length);
        }

        [Fact]
        public void NopProperty_NonExistentProperty_ReturnsFalse()
        {
            var tree = new DeviceTree();

            using var modifier = DeviceTreeInPlaceModifier.Create(tree);
            var result = modifier.NopProperty("/", "nonexistent");

            Assert.False(result);
            Assert.False(modifier.IsModified);
        }

        [Fact]
        public void NopProperty_NonExistentNode_ReturnsFalse()
        {
            var tree = new DeviceTree();

            using var modifier = DeviceTreeInPlaceModifier.Create(tree);
            var result = modifier.NopProperty("/nonexistent", "prop");

            Assert.False(result);
        }

        [Fact]
        public void NopNode_ExistingNode_MarksAsNop()
        {
            var tree = new DeviceTree();
            tree.Root.AddChild("removable");

            using var modifier = DeviceTreeInPlaceModifier.Create(tree);
            var result = modifier.NopNode("/removable");

            Assert.True(result);
            Assert.True(modifier.IsModified);

            var node = modifier.Tree.FindNode("/removable");
            Assert.NotNull(node);
            Assert.True(node!.IsNop);
        }

        [Fact]
        public void NopNode_RootNode_ReturnsFalse()
        {
            var tree = new DeviceTree();

            using var modifier = DeviceTreeInPlaceModifier.Create(tree);
            var result = modifier.NopNode("/");

            Assert.False(result);
        }

        [Fact]
        public void NopNode_NonExistentNode_ReturnsFalse()
        {
            var tree = new DeviceTree();

            using var modifier = DeviceTreeInPlaceModifier.Create(tree);
            var result = modifier.NopNode("/nonexistent");

            Assert.False(result);
        }

        [Fact]
        public void AppendValue_AppendsDataCorrectly()
        {
            var prop = DeviceTreeProperty.CreateCells("test", 1, 2);

            prop.AppendUInt32(3);

            Assert.Equal(12, prop.Length);
            var cells = prop.AsCellList();
            Assert.Equal(3, cells.Length);
            Assert.Equal(1u, cells[0]);
            Assert.Equal(2u, cells[1]);
            Assert.Equal(3u, cells[2]);
        }

        [Fact]
        public void AppendString_AppendsNullTerminatedString()
        {
            var prop = DeviceTreeProperty.CreateString("test", "first");

            prop.AppendString("second");

            var strings = prop.AsStringList().ToList();
            Assert.Equal(2, strings.Count);
            Assert.Equal("first", strings[0]);
            Assert.Equal("second", strings[1]);
        }

        [Fact]
        public void AppendUInt64_AppendsCorrectly()
        {
            var prop = DeviceTreeProperty.CreateU64("test", 0x1000);

            prop.AppendUInt64(0x2000);

            Assert.Equal(16, prop.Length);
            Assert.Equal(0x1000ul, prop.AsUInt64());
        }

        [Fact]
        public void MarkAsNop_And_IsNop_WorkCorrectly()
        {
            var node = new DeviceTreeNode("test");

            Assert.False(node.IsNop);

            node.MarkAsNop();

            Assert.True(node.IsNop);

            node.UnmarkNop();

            Assert.False(node.IsNop);
        }

        [Fact]
        public void DtsFormat_Parse_WithIncludePaths_ProcessesDefines()
        {
            var source = @"
    #define MY_COMPAT ""test,device""
    /dts-v1/;
    / {
        compatible = MY_COMPAT;
    };";

            var tree = DtsFormat.Parse(source, includePaths: null);

            Assert.NotNull(tree);
            Assert.True(tree.Root.IsCompatible("test,device"));
        }

        [Fact]
        public void DeviceTree_FromDts_WithPreprocessor_Works()
        {
            var source = @"
    #define COMPAT_STR ""acme,widget""
    /dts-v1/;
    / {
        compatible = COMPAT_STR;
    };";

            var tree = DeviceTree.FromDts(source, includePaths: null);

            Assert.NotNull(tree);
            Assert.True(tree.Root.IsCompatible("acme,widget"));
        }

        [Fact]
        public void DeviceTree_LoadDtsFile_WithPreprocessor_OverloadExists()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                File.WriteAllText(tempFile, @"
    #define VAL 42
    /dts-v1/;
    / {
        magic = <VAL>;
    };");

                var tree = DeviceTree.LoadDtsFile(tempFile, includePaths: null);

                Assert.NotNull(tree);
                var prop = tree.Root.Property("magic");
                Assert.NotNull(prop);
                Assert.Equal(42u, prop!.AsUInt32());
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }
    }

}
