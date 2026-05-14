namespace FirmwareKit.DT.Tests.Formatting;

public class DtsOutputImprovementTests
{
    [Fact]
    public void PhandleReference_WhenTargetHasLabel_ShouldOutputLabelSyntax()
    {
        var tree = DeviceTree.Create();
        var target = new DeviceTreeNode("target");
        target.AddLabel("target_label");
        target.Phandle = 1;
        target.SetPropertyCells("phandle", 1u);
        tree.Root.AddChild(target);

        var consumer = new DeviceTreeNode("consumer");
        consumer.SetPropertyCells("target", 1u);
        tree.Root.AddChild(consumer);

        var dts = tree.ToDts();

        Assert.Contains("&target_label", dts);
    }

    [Fact]
    public void PhandleReference_WhenTargetHasNoLabel_ShouldOutputHexValue()
    {
        var tree = DeviceTree.Create();
        var target = new DeviceTreeNode("target");
        target.Phandle = 1;
        target.SetPropertyCells("phandle", 1u);
        tree.Root.AddChild(target);

        var consumer = new DeviceTreeNode("consumer");
        consumer.SetPropertyCells("target", 1u);
        tree.Root.AddChild(consumer);

        var dts = tree.ToDts();

        Assert.DoesNotContain("&", dts.Replace("/dts-v1/;", "").Replace("phandle", ""));
    }

    [Fact]
    public void PhandleReference_UsePhandleReferencesFalse_ShouldOutputHexValues()
    {
        var tree = DeviceTree.Create();
        var target = new DeviceTreeNode("target");
        target.AddLabel("target_label");
        target.Phandle = 1;
        target.SetPropertyCells("phandle", 1u);
        tree.Root.AddChild(target);

        var consumer = new DeviceTreeNode("consumer");
        consumer.SetPropertyCells("target", 1u);
        tree.Root.AddChild(consumer);

        var options = new DtsWriteOptions { UsePhandleReferences = false };
        var dts = tree.ToDts(options);

        Assert.DoesNotContain("&target_label", dts);
    }

    [Fact]
    public void PhandleReference_MultiplePhandles_ShouldResolveAll()
    {
        var tree = DeviceTree.Create();

        var intc = new DeviceTreeNode("intc");
        intc.AddLabel("intc_label");
        intc.Phandle = 1;
        intc.SetPropertyCells("phandle", 1u);
        tree.Root.AddChild(intc);

        var gpio = new DeviceTreeNode("gpio");
        gpio.AddLabel("gpio_label");
        gpio.Phandle = 2;
        gpio.SetPropertyCells("phandle", 2u);
        tree.Root.AddChild(gpio);

        var consumer = new DeviceTreeNode("consumer");
        consumer.SetPropertyCells("interrupt-parent", 1u);
        consumer.SetPropertyCells("gpio-parent", 2u);
        tree.Root.AddChild(consumer);

        var dts = tree.ToDts();

        Assert.Contains("&intc_label", dts);
        Assert.Contains("&gpio_label", dts);
    }

    [Fact]
    public void DtsWriteOptions_UsePhandleReferencesFalse_ShouldOutputHexCellValues()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyCells("#address-cells", 1u);
        tree.Root.SetPropertyCells("#size-cells", 1u);

        var options = new DtsWriteOptions { UsePhandleReferences = false, UseHexForCells = true };
        var dts = tree.ToDts(options);

