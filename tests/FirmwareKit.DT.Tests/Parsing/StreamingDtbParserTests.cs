namespace FirmwareKit.DT.Tests.Parsing
{
    public class StreamingDtbParserTests
    {
        [Fact]
        public void Parse_SimpleProperty_ShouldParseCorrectly()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = parser.Parse();

            Assert.NotNull(result);
            Assert.Single(result.Root.Properties);
            Assert.Equal("compatible", result.Root.Properties[0].Name);
            Assert.Equal("test", result.Root.Properties[0].AsString());
        }

        [Fact]
        public void Parse_ValidDtb_ShouldParseCorrectly()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            tree.Root.AddChild(serial);

            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = parser.Parse();

            Assert.NotNull(result);
            Assert.Equal("test,board", result.Root.Property("compatible")?.AsString());
            Assert.Equal("serial", result.Root.Children.First().Name);
        }

        [Fact]
        public void Parse_WithMemoryReservations_ShouldParseReservations()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            tree.MemoryReservations.Add(new MemoryReservation(0x10000000, 0x1000));
            tree.MemoryReservations.Add(new MemoryReservation(0x20000000, 0x2000));

            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = parser.Parse();

            Assert.Equal(2, result.MemoryReservations.Count);
            Assert.Equal(0x10000000ul, result.MemoryReservations[0].Address);
            Assert.Equal(0x1000ul, result.MemoryReservations[0].Size);
        }

        [Fact]
        public void Parse_DeepNodeHierarchy_ShouldParseCorrectly()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var soc = new DeviceTreeNode("soc", "0");
            var bus = new DeviceTreeNode("bus", "1000");
            var device = new DeviceTreeNode("device", "2000");
            device.AddProperty(DeviceTreeProperty.CreateString("compatible", "deep,device"));
            bus.AddChild(device);
            soc.AddChild(bus);
            tree.Root.AddChild(soc);

            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = parser.Parse();

            var socNode = result.Root.Children.First();
            Assert.Equal("soc", socNode.Name);
            var busNode = socNode.Children.First();
            Assert.Equal("bus", busNode.Name);
            var devNode = busNode.Children.First();
            Assert.Equal("device", devNode.Name);
            Assert.Equal("deep,device", devNode.Property("compatible")?.AsString());
        }

        [Fact]
        public void Parse_NullStream_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new StreamingDtbParser(null!));
        }

        [Fact]
        public void Parse_NonReadableStream_ShouldThrow()
        {
            var stream = new MemoryStream();
            stream.Close();
            Assert.Throws<ArgumentException>(() => new StreamingDtbParser(stream));
        }

        [Fact]
        public void Parse_InvalidMagic_ShouldThrow()
        {
            var data = new byte[40];
            for (int i = 0; i < data.Length; i++) data[i] = 0xFF;

            using var stream = new MemoryStream(data);
            using var parser = new StreamingDtbParser(stream);
            Assert.Throws<InvalidFormatException>(() => parser.Parse());
        }

        [Fact]
        public void Parse_AfterDispose_ShouldThrow()
        {
            var tree = new DeviceTree();
            var dtbData = tree.ToDtb();
            var stream = new MemoryStream(dtbData);
            var parser = new StreamingDtbParser(stream);
            parser.Dispose();
            Assert.Throws<ObjectDisposedException>(() => parser.Parse());
        }

        [Fact]
        public async Task ParseAsync_ValidDtb_ShouldParseCorrectly()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "async,test"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));

            var node = new DeviceTreeNode("device", "0");
            node.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            tree.Root.AddChild(node);

            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = await parser.ParseAsync();

            Assert.NotNull(result);
            Assert.Equal("async,test", result.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public async Task ParseAsync_AfterDispose_ShouldThrow()
        {
            var tree = new DeviceTree();
            var dtbData = tree.ToDtb();
            var stream = new MemoryStream(dtbData);
            var parser = new StreamingDtbParser(stream);
            parser.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => parser.ParseAsync());
        }

        [Fact]
        public void Parse_LeaveOpen_ShouldNotCloseStream()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtbData = tree.ToDtb();

            var stream = new MemoryStream(dtbData);
            var parser = new StreamingDtbParser(stream, leaveOpen: true);
            parser.Parse();
            parser.Dispose();

            Assert.True(stream.CanRead);
            stream.Dispose();
        }

        [Fact]
        public void Parse_MultipleProperties_ShouldParseAll()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test Board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateEmpty("interrupt-controller"));

            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = parser.Parse();

            Assert.Equal(5, result.Root.Properties.Count());
        }

        [Fact]
        public void Parse_StringListProperty_ShouldParseCorrectly()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc"));

            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = parser.Parse();

            var compat = result.Root.Property("compatible")?.AsStringList().ToList();
            Assert.Equal(2, compat!.Count);
            Assert.Equal("vendor,board", compat[0]);
            Assert.Equal("vendor,soc", compat[1]);
        }

        [Fact]
        public void Parse_UInt64Property_ShouldParseCorrectly()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateU64("reg", 0x123456789ABCDEF0));

            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = parser.Parse();

            Assert.Equal(0x123456789ABCDEF0ul, result.Root.Property("reg")?.AsUInt64());
        }

        [Fact]
        public async Task DisposeAsync_ShouldDisposeParser()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtbData = tree.ToDtb();

            var stream = new MemoryStream(dtbData);
            var parser = new StreamingDtbParser(stream);
            await parser.DisposeAsync();

            Assert.Throws<ObjectDisposedException>(() => parser.Parse());
        }

        [Fact]
        public async Task DisposeAsync_LeaveOpen_ShouldNotCloseStream()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtbData = tree.ToDtb();

            var stream = new MemoryStream(dtbData);
            var parser = new StreamingDtbParser(stream, leaveOpen: true);
            await parser.DisposeAsync();

            Assert.True(stream.CanRead);
            stream.Dispose();
        }

        [Fact]
        public async Task DisposeAsync_DoubleDispose_ShouldNotThrow()
        {
            var tree = new DeviceTree();
            var dtbData = tree.ToDtb();

            var stream = new MemoryStream(dtbData);
            var parser = new StreamingDtbParser(stream);
            await parser.DisposeAsync();
            await parser.DisposeAsync();
        }

        [Fact]
        public async Task ParseAsync_WithIAsyncDisposable_ShouldWork()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "async-dispose-test"));
            var dtbData = tree.ToDtb();

            await using var stream = new MemoryStream(dtbData);
            await using var parser = new StreamingDtbParser(stream);
            var result = await parser.ParseAsync();

            Assert.NotNull(result);
            Assert.Equal("async-dispose-test", result.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public async Task ValidateHeaderAsync_ValidDtb_ShouldReturnValid()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = await parser.ValidateHeaderAsync();

            Assert.True(result.IsValid);
            Assert.NotNull(result.Header);
            Assert.Equal(FdtConstants.FdtMagic, result.Header!.Magic);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public async Task ValidateHeaderAsync_InvalidMagic_ShouldReturnInvalid()
        {
            var data = new byte[40];
            for (int i = 0; i < data.Length; i++) data[i] = 0xFF;

            using var stream = new MemoryStream(data);
            using var parser = new StreamingDtbParser(stream);
            var result = await parser.ValidateHeaderAsync();

            Assert.False(result.IsValid);
            Assert.Contains("Invalid FDT magic", result.Errors[0]);
        }

        [Fact]
        public async Task ValidateHeaderAsync_IncompleteHeader_ShouldReturnInvalid()
        {
            var data = new byte[10];

            using var stream = new MemoryStream(data);
            using var parser = new StreamingDtbParser(stream);
            var result = await parser.ValidateHeaderAsync();

            Assert.False(result.IsValid);
            Assert.Contains("Incomplete", result.Errors[0]);
        }

        [Fact]
        public async Task ValidateHeaderAsync_AfterDispose_ShouldThrow()
        {
            var tree = new DeviceTree();
            var dtbData = tree.ToDtb();
            var stream = new MemoryStream(dtbData);
            var parser = new StreamingDtbParser(stream);
            parser.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => parser.ValidateHeaderAsync());
        }

        [Fact]
        public async Task ValidateHeaderAsync_ShouldReportVersion()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtbData = tree.ToDtb();

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = await parser.ValidateHeaderAsync();

            Assert.True(result.IsValid);
            Assert.True(result.Header!.Version >= FdtConstants.FdtFirstSupportedVersion);
            Assert.True(result.Header!.Version <= FdtConstants.FdtLastSupportedVersion);
        }

        [Fact]
        public async Task ValidateHeaderAsync_ZeroTotalSize_ShouldReturnInvalid()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtbData = tree.ToDtb();

            dtbData[4] = 0; dtbData[5] = 0; dtbData[6] = 0; dtbData[7] = 0;
            dtbData[8] = 0; dtbData[9] = 0; dtbData[10] = 0; dtbData[11] = 0;
            dtbData[12] = 0; dtbData[13] = 0; dtbData[14] = 0; dtbData[15] = 0;
            dtbData[16] = 0; dtbData[17] = 0; dtbData[18] = 0; dtbData[19] = 0;
            dtbData[20] = 0; dtbData[21] = 0; dtbData[22] = 0; dtbData[23] = 0;

            using var stream = new MemoryStream(dtbData);
            using var parser = new StreamingDtbParser(stream);
            var result = await parser.ValidateHeaderAsync();

            Assert.False(result.IsValid);
        }
    }

}
