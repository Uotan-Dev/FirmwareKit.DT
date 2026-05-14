namespace FirmwareKit.DT.Tests.Semantics
{
    public class CompatibleStringListPhandleTests
    {
        [Fact]
        public void FindCompatibleByPrefix_ShouldMatchPrefix()
        {
            var dts = """
                /dts-v1/;

                / {
                    cpu0: cpu@0 {
                        compatible = "arm,cortex-a53";
                    };
                    cpu1: cpu@1 {
                        compatible = "arm,cortex-a72";
                    };
                    uart: serial@10000 {
                        compatible = "ns16550";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var armNodes = tree.FindCompatibleByPrefix("arm,").ToList();

            Assert.Equal(2, armNodes.Count);
            Assert.All(armNodes, n => Assert.StartsWith("arm,", n.Property("compatible")!.AsStringList().First()));
        }

        [Fact]
        public void FindCompatibleByPrefix_NoMatch_ShouldReturnEmpty()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        compatible = "ns16550";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var result = tree.FindCompatibleByPrefix("arm,").ToList();

            Assert.Empty(result);
        }

        [Fact]
        public void HasCompatible_ShouldReturnCorrectResult()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        compatible = "ns16550";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.True(tree.HasCompatible("ns16550"));
            Assert.False(tree.HasCompatible("arm,cortex-a53"));
        }

        [Fact]
        public void ContainsInStringList_ShouldFindValue()
        {
            var prop = DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc");
            Assert.True(prop.ContainsInStringList("vendor,board"));
            Assert.True(prop.ContainsInStringList("vendor,soc"));
            Assert.False(prop.ContainsInStringList("other"));
        }

        [Fact]
        public void AddToStringList_ShouldAddValue()
        {
            var prop = DeviceTreeProperty.CreateStringList("clock-names", "core", "bus");
            prop.AddToStringList("ref");

            var list = prop.AsStringList().ToList();
            Assert.Equal(3, list.Count);
            Assert.Equal("ref", list[2]);
        }

        [Fact]
        public void AddToStringList_NullValue_ShouldThrow()
        {
            var prop = DeviceTreeProperty.CreateStringList("test", "a");
            Assert.Throws<ArgumentNullException>(() => prop.AddToStringList(null!));
        }

        [Fact]
        public void RemoveFromStringList_ShouldRemoveValue()
        {
            var prop = DeviceTreeProperty.CreateStringList("clock-names", "core", "bus", "ref");
            var result = prop.RemoveFromStringList("bus");

            Assert.True(result);
            var list = prop.AsStringList().ToList();
            Assert.Equal(2, list.Count);
            Assert.DoesNotContain("bus", list);
        }

        [Fact]
        public void RemoveFromStringList_NotFound_ShouldReturnFalse()
        {
            var prop = DeviceTreeProperty.CreateStringList("clock-names", "core", "bus");
            var result = prop.RemoveFromStringList("nonexistent");

            Assert.False(result);
            Assert.Equal(2, prop.AsStringList().Count());
        }

        [Fact]
        public void IndexInStringList_ShouldReturnCorrectIndex()
        {
            var prop = DeviceTreeProperty.CreateStringList("clock-names", "core", "bus", "ref");

            Assert.Equal(0, prop.IndexInStringList("core"));
            Assert.Equal(1, prop.IndexInStringList("bus"));
            Assert.Equal(2, prop.IndexInStringList("ref"));
            Assert.Equal(-1, prop.IndexInStringList("nonexistent"));
        }

        [Fact]
        public void AllocatePhandle_ShouldReturnUniqueValue()
        {
            var dts = """
                /dts-v1/;

                / {
                    pic: interrupt-controller@1000 {
                        phandle = <0x1>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var newPhandle = tree.AllocatePhandle();

            Assert.Equal(2u, newPhandle);
        }

        [Fact]
        public void AllocatePhandle_NoExistingPhandles_ShouldReturn1()
        {
            var tree = new DeviceTree();
            var phandle = tree.AllocatePhandle();

            Assert.Equal(1u, phandle);
        }

        [Fact]
        public void EnsurePhandle_NodeWithoutPhandle_ShouldAssign()
        {
            var tree = new DeviceTree();
            var node = new DeviceTreeNode("test");
            tree.Root.AddChild(node);

            var phandle = tree.EnsurePhandle(node);

            Assert.Equal(1u, phandle);
            Assert.Equal(1u, node.Phandle);
            var phandleProp = node.Property("phandle");
            Assert.NotNull(phandleProp);
            Assert.Equal(1u, phandleProp.AsUInt32());
        }

        [Fact]
        public void EnsurePhandle_NodeWithExistingPhandle_ShouldReturnExisting()
        {
            var tree = new DeviceTree();
            var node = new DeviceTreeNode("test");
            node.Phandle = 5;
            tree.Root.AddChild(node);

            var phandle = tree.EnsurePhandle(node);

            Assert.Equal(5u, phandle);
        }

        [Fact]
        public void EnsurePhandle_NullNode_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => tree.EnsurePhandle(null!));
        }

        [Fact]
        public void ValidatePhandleReferences_AllValid_ShouldReturnEmpty()
        {
            var dts = """
                /dts-v1/;

                / {
                    pic: interrupt-controller@1000 {
                        phandle = <0x1>;
                    };
                    device@2000 {
                        interrupt-parent = <0x1>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var invalidRefs = tree.ValidatePhandleReferences();

            Assert.Empty(invalidRefs);
        }

        [Fact]
        public void ValidatePhandleReferences_InvalidRef_ShouldReport()
        {
            var dts = """
                /dts-v1/;

                / {
                    interrupt-controller@1000 {
                        phandle = <0x1>;
                    };
                    device@2000 {
                        interrupt-parent = <0x99>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var invalidRefs = tree.ValidatePhandleReferences();

            Assert.NotEmpty(invalidRefs);
        }

        [Fact]
        public void CompatibleToNodes_ShouldGroupByCompatible()
        {
            var dts = """
                /dts-v1/;

                / {
                    uart0: serial@10000 {
                        compatible = "ns16550";
                    };
                    uart1: serial@20000 {
                        compatible = "ns16550";
                    };
                    i2c: i2c@30000 {
                        compatible = "snps,designware-i2c";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.True(tree.CompatibleToNodes.ContainsKey("ns16550"));
            Assert.Equal(2, tree.CompatibleToNodes["ns16550"].Count);
            Assert.Single(tree.CompatibleToNodes["snps,designware-i2c"]);
        }

        [Fact]
        public void FindAllCompatible_MultipleCompatibles_ShouldReturnAll()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        compatible = "ns16550";
                    };
                    i2c@20000 {
                        compatible = "snps,designware-i2c";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var nodes = tree.FindAllCompatible("ns16550", "snps,designware-i2c").ToList();

            Assert.Equal(2, nodes.Count);
        }

        [Fact]
        public void StringListRoundTrip_ShouldPreserveValues()
        {
            var prop = DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc-v2");
            var list = prop.AsStringList().ToList();

            Assert.Equal(2, list.Count);
            Assert.Equal("vendor,board", list[0]);
            Assert.Equal("vendor,soc-v2", list[1]);
        }

        [Fact]
        public void AddThenRemoveStringList_ShouldRoundTrip()
        {
            var prop = DeviceTreeProperty.CreateStringList("names", "a", "b");
            prop.AddToStringList("c");
            prop.RemoveFromStringList("b");

            var list = prop.AsStringList().ToList();
            Assert.Equal(2, list.Count);
            Assert.Equal("a", list[0]);
            Assert.Equal("c", list[1]);
        }
    }

}
