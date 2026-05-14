namespace FirmwareKit.DT.Tests.Models
{
    public class FindNodeByPropertyValueTests
    {
        private static DeviceTree BuildTestTree()
        {
            var root = new DeviceTreeNode("");
            root.AddProperty(new DeviceTreeProperty("compatible", "test,vendor\0"u8.ToArray()));
            root.AddProperty(new DeviceTreeProperty("#address-cells", new byte[] { 0, 0, 0, 1 }));
            root.AddProperty(new DeviceTreeProperty("#size-cells", new byte[] { 0, 0, 0, 1 }));

            var serial = new DeviceTreeNode("serial@10000");
            serial.AddProperty(new DeviceTreeProperty("status", "okay\0"u8.ToArray()));
            serial.AddProperty(new DeviceTreeProperty("reg", new byte[] { 0, 0, 0, 0, 0, 0, 0x10, 0 }));
            root.AddChild(serial);

            var gpio = new DeviceTreeNode("gpio@20000");
            gpio.AddProperty(new DeviceTreeProperty("status", "disabled\0"u8.ToArray()));
            gpio.AddProperty(new DeviceTreeProperty("gpio-controller", Array.Empty<byte>()));
            root.AddChild(gpio);

            var i2c = new DeviceTreeNode("i2c@30000");
            i2c.AddProperty(new DeviceTreeProperty("status", "okay\0"u8.ToArray()));
            root.AddChild(i2c);

            return new DeviceTree(root);
        }

        [Fact]
        public void FindNodeByPropertyValue_WithMatchingProperty_ShouldReturnNode()
        {
            var tree = BuildTestTree();
            var value = "okay\0"u8.ToArray();

            var result = tree.FindNodeByPropertyValue("status", value);

            Assert.NotNull(result);
            Assert.Equal("okay", result.Property("status")!.AsString());
        }

        [Fact]
        public void FindNodeByPropertyValue_WithNoMatch_ShouldReturnNull()
        {
            var tree = BuildTestTree();
            var value = "nonexistent\0"u8.ToArray();

            var result = tree.FindNodeByPropertyValue("status", value);

            Assert.Null(result);
        }

        [Fact]
        public void FindNodeByPropertyValue_WithStartNode_ShouldReturnNodeAfterStart()
        {
            var tree = BuildTestTree();
            var i2c = tree.Root.FindChild("i2c@30000")!;
            var value = "okay\0"u8.ToArray();

            var result = tree.FindNodeByPropertyValue("status", value, i2c);

            Assert.NotNull(result);
            Assert.Equal("i2c@30000", result.Name);
        }

        [Fact]
        public void FindNodeByPropertyValue_WithStartNodePastMatch_ShouldReturnNextMatch()
        {
            var tree = BuildTestTree();
            var serial = tree.Root.FindChild("serial@10000")!;
            var value = "okay\0"u8.ToArray();

            var result = tree.FindNodeByPropertyValue("status", value, serial);

            Assert.NotNull(result);
            Assert.Equal("serial@10000", result.Name);
        }

        [Fact]
        public void FindNodeByPropertyValue_NullPropertyName_ShouldThrowArgumentNullException()
        {
            var tree = BuildTestTree();
            Assert.Throws<ArgumentNullException>(() => tree.FindNodeByPropertyValue(null!, Array.Empty<byte>()));
        }

        [Fact]
        public void FindNodeByPropertyValue_NullValue_ShouldThrowArgumentNullException()
        {
            var tree = BuildTestTree();
            Assert.Throws<ArgumentNullException>(() => tree.FindNodeByPropertyValue("status", null!));
        }

        [Fact]
        public void FindNodeByPropertyValue_NullStartNode_ShouldThrowArgumentNullException()
        {
            var tree = BuildTestTree();
            Assert.Throws<ArgumentNullException>(() => tree.FindNodeByPropertyValue("status", Array.Empty<byte>(), null!));
        }

        [Fact]
        public void FindAllNodesByPropertyValue_WithMultipleMatches_ShouldReturnAll()
        {
            var tree = BuildTestTree();
            var value = "okay\0"u8.ToArray();

            var results = tree.FindAllNodesByPropertyValue("status", value).ToList();

            Assert.Equal(2, results.Count);
            Assert.All(results, r => Assert.Equal("okay", r.Property("status")!.AsString()));
        }

        [Fact]
        public void FindAllNodesByPropertyValue_NoMatch_ShouldReturnEmpty()
        {
            var tree = BuildTestTree();
            var value = "nonexistent\0"u8.ToArray();

            var results = tree.FindAllNodesByPropertyValue("status", value).ToList();

            Assert.Empty(results);
        }

        [Fact]
        public void FindAllNodesByPropertyValue_NullPropertyName_ShouldThrowArgumentNullException()
        {
            var tree = BuildTestTree();
            Assert.Throws<ArgumentNullException>(() => tree.FindAllNodesByPropertyValue(null!, Array.Empty<byte>()).ToList());
        }

        [Fact]
        public void FindAllNodesByPropertyValue_NullValue_ShouldThrowArgumentNullException()
        {
            var tree = BuildTestTree();
            Assert.Throws<ArgumentNullException>(() => tree.FindAllNodesByPropertyValue("status", null!).ToList());
        }

        [Fact]
        public void FindNodeByProperty_WithMatchingProperty_ShouldReturnNode()
        {
            var tree = BuildTestTree();

            var result = tree.FindNodeByProperty("gpio-controller");

            Assert.NotNull(result);
            Assert.Equal("gpio@20000", result.Name);
        }

        [Fact]
        public void FindNodeByProperty_NoMatch_ShouldReturnNull()
        {
            var tree = BuildTestTree();

            var result = tree.FindNodeByProperty("nonexistent-property");

            Assert.Null(result);
        }

        [Fact]
        public void FindNodeByProperty_NullPropertyName_ShouldThrowArgumentNullException()
        {
            var tree = BuildTestTree();
            Assert.Throws<ArgumentNullException>(() => tree.FindNodeByProperty(null!));
        }

        [Fact]
        public void FindAllNodesByProperty_WithMultipleMatches_ShouldReturnAll()
        {
            var tree = BuildTestTree();

            var results = tree.FindAllNodesByProperty("status").ToList();

            Assert.Equal(3, results.Count);
        }

        [Fact]
        public void FindAllNodesByProperty_NoMatch_ShouldReturnEmpty()
        {
            var tree = BuildTestTree();

            var results = tree.FindAllNodesByProperty("nonexistent-property").ToList();

            Assert.Empty(results);
        }

        [Fact]
        public void FindAllNodesByProperty_NullPropertyName_ShouldThrowArgumentNullException()
        {
            var tree = BuildTestTree();
            Assert.Throws<ArgumentNullException>(() => tree.FindAllNodesByProperty(null!).ToList());
        }

        [Fact]
        public void FindNodeByPropertyValue_WithBinaryValue_ShouldMatchCorrectly()
        {
            var tree = BuildTestTree();
            var expectedValue = new byte[] { 0, 0, 0, 1 };
            var node = new DeviceTreeNode("test-node");
            node.AddProperty(new DeviceTreeProperty("#address-cells", expectedValue));
            tree.Root.AddChild(node);

            var result = tree.FindNodeByPropertyValue("#address-cells", expectedValue);

            Assert.NotNull(result);
        }

        [Fact]
        public void FindNodeByPropertyValue_WithDifferentLengthValue_ShouldNotMatch()
        {
            var tree = BuildTestTree();
            var searchValue = new byte[] { 0, 0, 0, 1, 0 };

            var result = tree.FindNodeByPropertyValue("#address-cells", searchValue);

            Assert.Null(result);
        }
    }
}