        Assert.Contains("0x01", dts);
    }

    [Fact]
    public void DtsWriteOptions_IncludeCommentsFalse_ShouldSkipComments()
    {
        var tree = DeviceTree.Create();
        var node = new DeviceTreeNode("test");
        node.PrecedingComment = "This is a comment";
        node.SetPropertyString("status", "okay");
        tree.Root.AddChild(node);

        var options = new DtsWriteOptions { IncludeComments = false };
        var dts = tree.ToDts(options);

        Assert.DoesNotContain("// This is a comment", dts);
        Assert.Contains("test", dts);
    }

    [Fact]
    public void DtsWriteOptions_IncludeCommentsTrue_ShouldIncludeComments()
    {
        var tree = DeviceTree.Create();
        var node = new DeviceTreeNode("test");
        node.PrecedingComment = "This is a comment";
        node.SetPropertyString("status", "okay");
        tree.Root.AddChild(node);

        var options = new DtsWriteOptions { IncludeComments = true };
        var dts = tree.ToDts(options);

        Assert.Contains("// This is a comment", dts);
    }

    [Fact]
    public void DtsWriteOptions_SortPropertiesTrue_ShouldSortAlphabetically()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyCells("#size-cells", 1u);
        tree.Root.SetPropertyString("compatible", "test");
        tree.Root.SetPropertyCells("#address-cells", 1u);

        var options = new DtsWriteOptions { SortProperties = true };
        var dts = tree.ToDts(options);

        var addrCellsIdx = dts.IndexOf("#address-cells", StringComparison.Ordinal);
        var compatIdx = dts.IndexOf("compatible", StringComparison.Ordinal);
        var sizeCellsIdx = dts.IndexOf("#size-cells", StringComparison.Ordinal);

        Assert.True(addrCellsIdx < sizeCellsIdx, "#address-cells should come before #size-cells alphabetically");
        Assert.True(sizeCellsIdx < compatIdx, "#size-cells should come before compatible alphabetically (# sorts before letters)");
    }

    [Fact]
    public void DtsWriteOptions_SortPropertiesFalse_ShouldPreserveOrder()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyString("compatible", "test");
        tree.Root.SetPropertyCells("#address-cells", 1u);
        tree.Root.SetPropertyCells("#size-cells", 1u);

        var options = new DtsWriteOptions { SortProperties = false };
        var dts = tree.ToDts(options);

        var compatIdx = dts.IndexOf("compatible", StringComparison.Ordinal);
        var addrCellsIdx = dts.IndexOf("#address-cells", StringComparison.Ordinal);

        Assert.True(compatIdx < addrCellsIdx, "compatible should appear before #address-cells in insertion order");
    }

    [Fact]
    public void DtsWriteOptions_PropertyCommentIncludeCommentsFalse_ShouldSkipPropertyComments()
    {
        var tree = DeviceTree.Create();
        var prop = DeviceTreeProperty.CreateString("status", "okay");
        prop.PrecedingComment = "Property comment";
        tree.Root.AddProperty(prop);

        var options = new DtsWriteOptions { IncludeComments = false };
        var dts = tree.ToDts(options);

        Assert.DoesNotContain("// Property comment", dts);
        Assert.Contains("status", dts);
    }

    [Fact]
    public void DtsWriteOptions_Default_ShouldIncludeCommentsAndPhandleReferences()
    {
        var options = DtsWriteOptions.Default;

        Assert.True(options.IncludeComments);
        Assert.True(options.UsePhandleReferences);
        Assert.False(options.SortProperties);
    }

    [Fact]
    public void StringProperty_NamesSuffix_ShouldBeDetectedAsStringProperty()
    {
        var tree = DeviceTree.Create();
        tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("my-custom-names", "name1", "name2"));
        var dts = tree.ToDts();

        Assert.Contains("\"name1\"", dts);
        Assert.Contains("\"name2\"", dts);
    }

    [Fact]
    public void StringProperty_ClockNames_ShouldBeDetectedAsStringProperty()
    {
        var tree = DeviceTree.Create();
        tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("clock-names", "clk1", "clk2"));
        var dts = tree.ToDts();

        Assert.Contains("\"clk1\"", dts);
        Assert.Contains("\"clk2\"", dts);
    }

    [Fact]
    public void StringProperty_RegNames_ShouldBeDetectedAsStringProperty()
    {
        var tree = DeviceTree.Create();
        tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("reg-names", "core", "peri"));
        var dts = tree.ToDts();

        Assert.Contains("\"core\"", dts);
        Assert.Contains("\"peri\"", dts);
    }

    [Fact]
    public void StringProperty_CustomNamesSuffix_ShouldBeDetectedAsStringProperty()
    {
        var tree = DeviceTree.Create();
        tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("supply-names", "vdd", "vss"));
        var dts = tree.ToDts();

        Assert.Contains("\"vdd\"", dts);
        Assert.Contains("\"vss\"", dts);
    }

    [Fact]
    public void StringProperty_ClockFrequency_ShouldNotBeDetectedAsStringProperty()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyCells("clock-frequency", 100000000u);
        var dts = tree.ToDts();

        Assert.DoesNotContain("\"", dts.Substring(dts.IndexOf("clock-frequency", StringComparison.Ordinal)));
    }

    [Fact]
    public void DtsRoundTrip_SimpleTree_ShouldProduceEquivalentTree()
    {
        var dts = "/dts-v1/; / { compatible = \"test\"; #address-cells = <0x01>; #size-cells = <0x01>; child@1000 { reg = <0x01 0x1000 0x01 0x100>; }; };";
        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        Assert.Equal("test", tree2.Root.Property("compatible")?.AsString());
        Assert.Equal(1u, tree2.Root.Property("#address-cells")?.AsUInt32());
        Assert.Equal(1u, tree2.Root.Property("#size-cells")?.AsUInt32());

        var child = tree2.Root.FindChildByFullName("child@1000");
        Assert.NotNull(child);
        Assert.Equal("child", child.Name);
        Assert.Equal("1000", child.UnitAddress);

        var reg = child.Property("reg")?.AsCellList();
        Assert.NotNull(reg);
        Assert.Equal(4, reg.Length);
    }

    [Fact]
    public void DtsRoundTrip_DtbIntermediate_ShouldProduceEquivalentTree()
    {
        var dts = """
            /dts-v1/;

            / {
                compatible = "vendor,board";
                model = "Test Board";
                #address-cells = <1>;
                #size-cells = <1>;

                memory@40000000 {
                    device_type = "memory";
                    reg = <0x40000000 0x40000000>;
                };

                chosen {
                    bootargs = "console=ttyS0";
                };
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dtb = tree1.ToDtb();
        var tree2 = DeviceTree.FromDtb(dtb);

        Assert.Equal("vendor,board", tree2.Root.Property("compatible")?.AsString());
        Assert.Equal("Test Board", tree2.Root.Property("model")?.AsString());

        var memory = tree2.Root.FindChildByFullName("memory@40000000");
        Assert.NotNull(memory);
        Assert.Equal("memory", memory.Property("device_type")?.AsString());

        var chosen = tree2.Root.FindChild("chosen");
        Assert.NotNull(chosen);
        Assert.Equal("console=ttyS0", chosen.Property("bootargs")?.AsString());
    }

    [Fact]
    public void DtsRoundTrip_StringListProperty_ShouldPreserveAllStrings()
    {
        var dts = """
            /dts-v1/;

            / {
                compatible = "vendor,board", "vendor,soc";
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        var compat = tree2.Root.Property("compatible")?.AsStringList().ToList();
        Assert.NotNull(compat);
        Assert.Equal(2, compat.Count);
        Assert.Equal("vendor,board", compat[0]);
        Assert.Equal("vendor,soc", compat[1]);
    }

    [Fact]
    public void DtsRoundTrip_EmptyProperty_ShouldPreserveEmptyProperty()
    {
        var dts = """
            /dts-v1/;

            / {
                interrupt-controller;
                compatible = "test";
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        Assert.True(tree2.Root.HasProperty("interrupt-controller"));
        Assert.True(tree2.Root.Property("interrupt-controller")?.IsEmpty);
    }

    [Fact]
    public void DtsRoundTrip_ByteStringProperty_ShouldPreserveData()
    {
        var dts = """
            /dts-v1/;

            / {
                mac-address = [00 11 22 33 44 55];
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        var mac = tree2.Root.Property("mac-address")?.AsBytes();
        Assert.NotNull(mac);
        Assert.Equal(6, mac.Length);
        Assert.Equal(0x00, mac[0]);
        Assert.Equal(0x11, mac[1]);
        Assert.Equal(0x55, mac[5]);
    }

    [Fact]
    public void DtsRoundTrip_MemoryReservations_ShouldPreserve()
    {
        var dts = """
            /dts-v1/;

            /memreserve/ 0x10000000 0x1000;
            /memreserve/ 0x20000000 0x2000;

            / {
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        Assert.Equal(2, tree2.MemoryReservations.Count);
        Assert.Equal(0x10000000ul, tree2.MemoryReservations[0].Address);
        Assert.Equal(0x1000ul, tree2.MemoryReservations[0].Size);
    }

    [Fact]
    public void ComplexDtsRoundTrip_LabelsAndPhandles_ShouldProduceEquivalentTree()
    {
        var dts = """
            /dts-v1/;

            / {
                compatible = "vendor,soc";
                #address-cells = <1>;
                #size-cells = <1>;

                soc {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    intc: interrupt-controller@1000 {
                        compatible = "vendor,intc";
                        interrupt-controller;
                        #interrupt-cells = <2>;
                        phandle = <0x01>;
                    };

                    serial@2000 {
                        compatible = "vendor,uart";
                        reg = <0x2000 0x100>;
                        interrupts = <0x00 0x01>;
                        interrupt-parent = <0x01>;
                    };
                };
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        Assert.Equal("vendor,soc", tree2.Root.Property("compatible")?.AsString());

        var soc = tree2.Root.FindChild("soc");
        Assert.NotNull(soc);

        var intc = soc.FindChildByFullName("interrupt-controller@1000");
        Assert.NotNull(intc);
        Assert.Equal("vendor,intc", intc.Property("compatible")?.AsString());
        Assert.True(intc.HasProperty("interrupt-controller"));
        Assert.Equal(2u, intc.Property("#interrupt-cells")?.AsUInt32());

        var serial = soc.FindChildByFullName("serial@2000");
        Assert.NotNull(serial);
        Assert.Equal("vendor,uart", serial.Property("compatible")?.AsString());

        var reg = serial.Property("reg")?.AsCellList();
        Assert.NotNull(reg);
        Assert.Equal(0x2000u, reg[0]);
        Assert.Equal(0x100u, reg[1]);
    }

    [Fact]
    public void ComplexDtsRoundTrip_DeeplyNestedNodes_ShouldPreserveStructure()
    {
        var dts = """
            /dts-v1/;

            / {
                #address-cells = <2>;
                #size-cells = <2>;

                soc@0 {
                    compatible = "simple-bus";
                    #address-cells = <2>;
                    #size-cells = <2>;

                    bus@100000 {
                        compatible = "simple-bus";
                        #address-cells = <1>;
                        #size-cells = <1>;

                        device@1000 {
                            compatible = "vendor,device";
                            reg = <0x1000 0x100>;
                        };
                    };
                };
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        var device = tree2.FindNode("soc@0/bus@100000/device@1000");
        Assert.NotNull(device);
        Assert.Equal("vendor,device", device.Property("compatible")?.AsString());
    }

    [Fact]
    public void ComplexDtsRoundTrip_MultipleChildrenWithUnitAddresses_ShouldPreserveAll()
    {
        var dts = """
            /dts-v1/;

            / {
                #address-cells = <1>;
                #size-cells = <1>;

                serial@10000 {
                    compatible = "vendor,uart";
                    reg = <0x10000 0x100>;
                };

                serial@20000 {
                    compatible = "vendor,uart";
                    reg = <0x20000 0x100>;
                };

                gpio@30000 {
                    compatible = "vendor,gpio";
                    reg = <0x30000 0x200>;
                };
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        var serial1 = tree2.Root.FindChildByFullName("serial@10000");
        Assert.NotNull(serial1);
        Assert.Equal(0x10000u, serial1.Property("reg")?.AsCellList()[0]);

        var serial2 = tree2.Root.FindChildByFullName("serial@20000");
        Assert.NotNull(serial2);
        Assert.Equal(0x20000u, serial2.Property("reg")?.AsCellList()[0]);

        var gpio = tree2.Root.FindChildByFullName("gpio@30000");
        Assert.NotNull(gpio);
        Assert.Equal(0x30000u, gpio.Property("reg")?.AsCellList()[0]);
    }

    [Fact]
    public void ComplexDtsRoundTrip_LabelOnNode_ShouldPreserveLabel()
    {
        var dts = """
            /dts-v1/;

            / {
                mylabel: test@100 {
                    compatible = "test";
                };
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        Assert.True(tree1.Root.FindChildByFullName("test@100")?.HasLabel("mylabel") ?? false);

        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        var testNode = tree2.Root.FindChildByFullName("test@100");
        Assert.NotNull(testNode);
        Assert.True(testNode.HasLabel("mylabel"));
    }

    [Fact]
    public void DtsWriteOptions_NullOptions_ShouldThrowArgumentNullException()
    {
        var tree = DeviceTree.Create();
        Assert.Throws<ArgumentNullException>(() => tree.ToDts(null!));
    }

    [Fact]
    public void DtsFormat_Write_NullTree_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DtsFormat.Write(null!));
    }

    [Fact]
    public void DtsFormat_WriteWithOptions_NullTree_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DtsFormat.Write(null!, new DtsWriteOptions()));
    }

    [Fact]
    public void DtsFormat_WriteWithOptions_NullOptions_ShouldThrowArgumentNullException()
    {
        var tree = DeviceTree.Create();
        Assert.Throws<ArgumentNullException>(() => DtsFormat.Write(tree, null!));
    }

    [Fact]
    public void PhandleReference_PhandleWithSymbolsNode_ShouldResolveFromSymbols()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyCells("#address-cells", 1u);
        tree.Root.SetPropertyCells("#size-cells", 1u);

        var target = new DeviceTreeNode("target");
        target.AddLabel("target_ref");
        target.Phandle = 5;
        target.SetPropertyCells("phandle", 5u);
        tree.Root.AddChild(target);

        var consumer = new DeviceTreeNode("consumer");
        consumer.SetPropertyCells("target", 5u);
        tree.Root.AddChild(consumer);

        tree.InvalidateCaches();

        var outputDts = tree.ToDts();

        Assert.Contains("&target_ref", outputDts);
    }

    [Fact]
    public void DtsRoundTrip_CellPropertyPreservesValue()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyCells("value", 0xDEADBEEFu);

        var dts = tree.ToDts();
        var tree2 = DeviceTree.FromDts(dts);

        Assert.Equal(0xDEADBEEFu, tree2.Root.Property("value")?.AsUInt32());
    }

    [Fact]
    public void DtsRoundTrip_MultipleCellValuesPreserved()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyCells("reg", 0x10000u, 0x200u, 0x30000u, 0x400u);

        var dts = tree.ToDts();
        var tree2 = DeviceTree.FromDts(dts);

        var cells = tree2.Root.Property("reg")?.AsCellList();
        Assert.NotNull(cells);
        Assert.Equal(4, cells.Length);
        Assert.Equal(0x10000u, cells[0]);
        Assert.Equal(0x200u, cells[1]);
        Assert.Equal(0x30000u, cells[2]);
        Assert.Equal(0x400u, cells[3]);
    }

    [Fact]
    public void DtsWriteOptions_UseHexForCellsTrue_ShouldOutputHexFormat()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyCells("test-value", 255u);

        var options = new DtsWriteOptions { UseHexForCells = true };
        var dts = tree.ToDts(options);

        Assert.Contains("0xff", dts);
    }

    [Fact]
    public void DtsWriteOptions_UseHexForCellsFalse_ShouldOutputDecimalFormat()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyCells("test-value", 255u);

        var options = new DtsWriteOptions { UseHexForCells = false };
        var dts = tree.ToDts(options);

        Assert.Contains("255", dts);
    }

    [Fact]
    public void SetPropertyString_MultipleValues_ShouldCreateStringList()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyString("my-names", "alpha", "beta", "gamma");

        var prop = tree.Root.Property("my-names");
        Assert.NotNull(prop);

        var strings = prop.AsStringList().ToList();
        Assert.Equal(3, strings.Count);
        Assert.Equal("alpha", strings[0]);
        Assert.Equal("beta", strings[1]);
        Assert.Equal("gamma", strings[2]);
    }

    [Fact]
    public void SetPropertyString_SingleValue_ShouldCreateSingleString()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyString("status", "okay");

        var prop = tree.Root.Property("status");
        Assert.NotNull(prop);
        Assert.Equal("okay", prop.AsString());
    }

    [Fact]
    public void DtsRoundTrip_WithDtsWriteOptionsPreservesData()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyString("compatible", "test-device");
        tree.Root.SetPropertyCells("#address-cells", 2u);
        tree.Root.SetPropertyCells("#size-cells", 1u);

        var child = new DeviceTreeNode("child@1000");
        child.SetPropertyCells("reg", 0x1000u);
        tree.Root.AddChild(child);

        var options = new DtsWriteOptions
        {
            UsePhandleReferences = true,
            IncludeComments = true,
            SortProperties = false,
            UseHexForCells = true
        };

        var dts = tree.ToDts(options);
        var tree2 = DeviceTree.FromDts(dts);

        Assert.Equal("test-device", tree2.Root.Property("compatible")?.AsString());
        Assert.Equal(2u, tree2.Root.Property("#address-cells")?.AsUInt32());
        Assert.Equal(1u, tree2.Root.Property("#size-cells")?.AsUInt32());

        var child2 = tree2.Root.FindChildByFullName("child@1000");
        Assert.NotNull(child2);
        Assert.Equal(0x1000u, child2.Property("reg")?.AsUInt32());
    }

    [Fact]
    public void ComplexDtsRoundTrip_EscapedStrings_ShouldPreserveEscapes()
    {
        var dts = """
            /dts-v1/;

            / {
                bootargs = "console=ttyS0\0root=/dev/mmcblk0p2";
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        var bootargs = tree2.Root.Property("bootargs")?.AsString();
        Assert.NotNull(bootargs);
        Assert.Contains("console=ttyS0", bootargs);
    }

    [Fact]
    public void ComplexDtsRoundTrip_MixedPropertyTypes_ShouldPreserveAll()
    {
        var dts = """
            /dts-v1/;

            / {
                compatible = "vendor,board";
                model = "Test Board";
                #address-cells = <1>;
                #size-cells = <1>;
                interrupt-controller;
                mac-address = [00 11 22 33 44 55];
                clock-frequency = <115200>;

                chosen {
                    bootargs = "console=ttyS0,115200";
                };

                memory@40000000 {
                    device_type = "memory";
                    reg = <0x40000000 0x40000000>;
                };
            };
            """;

        var tree1 = DeviceTree.FromDts(dts);
        var dts2 = tree1.ToDts();
        var tree2 = DeviceTree.FromDts(dts2);

        Assert.Equal("vendor,board", tree2.Root.Property("compatible")?.AsString());
        Assert.Equal("Test Board", tree2.Root.Property("model")?.AsString());
        Assert.Equal(1u, tree2.Root.Property("#address-cells")?.AsUInt32());
        Assert.True(tree2.Root.HasProperty("interrupt-controller"));

        var mac = tree2.Root.Property("mac-address")?.AsBytes();
        Assert.NotNull(mac);
        Assert.Equal(6, mac.Length);

        Assert.Equal(115200u, tree2.Root.Property("clock-frequency")?.AsUInt32());

        var chosen = tree2.Root.FindChild("chosen");
        Assert.NotNull(chosen);
        Assert.Equal("console=ttyS0,115200", chosen.Property("bootargs")?.AsString());

        var memory = tree2.Root.FindChildByFullName("memory@40000000");
        Assert.NotNull(memory);
        Assert.Equal("memory", memory.Property("device_type")?.AsString());
    }
}
