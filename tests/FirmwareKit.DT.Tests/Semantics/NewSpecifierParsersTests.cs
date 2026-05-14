using System.Buffers.Binary;

namespace FirmwareKit.DT.Tests.Semantics
{
    /// <summary>
    /// Tests for the newly added semantic parsers: ThermalSensor, SoundDai, IoChannel, Pwm, and AssignedClock.
    /// <para>测试新增的语义解析器：ThermalSensor、SoundDai、IoChannel、Pwm和AssignedClock。</para>
    /// </summary>
    public class NewSpecifierParsersTests
    {
        private static DeviceTree BuildTreeWithProvider(string providerName, uint phandle, string cellsPropertyName, uint cellsValue)
        {
            var root = new DeviceTreeNode("");
            root.AddProperty(new DeviceTreeProperty("compatible", "test,vendor\0"u8.ToArray()));
            root.AddProperty(new DeviceTreeProperty("#address-cells", new byte[] { 0, 0, 0, 2 }));
            root.AddProperty(new DeviceTreeProperty("#size-cells", new byte[] { 0, 0, 0, 1 }));

            var provider = new DeviceTreeNode(providerName);
            provider.Phandle = phandle;
            var phandleBytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes, phandle);
            provider.AddProperty(new DeviceTreeProperty("phandle", phandleBytes));

            var cellsBytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(cellsBytes, cellsValue);
            provider.AddProperty(new DeviceTreeProperty(cellsPropertyName, cellsBytes));

            root.AddChild(provider);
            return new DeviceTree(root);
        }

