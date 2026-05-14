namespace FirmwareKit.DT.Tests.Formatting
{
    public class DtbFormatTests
    {
        private static DeviceTree CreateSampleTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test Board v1"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));

            var cpus = new DeviceTreeNode("cpus");
            cpus.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            cpus.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 0));

            var cpu0 = new DeviceTreeNode("cpu", "0");
            cpu0.AddProperty(DeviceTreeProperty.CreateString("device_type", "cpu"));
            cpu0.AddProperty(DeviceTreeProperty.CreateString("compatible", "arm,cortex-a53"));
            cpu0.AddProperty(DeviceTreeProperty.CreateCells("reg", 0));
            cpu0.AddProperty(DeviceTreeProperty.CreateEmpty("enable-method"));
            cpus.AddChild(cpu0);

            var cpu1 = new DeviceTreeNode("cpu", "1");
            cpu1.AddProperty(DeviceTreeProperty.CreateString("device_type", "cpu"));
            cpu1.AddProperty(DeviceTreeProperty.CreateString("compatible", "arm,cortex-a53"));
            cpu1.AddProperty(DeviceTreeProperty.CreateCells("reg", 1));
            cpus.AddChild(cpu1);

            tree.Root.AddChild(cpus);

            var memory = new DeviceTreeNode("memory", "40000000");
            memory.AddProperty(DeviceTreeProperty.CreateString("device_type", "memory"));
            memory.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x0, 0x40000000, 0x0, 0x40000000));
            tree.Root.AddChild(memory);

            var chosen = new DeviceTreeNode("chosen");
            chosen.AddProperty(DeviceTreeProperty.CreateString("bootargs", "console=ttyS0,115200"));
            chosen.AddProperty(DeviceTreeProperty.CreateString("stdout-path", "/soc/serial@10000"));
            tree.Root.AddChild(chosen);

            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));
            soc.AddProperty(DeviceTreeProperty.CreateEmpty("ranges"));

            var intc = new DeviceTreeNode("interrupt-controller", "1000");
            intc.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,intc"));
            intc.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x0, 0x1000, 0x0, 0x200));
            intc.AddProperty(DeviceTreeProperty.CreateEmpty("interrupt-controller"));
            intc.AddProperty(DeviceTreeProperty.CreateCells("#interrupt-cells", 2));
            intc.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
            intc.Phandle = 1;
            soc.AddChild(intc);

            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            serial.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x0, 0x10000, 0x0, 0x100));
            serial.AddProperty(DeviceTreeProperty.CreateCells("interrupts", 0x10, 0x1));
            serial.AddProperty(DeviceTreeProperty.CreateCells("interrupt-parent", 1));
            serial.AddProperty(DeviceTreeProperty.CreateCells("clock-frequency", 115200));
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            soc.AddChild(serial);

            tree.Root.AddChild(soc);

            return tree;
        }

        [Fact]
        public void Write_ShouldProduceValidDtb()
        {
            var tree = CreateSampleTree();
            var data = tree.ToDtb();

            Assert.NotEmpty(data);
            Assert.True(data.Length >= FdtConstants.HeaderSize);

            var magic = (uint)(data[0] << 24 | data[1] << 16 | data[2] << 8 | data[3]);
            Assert.Equal(FdtConstants.FdtMagic, magic);
        }

        [Fact]
        public void RoundTrip_ShouldPreserveTreeStructure()
        {
            var original = CreateSampleTree();
            var data = original.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            Assert.Equal("vendor,board", parsed.Root.Property("compatible")?.AsStringList().First());
            Assert.Equal("Test Board v1", parsed.Root.Property("model")?.AsString());
            Assert.Equal(2u, parsed.Root.Property("#address-cells")?.AsUInt32());
            Assert.Equal(2u, parsed.Root.Property("#size-cells")?.AsUInt32());
        }

        [Fact]
        public void RoundTrip_ShouldPreserveChildNodes()
        {
            var original = CreateSampleTree();
            var data = original.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            Assert.NotNull(parsed.Root.FindChild("cpus"));
            Assert.NotNull(parsed.Root.FindChild("memory"));
            Assert.NotNull(parsed.Root.FindChild("chosen"));
            Assert.NotNull(parsed.Root.FindChildByFullName("soc@0"));
        }

        [Fact]
        public void RoundTrip_ShouldPreserveCpuNodes()
        {
            var original = CreateSampleTree();
            var data = original.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            var cpus = parsed.Root.FindChild("cpus");
            Assert.NotNull(cpus);
            Assert.Equal(2, cpus.Children.Count);

            var cpu0 = cpus.FindChildByFullName("cpu@0");
            Assert.NotNull(cpu0);
            Assert.Equal("arm,cortex-a53", cpu0.Property("compatible")?.AsString());
            Assert.Equal(0u, cpu0.Property("reg")?.AsUInt32());

            var cpu1 = cpus.FindChildByFullName("cpu@1");
            Assert.NotNull(cpu1);
            Assert.Equal(1u, cpu1.Property("reg")?.AsUInt32());
        }

        [Fact]
        public void RoundTrip_ShouldPreserveDeepHierarchy()
        {
            var original = CreateSampleTree();
            var data = original.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            var soc = parsed.Root.FindChildByFullName("soc@0");
            Assert.NotNull(soc);

            var serial = soc.FindChildByFullName("serial@10000");
            Assert.NotNull(serial);
            Assert.Equal("vendor,uart", serial.Property("compatible")?.AsString());
            Assert.Equal("okay", serial.Property("status")?.AsString());
        }

        [Fact]
        public void RoundTrip_ShouldPreservePhandle()
        {
            var original = CreateSampleTree();
            var data = original.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            var intc = parsed.FindNodeByPhandle(1);
            Assert.NotNull(intc);
            Assert.Equal("interrupt-controller", intc.Name);
        }

        [Fact]
        public void RoundTrip_ShouldPreserveEmptyProperties()
        {
            var original = CreateSampleTree();
            var data = original.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            var intc = parsed.Root.FindChildByFullName("soc@0")?.FindChildByFullName("interrupt-controller@1000");
            Assert.NotNull(intc);
            Assert.True(intc.HasProperty("interrupt-controller"));
            Assert.True(intc.Property("interrupt-controller")?.IsEmpty);
        }

        [Fact]
        public void RoundTrip_ShouldPreserveMemoryReservations()
        {
            var original = CreateSampleTree();
            original.AddMemoryReservation(0x10000000, 0x1000);
            original.AddMemoryReservation(0x20000000, 0x2000);

            var data = original.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            Assert.Equal(2, parsed.MemoryReservations.Count);
            Assert.Equal(0x10000000ul, parsed.MemoryReservations[0].Address);
            Assert.Equal(0x1000ul, parsed.MemoryReservations[0].Size);
            Assert.Equal(0x20000000ul, parsed.MemoryReservations[1].Address);
            Assert.Equal(0x2000ul, parsed.MemoryReservations[1].Size);
        }

        [Fact]
        public void Read_InvalidMagic_ShouldThrow()
        {
            var data = new byte[40];
            Assert.Throws<InvalidFormatException>(() => DeviceTree.FromDtb(data));
        }

        [Fact]
        public void Read_TooSmallData_ShouldThrow()
        {
            var data = new byte[10];
            Assert.Throws<InvalidFormatException>(() => DeviceTree.FromDtb(data));
        }

        [Fact]
        public void Write_ThenRead_HeaderFieldsShouldBeValid()
        {
            var tree = CreateSampleTree();
            var data = tree.ToDtb();

            Assert.True(data.Length >= FdtConstants.HeaderSize);

            var totalsize = (uint)(data[4] << 24 | data[5] << 16 | data[6] << 8 | data[7]);
            Assert.Equal((uint)data.Length, totalsize);

            var version = (uint)(data[20] << 24 | data[21] << 16 | data[22] << 8 | data[23]);
            Assert.Equal(FdtConstants.FdtVersion, version);
        }

        [Fact]
        public void Write_ThenRead_CellDataShouldBePreserved()
        {
            var tree = CreateSampleTree();
            var data = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            var soc = parsed.Root.FindChildByFullName("soc@0");
            Assert.NotNull(soc);

            var serial = soc.FindChildByFullName("serial@10000");
            Assert.NotNull(serial);

            var interrupts = serial.Property("interrupts")?.AsCellList();
            Assert.NotNull(interrupts);
            Assert.Equal(2, interrupts.Length);
            Assert.Equal(0x10u, interrupts[0]);
            Assert.Equal(0x1u, interrupts[1]);
        }

        [Fact]
        public void RoundTrip_MultipleRegEntries_ShouldPreserve()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var flash = new DeviceTreeNode("flash", "0");
            flash.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x10000, 0x200, 0x30000, 0x100));
            tree.Root.AddChild(flash);

            var data = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            var parsedFlash = parsed.Root.FindChildByFullName("flash@0");
            Assert.NotNull(parsedFlash);

            var regCells = parsedFlash.Property("reg")?.AsCellList();
            Assert.NotNull(regCells);
            Assert.Equal(4, regCells.Length);
            Assert.Equal(0x10000u, regCells[0]);
            Assert.Equal(0x200u, regCells[1]);
            Assert.Equal(0x30000u, regCells[2]);
            Assert.Equal(0x100u, regCells[3]);
        }

        [Fact]
        public void RoundTrip_ByteProperty_ShouldPreserve()
        {
            var tree = new DeviceTree();
            var macData = new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55 };
            tree.Root.AddProperty(DeviceTreeProperty.CreateBytes("mac-address", macData));

            var data = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            var macProp = parsed.Root.Property("mac-address");
            Assert.NotNull(macProp);
            Assert.Equal(macData, macProp.AsBytes());
        }

        [Fact]
        public void RoundTrip_StringListProperty_ShouldPreserve()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc", "vendor,chip"));

            var data = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            var compat = parsed.Root.Property("compatible")?.AsStringList().ToList();
            Assert.NotNull(compat);
            Assert.Equal(3, compat.Count);
            Assert.Equal("vendor,board", compat[0]);
            Assert.Equal("vendor,soc", compat[1]);
            Assert.Equal("vendor,chip", compat[2]);
        }

        [Fact]
        public void RoundTrip_LargeTree_ShouldPreserve()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            for (int i = 0; i < 100; i++)
            {
                var node = new DeviceTreeNode("device", $"{i:X}");
                node.AddProperty(DeviceTreeProperty.CreateCells("reg", (uint)i, 0x100));
                node.AddProperty(DeviceTreeProperty.CreateString("status", i % 2 == 0 ? "okay" : "disabled"));
                tree.Root.AddChild(node);
            }

            var data = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            Assert.Equal(100, parsed.Root.Children.Count);
        }

        [Fact]
        public void RoundTrip_U64Property_ShouldPreserve()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateU64("big-value", 0xDEADBEEFCAFEBABEul));

            var data = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            Assert.Equal(0xDEADBEEFCAFEBABEul, parsed.Root.Property("big-value")?.AsUInt64());
        }

        [Fact]
        public void RoundTrip_BootCpuId_ShouldPreserve()
        {
            var tree = CreateSampleTree();
            tree.BootCpuId = 42;

            var data = tree.ToDtb();
            var parsed = DeviceTree.FromDtb(data);

            Assert.Equal(42u, parsed.BootCpuId);
        }
    }

}
