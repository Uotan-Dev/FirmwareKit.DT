namespace FirmwareKit.DT.Tests.Integration
{
    public class IntegrationTests
    {
        [Fact]
        public void FullWorkflow_DtsToDtbToDts_ShouldPreserveAllData()
        {
            var dts = """
                /dts-v1/;

                /memreserve/ 0x10000000 0x1000;

                / {
                    compatible = "vendor,board", "vendor,soc";
                    model = "Integration Test Board";
                    #address-cells = <2>;
                    #size-cells = <2>;

                    cpus {
                        #address-cells = <1>;
                        #size-cells = <0>;

                        cpu@0 {
                            device_type = "cpu";
                            compatible = "arm,cortex-a53";
                            reg = <0x0>;
                        };

                        cpu@1 {
                            device_type = "cpu";
                            compatible = "arm,cortex-a53";
                            reg = <0x1>;
                        };
                    };

                    memory@40000000 {
                        device_type = "memory";
                        reg = <0x0 0x40000000 0x0 0x40000000>;
                    };

                    chosen {
                        bootargs = "console=ttyS0,115200 root=/dev/ram0";
                        stdout-path = "/soc@0/serial@10000";
                    };

                    soc@0 {
                        compatible = "simple-bus";
                        #address-cells = <2>;
                        #size-cells = <2>;
                        ranges;

                        interrupt-controller@1000 {
                            compatible = "vendor,intc";
                            reg = <0x0 0x1000 0x0 0x200>;
                            interrupt-controller;
                            #interrupt-cells = <2>;
                            phandle = <0x1>;
                        };

                        serial@10000 {
                            compatible = "vendor,uart";
                            reg = <0x0 0x10000 0x0 0x100>;
                            interrupts = <0x10 0x1>;
                            interrupt-parent = <0x1>;
                            clock-frequency = <115200>;
                            status = "okay";
                        };
                    };
                };
                """;

            var tree1 = DeviceTree.FromDts(dts);

            Assert.Equal("Integration Test Board", tree1.Root.Property("model")?.AsString());
            Assert.Single(tree1.MemoryReservations);
            Assert.NotNull(tree1.CpusNode);
            Assert.Equal(2, tree1.CpusNode!.Children.Count);

            var dtb = tree1.ToDtb();
            Assert.NotEmpty(dtb);

            var magic = (uint)(dtb[0] << 24 | dtb[1] << 16 | dtb[2] << 8 | dtb[3]);
            Assert.Equal(0xD00DFEEDu, magic);

            var tree2 = DeviceTree.FromDtb(dtb);

            Assert.Equal("Integration Test Board", tree2.Root.Property("model")?.AsString());
            Assert.Equal("vendor,board", tree2.Root.Property("compatible")?.AsStringList().First());

            var cpus = tree2.Root.FindChild("cpus");
            Assert.NotNull(cpus);
            Assert.Equal(2, cpus.Children.Count);

            var cpu0 = cpus.FindChildByFullName("cpu@0");
            Assert.NotNull(cpu0);
            Assert.Equal("arm,cortex-a53", cpu0.Property("compatible")?.AsString());
            Assert.Equal(0u, cpu0.Property("reg")?.AsUInt32());

            var memory = tree2.Root.FindChildByFullName("memory@40000000");
            Assert.NotNull(memory);
            Assert.Equal("memory", memory.Property("device_type")?.AsString());

            var chosen = tree2.Root.FindChild("chosen");
            Assert.NotNull(chosen);
            Assert.Equal("console=ttyS0,115200 root=/dev/ram0", chosen.Property("bootargs")?.AsString());

            var soc = tree2.Root.FindChildByFullName("soc@0");
            Assert.NotNull(soc);

            var intc = soc.FindChildByFullName("interrupt-controller@1000");
            Assert.NotNull(intc);
            Assert.True(intc.HasProperty("interrupt-controller"));
            Assert.True(intc.Property("interrupt-controller")?.IsEmpty);

            var serial = soc.FindChildByFullName("serial@10000");
            Assert.NotNull(serial);
            Assert.Equal("okay", serial.Property("status")?.AsString());
            Assert.Equal(115200u, serial.Property("clock-frequency")?.AsUInt32());

            var dts2 = tree2.ToDts();
            Assert.Contains("/dts-v1/;", dts2);
            Assert.Contains("Integration Test Board", dts2);
        }

        [Fact]
        public void FileRoundTrip_Dtb_ShouldWork()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "File Test"));
            tree.AddMemoryReservation(0x1000, 0x100);

            var tempFile = Path.GetTempFileName();
            try
            {
                tree.SaveDtbFile(tempFile);
                Assert.True(File.Exists(tempFile));

                var loaded = DeviceTree.LoadDtbFile(tempFile);
                Assert.Equal("File Test", loaded.Root.Property("model")?.AsString());
                Assert.Single(loaded.MemoryReservations);
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }

        [Fact]
        public void FileRoundTrip_Dts_ShouldWork()
        {
            var tempFile = Path.GetTempFileName() + ".dts";
            try
            {
                var dtsContent = """
                    /dts-v1/;

                    / {
                        model = "File DTS Test";
                    };
                    """;
                File.WriteAllText(tempFile, dtsContent);

                var loaded = DeviceTree.LoadDtsFile(tempFile);
                Assert.Equal("File DTS Test", loaded.Root.Property("model")?.AsString());
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }

        [Fact]
        public void Convert_DtsToDtb_ShouldWork()
        {
            var dts = """
                /dts-v1/;

                / {
                    model = "Convert Test";
                    #address-cells = <1>;
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var dtb = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(dtb);

            Assert.Equal("Convert Test", parsed.Root.Property("model")?.AsString());
        }

        [Fact]
        public void Convert_DtbToDts_ShouldWork()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Convert Test"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));

            var dtb = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(dtb);
            var dts = parsed.ToDts();

            Assert.Contains("/dts-v1/;", dts);
            Assert.Contains("Convert Test", dts);

            var reparsed = DeviceTree.FromDts(dts);
            Assert.Equal("Convert Test", reparsed.Root.Property("model")?.AsString());
        }

        [Fact]
        public void ModifyAndSave_ShouldPersistChanges()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            var dtb1 = tree.ToDtb();
            var parsed1 = DeviceTree.FromDtb(dtb1);
            Assert.Equal("disabled", parsed1.Root.Property("status")?.AsString());

            parsed1.Root.SetPropertyString("status", "okay");
            var dtb2 = parsed1.ToDtb();
            var parsed2 = DeviceTree.FromDtb(dtb2);
            Assert.Equal("okay", parsed2.Root.Property("status")?.AsString());
        }

        [Fact]
        public void LargeTree_Performance_ShouldCompleteInReasonableTime()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            for (int i = 0; i < 500; i++)
            {
                var node = new DeviceTreeNode("device", $"{i:X4}");
                node.AddProperty(DeviceTreeProperty.CreateCells("reg", (uint)i, 0x100));
                node.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
                node.AddProperty(DeviceTreeProperty.CreateStringList("compatible", $"vendor,dev{i}"));
                tree.Root.AddChild(node);
            }

            var dtb = tree.ToDtb();
            Assert.True(dtb.Length > 0);

            var parsed = DeviceTree.FromDtb(dtb);
            Assert.Equal(500, parsed.Root.Children.Count);
        }

        [Fact]
        public void OverlayWorkflow_ShouldModifyBaseTree()
        {
            var baseTree = new DeviceTree();
            baseTree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            baseTree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            soc.AddChild(serial);

            baseTree.Root.AddChild(soc);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));

            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);

            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            var serialNode = baseTree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serialNode);
            Assert.Equal("okay", serialNode.Property("status")?.AsString());

            var dtb = baseTree.ToDtb();
            var reparsed = DeviceTree.FromDtb(dtb);
            var serialReparsed = reparsed.FindNode("soc@0/serial@10000");
            Assert.NotNull(serialReparsed);
            Assert.Equal("okay", serialReparsed.Property("status")?.AsString());
        }

        [Fact]
        public void RegEntriesParsing_ShouldWorkWithDifferentCellSizes()
        {
            var dts = """
                /dts-v1/;

                / {
                    #address-cells = <1>;
                    #size-cells = <1>;

                    device@1000 {
                        reg = <0x1000 0x100>;
                    };
                };
                """;

            var tree = DeviceTree.FromDts(dts);
            var device = tree.FindNode("device@1000");
            Assert.NotNull(device);

            var entries = device.GetRegEntries().ToList();
            Assert.Single(entries);
            Assert.Equal(0x1000ul, entries[0].Address);
            Assert.Equal(0x100ul, entries[0].Size);
        }

        [Fact]
        public void RegEntriesParsing_64BitAddress_ShouldWork()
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
            var memory = tree.FindNode("memory@40000000");
            Assert.NotNull(memory);

            var entries = memory.GetRegEntries().ToList();
            Assert.Single(entries);
            Assert.Equal(0x40000000ul, entries[0].Address);
            Assert.Equal(0x80000000ul, entries[0].Size);
        }
    }

}
