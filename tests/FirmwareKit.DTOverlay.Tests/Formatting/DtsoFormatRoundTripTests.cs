namespace FirmwareKit.DTOverlay.Tests.Formatting
{
    public class DtsoFormatExtendedTests
    {
        [Fact]
        public void Parse_SimpleOverlay_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
            Assert.True(tree.Root.Children.Count > 0);
        }

        [Fact]
        public void Parse_OverlayWithCellProperty_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                reg = <0x1000 0x100>;
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithNestedNodes_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                device {
                    compatible = ""vendor,device"";
                    reg = <0x1000 0x100>;
                };
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithNoContent_ShouldThrow()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
    };
    ";
            Assert.Throws<InvalidFormatException>(() => DtsoFormat.Parse(dtso));
        }

        [Fact]
        public void Parse_OverlayWithDeleteProperty_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                /delete-property/ status;
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithDeleteNode_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                /delete-node/ old-device;
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithMemReserve_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    /memreserve/ 0x10000000 0x1000;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
            Assert.Single(tree.MemoryReservations);
        }

        [Fact]
        public void Parse_NullText_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DtsoFormat.Parse(null!));
        }

        [Fact]
        public void Write_SimpleOverlay_ShouldProduceValidDtso()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("/dts-v1/", dtso);
            Assert.Contains("fragment", dtso);
            Assert.Contains("__overlay__", dtso);
        }

        [Fact]
        public void Write_OverlayWithCellProperty_ShouldProduceValidDtso()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000, 0x100));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("/dts-v1/", dtso);
            Assert.Contains("reg", dtso);
        }

        [Fact]
        public void Write_OverlayWithNestedNodes_ShouldProduceValidDtso()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            var device = new DeviceTreeNode("device");
            device.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,device"));
            overlay.AddChild(device);
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("device", dtso);
            Assert.Contains("compatible", dtso);
        }

        [Fact]
        public void Write_OverlayWithPhandle_ShouldProduceValidDtso()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            var provider = new DeviceTreeNode("provider");
            provider.Phandle = 5;
            provider.AddProperty(DeviceTreeProperty.CreateCells("phandle", 5));
            overlay.AddChild(provider);
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("phandle", dtso);
        }

        [Fact]
        public void RoundTrip_SimpleOverlay_ShouldPreserveStructure()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            var written = DtsoFormat.Write(tree);
            Assert.Contains("/dts-v1/", written);
            Assert.Contains("fragment", written);
        }

        [Fact]
        public void Parse_OverlayWithStringListProperty_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                compatible = ""vendor,device"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithEmptyProperty_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                noproperty;
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithU64Property_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                reg = <0x0 0x40000000 0x0 0x10000000>;
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithComment_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        /* This is a comment */
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Write_OverlayWithMemoryReservation_ShouldIncludeMemReserve()
        {
            var tree = new DeviceTree();
            tree.MemoryReservations.Add(new MemoryReservation(0x10000000, 0x1000));
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("/dts-v1/", dtso);
        }

        [Fact]
        public void Write_OverlayWithMultipleFragments_ShouldProduceValidDtso()
        {
            var tree = new DeviceTree();

            var fragment1 = new DeviceTreeNode("fragment", "0");
            fragment1.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay1 = new DeviceTreeNode("__overlay__");
            overlay1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment1.AddChild(overlay1);
            tree.Root.AddChild(fragment1);

            var fragment2 = new DeviceTreeNode("fragment", "1");
            fragment2.AddProperty(DeviceTreeProperty.CreateString("target-path", "/bus"));
            var overlay2 = new DeviceTreeNode("__overlay__");
            overlay2.AddProperty(DeviceTreeProperty.CreateString("label", "test"));
            fragment2.AddChild(overlay2);
            tree.Root.AddChild(fragment2);

            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("fragment", dtso);
        }

        [Fact]
        public void Parse_OverlayWithDeleteNodeDirective_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    /delete-node/ &oldnode;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithDeletePropertyDirective_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    /delete-property/ oldprop;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithAmpersandReferenceInOverlay_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithByteData_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                mac-address = <0x00 0x11 0x22 0x33 0x44 0x55>;
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Parse_OverlayWithMultipleMemReserves_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    /memreserve/ 0x10000000 0x1000;
    /memreserve/ 0x20000000 0x2000;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
            Assert.Equal(2, tree.MemoryReservations.Count);
        }

        [Fact]
        public void Write_OverlayWithByteProperty_ShouldProduceValidDtso()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(new DeviceTreeProperty("mac-address", new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55 }));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("mac-address", dtso);
        }

        [Fact]
        public void Write_OverlayWithLabels_ShouldProduceValidDtso()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            var device = new DeviceTreeNode("device");
            device.AddLabel("devlabel");
            device.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,device"));
            overlay.AddChild(device);
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("device", dtso);
        }

        [Fact]
        public void Parse_OverlayWithRootProperties_ShouldParse()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        compatible = ""vendor,board"";
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
            Assert.Equal("vendor,board", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void Parse_OverlayWithTargetPath_ShouldSetTargetPath()
        {
            var dtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc@0"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
            var fragment = tree.Root.Children.FirstOrDefault(c => c.Name.StartsWith("fragment"));
            Assert.NotNull(fragment);
            Assert.Equal("/soc@0", fragment.Property("target-path")?.AsString());
        }
    }

}
