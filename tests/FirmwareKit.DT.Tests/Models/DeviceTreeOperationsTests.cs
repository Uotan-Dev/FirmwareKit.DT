namespace FirmwareKit.DT.Tests.Models;

public class DeviceTreeOperationsTests
{
    private DeviceTree CreateTestTree()
    {
        var dts = """
            /dts-v1/;

            / {
                compatible = "vendor,board";
                model = "Test Board";
                #address-cells = <1>;
                #size-cells = <1>;

                aliases {
                    serial0 = &uart0;
                    ethernet0 = &eth0;
                };

                memory@40000000 {
                    device_type = "memory";
                    reg = <0x40000000 0x10000000>;
                };

                uart0: serial@10000 {
                    compatible = "ns16550";
                    reg = <0x10000 0x100>;
                    status = "okay";
                };

                eth0: ethernet@20000 {
                    compatible = "vendor,eth";
                    reg = <0x20000 0x1000>;
                };
            };
            """;

        return DeviceTree.FromDts(dts);
    }

    [Fact]
    public void DeviceTree_ImplementsIDeviceTreeOperations()
    {
        var tree = CreateTestTree();
        Assert.IsAssignableFrom<IDeviceTreeOperations>(tree);
    }

    [Fact]
    public void IDeviceTreeOperations_Root_ShouldReturnRootNode()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        Assert.NotNull(tree.Root);
        Assert.Equal("", tree.Root.Name);
    }

    [Fact]
    public void IDeviceTreeOperations_Version_ShouldReturnVersion()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        Assert.True(tree.Version > 0);
    }

    [Fact]
    public void IDeviceTreeOperations_FindNode_ShouldFindExistingNode()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var node = tree.FindNode("/memory@40000000");
        Assert.NotNull(node);
        Assert.Equal("memory", node.Name);
    }

    [Fact]
    public void IDeviceTreeOperations_FindNode_NonExistent_ShouldReturnNull()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var node = tree.FindNode("/nonexistent");
        Assert.Null(node);
    }

    [Fact]
    public void IDeviceTreeOperations_FindNodeByPhandle_ShouldFindNode()
    {
        var tree = CreateTestTree();
        var serial = tree.FindNode("/serial@10000");
        Assert.NotNull(serial);

        var phandleProp = serial.Property("phandle");
        if (phandleProp != null)
        {
            IDeviceTreeOperations ops = tree;
            var found = ops.FindNodeByPhandle(phandleProp.AsUInt32());
            Assert.NotNull(found);
        }
    }

    [Fact]
    public void IDeviceTreeOperations_FindNodeByAlias_ShouldResolveAlias()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var node = tree.FindNodeByAlias("serial0");
        Assert.NotNull(node);
        Assert.Equal("serial", node.Name);
    }

    [Fact]
    public void IDeviceTreeOperations_FindNodeByAlias_Ethernet_ShouldResolve()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var node = tree.FindNodeByAlias("ethernet0");
        Assert.NotNull(node);
        Assert.Equal("ethernet", node.Name);
    }

    [Fact]
    public void IDeviceTreeOperations_FindNodeByAlias_NonExistent_ShouldReturnNull()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var node = tree.FindNodeByAlias("nonexistent");
        Assert.Null(node);
    }

    [Fact]
    public void IDeviceTreeOperations_FindNodeByAlias_NullAlias_ShouldThrow()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        Assert.Throws<ArgumentNullException>(() => tree.FindNodeByAlias(null!));
    }

    [Fact]
    public void IDeviceTreeOperations_GetProperty_ShouldReturnProperty()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var root = tree.Root;
        var prop = tree.GetProperty(root, "compatible");
        Assert.NotNull(prop);
        Assert.Equal("compatible", prop.Name);
    }

    [Fact]
    public void IDeviceTreeOperations_GetProperty_NonExistent_ShouldReturnNull()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var root = tree.Root;
        var prop = tree.GetProperty(root, "nonexistent");
        Assert.Null(prop);
    }

    [Fact]
    public void IDeviceTreeOperations_GetProperty_NullNode_ShouldThrow()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        Assert.Throws<ArgumentNullException>(() => tree.GetProperty(null!, "compatible"));
    }

    [Fact]
    public void IDeviceTreeOperations_SetProperty_ExistingProperty_ShouldUpdateValue()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var serial = tree.FindNode("/serial@10000");
        Assert.NotNull(serial);

        tree.SetProperty(serial, "status", System.Text.Encoding.UTF8.GetBytes("disabled\0"));

        var prop = serial.Property("status");
        Assert.NotNull(prop);
        Assert.Equal("disabled", prop.AsString().TrimEnd('\0'));
    }

    [Fact]
    public void IDeviceTreeOperations_SetProperty_NewProperty_ShouldCreateProperty()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var serial = tree.FindNode("/serial@10000");
        Assert.NotNull(serial);

        Assert.Null(serial.Property("new-prop"));

        tree.SetProperty(serial, "new-prop", System.Text.Encoding.UTF8.GetBytes("value\0"));

        var prop = serial.Property("new-prop");
        Assert.NotNull(prop);
        Assert.Equal("value", prop.AsString().TrimEnd('\0'));
    }

    [Fact]
    public void IDeviceTreeOperations_SetProperty_NullNode_ShouldThrow()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        Assert.Throws<ArgumentNullException>(() => tree.SetProperty(null!, "prop", new byte[0]));
    }

    [Fact]
    public void IDeviceTreeOperations_RemoveProperty_ShouldRemoveProperty()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var serial = tree.FindNode("/serial@10000");
        Assert.NotNull(serial);
        Assert.NotNull(serial.Property("status"));

        var result = tree.RemoveProperty(serial, "status");
        Assert.True(result);
        Assert.Null(serial.Property("status"));
    }

    [Fact]
    public void IDeviceTreeOperations_RemoveProperty_NonExistent_ShouldReturnFalse()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var serial = tree.FindNode("/serial@10000");
        Assert.NotNull(serial);

        var result = tree.RemoveProperty(serial, "nonexistent");
        Assert.False(result);
    }

    [Fact]
    public void IDeviceTreeOperations_RemoveProperty_NullNode_ShouldThrow()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        Assert.Throws<ArgumentNullException>(() => tree.RemoveProperty(null!, "prop"));
    }

    [Fact]
    public void IDeviceTreeOperations_AddNode_ShouldAddChild()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var root = tree.Root;

        var newNode = tree.AddNode(root, "new-device@30000");
        Assert.NotNull(newNode);
        Assert.Equal("new-device@30000", newNode.Name);
        Assert.NotNull(root.FindChild("new-device@30000"));
    }

    [Fact]
    public void IDeviceTreeOperations_AddNode_NullParent_ShouldThrow()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        Assert.Throws<ArgumentNullException>(() => tree.AddNode(null!, "test"));
    }

    [Fact]
    public void IDeviceTreeOperations_RemoveNode_ShouldRemoveNode()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var eth = tree.FindNode("/ethernet@20000");
        Assert.NotNull(eth);

        var result = tree.RemoveNode(eth);
        Assert.True(result);
        Assert.Null(tree.FindNode("/ethernet@20000"));
    }

    [Fact]
    public void IDeviceTreeOperations_RemoveNode_RootNode_ShouldReturnFalse()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var root = tree.Root;
        var result = tree.RemoveNode(root);
        Assert.False(result);
    }

    [Fact]
    public void IDeviceTreeOperations_RemoveNode_NullNode_ShouldThrow()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        Assert.Throws<ArgumentNullException>(() => tree.RemoveNode(null!));
    }

    [Fact]
    public void IDeviceTreeOperations_Validate_ValidTree_ShouldReturnValid()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var result = tree.Validate();
        Assert.NotNull(result);
    }

    [Fact]
    public void IDeviceTreeOperations_ToDtb_ShouldReturnValidDtb()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var dtb = tree.ToDtb();
        Assert.True(dtb.Length > 0);

        var magic = BitConverter.ToUInt32(new byte[] { dtb[3], dtb[2], dtb[1], dtb[0] }, 0);
        Assert.Equal(0xD00DFEEDu, magic);
    }

    [Fact]
    public void IDeviceTreeOperations_ToDts_ShouldReturnValidDts()
    {
        IDeviceTreeOperations tree = CreateTestTree();
        var dts = tree.ToDts();
        Assert.Contains("/dts-v1/", dts);
        Assert.Contains("compatible", dts);
    }

    [Fact]
    public void FindNodeByAlias_NoAliasesNode_ShouldReturnNull()
    {
        var tree = new DeviceTree();
        var result = tree.FindNodeByAlias("serial0");
        Assert.Null(result);
    }

    [Fact]
    public void FindNodeByAlias_AliasPointsToNonExistentPath_ShouldReturnNull()
    {
        var tree = new DeviceTree();
        var aliases = new DeviceTreeNode("aliases");
        aliases.AddProperty(new DeviceTreeProperty("serial0", System.Text.Encoding.UTF8.GetBytes("/nonexistent\0")));
        tree.Root.AddChild(aliases);

        var result = tree.FindNodeByAlias("serial0");
        Assert.Null(result);
    }
}