        private static byte[] BuildSpecifierData(uint phandle, params uint[] cells)
        {
            var data = new byte[4 + cells.Length * 4];
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0, 4), phandle);
            for (int i = 0; i < cells.Length; i++)
                BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4 + i * 4, 4), cells[i]);
            return data;
        }

        #region ParseThermalSensors

        [Fact]
        public void ParseThermalSensors_ValidData_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("thermal-sensor", 5, "#thermal-sensor-cells", 1);
            var data = BuildSpecifierData(5, 2);
            var prop = new DeviceTreeProperty("thermal-sensors", data);

            var result = prop.ParseThermalSensors(tree);

            Assert.Single(result);
            Assert.Equal(5u, result[0].Phandle);
            Assert.Equal(2u, result[0].SensorId);
            Assert.Single(result[0].Cells);
            Assert.Equal(2u, result[0].Cells[0]);
        }

        [Fact]
        public void ParseThermalSensors_MultipleSpecifiers_ShouldParseAll()
        {
            var tree = BuildTreeWithProvider("thermal-sensor", 1, "#thermal-sensor-cells", 1);

            var provider2 = new DeviceTreeNode("thermal-sensor2");
            provider2.Phandle = 2;
            var phandleBytes2 = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes2, 2);
            provider2.AddProperty(new DeviceTreeProperty("phandle", phandleBytes2));
            provider2.AddProperty(new DeviceTreeProperty("#thermal-sensor-cells", new byte[] { 0, 0, 0, 1 }));
            tree.Root.AddChild(provider2);

            var data = new byte[16];
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0, 4), 1);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4, 4), 3);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8, 4), 2);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(12, 4), 7);
            var prop = new DeviceTreeProperty("thermal-sensors", data);

            var result = prop.ParseThermalSensors(tree);

            Assert.Equal(2, result.Count);
            Assert.Equal(1u, result[0].Phandle);
            Assert.Equal(3u, result[0].SensorId);
            Assert.Equal(2u, result[1].Phandle);
            Assert.Equal(7u, result[1].SensorId);
        }

        [Fact]
        public void ParseThermalSensors_ZeroCells_ShouldParsePhandleOnly()
        {
            var tree = BuildTreeWithProvider("thermal-sensor", 5, "#thermal-sensor-cells", 0);
            var data = BuildSpecifierData(5);
            var prop = new DeviceTreeProperty("thermal-sensors", data);

            var result = prop.ParseThermalSensors(tree);

            Assert.Single(result);
            Assert.Equal(5u, result[0].Phandle);
            Assert.Empty(result[0].Cells);
            Assert.Equal(0u, result[0].SensorId);
        }

        [Fact]
        public void ParseThermalSensors_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseThermalSensors(tree));
        }

        [Fact]
        public void ParseThermalSensors_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("thermal-sensors", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParseThermalSensors(null!));
        }

        [Fact]
        public void ParseThermalSensors_MalformedData_IncompletePhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("thermal-sensor", 5, "#thermal-sensor-cells", 1);
            var data = new byte[] { 0, 0, 0 };
            var prop = new DeviceTreeProperty("thermal-sensors", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseThermalSensors(tree));
        }

        [Fact]
        public void ParseThermalSensors_MalformedData_IncompleteSpecifier_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("thermal-sensor", 5, "#thermal-sensor-cells", 1);
            var data = new byte[] { 0, 0, 0, 5 };
            var prop = new DeviceTreeProperty("thermal-sensors", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseThermalSensors(tree));
        }

        [Fact]
        public void ParseThermalSensors_UnknownPhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("thermal-sensor", 5, "#thermal-sensor-cells", 1);
            var data = BuildSpecifierData(99, 5);
            var prop = new DeviceTreeProperty("thermal-sensors", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseThermalSensors(tree));
        }

        [Fact]
        public void ParseThermalSensors_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("thermal-sensor", 5, "#thermal-sensor-cells", 1);
            var prop = new DeviceTreeProperty("thermal-sensors", Array.Empty<byte>());

            var result = prop.ParseThermalSensors(tree);

            Assert.Empty(result);
        }

        [Fact]
        public void ParseThermalSensors_DefaultCells_ShouldUseOneCell()
        {
            var root = new DeviceTreeNode("");
            var provider = new DeviceTreeNode("thermal-sensor");
            provider.Phandle = 5;
            var phandleBytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes, 5);
            provider.AddProperty(new DeviceTreeProperty("phandle", phandleBytes));
            root.AddChild(provider);
            var tree = new DeviceTree(root);

            var data = BuildSpecifierData(5, 10);
            var prop = new DeviceTreeProperty("thermal-sensors", data);

            var result = prop.ParseThermalSensors(tree);

            Assert.Single(result);
            Assert.Equal(5u, result[0].Phandle);
            Assert.Equal(10u, result[0].SensorId);
        }

        #endregion

        #region ParseSoundDais

        [Fact]
        public void ParseSoundDais_ValidData_ZeroCells_ShouldParsePhandleOnly()
        {
            var tree = BuildTreeWithProvider("sound-dai", 3, "#sound-dai-cells", 0);
            var data = BuildSpecifierData(3);
            var prop = new DeviceTreeProperty("sound-dai", data);

            var result = prop.ParseSoundDais(tree);

            Assert.Single(result);
            Assert.Equal(3u, result[0].Phandle);
            Assert.Empty(result[0].Cells);
        }

        [Fact]
        public void ParseSoundDais_ValidData_WithCells_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("sound-dai", 3, "#sound-dai-cells", 1);
            var data = BuildSpecifierData(3, 42);
            var prop = new DeviceTreeProperty("sound-dai", data);

            var result = prop.ParseSoundDais(tree);

            Assert.Single(result);
            Assert.Equal(3u, result[0].Phandle);
            Assert.Single(result[0].Cells);
            Assert.Equal(42u, result[0].Cells[0]);
        }

        [Fact]
        public void ParseSoundDais_MultipleSpecifiers_ShouldParseAll()
        {
            var tree = BuildTreeWithProvider("codec", 1, "#sound-dai-cells", 0);

            var provider2 = new DeviceTreeNode("codec2");
            provider2.Phandle = 2;
            var phandleBytes2 = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes2, 2);
            provider2.AddProperty(new DeviceTreeProperty("phandle", phandleBytes2));
            provider2.AddProperty(new DeviceTreeProperty("#sound-dai-cells", new byte[] { 0, 0, 0, 0 }));
            tree.Root.AddChild(provider2);

            var data = new byte[8];
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0, 4), 1);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4, 4), 2);
            var prop = new DeviceTreeProperty("sound-dai", data);

            var result = prop.ParseSoundDais(tree);

            Assert.Equal(2, result.Count);
            Assert.Equal(1u, result[0].Phandle);
            Assert.Equal(2u, result[1].Phandle);
        }

        [Fact]
        public void ParseSoundDais_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseSoundDais(tree));
        }

        [Fact]
        public void ParseSoundDais_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("sound-dai", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParseSoundDais(null!));
        }

        [Fact]
        public void ParseSoundDais_MalformedData_IncompletePhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("sound-dai", 3, "#sound-dai-cells", 0);
            var data = new byte[] { 0, 0 };
            var prop = new DeviceTreeProperty("sound-dai", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseSoundDais(tree));
        }

        [Fact]
        public void ParseSoundDais_MalformedData_IncompleteSpecifier_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("sound-dai", 3, "#sound-dai-cells", 1);
            var data = new byte[] { 0, 0, 0, 3 };
            var prop = new DeviceTreeProperty("sound-dai", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseSoundDais(tree));
        }

        [Fact]
        public void ParseSoundDais_UnknownPhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("sound-dai", 3, "#sound-dai-cells", 0);
            var data = BuildSpecifierData(99);
            var prop = new DeviceTreeProperty("sound-dai", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseSoundDais(tree));
        }

        [Fact]
        public void ParseSoundDais_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("sound-dai", 3, "#sound-dai-cells", 0);
            var prop = new DeviceTreeProperty("sound-dai", Array.Empty<byte>());

            var result = prop.ParseSoundDais(tree);

            Assert.Empty(result);
        }

        [Fact]
        public void ParseSoundDais_DefaultCells_ShouldUseZeroCells()
        {
            var root = new DeviceTreeNode("");
            var provider = new DeviceTreeNode("codec");
            provider.Phandle = 3;
            var phandleBytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes, 3);
            provider.AddProperty(new DeviceTreeProperty("phandle", phandleBytes));
            root.AddChild(provider);
            var tree = new DeviceTree(root);

            var data = BuildSpecifierData(3);
            var prop = new DeviceTreeProperty("sound-dai", data);

            var result = prop.ParseSoundDais(tree);

            Assert.Single(result);
            Assert.Equal(3u, result[0].Phandle);
            Assert.Empty(result[0].Cells);
        }

        #endregion

        #region ParseIoChannels

        [Fact]
        public void ParseIoChannels_ValidData_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("adc", 7, "#io-channel-cells", 1);
            var data = BuildSpecifierData(7, 4);
            var prop = new DeviceTreeProperty("io-channels", data);

            var result = prop.ParseIoChannels(tree);

            Assert.Single(result);
            Assert.Equal(7u, result[0].Phandle);
            Assert.Equal(4u, result[0].ChannelId);
            Assert.Single(result[0].Cells);
            Assert.Equal(4u, result[0].Cells[0]);
        }

        [Fact]
        public void ParseIoChannels_MultipleSpecifiers_ShouldParseAll()
        {
            var tree = BuildTreeWithProvider("adc", 1, "#io-channel-cells", 1);

            var provider2 = new DeviceTreeNode("adc2");
            provider2.Phandle = 2;
            var phandleBytes2 = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes2, 2);
            provider2.AddProperty(new DeviceTreeProperty("phandle", phandleBytes2));
            provider2.AddProperty(new DeviceTreeProperty("#io-channel-cells", new byte[] { 0, 0, 0, 1 }));
            tree.Root.AddChild(provider2);

            var data = new byte[16];
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0, 4), 1);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4, 4), 10);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8, 4), 2);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(12, 4), 20);
            var prop = new DeviceTreeProperty("io-channels", data);

            var result = prop.ParseIoChannels(tree);

            Assert.Equal(2, result.Count);
            Assert.Equal(1u, result[0].Phandle);
            Assert.Equal(10u, result[0].ChannelId);
            Assert.Equal(2u, result[1].Phandle);
            Assert.Equal(20u, result[1].ChannelId);
        }

        [Fact]
        public void ParseIoChannels_ZeroCells_ShouldParsePhandleOnly()
        {
            var tree = BuildTreeWithProvider("adc", 7, "#io-channel-cells", 0);
            var data = BuildSpecifierData(7);
            var prop = new DeviceTreeProperty("io-channels", data);

            var result = prop.ParseIoChannels(tree);

            Assert.Single(result);
            Assert.Equal(7u, result[0].Phandle);
            Assert.Empty(result[0].Cells);
            Assert.Equal(0u, result[0].ChannelId);
        }

        [Fact]
        public void ParseIoChannels_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseIoChannels(tree));
        }

        [Fact]
        public void ParseIoChannels_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("io-channels", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParseIoChannels(null!));
        }

        [Fact]
        public void ParseIoChannels_MalformedData_IncompletePhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("adc", 7, "#io-channel-cells", 1);
            var data = new byte[] { 0, 0, 1 };
            var prop = new DeviceTreeProperty("io-channels", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseIoChannels(tree));
        }

        [Fact]
        public void ParseIoChannels_MalformedData_IncompleteSpecifier_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("adc", 7, "#io-channel-cells", 1);
            var data = new byte[] { 0, 0, 0, 7 };
            var prop = new DeviceTreeProperty("io-channels", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseIoChannels(tree));
        }

        [Fact]
        public void ParseIoChannels_UnknownPhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("adc", 7, "#io-channel-cells", 1);
            var data = BuildSpecifierData(99, 4);
            var prop = new DeviceTreeProperty("io-channels", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseIoChannels(tree));
        }

        [Fact]
        public void ParseIoChannels_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("adc", 7, "#io-channel-cells", 1);
            var prop = new DeviceTreeProperty("io-channels", Array.Empty<byte>());

            var result = prop.ParseIoChannels(tree);

            Assert.Empty(result);
        }

        [Fact]
        public void ParseIoChannels_DefaultCells_ShouldUseOneCell()
        {
            var root = new DeviceTreeNode("");
            var provider = new DeviceTreeNode("adc");
            provider.Phandle = 7;
            var phandleBytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes, 7);
            provider.AddProperty(new DeviceTreeProperty("phandle", phandleBytes));
            root.AddChild(provider);
            var tree = new DeviceTree(root);

            var data = BuildSpecifierData(7, 4);
            var prop = new DeviceTreeProperty("io-channels", data);

            var result = prop.ParseIoChannels(tree);

            Assert.Single(result);
            Assert.Equal(7u, result[0].Phandle);
            Assert.Equal(4u, result[0].ChannelId);
        }

        #endregion

        #region ParsePwms

        [Fact]
        public void ParsePwms_ValidData_TwoCells_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("pwm-controller", 4, "#pwm-cells", 2);
            var data = BuildSpecifierData(4, 0, 1);
            var prop = new DeviceTreeProperty("pwms", data);

            var result = prop.ParsePwms(tree);

            Assert.Single(result);
            Assert.Equal(4u, result[0].Phandle);
            Assert.Equal(0u, result[0].PwmNumber);
            Assert.Equal(1u, result[0].Flags);
            Assert.Equal(2, result[0].Cells.Count);
        }

        [Fact]
        public void ParsePwms_MultipleSpecifiers_ShouldParseAll()
        {
            var tree = BuildTreeWithProvider("pwm-controller", 1, "#pwm-cells", 2);

            var provider2 = new DeviceTreeNode("pwm-controller2");
            provider2.Phandle = 2;
            var phandleBytes2 = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes2, 2);
            provider2.AddProperty(new DeviceTreeProperty("phandle", phandleBytes2));
            provider2.AddProperty(new DeviceTreeProperty("#pwm-cells", new byte[] { 0, 0, 0, 2 }));
            tree.Root.AddChild(provider2);

            var data = new byte[24];
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0, 4), 1);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4, 4), 3);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8, 4), 0);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(12, 4), 2);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(16, 4), 5);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(20, 4), 1);
            var prop = new DeviceTreeProperty("pwms", data);

            var result = prop.ParsePwms(tree);

            Assert.Equal(2, result.Count);
            Assert.Equal(1u, result[0].Phandle);
            Assert.Equal(3u, result[0].PwmNumber);
            Assert.Equal(0u, result[0].Flags);
            Assert.Equal(2u, result[1].Phandle);
            Assert.Equal(5u, result[1].PwmNumber);
            Assert.Equal(1u, result[1].Flags);
        }

        [Fact]
        public void ParsePwms_ThreeCells_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("pwm-controller", 4, "#pwm-cells", 3);
            var data = BuildSpecifierData(4, 1, 1000, 0);
            var prop = new DeviceTreeProperty("pwms", data);

            var result = prop.ParsePwms(tree);

            Assert.Single(result);
            Assert.Equal(4u, result[0].Phandle);
            Assert.Equal(3, result[0].Cells.Count);
            Assert.Equal(1u, result[0].PwmNumber);
            Assert.Equal(1000u, result[0].Flags);
            Assert.Equal(0u, result[0].Cells[2]);
        }

        [Fact]
        public void ParsePwms_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParsePwms(tree));
        }

        [Fact]
        public void ParsePwms_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("pwms", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParsePwms(null!));
        }

        [Fact]
        public void ParsePwms_MalformedData_IncompletePhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("pwm-controller", 4, "#pwm-cells", 2);
            var data = new byte[] { 0, 0 };
            var prop = new DeviceTreeProperty("pwms", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParsePwms(tree));
        }

        [Fact]
        public void ParsePwms_MalformedData_IncompleteSpecifier_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("pwm-controller", 4, "#pwm-cells", 2);
            var data = new byte[] { 0, 0, 0, 4, 0, 0, 0, 1 };
            var prop = new DeviceTreeProperty("pwms", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParsePwms(tree));
        }

        [Fact]
        public void ParsePwms_UnknownPhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("pwm-controller", 4, "#pwm-cells", 2);
            var data = BuildSpecifierData(99, 0, 1);
            var prop = new DeviceTreeProperty("pwms", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParsePwms(tree));
        }

        [Fact]
        public void ParsePwms_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("pwm-controller", 4, "#pwm-cells", 2);
            var prop = new DeviceTreeProperty("pwms", Array.Empty<byte>());

            var result = prop.ParsePwms(tree);

            Assert.Empty(result);
        }

        [Fact]
        public void ParsePwms_DefaultCells_ShouldUseTwoCells()
        {
            var root = new DeviceTreeNode("");
            var provider = new DeviceTreeNode("pwm-controller");
            provider.Phandle = 4;
            var phandleBytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes, 4);
            provider.AddProperty(new DeviceTreeProperty("phandle", phandleBytes));
            root.AddChild(provider);
            var tree = new DeviceTree(root);

            var data = BuildSpecifierData(4, 2, 1);
            var prop = new DeviceTreeProperty("pwms", data);

            var result = prop.ParsePwms(tree);

            Assert.Single(result);
            Assert.Equal(4u, result[0].Phandle);
            Assert.Equal(2u, result[0].PwmNumber);
            Assert.Equal(1u, result[0].Flags);
        }

        #endregion

        #region ParseAssignedClocks

        [Fact]
        public void ParseAssignedClocks_ValidData_ClockOnly_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("clock-controller", 1, "#clock-cells", 1);

            var node = new DeviceTreeNode("device");
            var clocksData = BuildSpecifierData(1, 5);
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", clocksData));
            tree.Root.AddChild(node);

            var result = node.ParseAssignedClocks(tree);

            Assert.Single(result);
            Assert.Equal(1u, result[0].ClockPhandle);
            Assert.Equal(5u, result[0].ClockId);
            Assert.Null(result[0].ClockParentPhandle);
            Assert.Null(result[0].ClockRate);
        }

        [Fact]
        public void ParseAssignedClocks_WithParentAndRate_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("clock-controller", 1, "#clock-cells", 1);

            var node = new DeviceTreeNode("device");
            var clocksData = BuildSpecifierData(1, 5);
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", clocksData));

            var parentData = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(parentData, 2u);
            node.AddProperty(new DeviceTreeProperty("assigned-clock-parents", parentData));

            var rateData = new byte[8];
            BinaryPrimitives.WriteUInt64BigEndian(rateData, 1000000000UL);
            node.AddProperty(new DeviceTreeProperty("assigned-clock-rates", rateData));

            tree.Root.AddChild(node);

            var result = node.ParseAssignedClocks(tree);

            Assert.Single(result);
            Assert.Equal(1u, result[0].ClockPhandle);
            Assert.Equal(5u, result[0].ClockId);
            Assert.Equal(2u, result[0].ClockParentPhandle);
            Assert.Equal(1000000000UL, result[0].ClockRate);
        }

        [Fact]
        public void ParseAssignedClocks_ZeroClockCells_ShouldHaveNullClockId()
        {
            var tree = BuildTreeWithProvider("clock-controller", 1, "#clock-cells", 0);

            var node = new DeviceTreeNode("device");
            var clocksData = BuildSpecifierData(1);
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", clocksData));
            tree.Root.AddChild(node);

            var result = node.ParseAssignedClocks(tree);

            Assert.Single(result);
            Assert.Equal(1u, result[0].ClockPhandle);
            Assert.Null(result[0].ClockId);
        }

        [Fact]
        public void ParseAssignedClocks_MultipleEntries_ShouldParseAll()
        {
            var tree = BuildTreeWithProvider("clk1", 1, "#clock-cells", 1);

            var provider2 = new DeviceTreeNode("clk2");
            provider2.Phandle = 2;
            var phandleBytes2 = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes2, 2);
            provider2.AddProperty(new DeviceTreeProperty("phandle", phandleBytes2));
            provider2.AddProperty(new DeviceTreeProperty("#clock-cells", new byte[] { 0, 0, 0, 1 }));
            tree.Root.AddChild(provider2);

            var node = new DeviceTreeNode("device");

            var clocksData = new byte[16];
            BinaryPrimitives.WriteUInt32BigEndian(clocksData.AsSpan(0, 4), 1);
            BinaryPrimitives.WriteUInt32BigEndian(clocksData.AsSpan(4, 4), 10);
            BinaryPrimitives.WriteUInt32BigEndian(clocksData.AsSpan(8, 4), 2);
            BinaryPrimitives.WriteUInt32BigEndian(clocksData.AsSpan(12, 4), 20);
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", clocksData));

            var parentData = new byte[8];
            BinaryPrimitives.WriteUInt32BigEndian(parentData.AsSpan(0, 4), 3);
            BinaryPrimitives.WriteUInt32BigEndian(parentData.AsSpan(4, 4), 4);
            node.AddProperty(new DeviceTreeProperty("assigned-clock-parents", parentData));

            tree.Root.AddChild(node);

            var result = node.ParseAssignedClocks(tree);

            Assert.Equal(2, result.Count);
            Assert.Equal(1u, result[0].ClockPhandle);
            Assert.Equal(10u, result[0].ClockId);
            Assert.Equal(3u, result[0].ClockParentPhandle);
            Assert.Equal(2u, result[1].ClockPhandle);
            Assert.Equal(20u, result[1].ClockId);
            Assert.Equal(4u, result[1].ClockParentPhandle);
        }

        [Fact]
        public void ParseAssignedClocks_NoAssignedClocksProperty_ShouldReturnEmpty()
        {
            var tree = new DeviceTree();
            var node = new DeviceTreeNode("device");
            tree.Root.AddChild(node);

            var result = node.ParseAssignedClocks(tree);

            Assert.Empty(result);
        }

        [Fact]
        public void ParseAssignedClocks_NullNode_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).ParseAssignedClocks(tree));
        }

        [Fact]
        public void ParseAssignedClocks_NullTree_ShouldThrowArgumentNullException()
        {
            var node = new DeviceTreeNode("device");
            Assert.Throws<ArgumentNullException>(() => node.ParseAssignedClocks(null!));
        }

        [Fact]
        public void ParseAssignedClocks_MalformedClocksData_IncompletePhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("clock-controller", 1, "#clock-cells", 1);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", new byte[] { 0, 0, 1 }));
            tree.Root.AddChild(node);

            Assert.Throws<InvalidFormatException>(() => node.ParseAssignedClocks(tree));
        }

        [Fact]
        public void ParseAssignedClocks_MalformedClocksData_IncompleteSpecifier_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("clock-controller", 1, "#clock-cells", 1);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", new byte[] { 0, 0, 0, 1 }));
            tree.Root.AddChild(node);

            Assert.Throws<InvalidFormatException>(() => node.ParseAssignedClocks(tree));
        }

        [Fact]
        public void ParseAssignedClocks_MalformedParentsData_NotMultipleOf4_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("clock-controller", 1, "#clock-cells", 1);

            var node = new DeviceTreeNode("device");
            var clocksData = BuildSpecifierData(1, 5);
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", clocksData));
            node.AddProperty(new DeviceTreeProperty("assigned-clock-parents", new byte[] { 0, 0, 1 }));
            tree.Root.AddChild(node);

            Assert.Throws<InvalidFormatException>(() => node.ParseAssignedClocks(tree));
        }

        [Fact]
        public void ParseAssignedClocks_MalformedRatesData_NotMultipleOf8_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("clock-controller", 1, "#clock-cells", 1);

            var node = new DeviceTreeNode("device");
            var clocksData = BuildSpecifierData(1, 5);
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", clocksData));
            node.AddProperty(new DeviceTreeProperty("assigned-clock-rates", new byte[] { 0, 0, 0, 0, 0, 0, 1 }));
            tree.Root.AddChild(node);

            Assert.Throws<InvalidFormatException>(() => node.ParseAssignedClocks(tree));
        }

        [Fact]
        public void ParseAssignedClocks_UnknownPhandle_ShouldUseZeroClockCells()
        {
            var tree = new DeviceTree();
            var root = new DeviceTreeNode("");
            var node = new DeviceTreeNode("device");

            var clocksData = BuildSpecifierData(99);
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", clocksData));
            root.AddChild(node);
            tree = new DeviceTree(root);

            var result = node.ParseAssignedClocks(tree);

            Assert.Single(result);
            Assert.Equal(99u, result[0].ClockPhandle);
            Assert.Null(result[0].ClockId);
        }

        [Fact]
        public void ParseAssignedClocks_PartialParentAndRate_ShouldPadWithNull()
        {
            var tree = BuildTreeWithProvider("clock-controller", 1, "#clock-cells", 1);

            var provider2 = new DeviceTreeNode("clk2");
            provider2.Phandle = 2;
            var phandleBytes2 = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes2, 2);
            provider2.AddProperty(new DeviceTreeProperty("phandle", phandleBytes2));
            provider2.AddProperty(new DeviceTreeProperty("#clock-cells", new byte[] { 0, 0, 0, 1 }));
            tree.Root.AddChild(provider2);

            var node = new DeviceTreeNode("device");

            var clocksData = new byte[16];
            BinaryPrimitives.WriteUInt32BigEndian(clocksData.AsSpan(0, 4), 1);
            BinaryPrimitives.WriteUInt32BigEndian(clocksData.AsSpan(4, 4), 10);
            BinaryPrimitives.WriteUInt32BigEndian(clocksData.AsSpan(8, 4), 2);
            BinaryPrimitives.WriteUInt32BigEndian(clocksData.AsSpan(12, 4), 20);
            node.AddProperty(new DeviceTreeProperty("assigned-clocks", clocksData));

            var parentData = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(parentData, 3u);
            node.AddProperty(new DeviceTreeProperty("assigned-clock-parents", parentData));

            tree.Root.AddChild(node);

            var result = node.ParseAssignedClocks(tree);

            Assert.Equal(2, result.Count);
            Assert.Equal(3u, result[0].ClockParentPhandle);
            Assert.Null(result[1].ClockParentPhandle);
        }

        #endregion

        #region GetCells Helpers

        [Fact]
        public void GetThermalSensorCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("thermal-sensor");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 2);
            node.AddProperty(new DeviceTreeProperty("#thermal-sensor-cells", bytes));

            Assert.Equal(2, SemanticPropertyParser.GetThermalSensorCells(node));
        }

        [Fact]
        public void GetThermalSensorCells_NullNode_ShouldReturnDefault1()
        {
            Assert.Equal(1, SemanticPropertyParser.GetThermalSensorCells(null));
        }

        [Fact]
        public void GetThermalSensorCells_NoProperty_ShouldReturnDefault1()
        {
            var node = new DeviceTreeNode("thermal-sensor");
            Assert.Equal(1, SemanticPropertyParser.GetThermalSensorCells(node));
        }

        [Fact]
        public void GetSoundDaiCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("codec");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 1);
            node.AddProperty(new DeviceTreeProperty("#sound-dai-cells", bytes));

            Assert.Equal(1, SemanticPropertyParser.GetSoundDaiCells(node));
        }

        [Fact]
        public void GetSoundDaiCells_NullNode_ShouldReturnDefault0()
        {
            Assert.Equal(0, SemanticPropertyParser.GetSoundDaiCells(null));
        }

        [Fact]
        public void GetSoundDaiCells_NoProperty_ShouldReturnDefault0()
        {
            var node = new DeviceTreeNode("codec");
            Assert.Equal(0, SemanticPropertyParser.GetSoundDaiCells(node));
        }

        [Fact]
        public void GetIoChannelCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("adc");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 2);
            node.AddProperty(new DeviceTreeProperty("#io-channel-cells", bytes));

            Assert.Equal(2, SemanticPropertyParser.GetIoChannelCells(node));
        }

        [Fact]
        public void GetIoChannelCells_NullNode_ShouldReturnDefault1()
        {
            Assert.Equal(1, SemanticPropertyParser.GetIoChannelCells(null));
        }

        [Fact]
        public void GetIoChannelCells_NoProperty_ShouldReturnDefault1()
        {
            var node = new DeviceTreeNode("adc");
            Assert.Equal(1, SemanticPropertyParser.GetIoChannelCells(node));
        }

        [Fact]
        public void GetPwmCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("pwm-controller");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 3);
            node.AddProperty(new DeviceTreeProperty("#pwm-cells", bytes));

            Assert.Equal(3, SemanticPropertyParser.GetPwmCells(node));
        }

        [Fact]
        public void GetPwmCells_NullNode_ShouldReturnDefault2()
        {
            Assert.Equal(2, SemanticPropertyParser.GetPwmCells(null));
        }

        [Fact]
        public void GetPwmCells_NoProperty_ShouldReturnDefault2()
        {
            var node = new DeviceTreeNode("pwm-controller");
            Assert.Equal(2, SemanticPropertyParser.GetPwmCells(node));
        }

        #endregion

        #region Struct Equality and Formatting

        [Fact]
        public void ThermalSensorSpecifier_Equality_ShouldWork()
        {
            var a = new ThermalSensorSpecifier(5, new uint[] { 2 });
            var b = new ThermalSensorSpecifier(5, new uint[] { 2 });
            var c = new ThermalSensorSpecifier(5, new uint[] { 3 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
            Assert.True(a != c);
        }

        [Fact]
        public void ThermalSensorSpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new ThermalSensorSpecifier(5, new uint[] { 2 });
            var b = new ThermalSensorSpecifier(5, new uint[] { 2 });

            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void ThermalSensorSpecifier_ToString_ShouldFormat()
        {
            var spec = new ThermalSensorSpecifier(5, new uint[] { 2 });
            var str = spec.ToString();

            Assert.Contains("5", str);
            Assert.Contains("0x2", str);
        }

        [Fact]
        public void ThermalSensorSpecifier_EqualsObject_Null_ShouldReturnFalse()
        {
            var spec = new ThermalSensorSpecifier(5, new uint[] { 2 });
            Assert.False(spec.Equals((object?)null));
        }

        [Fact]
        public void ThermalSensorSpecifier_EqualsObject_DifferentType_ShouldReturnFalse()
        {
            var spec = new ThermalSensorSpecifier(5, new uint[] { 2 });
            Assert.False(spec.Equals("not a specifier"));
        }

        [Fact]
        public void ThermalSensorSpecifier_EmptyCells_SensorIdReturnsZero()
        {
            var spec = new ThermalSensorSpecifier(5, Array.Empty<uint>());
            Assert.Equal(0u, spec.SensorId);
        }

        [Fact]
        public void SoundDaiSpecifier_Equality_ShouldWork()
        {
            var a = new SoundDaiSpecifier(3, new uint[] { 42 });
            var b = new SoundDaiSpecifier(3, new uint[] { 42 });
            var c = new SoundDaiSpecifier(3, new uint[] { 99 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void SoundDaiSpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new SoundDaiSpecifier(3, new uint[] { 42 });
            var b = new SoundDaiSpecifier(3, new uint[] { 42 });
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void SoundDaiSpecifier_ToString_ShouldFormat()
        {
            var spec = new SoundDaiSpecifier(3, new uint[] { 42 });
            var str = spec.ToString();
            Assert.Contains("3", str);
            Assert.Contains("0x2A", str);
        }

        [Fact]
        public void SoundDaiSpecifier_EqualsObject_Null_ShouldReturnFalse()
        {
            var spec = new SoundDaiSpecifier(3, new uint[] { 42 });
            Assert.False(spec.Equals((object?)null));
        }

        [Fact]
        public void SoundDaiSpecifier_EqualsObject_DifferentType_ShouldReturnFalse()
        {
            var spec = new SoundDaiSpecifier(3, new uint[] { 42 });
            Assert.False(spec.Equals("not a specifier"));
        }

        [Fact]
        public void IoChannelSpecifier_Equality_ShouldWork()
        {
            var a = new IoChannelSpecifier(7, new uint[] { 4 });
            var b = new IoChannelSpecifier(7, new uint[] { 4 });
            var c = new IoChannelSpecifier(7, new uint[] { 8 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void IoChannelSpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new IoChannelSpecifier(7, new uint[] { 4 });
            var b = new IoChannelSpecifier(7, new uint[] { 4 });
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void IoChannelSpecifier_ToString_ShouldFormat()
        {
            var spec = new IoChannelSpecifier(7, new uint[] { 4 });
            var str = spec.ToString();
            Assert.Contains("7", str);
            Assert.Contains("0x4", str);
        }

        [Fact]
        public void IoChannelSpecifier_EqualsObject_Null_ShouldReturnFalse()
        {
            var spec = new IoChannelSpecifier(7, new uint[] { 4 });
            Assert.False(spec.Equals((object?)null));
        }

        [Fact]
        public void IoChannelSpecifier_EqualsObject_DifferentType_ShouldReturnFalse()
        {
            var spec = new IoChannelSpecifier(7, new uint[] { 4 });
            Assert.False(spec.Equals("not a specifier"));
        }

        [Fact]
        public void IoChannelSpecifier_EmptyCells_ChannelIdReturnsZero()
        {
            var spec = new IoChannelSpecifier(7, Array.Empty<uint>());
            Assert.Equal(0u, spec.ChannelId);
        }

        [Fact]
        public void PwmSpecifier_Equality_ShouldWork()
        {
            var a = new PwmSpecifier(4, new uint[] { 0, 1 });
            var b = new PwmSpecifier(4, new uint[] { 0, 1 });
            var c = new PwmSpecifier(4, new uint[] { 1, 0 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void PwmSpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new PwmSpecifier(4, new uint[] { 0, 1 });
            var b = new PwmSpecifier(4, new uint[] { 0, 1 });
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void PwmSpecifier_ToString_ShouldFormat()
        {
            var spec = new PwmSpecifier(4, new uint[] { 0, 1 });
            var str = spec.ToString();
            Assert.Contains("4", str);
            Assert.Contains("0x0", str);
            Assert.Contains("0x1", str);
        }

        [Fact]
        public void PwmSpecifier_EqualsObject_Null_ShouldReturnFalse()
        {
            var spec = new PwmSpecifier(4, new uint[] { 0, 1 });
            Assert.False(spec.Equals((object?)null));
        }

        [Fact]
        public void PwmSpecifier_EqualsObject_DifferentType_ShouldReturnFalse()
        {
            var spec = new PwmSpecifier(4, new uint[] { 0, 1 });
            Assert.False(spec.Equals("not a specifier"));
        }

        [Fact]
        public void PwmSpecifier_EmptyCells_PropertiesReturnZero()
        {
            var spec = new PwmSpecifier(4, Array.Empty<uint>());
            Assert.Equal(0u, spec.PwmNumber);
            Assert.Equal(0u, spec.Flags);
        }

        [Fact]
        public void PwmSpecifier_OneCell_FlagsReturnZero()
        {
            var spec = new PwmSpecifier(4, new uint[] { 3 });
            Assert.Equal(3u, spec.PwmNumber);
            Assert.Equal(0u, spec.Flags);
        }

        [Fact]
        public void AssignedClockEntry_Equality_ShouldWork()
        {
            var a = new AssignedClockEntry(1, 5, 2, 1000);
            var b = new AssignedClockEntry(1, 5, 2, 1000);
            var c = new AssignedClockEntry(1, 5, 2, 2000);

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void AssignedClockEntry_GetHashCode_ShouldBeConsistent()
        {
            var a = new AssignedClockEntry(1, 5, 2, 1000);
            var b = new AssignedClockEntry(1, 5, 2, 1000);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void AssignedClockEntry_ToString_WithAllFields_ShouldFormat()
        {
            var entry = new AssignedClockEntry(1, 5, 2, 1000);
            var str = entry.ToString();

            Assert.Contains("1", str);
            Assert.Contains("0x5", str);
            Assert.Contains("2", str);
            Assert.Contains("1000", str);
        }

        [Fact]
        public void AssignedClockEntry_ToString_NullClockId_ShouldFormat()
        {
            var entry = new AssignedClockEntry(1, null, 2, null);
            var str = entry.ToString();

            Assert.Contains("1", str);
            Assert.Contains("2", str);
        }

        [Fact]
        public void AssignedClockEntry_EqualsObject_Null_ShouldReturnFalse()
        {
            var entry = new AssignedClockEntry(1, 5, 2, 1000);
            Assert.False(entry.Equals((object?)null));
        }

        [Fact]
        public void AssignedClockEntry_EqualsObject_DifferentType_ShouldReturnFalse()
        {
            var entry = new AssignedClockEntry(1, 5, 2, 1000);
            Assert.False(entry.Equals("not an entry"));
        }

        [Fact]
        public void AssignedClockEntry_NullableFields_Equality_ShouldWork()
        {
            var a = new AssignedClockEntry(1, null, null, null);
            var b = new AssignedClockEntry(1, null, null, null);
            var c = new AssignedClockEntry(1, 5, null, null);

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
        }

        #endregion
    }
}
