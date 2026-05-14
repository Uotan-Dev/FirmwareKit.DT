namespace FirmwareKit.DT.Tests.Semantics
{
    public class SemanticPropertyParserTests
    {
        [Fact]
        public void ParseReg_SingleEntry_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    serial@10000 {
                        reg = <0x10000 0x100>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var serial = tree.Root.FindChild("serial@10000")!;
            var entries = serial.ParseReg();

            Assert.Single(entries);
            Assert.Equal(0x10000u, entries[0].Address);
            Assert.Equal(0x100u, entries[0].Size);
        }

        [Fact]
        public void ParseReg_MultipleEntries_ShouldParseAll()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    device@0 {
                        reg = <0x1000 0x100>, <0x2000 0x200>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device@0")!;
            var entries = device.ParseReg();

            Assert.Equal(2, entries.Count);
            Assert.Equal(0x1000u, entries[0].Address);
            Assert.Equal(0x100u, entries[0].Size);
            Assert.Equal(0x2000u, entries[1].Address);
            Assert.Equal(0x200u, entries[1].Size);
        }

        [Fact]
        public void ParseReg_64BitAddress_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <2>;
                    #size-cells = <2>;

                    memory@40000000 {
                        reg = <0x0 0x40000000 0x0 0x80000000>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var memory = tree.Root.FindChild("memory@40000000")!;
            var entries = memory.ParseReg();

            Assert.Single(entries);
            Assert.Equal(0x40000000ul, entries[0].Address);
            Assert.Equal(0x80000000ul, entries[0].Size);
        }

        [Fact]
        public void ParseReg_NoRegProperty_ShouldReturnEmpty()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    device {
                        compatible = "test";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device")!;
            var entries = device.ParseReg();

            Assert.Empty(entries);
        }

        [Fact]
        public void ParseReg_ZeroSizeCells_ShouldParseAddressOnly()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <0>;

                    cpus {
                        #address-cells = <1>;
                        #size-cells = <0>;

                        cpu@0 {
                            reg = <0x0>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var cpus = tree.Root.FindChild("cpus")!;
            var cpu = cpus.FindChild("cpu@0")!;
            var entries = cpu.ParseReg();

            Assert.Single(entries);
            Assert.Equal(0x0u, entries[0].Address);
            Assert.Equal(0u, entries[0].Size);
        }

        [Fact]
        public void ParseRanges_WithTranslation_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        compatible = "simple-bus";
                        ranges = <0x0 0x40000000 0x40000000>;

                        serial@10000 {
                            reg = <0x10000 0x100>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var ranges = soc.ParseRanges();

            Assert.Single(ranges);
            Assert.Equal(0x0u, ranges[0].ChildAddress);
            Assert.Equal(0x40000000u, ranges[0].ParentAddress);
            Assert.Equal(0x40000000u, ranges[0].Size);
        }

        [Fact]
        public void ParseRanges_EmptyRanges_ShouldReturnEmpty()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        compatible = "simple-bus";
                        ranges;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var ranges = soc.ParseRanges();

            Assert.Empty(ranges);
        }

        [Fact]
        public void ParseRanges_NoRangesProperty_ShouldReturnEmpty()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        compatible = "simple-bus";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var ranges = soc.ParseRanges();

            Assert.Empty(ranges);
        }

        [Fact]
        public void TranslateAddress_WithinRange_ShouldTranslate()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        compatible = "simple-bus";
                        ranges = <0x0 0x40000000 0x40000000>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var translated = soc.TranslateAddress(0x10000);

            Assert.NotNull(translated);
            Assert.Equal(0x40010000u, translated.Value);
        }

        [Fact]
        public void TranslateAddress_OutsideRange_ShouldReturnNull()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        compatible = "simple-bus";
                        ranges = <0x0 0x40000000 0x1000>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var translated = soc.TranslateAddress(0x2000);

            Assert.Null(translated);
        }

        [Fact]
        public void TranslateAddress_IdentityMapping_ShouldReturnSameAddress()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        compatible = "simple-bus";
                        ranges;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var translated = soc.TranslateAddress(0x10000);

            Assert.Equal(0x10000u, translated);
        }

        [Fact]
        public void ParseInterrupts_SingleInterrupt_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    intc: interrupt-controller@1000 {
                        #interrupt-cells = <2>;
                        interrupt-controller;
                    };

                    device@2000 {
                        interrupts = <0x1 0x4>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device@2000")!;
            var interrupts = device.ParseInterrupts(2);

            Assert.Single(interrupts);
            Assert.Equal(0x1u, interrupts[0][0]);
            Assert.Equal(0x4u, interrupts[0][1]);
        }

        [Fact]
        public void ParseInterrupts_MultipleInterrupts_ShouldParseAll()
        {
            var dts = """
                /dts-v1/;

                / {
                    device@2000 {
                        interrupts = <0x1 0x4>, <0x2 0x8>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device@2000")!;
            var interrupts = device.ParseInterrupts(2);

            Assert.Equal(2, interrupts.Count);
            Assert.Equal(0x1u, interrupts[0][0]);
            Assert.Equal(0x4u, interrupts[0][1]);
            Assert.Equal(0x2u, interrupts[1][0]);
            Assert.Equal(0x8u, interrupts[1][1]);
        }

        [Fact]
        public void ParseInterrupts_ZeroInterruptCells_ShouldThrow()
        {
            var tree = new DeviceTree();
            var node = new DeviceTreeNode("test");
            tree.Root.AddChild(node);

            Assert.Throws<ArgumentOutOfRangeException>(() => node.ParseInterrupts(0));
        }

        [Fact]
        public void ParseInterrupts_NoInterruptsProperty_ShouldReturnEmpty()
        {
            var tree = new DeviceTree();
            var node = new DeviceTreeNode("test");
            tree.Root.AddChild(node);

            var result = node.ParseInterrupts(2);
            Assert.Empty(result);
        }

        [Fact]
        public void RegEntry_Equality_ShouldWork()
        {
            var a = new RegEntry(0x1000, 0x100);
            var b = new RegEntry(0x1000, 0x100);
            var c = new RegEntry(0x2000, 0x100);

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void RangeEntry_Equality_ShouldWork()
        {
            var a = new RangeEntry(0x0, 0x40000000, 0x10000000);
            var b = new RangeEntry(0x0, 0x40000000, 0x10000000);
            var c = new RangeEntry(0x0, 0x50000000, 0x10000000);

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void InterruptSpecifier_Equality_ShouldWork()
        {
            var a = new InterruptSpecifier(new uint[] { 1, 4 });
            var b = new InterruptSpecifier(new uint[] { 1, 4 });
            var c = new InterruptSpecifier(new uint[] { 2, 4 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void RegEntry_ToString_ShouldFormat()
        {
            var entry = new RegEntry(0x10000, 0x100);
            var str = entry.ToString();

            Assert.Contains("0x10000", str);
            Assert.Contains("0x100", str);
        }

        [Fact]
        public void RangeEntry_ToString_ShouldFormat()
        {
            var entry = new RangeEntry(0x0, 0x40000000, 0x10000000);
            var str = entry.ToString();

            Assert.Contains("0x40000000", str);
        }

        [Fact]
        public void GetAddressCells_Default_ShouldReturn2()
        {
            Assert.Equal(2, SemanticPropertyParser.GetAddressCells(null));
        }

        [Fact]
        public void GetSizeCells_Default_ShouldReturn1()
        {
            Assert.Equal(1, SemanticPropertyParser.GetSizeCells(null));
        }

        [Fact]
        public void GetInterruptCells_Default_ShouldReturn1()
        {
            Assert.Equal(1, SemanticPropertyParser.GetInterruptCells(null));
        }

        [Fact]
        public void ParseRanges_MultipleRanges_ShouldParseAll()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        compatible = "simple-bus";
                        ranges = <0x0 0x40000000 0x10000000>, <0x10000000 0x50000000 0x10000000>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var ranges = soc.ParseRanges();

            Assert.Equal(2, ranges.Count);
            Assert.Equal(0x0u, ranges[0].ChildAddress);
            Assert.Equal(0x40000000u, ranges[0].ParentAddress);
            Assert.Equal(0x10000000u, ranges[0].Size);
            Assert.Equal(0x10000000u, ranges[1].ChildAddress);
            Assert.Equal(0x50000000u, ranges[1].ParentAddress);
            Assert.Equal(0x10000000u, ranges[1].Size);
        }

        [Fact]
        public void ParseGpios_SingleSpecifier_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    gpio0: gpio@1000 {
                        #gpio-cells = <2>;
                        gpio-controller;
                    };

                    device {
                        gpios = <&gpio0 5 0>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device")!;
            var gpioProp = device.Property("gpios")!;
            var specifiers = gpioProp.ParseGpios(tree);

            Assert.Single(specifiers);
            Assert.Equal(5u, specifiers[0].Cells[0]);
            Assert.Equal(0u, specifiers[0].Cells[1]);
        }

        [Fact]
        public void ParseGpios_NullProperty_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseGpios(tree));
        }

        [Fact]
        public void ParseGpios_NullTree_ShouldThrow()
        {
            var prop = new DeviceTreeProperty("gpios", new byte[0]);
            Assert.Throws<ArgumentNullException>(() => prop.ParseGpios(null!));
        }

        [Fact]
        public void ParseDmas_SingleSpecifier_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    dma0: dma@2000 {
                        #dma-cells = <1>;
                    };

                    device {
                        dmas = <&dma0 3>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device")!;
            var dmaProp = device.Property("dmas")!;
            var specifiers = dmaProp.ParseDmas(tree);

            Assert.Single(specifiers);
            Assert.Equal(3u, specifiers[0].Cells[0]);
        }

        [Fact]
        public void ParseDmas_NullProperty_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseDmas(tree));
        }

        [Fact]
        public void ParseClocks_SingleSpecifier_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    osc: oscillator {
                        #clock-cells = <0>;
                    };

                    device {
                        clocks = <&osc>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device")!;
            var clkProp = device.Property("clocks")!;
            var specifiers = clkProp.ParseClocks(tree);

            Assert.Single(specifiers);
            Assert.Empty(specifiers[0].Cells);
        }

        [Fact]
        public void ParseClocks_WithCells_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    clkctrl: clock-controller {
                        #clock-cells = <1>;
                    };

                    device {
                        clocks = <&clkctrl 5>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device")!;
            var clkProp = device.Property("clocks")!;
            var specifiers = clkProp.ParseClocks(tree);

            Assert.Single(specifiers);
            Assert.Equal(5u, specifiers[0].Cells[0]);
        }

        [Fact]
        public void ParseClocks_NullProperty_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseClocks(tree));
        }

        [Fact]
        public void ParsePhandleWithArgs_SingleSpecifier_ShouldParseCorrectly()
        {
            var dts = """
                /dts-v1/;

                / {
                    target: target-node {
                        #target-cells = <2>;
                    };

                    device {
                        custom-prop = <&target 0x10 0x20>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("device")!;
            var prop = device.Property("custom-prop")!;
            var specifiers = prop.ParsePhandleWithArgs(tree, "#target-cells");

            Assert.Single(specifiers);
            Assert.Equal(0x10u, specifiers[0].Args[0]);
            Assert.Equal(0x20u, specifiers[0].Args[1]);
        }

        [Fact]
        public void ParsePhandleWithArgs_NullProperty_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParsePhandleWithArgs(tree, "#cells"));
        }

        [Fact]
        public void ParsePhandleWithArgs_NullTree_ShouldThrow()
        {
            var prop = new DeviceTreeProperty("test", new byte[0]);
            Assert.Throws<ArgumentNullException>(() => prop.ParsePhandleWithArgs(null!, "#cells"));
        }

        [Fact]
        public void ParsePhandleWithArgs_NullCellsName_ShouldThrow()
        {
            var tree = new DeviceTree();
            var prop = new DeviceTreeProperty("test", new byte[0]);
            Assert.Throws<ArgumentNullException>(() => prop.ParsePhandleWithArgs(tree, null!));
        }
    }

}
