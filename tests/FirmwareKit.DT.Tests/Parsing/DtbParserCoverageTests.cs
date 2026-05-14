namespace FirmwareKit.DT.Tests.Parsing
{
    public class DtsoParserTests
    {
        [Fact]
        public void Parse_SimpleOverlay_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithDeleteNode_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                /delete-node/ old-node;
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithDeleteProperty_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                /delete-property/ old-prop;
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithCellProperty_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                reg = <0x1000 0x100>;
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_NullText_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DtsoFormat.Parse(null!));
        }

        [Fact]
        public void Parse_OverlayWithPhandle_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                phandle = <0x1>;
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithNestedNode_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                uart@10000 {
                    compatible = ""ns16550"";
                    status = ""okay"";
                };
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithRootReference_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/"";
            __overlay__ {
                model = ""New Board"";
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithMultipleFragments_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
        fragment@1 {
            target-path = ""/"";
            __overlay__ {
                model = ""Board"";
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithReferenceByPath_ShouldParse()
        {
            var dtso = @"/dts-v1/;
    / {
        fragment@0 {
            target-path = ""/soc/uart@10000"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }
    }

    public class DtsParserExtendedTests
    {
        [Fact]
        public void Parse_DtsWithInclude_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        compatible = ""vendor,board"";
        model = ""Test Board"";
        #address-cells = <1>;
        #size-cells = <1>;

        soc {
            compatible = ""simple-bus"";
            #address-cells = <1>;
            #size-cells = <1>;

            uart@10000 {
                compatible = ""ns16550"";
                reg = <0x10000 0x100>;
                interrupts = <1>;
                status = ""okay"";
            };
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
            Assert.Equal("vendor,board", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void Parse_DtsWithMemoryReservation_ShouldParse()
        {
            var dts = @"/dts-v1/;

    /memreserve/ 0x10000000 0x1000;

    / {
        compatible = ""test"";
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
            Assert.Single(tree.MemoryReservations);
        }

        [Fact]
        public void Parse_DtsWithMultipleMemoryReservations_ShouldParse()
        {
            var dts = @"/dts-v1/;

    /memreserve/ 0x10000000 0x1000;
    /memreserve/ 0x20000000 0x2000;

    / {
        compatible = ""test"";
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.Equal(2, tree.MemoryReservations.Count);
        }

        [Fact]
        public void Parse_DtsWithLabels_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        soc: soc {
            uart: uart@10000 {
                compatible = ""ns16550"";
            };
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_DtsWithDeleteNode_ShouldRemoveChild()
        {
            var dts = @"/dts-v1/;

    / {
        soc {
            old-node {
                compatible = ""old"";
            };
            /delete-node/ old-node;
        };
    };";
            var tree = DtsFormat.Parse(dts);
            var soc = tree.Root.FindChild("soc");
            Assert.NotNull(soc);
            Assert.Null(soc.FindChild("old-node"));
        }

        [Fact]
        public void Parse_DtsWithDeleteProperty_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        soc {
            /delete-property/ old-prop;
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_DtsWithByteStringProperty_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        mac-address = [00 11 22 33 44 55];
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
            var mac = tree.Root.Property("mac-address");
            Assert.NotNull(mac);
            Assert.Equal(6, mac.Value.Length);
        }

        [Fact]
        public void Parse_DtsWithU64Property_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        clock-frequency = <0x0 0x12345678>;
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_DtsWithEmptyNode_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        empty-node {
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root.FindChild("empty-node"));
        }

        [Fact]
        public void Parse_DtsWithNodeWithUnitAddress_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        serial@10000 {
            compatible = ""ns16550"";
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
            var serial = tree.Root.FindChild("serial");
            Assert.NotNull(serial);
            Assert.Equal("10000", serial.UnitAddress);
        }

        [Fact]
        public void Parse_DtsWithComment_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        /* This is a comment */
        compatible = ""test""; // inline comment
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
            Assert.Equal("test", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void Parse_DtsWithNoProperties_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        child {
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_NullText_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DtsFormat.Parse(null!));
        }

        [Fact]
        public void Parse_DtsWithBoolProperty_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        my-bool;
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_DtsWithStringProperty_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        compatible = ""vendor,board"";
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.Equal("vendor,board", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void Parse_DtsWithRegProperty_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        #address-cells = <1>;
        #size-cells = <1>;
        device {
            reg = <0x1000 0x100>;
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_DtsWithDeeplyNestedNodes_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        level1 {
            level2 {
                level3 {
                    compatible = ""deep"";
                };
            };
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_DtsWithMultipleChildren_ShouldParse()
        {
            var dts = @"/dts-v1/;

    / {
        child1 {
            compatible = ""c1"";
        };
        child2 {
            compatible = ""c2"";
        };
        child3 {
            compatible = ""c3"";
        };
    };";
            var tree = DtsFormat.Parse(dts);
            Assert.Equal(3, tree.Root.Children.Count);
        }
    }

    public class DeviceTreeQueryExtendedTests
    {
        [Fact]
        public void SelectNodes_ShouldFindNodes()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));
            var soc = new DeviceTreeNode("soc");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            var uart = new DeviceTreeNode("uart");
            uart.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));
            soc.AddChild(uart);
            tree.Root.AddChild(soc);

            var query = new DeviceTreeQuery(tree);
            var result = query.SelectNodesByCompatible("simple-bus").ToList();
            Assert.Single(result);
        }

        [Fact]
        public void SelectNodesByStatus_ShouldFindNodes()
        {
            var tree = new DeviceTree();
            var soc = new DeviceTreeNode("soc");
            soc.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            var uart = new DeviceTreeNode("uart");
            uart.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            tree.Root.AddChild(soc);
            tree.Root.AddChild(uart);

            var query = new DeviceTreeQuery(tree);
            var result = query.SelectNodesByStatus("okay").ToList();
            Assert.Single(result);
        }

        [Fact]
        public void SelectNodesByProperty_ShouldFindNodes()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));
            var soc = new DeviceTreeNode("soc");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            tree.Root.AddChild(soc);

            var query = new DeviceTreeQuery(tree);
            var result = query.SelectNodesByProperty("compatible", "simple-bus").ToList();
            Assert.Single(result);
            Assert.Equal("soc", result[0].Name);
        }

        [Fact]
        public void SelectSingleNode_ShouldFindFirstMatch()
        {
            var tree = new DeviceTree();
            var soc = new DeviceTreeNode("soc");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            tree.Root.AddChild(soc);

            var query = new DeviceTreeQuery(tree);
            var result = query.SelectSingleNode("/soc");
            Assert.NotNull(result);
            Assert.Equal("soc", result.Name);
        }

        [Fact]
        public void SelectNodesByCompatible_ShouldFindMultiple()
        {
            var tree = new DeviceTree();
            var dev1 = new DeviceTreeNode("dev1");
            dev1.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));
            var dev2 = new DeviceTreeNode("dev2");
            dev2.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));
            tree.Root.AddChild(dev1);
            tree.Root.AddChild(dev2);

            var query = new DeviceTreeQuery(tree);
            var result = query.SelectNodesByCompatible("ns16550").ToList();
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void SelectNodesByProperty_NoMatch_ShouldReturnEmpty()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "base"));

            var query = new DeviceTreeQuery(tree);
            var result = query.SelectNodesByProperty("nonexistent").ToList();
            Assert.Empty(result);
        }

        [Fact]
        public void SelectNodesByCompatible_NoMatch_ShouldReturnEmpty()
        {
            var tree = new DeviceTree();

            var query = new DeviceTreeQuery(tree);
            var result = query.SelectNodesByCompatible("nonexistent").ToList();
            Assert.Empty(result);
        }

        [Fact]
        public void SelectNodesByStatus_NoMatch_ShouldReturnEmpty()
        {
            var tree = new DeviceTree();

            var query = new DeviceTreeQuery(tree);
            var result = query.SelectNodesByStatus("nonexistent").ToList();
            Assert.Empty(result);
        }
    }

}
