namespace FirmwareKit.DT.Tests.Query
{
    public class ConsistentDeviceTreeApiTests
    {
        [Fact]
        public void Constructor_NullTree_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new ConsistentDeviceTreeApi(null!));
        }

        [Fact]
        public void Constructor_NullBuffer_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => new ConsistentDeviceTreeApi(tree, null!));
        }

        [Fact]
        public void Root_ShouldReturnTreeRoot()
        {
            var tree = new DeviceTree();
            var api = new ConsistentDeviceTreeApi(tree);
            Assert.Same(tree.Root, api.Root);
        }

        [Fact]
        public void Version_ShouldReturnTreeVersion()
        {
            var tree = new DeviceTree();
            var api = new ConsistentDeviceTreeApi(tree);
            Assert.Equal(tree.Version, api.Version);
        }

        [Fact]
        public void FindNode_EmptyPath_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentException>(() => api.FindNode(""));
        }

        [Fact]
        public void FindNode_NullPath_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentException>(() => api.FindNode(null!));
        }

        [Fact]
        public void FindNode_ShouldFindNode()
        {
            var tree = new DeviceTree();
            tree.Root.AddChild(new DeviceTreeNode("serial", "10000"));
            var api = new ConsistentDeviceTreeApi(tree);

            var node = api.FindNode("/serial@10000");
            Assert.NotNull(node);
            Assert.Equal("serial", node.Name);
        }

        [Fact]
        public void FindNodeByPhandle_InvalidPhandle_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentException>(() => api.FindNodeByPhandle(FdtConstants.InvalidPhandle));
        }

        [Fact]
        public void FindNodeByAlias_EmptyAlias_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentException>(() => api.FindNodeByAlias(""));
        }

        [Fact]
        public void FindNodeByAlias_NoAliasesNode_ShouldReturnNull()
        {
            var api = ConsistentDeviceTreeApi.Create();
            var result = api.FindNodeByAlias("serial0");
            Assert.Null(result);
        }

        [Fact]
        public void FindNodeByAlias_ShouldFindNode()
        {
            var tree = new DeviceTree();
            var serial = new DeviceTreeNode("serial", "10000");
            serial.Phandle = 1;
            tree.Root.AddChild(serial);

            var aliases = new DeviceTreeNode("aliases");
            aliases.AddProperty(DeviceTreeProperty.CreateString("serial0", "/serial@10000"));
            tree.Root.AddChild(aliases);

            var api = new ConsistentDeviceTreeApi(tree);
            var result = api.FindNodeByAlias("serial0");
            Assert.NotNull(result);
            Assert.Equal("serial", result.Name);
        }

        [Fact]
        public void GetProperty_ShouldReturnProperty()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var api = new ConsistentDeviceTreeApi(tree);

            var prop = api.GetProperty(tree.Root, "compatible");
            Assert.NotNull(prop);
            Assert.Equal("test", prop.AsString());
        }

        [Fact]
        public void GetProperty_NullNode_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentNullException>(() => api.GetProperty(null!, "prop"));
        }

        [Fact]
        public void GetProperty_EmptyName_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentException>(() => api.GetProperty(api.Root, ""));
        }

        [Fact]
        public void SetProperty_ShouldSetProperty()
        {
            var tree = new DeviceTree();
            var api = new ConsistentDeviceTreeApi(tree);

            api.SetProperty(tree.Root, "compatible", System.Text.Encoding.UTF8.GetBytes("test"));
            Assert.Equal("test", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void SetProperty_NullNode_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentNullException>(() => api.SetProperty(null!, "prop", new byte[4]));
        }

        [Fact]
        public void SetProperty_NullValue_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentNullException>(() => api.SetProperty(api.Root, "prop", null!));
        }

        [Fact]
        public void RemoveProperty_ShouldRemoveProperty()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var api = new ConsistentDeviceTreeApi(tree);

            var result = api.RemoveProperty(tree.Root, "compatible");
            Assert.True(result);
            Assert.Null(tree.Root.Property("compatible"));
        }

        [Fact]
        public void RemoveProperty_NonExistent_ShouldReturnFalse()
        {
            var tree = new DeviceTree();
            var api = new ConsistentDeviceTreeApi(tree);

            var result = api.RemoveProperty(tree.Root, "nonexistent");
            Assert.False(result);
        }

        [Fact]
        public void AddNode_ShouldAddNode()
        {
            var tree = new DeviceTree();
            var api = new ConsistentDeviceTreeApi(tree);

            var node = api.AddNode(tree.Root, "child");
            Assert.NotNull(node);
            Assert.Equal("child", node.Name);
            Assert.Equal("child", tree.Root.FindChild("child")?.Name);
        }

        [Fact]
        public void AddNode_NullParent_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentNullException>(() => api.AddNode(null!, "child"));
        }

        [Fact]
        public void AddNode_EmptyName_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentException>(() => api.AddNode(api.Root, ""));
        }

        [Fact]
        public void RemoveNode_ShouldRemoveNode()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);
            var api = new ConsistentDeviceTreeApi(tree);

            var result = api.RemoveNode(child);
            Assert.True(result);
            Assert.Null(tree.Root.FindChild("child"));
        }

        [Fact]
        public void RemoveNode_NullNode_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<ArgumentNullException>(() => api.RemoveNode(null!));
        }

        [Fact]
        public void RemoveNode_RootNode_ShouldReturnFalse()
        {
            var tree = new DeviceTree();
            var api = new ConsistentDeviceTreeApi(tree);
            Assert.False(api.RemoveNode(tree.Root));
        }

        [Fact]
        public void Validate_ShouldReturnResult()
        {
            var api = ConsistentDeviceTreeApi.Create();
            var result = api.Validate();
            Assert.NotNull(result);
        }

        [Fact]
        public void ToDtb_ShouldReturnDtbData()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var api = new ConsistentDeviceTreeApi(tree);

            var dtb = api.ToDtb();
            Assert.NotEmpty(dtb);
        }

        [Fact]
        public void ToDts_ShouldReturnDtsString()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var api = new ConsistentDeviceTreeApi(tree);

            var dts = api.ToDts();
            Assert.Contains("compatible", dts);
        }

        [Fact]
        public void Resize_NoBuffer_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<InvalidOperationException>(() => api.Resize(2048));
        }

        [Fact]
        public void Pack_NoBuffer_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<InvalidOperationException>(() => api.Pack());
        }

        [Fact]
        public void OpenInto_NoBuffer_ShouldThrow()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Throws<InvalidOperationException>(() => api.OpenInto(new byte[100]));
        }

        [Fact]
        public void BufferSize_NoBuffer_ShouldReturnZero()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.Equal(0, api.BufferSize);
        }

        [Fact]
        public void MinimumSupportedVersion_ShouldReturnVersion()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.True(api.MinimumSupportedVersion > 0);
        }

        [Fact]
        public void MaximumSupportedVersion_ShouldReturnVersion()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.True(api.MaximumSupportedVersion >= api.MinimumSupportedVersion);
        }

        [Fact]
        public void IsVersionSupported_ShouldReturnTrueForValidVersions()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.True(api.IsVersionSupported(17));
        }

        [Fact]
        public void IsVersionSupported_ShouldReturnFalseForInvalidVersions()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.False(api.IsVersionSupported(0));
        }

        [Fact]
        public void SetPropertyString_ShouldSetStringProperty()
        {
            var api = ConsistentDeviceTreeApi.Create();
            api.SetPropertyString(api.Root, "compatible", "test");
            Assert.Equal("test", api.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void SetPropertyU32_ShouldSetUint32Property()
        {
            var api = ConsistentDeviceTreeApi.Create();
            api.SetPropertyU32(api.Root, "reg", 0x100000u);
            var result = api.Root.Property("reg")?.AsUInt32();
            Assert.NotNull(result);
            Assert.True(result > 0);
        }

        [Fact]
        public void GetPropertyString_ShouldGetStringProperty()
        {
            var api = ConsistentDeviceTreeApi.Create();
            api.SetPropertyString(api.Root, "compatible", "test");
            Assert.Equal("test", api.GetPropertyString(api.Root, "compatible"));
        }

        [Fact]
        public void GetPropertyU32_ShouldGetUint32Property()
        {
            var api = ConsistentDeviceTreeApi.Create();
            api.SetPropertyU32(api.Root, "reg", 0x100000u);
            var result = api.GetPropertyU32(api.Root, "reg");
            Assert.NotNull(result);
            Assert.True(result > 0);
        }

        [Fact]
        public void Create_Static_ShouldReturnApi()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.NotNull(api);
        }

        [Fact]
        public void FromDtb_Static_ShouldReturnApi()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtb = tree.ToDtb();

            var api = ConsistentDeviceTreeApi.FromDtb(dtb);
            Assert.NotNull(api);
            Assert.Equal("test", api.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void FromDts_Static_ShouldReturnApi()
        {
            var dts = "/dts-v1/;\n\n/ {\n\tcompatible = \"test\";\n};";
            var api = ConsistentDeviceTreeApi.FromDts(dts);
            Assert.NotNull(api);
            Assert.Equal("test", api.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void CreateWithBuffer_Static_ShouldReturnApiWithBuffer()
        {
            var api = ConsistentDeviceTreeApi.CreateWithBuffer(2048);
            Assert.NotNull(api);
            Assert.True(api.BufferSize > 0);
        }

        [Fact]
        public void ConvertToVersion_ShouldConvert()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var api = new ConsistentDeviceTreeApi(tree);

            var result = api.ConvertToVersion(17);
            Assert.NotEmpty(result);
        }

        [Fact]
        public void ConvertToVersion_UnsupportedVersion_ShouldThrow()
        {
            var tree = new DeviceTree();
            var api = new ConsistentDeviceTreeApi(tree);
            Assert.Throws<ArgumentException>(() => api.ConvertToVersion(99));
        }

        [Fact]
        public void ParseWithCompatibility_ShouldParse()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtb = tree.ToDtb();

            var api = ConsistentDeviceTreeApi.Create();
            var result = api.ParseWithCompatibility(dtb);
            Assert.NotNull(result);
        }

        [Fact]
        public void FreeSpace_NoBuffer_ShouldReturnNegativeOrZero()
        {
            var api = ConsistentDeviceTreeApi.Create();
            Assert.True(api.FreeSpace <= 0);
        }
    }

}
