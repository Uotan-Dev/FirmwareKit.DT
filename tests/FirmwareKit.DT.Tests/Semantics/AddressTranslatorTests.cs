namespace FirmwareKit.DT.Tests.Semantics
{
    public class AddressTranslatorTests
    {
        [Fact]
        public void TranslateAddressToParent_WithMatchingRange_ShouldTranslate()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;
                    ranges;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges = <0x0 0x40000000 0x40000000>;

                        device@10000 {
                            reg = <0x10000 0x100>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("device@10000")!;
            var translated = device.TranslateAddressToParent(0x10000);

            Assert.Equal(0x40010000UL, translated);
        }

        [Fact]
        public void TranslateAddressToParent_NoRangesProperty_ShouldReturnNull()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;

                        device@10000 {
                            reg = <0x10000 0x100>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("device@10000")!;
            var translated = device.TranslateAddressToParent(0x10000);

            Assert.Null(translated);
        }

        [Fact]
        public void TranslateAddressToRoot_SingleLevel_ShouldTranslate()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;
                    ranges;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges = <0x0 0x40000000 0x40000000>;

                        device@10000 {
                            reg = <0x10000 0x100>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("device@10000")!;
            var result = device.TranslateAddressToRoot(tree, 0x10000);

            Assert.True(result.IsTranslated);
            Assert.Equal(0x40010000UL, result.FinalAddress);
            Assert.Equal(2, result.HopCount);
        }

        [Fact]
        public void TranslateAddressToRoot_MultiLevel_ShouldTranslate()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;
                    ranges;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges = <0x0 0x10000000 0x10000>;

                        bus {
                            #address-cells = <1>;
                            #size-cells = <1>;
                            ranges = <0x0 0x200 0x100>;

                            device@10 {
                                reg = <0x10 0x4>;
                            };
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("bus")!.FindChild("device@10")!;
            var result = device.TranslateAddressToRoot(tree, 0x10);

            Assert.True(result.IsTranslated);
            Assert.Equal(0x10000210UL, result.FinalAddress);
            Assert.Equal(3, result.HopCount);

            Assert.Equal(0x10UL, result.Steps[0].InputAddress);
            Assert.Equal(0x210UL, result.Steps[0].OutputAddress);
            Assert.Equal("/soc/bus", result.Steps[0].NodePath);

            Assert.Equal(0x210UL, result.Steps[1].InputAddress);
            Assert.Equal(0x10000210UL, result.Steps[1].OutputAddress);
            Assert.Equal("/soc", result.Steps[1].NodePath);

            Assert.Equal(0x10000210UL, result.Steps[2].InputAddress);
            Assert.Equal(0x10000210UL, result.Steps[2].OutputAddress);
            Assert.Equal("/", result.Steps[2].NodePath);
        }

        [Fact]
        public void TranslateAddressToRoot_IdentityMapping_ShouldPassThrough()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;
                    ranges;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges;

                        device@10000 {
                            reg = <0x10000 0x100>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("device@10000")!;
            var result = device.TranslateAddressToRoot(tree, 0x10000);

            Assert.True(result.IsTranslated);
            Assert.Equal(0x10000UL, result.FinalAddress);
            Assert.Equal(2, result.HopCount);

            Assert.Equal(0x10000UL, result.Steps[0].InputAddress);
            Assert.Equal(0x10000UL, result.Steps[0].OutputAddress);
            Assert.Equal(0x10000UL, result.Steps[1].InputAddress);
            Assert.Equal(0x10000UL, result.Steps[1].OutputAddress);
        }

        [Fact]
        public void TranslateAddressToRoot_NoBusPath_ShouldFail()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;

                        device@10000 {
                            reg = <0x10000 0x100>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("device@10000")!;
            var result = device.TranslateAddressToRoot(tree, 0x10000);

            Assert.False(result.IsTranslated);
            Assert.NotNull(result.FailureReason);
            Assert.Contains("missing ranges property", result.FailureReason);
        }

        [Fact]
        public void TranslateAddressToNode_ValidAncestor_ShouldTranslate()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;
                    ranges;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges = <0x0 0x10000000 0x10000>;

                        bus {
                            #address-cells = <1>;
                            #size-cells = <1>;
                            ranges = <0x0 0x200 0x100>;

                            device@10 {
                                reg = <0x10 0x4>;
                            };
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var device = soc.FindChild("bus")!.FindChild("device@10")!;
            var result = device.TranslateAddressToNode(tree, soc, 0x10);

            Assert.NotNull(result);
            Assert.True(result.IsTranslated);
            Assert.Equal(0x10000210UL, result.FinalAddress);
            Assert.Equal(2, result.HopCount);

            Assert.Equal(0x10UL, result.Steps[0].InputAddress);
            Assert.Equal(0x210UL, result.Steps[0].OutputAddress);
            Assert.Equal("/soc/bus", result.Steps[0].NodePath);

            Assert.Equal(0x210UL, result.Steps[1].InputAddress);
            Assert.Equal(0x10000210UL, result.Steps[1].OutputAddress);
            Assert.Equal("/soc", result.Steps[1].NodePath);
        }

        [Fact]
        public void TranslateAddressToNode_NotAncestor_ShouldReturnNull()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges = <0x0 0x10000000 0x10000>;
                    };

                    other {
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;
            var other = tree.Root.FindChild("other")!;
            var result = soc.TranslateAddressToNode(tree, other, 0x100);

            Assert.Null(result);
        }

        [Fact]
        public void IsBusNode_WithRangesProperty_ShouldReturnTrue()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;
                    ranges;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges = <0x0 0x10000000 0x10000>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;

            Assert.True(soc.IsBusNode());
            Assert.True(tree.Root.IsBusNode());
        }

        [Fact]
        public void IsBusNode_WithoutRangesProperty_ShouldReturnFalse()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var soc = tree.Root.FindChild("soc")!;

            Assert.False(soc.IsBusNode());
        }

        [Fact]
        public void GetBusPath_ShouldReturnBusNodesInOrder()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;
                    ranges;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges = <0x0 0x10000000 0x10000>;

                        bus {
                            #address-cells = <1>;
                            #size-cells = <1>;
                            ranges = <0x0 0x200 0x100>;

                            device@10 {
                                reg = <0x10 0x4>;
                            };
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("bus")!.FindChild("device@10")!;
            var busPath = device.GetBusPath();

            Assert.Equal(3, busPath.Count);
            Assert.Same(tree.Root, busPath[0]);
            Assert.Equal("soc", busPath[1].Name);
            Assert.Equal("bus", busPath[2].Name);
        }

        [Fact]
        public void TranslateDmaAddress_WithDmaRanges_ShouldTranslate()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        dma-ranges = <0x0 0x20000000 0x10000000>;

                        device@100 {
                            reg = <0x100 0x4>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("device@100")!;
            var result = device.TranslateDmaAddress(tree, 0x100);

            Assert.True(result.IsTranslated);
            Assert.Equal(0x20000100UL, result.FinalAddress);
            Assert.Single(result.Steps);
            Assert.Equal(0x100UL, result.Steps[0].InputAddress);
            Assert.Equal(0x20000100UL, result.Steps[0].OutputAddress);
            Assert.Equal("/soc", result.Steps[0].NodePath);
        }

        [Fact]
        public void AddressTranslationStep_Equality_ShouldWork()
        {
            var node = new DeviceTreeNode("test-node");
            var step1 = new AddressTranslationStep(node, 0x100, 0x200, "/test-node");
            var step2 = new AddressTranslationStep(node, 0x100, 0x200, "/test-node");

            Assert.True(step1 == step2);
            Assert.True(step1.Equals(step2));
            Assert.False(step1 != step2);
            Assert.Equal(step1.GetHashCode(), step2.GetHashCode());

            var step3 = new AddressTranslationStep(node, 0x100, 0x300, "/test-node");
            Assert.False(step1 == step3);
            Assert.False(step1.Equals(step3));
            Assert.True(step1 != step3);

            var step4 = new AddressTranslationStep(node, 0x100, 0x200, "/other-path");
            Assert.False(step1 == step4);
            Assert.False(step1.Equals(step4));
        }

        [Fact]
        public void AddressTranslationResult_Success_ShouldHaveCorrectProperties()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;
                    ranges;

                    soc {
                        #address-cells = <1>;
                        #size-cells = <1>;
                        ranges = <0x0 0x40000000 0x40000000>;

                        device@10000 {
                            reg = <0x10000 0x100>;
                        };
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("device@10000")!;
            var result = device.TranslateAddressToRoot(tree, 0x10000);

            Assert.True(result.IsTranslated);
            Assert.Equal(0x40010000UL, result.FinalAddress);
            Assert.NotNull(result.Steps);
            Assert.Equal(2, result.Steps.Count);
            Assert.Null(result.FailureReason);
            Assert.Equal(result.Steps.Count, result.HopCount);
        }
    }
}
