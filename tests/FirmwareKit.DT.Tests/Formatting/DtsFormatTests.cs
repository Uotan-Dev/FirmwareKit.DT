namespace FirmwareKit.DT.Tests.Formatting
{
    public class DtsFormatTests
    {
        [Fact]
        public void Parse_SimpleDts_ShouldParseRootNode()
        {
            var dts = """
                /dts-v1/;

                / {
                    model = "Test Board";
                    compatible = "vendor,board";
                    #address-cells = <2>;
                    #size-cells = <2>;
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.Equal("Test Board", tree.Root.Property("model")?.AsString());
            Assert.Equal("vendor,board", tree.Root.Property("compatible")?.AsString());
            Assert.Equal(2u, tree.Root.Property("#address-cells")?.AsUInt32());
            Assert.Equal(2u, tree.Root.Property("#size-cells")?.AsUInt32());
        }

        [Fact]
        public void Parse_ChildNodes_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    cpus {
                        #address-cells = <1>;
                        #size-cells = <0>;

                        cpu@0 {
                            device_type = "cpu";
                            compatible = "arm,cortex-a53";
                            reg = <0x0>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            var cpus = tree.Root.FindChild("cpus");
            Assert.NotNull(cpus);
            Assert.Equal(1u, cpus.Property("#address-cells")?.AsUInt32());

            var cpu0 = cpus.FindChildByFullName("cpu@0");
            Assert.NotNull(cpu0);
            Assert.Equal("cpu", cpu0.Name);
            Assert.Equal("0", cpu0.UnitAddress);
            Assert.Equal("arm,cortex-a53", cpu0.Property("compatible")?.AsString());
        }

        [Fact]
        public void Parse_MemoryReservation_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                /memreserve/ 0x10000000 0x1000;
                /memreserve/ 0x20000000 0x2000;

                / {
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.Equal(2, tree.MemoryReservations.Count);
            Assert.Equal(0x10000000ul, tree.MemoryReservations[0].Address);
            Assert.Equal(0x1000ul, tree.MemoryReservations[0].Size);
            Assert.Equal(0x20000000ul, tree.MemoryReservations[1].Address);
            Assert.Equal(0x2000ul, tree.MemoryReservations[1].Size);
        }

        [Fact]
        public void Parse_EmptyProperty_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    interrupt-controller;
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.True(tree.Root.HasProperty("interrupt-controller"));
            Assert.True(tree.Root.Property("interrupt-controller")?.IsEmpty);
        }

        [Fact]
        public void Parse_CellList_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    reg = <0x10000 0x200>;
                    interrupts = <0x10 0x1>;
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            var regCells = tree.Root.Property("reg")?.AsCellList();
            Assert.NotNull(regCells);
            Assert.Equal(2, regCells.Length);
            Assert.Equal(0x10000u, regCells[0]);
            Assert.Equal(0x200u, regCells[1]);
        }

        [Fact]
        public void Parse_StringListProperty_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    compatible = "vendor,board", "vendor,soc";
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            var compat = tree.Root.Property("compatible")?.AsStringList().ToList();
            Assert.NotNull(compat);
            Assert.Equal(2, compat.Count);
            Assert.Equal("vendor,board", compat[0]);
            Assert.Equal("vendor,soc", compat[1]);
        }

        [Fact]
        public void Parse_ByteString_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    mac-address = [00 11 22 33 44 55];
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            var mac = tree.Root.Property("mac-address")?.AsBytes();
            Assert.NotNull(mac);
            Assert.Equal(6, mac.Length);
            Assert.Equal(0x00, mac[0]);
            Assert.Equal(0x11, mac[1]);
            Assert.Equal(0x55, mac[5]);
        }

        [Fact]
        public void Parse_HexValues_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    value = <0xDEADBEEF>;
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.Equal(0xDEADBEEFu, tree.Root.Property("value")?.AsUInt32());
        }

        [Fact]
        public void Parse_DecimalValues_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    clock-frequency = <115200>;
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.Equal(115200u, tree.Root.Property("clock-frequency")?.AsUInt32());
        }

        [Fact]
        public void Parse_Comments_ShouldBeIgnored()
        {
            var dts = """
                /dts-v1/;

                / {

                    model = "Test";
                    # address-cells = <1>; 
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.Equal("Test", tree.Root.Property("model")?.AsString());
        }

        [Fact]
        public void Parse_NoRootNode_ShouldThrow()
        {
            var dts = "/dts-v1/;";

            Assert.Throws<InvalidFormatException>(() => DeviceTree.FromDts(dts));
        }

        [Fact]
        public void Write_ShouldProduceValidDts()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test Board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));

            var dts = tree.ToDts();

            Assert.Contains("/dts-v1/;", dts);
            Assert.Contains("model", dts);
            Assert.Contains("Test Board", dts);
            Assert.Contains("#address-cells", dts);
        }

        [Fact]
        public void RoundTrip_DtsToDtbToDts_ShouldPreserveData()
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
            Assert.Equal(1u, tree2.Root.Property("#address-cells")?.AsUInt32());

            var memory = tree2.Root.FindChildByFullName("memory@40000000");
            Assert.NotNull(memory);
            Assert.Equal("memory", memory.Property("device_type")?.AsString());

            var chosen = tree2.Root.FindChild("chosen");
            Assert.NotNull(chosen);
            Assert.Equal("console=ttyS0", chosen.Property("bootargs")?.AsString());
        }

        [Fact]
        public void Write_MemoryReservations_ShouldBeIncluded()
        {
            var tree = new DeviceTree();
            tree.AddMemoryReservation(0x10000000, 0x1000);

            var dts = tree.ToDts();

            Assert.Contains("/memreserve/", dts);
            Assert.Contains("0x10000000", dts);
        }

        [Fact]
        public void Parse_EscapedString_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    value = "hello\\nworld";
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            var value = tree.Root.Property("value")?.AsString();
            Assert.Contains("hello", value);
            Assert.Contains("world", value);
        }

        [Fact]
        public void Parse_NodeWithUnitAddress_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        compatible = "vendor,uart";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            var serial = tree.Root.FindChildByFullName("serial@10000");
            Assert.NotNull(serial);
            Assert.Equal("serial", serial.Name);
            Assert.Equal("10000", serial.UnitAddress);
        }

        [Fact]
        public void Parse_DeeplyNestedNodes_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    soc@0 {
                        bus@100000 {
                            device@1000 {
                                compatible = "vendor,device";
                            };
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            var device = tree.FindNode("soc@0/bus@100000/device@1000");
            Assert.NotNull(device);
            Assert.Equal("vendor,device", device.Property("compatible")?.AsString());
        }

        [Fact]
        public void Parse_MultipleProperties_ShouldParseAll()
        {
            var dts = """
                /dts-v1/;

                / {
                    prop1 = "value1";
                    prop2 = <0x1234>;
                    prop3 = [AB CD];
                    prop4;
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.Equal(4, tree.Root.Properties.Count);
            Assert.Equal("value1", tree.Root.Property("prop1")?.AsString());
            Assert.Equal(0x1234u, tree.Root.Property("prop2")?.AsUInt32());
            Assert.True(tree.Root.HasProperty("prop4"));
        }

        [Fact]
        public void Parse_PluginDirective_ShouldNotThrow()
        {
            var dts = """
                /dts-v1/;
                /plugin/;

                / {
                    compatible = "vendor,overlay";
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            Assert.Equal("vendor,overlay", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void Parse_EmptyRootNode_ShouldParse()
        {
            var dts = """
                /dts-v1/;

                / {
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            Assert.NotNull(tree.Root);
        }

        [Fact]
        public void Parse_NullDts_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DeviceTree.FromDts(null!));
        }

        [Fact]
        public void Write_EmptyTree_ShouldProduceValidDts()
        {
            var tree = new DeviceTree();
            var dts = tree.ToDts();

            Assert.Contains("/dts-v1/;", dts);
            Assert.Contains("/", dts);
        }

        [Fact]
        public void RoundTrip_CompatibleStringList_ShouldPreserve()
        {
            var dts = """
                /dts-v1/;

                / {
                    compatible = "vendor,board", "vendor,soc", "vendor,chip";
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var dtb = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(dtb);

            var compat = parsed.Root.Property("compatible")?.AsStringList().ToList();
            Assert.Equal(3, compat!.Count);
            Assert.Equal("vendor,board", compat[0]);
            Assert.Equal("vendor,soc", compat[1]);
            Assert.Equal("vendor,chip", compat[2]);
        }
    }

}
