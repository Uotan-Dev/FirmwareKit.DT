namespace FirmwareKit.DT.Tests.Formatting
{
    public class LabelAndDeleteDirectiveTests
    {
        [Fact]
        public void Parse_NodeLabel_ShouldCollectLabel()
        {
            var dts = """
                /dts-v1/;

                / {
                    uart0: serial@10000 {
                        compatible = "ns16550";
                        reg = <0x10000 0x100>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var serialNode = tree.Root.FindChild("serial@10000");

            Assert.NotNull(serialNode);
            Assert.Single(serialNode.Labels);
            Assert.Equal("uart0", serialNode.Labels[0]);
        }

        [Fact]
        public void Parse_PropertyLabel_ShouldCollectLabel()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        clock_freq: clock-frequency = <0x11E1A300>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var serialNode = tree.Root.FindChild("serial@10000");
            Assert.NotNull(serialNode);

            var clockFreq = serialNode.Property("clock-frequency");
            Assert.NotNull(clockFreq);
            Assert.Single(clockFreq.Labels);
            Assert.Equal("clock_freq", clockFreq.Labels[0]);
        }

        [Fact]
        public void Parse_MultipleLabelsOnNode_ShouldCollectAll()
        {
            var dts = """
                /dts-v1/;

                / {
                    uart0: serial0: serial@10000 {
                        compatible = "ns16550";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var serialNode = tree.Root.FindChild("serial@10000");

            Assert.NotNull(serialNode);
            Assert.Equal(2, serialNode.Labels.Count);
            Assert.Contains("uart0", serialNode.Labels);
            Assert.Contains("serial0", serialNode.Labels);
        }

        [Fact]
        public void Parse_LabelOnNestedNode_ShouldCollectLabel()
        {
            var dts = """
                /dts-v1/;

                / {
                    soc {
                        uart0: serial@10000 {
                            compatible = "ns16550";
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc");
            Assert.NotNull(soc);

            var serial = soc.FindChild("serial@10000");
            Assert.NotNull(serial);
            Assert.Single(serial.Labels);
            Assert.Equal("uart0", serial.Labels[0]);
        }

        [Fact]
        public void FindNodeByLabel_ShouldReturnCorrectNode()
        {
            var dts = """
                /dts-v1/;

                / {
                    uart0: serial@10000 {
                        compatible = "ns16550";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var node = tree.FindNodeByLabel("uart0");

            Assert.NotNull(node);
            Assert.Equal("serial@10000", node.FullName);
        }

        [Fact]
        public void FindPropertyByLabel_ShouldReturnCorrectProperty()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        clock_freq: clock-frequency = <0x11E1A300>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var result = tree.FindPropertyByLabel("clock_freq");

            Assert.NotNull(result);
            Assert.Equal("clock-frequency", result.Value.Property.Name);
            Assert.Equal("serial@10000", result.Value.Node.FullName);
        }

        [Fact]
        public void LabelToNode_ShouldIncludeParsedLabels()
        {
            var dts = """
                /dts-v1/;

                / {
                    uart0: serial@10000 {
                        compatible = "ns16550";
                    };
                    i2c0: i2c@20000 {
                        compatible = "snps,designware-i2c";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.True(tree.LabelToNode.ContainsKey("uart0"));
            Assert.True(tree.LabelToNode.ContainsKey("i2c0"));
            Assert.Equal("serial@10000", tree.LabelToNode["uart0"].FullName);
            Assert.Equal("i2c@20000", tree.LabelToNode["i2c0"].FullName);
        }

        [Fact]
        public void LabelToProperty_ShouldIncludeParsedLabels()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        freq: clock-frequency = <0x11E1A300>;
                        status: status = "okay";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.True(tree.LabelToProperty.ContainsKey("freq"));
            Assert.True(tree.LabelToProperty.ContainsKey("status"));
            Assert.Equal("clock-frequency", tree.LabelToProperty["freq"].Property.Name);
            Assert.Equal("status", tree.LabelToProperty["status"].Property.Name);
        }

        [Fact]
        public void Parse_DeletePropertyInNode_ShouldRemoveProperty()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        compatible = "ns16550";
                        status = "disabled";
                        /delete-property/ status;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var serial = tree.Root.FindChild("serial@10000");

            Assert.NotNull(serial);
            Assert.NotNull(serial.Property("compatible"));
            Assert.Null(serial.Property("status"));
        }

        [Fact]
        public void Parse_DeleteNodeInParent_ShouldRemoveChild()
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
                    /delete-node/ i2c@20000;
                };
                """;

            var tree = DeviceTree.FromDts(dts);

            Assert.NotNull(tree.Root.FindChild("serial@10000"));
            Assert.Null(tree.Root.FindChild("i2c@20000"));
        }

        [Fact]
        public void Parse_DeletePropertyThenAddBack_ShouldWork()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        status = "disabled";
                        /delete-property/ status;
                        status = "okay";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var serial = tree.Root.FindChild("serial@10000");

            Assert.NotNull(serial);
            Assert.Equal("okay", serial.Property("status")?.AsString());
        }

        [Fact]
        public void Write_NodeWithLabels_ShouldOutputLabels()
        {
            var tree = new DeviceTree();
            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddLabel("uart0");
            serial.AddProperty(new DeviceTreeProperty("compatible", System.Text.Encoding.UTF8.GetBytes("ns16550\0")));
            tree.Root.AddChild(serial);

            var dts = tree.ToDts();

            Assert.Contains("uart0:", dts);
            Assert.Contains("serial@10000", dts);
        }

        [Fact]
        public void Write_PropertyWithLabels_ShouldOutputLabels()
        {
            var tree = new DeviceTree();
            var serial = new DeviceTreeNode("serial", "10000");
            var prop = new DeviceTreeProperty("clock-frequency", new byte[] { 0x00, 0x1E, 0x1A, 0x30 });
            prop.AddLabel("freq");
            serial.AddProperty(prop);
            tree.Root.AddChild(serial);

            var dts = tree.ToDts();

            Assert.Contains("freq:", dts);
            Assert.Contains("clock-frequency", dts);
        }

        [Fact]
        public void RoundTrip_Labels_ShouldPreserveLabels()
        {
            var dts = """
                /dts-v1/;

                / {
                    uart0: serial@10000 {
                        compatible = "ns16550";
                        freq: clock-frequency = <0x11E1A300>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var outputDts = tree.ToDts();

            Assert.Contains("uart0:", outputDts);
            Assert.Contains("freq:", outputDts);
        }

        [Fact]
        public void Node_AddLabel_ShouldNotAddDuplicate()
        {
            var node = new DeviceTreeNode("test");
            node.AddLabel("lbl");
            node.AddLabel("lbl");

            Assert.Single(node.Labels);
            Assert.Equal("lbl", node.Labels[0]);
        }

        [Fact]
        public void Node_RemoveLabel_ShouldWork()
        {
            var node = new DeviceTreeNode("test");
            node.AddLabel("lbl");
            var result = node.RemoveLabel("lbl");

            Assert.True(result);
            Assert.Empty(node.Labels);
        }

        [Fact]
        public void Node_HasLabel_ShouldReturnCorrectResult()
        {
            var node = new DeviceTreeNode("test");
            node.AddLabel("lbl");

            Assert.True(node.HasLabel("lbl"));
            Assert.False(node.HasLabel("other"));
        }

        [Fact]
        public void Property_AddLabel_ShouldNotAddDuplicate()
        {
            var prop = DeviceTreeProperty.CreateEmpty("test");
            prop.AddLabel("lbl");
            prop.AddLabel("lbl");

            Assert.Single(prop.Labels);
        }

        [Fact]
        public void Property_RemoveLabel_ShouldWork()
        {
            var prop = DeviceTreeProperty.CreateEmpty("test");
            prop.AddLabel("lbl");
            var result = prop.RemoveLabel("lbl");

            Assert.True(result);
            Assert.Empty(prop.Labels);
        }

        [Fact]
        public void Property_HasLabel_ShouldReturnCorrectResult()
        {
            var prop = DeviceTreeProperty.CreateEmpty("test");
            prop.AddLabel("lbl");

            Assert.True(prop.HasLabel("lbl"));
            Assert.False(prop.HasLabel("other"));
        }

        [Fact]
        public void Parse_LabelReferenceWithAmpersand_ShouldResolve()
        {
            var dts = """
                /dts-v1/;

                / {
                    uart0: serial@10000 {
                        compatible = "ns16550";
                    };
                    chosen {
                        stdout-path = &uart0;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var chosen = tree.Root.FindChild("chosen");

            Assert.NotNull(chosen);
            var stdoutPath = chosen.Property("stdout-path");
            Assert.NotNull(stdoutPath);
        }

        [Fact]
        public void Parse_DeleteNodeAtTopLevel_ShouldRemoveNode()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        compatible = "ns16550";
                    };
                    i2c0: i2c@20000 {
                        compatible = "snps,designware-i2c";
                    };
                };

                /delete-node/ &i2c0;
                """;

            var tree = DeviceTree.FromDts(dts);
            Assert.Null(tree.Root.FindChild("i2c@20000"));
        }

        [Fact]
        public void Parse_DeletePropertyAtTopLevelByPath_ShouldRemoveProperty()
        {
            var dts = """
                /dts-v1/;

                / {
                    serial@10000 {
                        compatible = "ns16550";
                        status = "disabled";
                    };
                };

                /delete-property/ /serial@10000 status;
                """;

            var tree = DeviceTree.FromDts(dts);
            var serial = tree.Root.FindChild("serial@10000");
            Assert.NotNull(serial);
            Assert.Null(serial.Property("status"));
            Assert.NotNull(serial.Property("compatible"));
        }

        [Fact]
        public void Parse_DeletePropertyAtTopLevelByLabel_ShouldRemoveProperty()
        {
            var dts = """
                /dts-v1/;

                / {
                    uart0: serial@10000 {
                        compatible = "ns16550";
                        status = "disabled";
                    };
                };

                /delete-property/ &uart0 status;
                """;

            var tree = DeviceTree.FromDts(dts);
            var serial = tree.Root.FindChild("serial@10000");
            Assert.NotNull(serial);
            Assert.Null(serial.Property("status"));
            Assert.NotNull(serial.Property("compatible"));
        }

        [Fact]
        public void Parse_LabelOnRootChild_ShouldBeInLabelCache()
        {
            var dts = """
                /dts-v1/;

                / {
                    soc: soc@0 {
                        compatible = "simple-bus";
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var node = tree.FindNodeByLabel("soc");

            Assert.NotNull(node);
            Assert.Equal("soc@0", node.FullName);
        }

        [Fact]
        public void AddLabel_NullLabel_ShouldThrow()
        {
            var node = new DeviceTreeNode("test");
            Assert.Throws<ArgumentNullException>(() => node.AddLabel(null!));
        }

        [Fact]
        public void Property_AddLabel_NullLabel_ShouldThrow()
        {
            var prop = DeviceTreeProperty.CreateEmpty("test");
            Assert.Throws<ArgumentNullException>(() => prop.AddLabel(null!));
        }

        [Fact]
        public void FindNodeByLabel_NotFound_ShouldReturnNull()
        {
            var tree = new DeviceTree();
            var result = tree.FindNodeByLabel("nonexistent");
            Assert.Null(result);
        }

        [Fact]
        public void FindPropertyByLabel_NotFound_ShouldReturnNull()
        {
            var tree = new DeviceTree();
            var result = tree.FindPropertyByLabel("nonexistent");
            Assert.Null(result);
        }
    }

}
