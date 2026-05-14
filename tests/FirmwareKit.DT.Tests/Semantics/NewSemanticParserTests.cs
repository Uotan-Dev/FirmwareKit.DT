using System.Buffers.Binary;

namespace FirmwareKit.DT.Tests.Semantics
{
    public class NewSemanticParserTests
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

        #region ParsePowerDomains

        [Fact]
        public void ParsePowerDomains_ValidData_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("power-controller", 1, "#power-domain-cells", 1);
            var data = BuildSpecifierData(1, 5);
            var prop = new DeviceTreeProperty("power-domains", data);

            var result = prop.ParsePowerDomains(tree);

            Assert.Single(result);
            Assert.Equal(1u, result[0].Phandle);
            Assert.Equal(5u, result[0].PowerDomainId);
        }

        [Fact]
        public void ParsePowerDomains_MultipleSpecifiers_ShouldParseAll()
        {
            var tree = BuildTreeWithProvider("power-controller", 1, "#power-domain-cells", 1);

            var provider2 = new DeviceTreeNode("power-controller2");
            provider2.Phandle = 2;
            var phandleBytes2 = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(phandleBytes2, 2);
            provider2.AddProperty(new DeviceTreeProperty("phandle", phandleBytes2));
            provider2.AddProperty(new DeviceTreeProperty("#power-domain-cells", new byte[] { 0, 0, 0, 1 }));
            tree.Root.AddChild(provider2);

            var data = new byte[16];
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0, 4), 1);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4, 4), 3);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8, 4), 2);
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(12, 4), 7);
            var prop = new DeviceTreeProperty("power-domains", data);

            var result = prop.ParsePowerDomains(tree);

            Assert.Equal(2, result.Count);
            Assert.Equal(1u, result[0].Phandle);
            Assert.Equal(3u, result[0].PowerDomainId);
            Assert.Equal(2u, result[1].Phandle);
            Assert.Equal(7u, result[1].PowerDomainId);
        }

        [Fact]
        public void ParsePowerDomains_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParsePowerDomains(tree));
        }

        [Fact]
        public void ParsePowerDomains_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("power-domains", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParsePowerDomains(null!));
        }

        [Fact]
        public void ParsePowerDomains_MalformedData_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("power-controller", 1, "#power-domain-cells", 1);
            var data = new byte[] { 0, 0, 0, 1 };
            var prop = new DeviceTreeProperty("power-domains", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParsePowerDomains(tree));
        }

        [Fact]
        public void ParsePowerDomains_UnknownPhandle_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("power-controller", 1, "#power-domain-cells", 1);
            var data = BuildSpecifierData(99, 5);
            var prop = new DeviceTreeProperty("power-domains", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParsePowerDomains(tree));
        }

        [Fact]
        public void ParsePowerDomains_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("power-controller", 1, "#power-domain-cells", 1);
            var prop = new DeviceTreeProperty("power-domains", Array.Empty<byte>());

            var result = prop.ParsePowerDomains(tree);

            Assert.Empty(result);
        }

        #endregion

        #region ParseIommus

        [Fact]
        public void ParseIommus_ValidData_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("iommu", 2, "#iommu-cells", 1);
            var data = BuildSpecifierData(2, 10);
            var prop = new DeviceTreeProperty("iommus", data);

            var result = prop.ParseIommus(tree);

            Assert.Single(result);
            Assert.Equal(2u, result[0].Phandle);
            Assert.Single(result[0].Cells);
            Assert.Equal(10u, result[0].Cells[0]);
        }

        [Fact]
        public void ParseIommus_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseIommus(tree));
        }

        [Fact]
        public void ParseIommus_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("iommus", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParseIommus(null!));
        }

        [Fact]
        public void ParseIommus_MalformedData_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("iommu", 2, "#iommu-cells", 1);
            var data = new byte[] { 0, 0, 0, 2 };
            var prop = new DeviceTreeProperty("iommus", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseIommus(tree));
        }

        [Fact]
        public void ParseIommus_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("iommu", 2, "#iommu-cells", 1);
            var prop = new DeviceTreeProperty("iommus", Array.Empty<byte>());

            var result = prop.ParseIommus(tree);

            Assert.Empty(result);
        }

        #endregion

        #region ParsePhys

        [Fact]
        public void ParsePhys_ValidData_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("phy", 3, "#phy-cells", 1);
            var data = BuildSpecifierData(3, 100);
            var prop = new DeviceTreeProperty("phys", data);

            var result = prop.ParsePhys(tree);

            Assert.Single(result);
            Assert.Equal(3u, result[0].Phandle);
            Assert.Equal(100u, result[0].PhyId);
        }

        [Fact]
        public void ParsePhys_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParsePhys(tree));
        }

        [Fact]
        public void ParsePhys_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("phys", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParsePhys(null!));
        }

        [Fact]
        public void ParsePhys_MalformedData_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("phy", 3, "#phy-cells", 1);
            var data = new byte[] { 0, 0, 0, 3 };
            var prop = new DeviceTreeProperty("phys", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParsePhys(tree));
        }

        [Fact]
        public void ParsePhys_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("phy", 3, "#phy-cells", 1);
            var prop = new DeviceTreeProperty("phys", Array.Empty<byte>());

            var result = prop.ParsePhys(tree);

            Assert.Empty(result);
        }

        #endregion

        #region ParseResets

        [Fact]
        public void ParseResets_ValidData_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("reset-controller", 4, "#reset-cells", 1);
            var data = BuildSpecifierData(4, 8);
            var prop = new DeviceTreeProperty("resets", data);

            var result = prop.ParseResets(tree);

            Assert.Single(result);
            Assert.Equal(4u, result[0].Phandle);
            Assert.Equal(8u, result[0].ResetId);
        }

        [Fact]
        public void ParseResets_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseResets(tree));
        }

        [Fact]
        public void ParseResets_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("resets", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParseResets(null!));
        }

        [Fact]
        public void ParseResets_MalformedData_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("reset-controller", 4, "#reset-cells", 1);
            var data = new byte[] { 0, 0, 0, 4 };
            var prop = new DeviceTreeProperty("resets", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseResets(tree));
        }

        [Fact]
        public void ParseResets_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("reset-controller", 4, "#reset-cells", 1);
            var prop = new DeviceTreeProperty("resets", Array.Empty<byte>());

            var result = prop.ParseResets(tree);

            Assert.Empty(result);
        }

        #endregion

        #region ParseMboxes

        [Fact]
        public void ParseMboxes_ValidData_ShouldParseCorrectly()
        {
            var tree = BuildTreeWithProvider("mailbox-controller", 5, "#mbox-cells", 1);
            var data = BuildSpecifierData(5, 2);
            var prop = new DeviceTreeProperty("mboxes", data);

            var result = prop.ParseMboxes(tree);

            Assert.Single(result);
            Assert.Equal(5u, result[0].Phandle);
            Assert.Equal(2u, result[0].MboxChannel);
        }

        [Fact]
        public void ParseMboxes_NullProperty_ShouldThrowArgumentNullException()
        {
            var tree = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => ((DeviceTreeProperty)null!).ParseMboxes(tree));
        }

        [Fact]
        public void ParseMboxes_NullTree_ShouldThrowArgumentNullException()
        {
            var prop = new DeviceTreeProperty("mboxes", Array.Empty<byte>());
            Assert.Throws<ArgumentNullException>(() => prop.ParseMboxes(null!));
        }

        [Fact]
        public void ParseMboxes_MalformedData_ShouldThrowInvalidFormatException()
        {
            var tree = BuildTreeWithProvider("mailbox-controller", 5, "#mbox-cells", 1);
            var data = new byte[] { 0, 0, 0, 5 };
            var prop = new DeviceTreeProperty("mboxes", data);

            Assert.Throws<InvalidFormatException>(() => prop.ParseMboxes(tree));
        }

        [Fact]
        public void ParseMboxes_EmptyPropertyData_ShouldReturnEmptyList()
        {
            var tree = BuildTreeWithProvider("mailbox-controller", 5, "#mbox-cells", 1);
            var prop = new DeviceTreeProperty("mboxes", Array.Empty<byte>());

            var result = prop.ParseMboxes(tree);

            Assert.Empty(result);
        }

        #endregion

        #region GetCells Helpers

        [Fact]
        public void GetPowerDomainCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("provider");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 2);
            node.AddProperty(new DeviceTreeProperty("#power-domain-cells", bytes));

            Assert.Equal(2, SemanticPropertyParser.GetPowerDomainCells(node));
        }

        [Fact]
        public void GetPowerDomainCells_NullNode_ShouldReturnDefault1()
        {
            Assert.Equal(1, SemanticPropertyParser.GetPowerDomainCells(null));
        }

        [Fact]
        public void GetIommuCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("iommu");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 1);
            node.AddProperty(new DeviceTreeProperty("#iommu-cells", bytes));

            Assert.Equal(1, SemanticPropertyParser.GetIommuCells(node));
        }

        [Fact]
        public void GetIommuCells_NullNode_ShouldReturnDefault0()
        {
            Assert.Equal(0, SemanticPropertyParser.GetIommuCells(null));
        }

        [Fact]
        public void GetPhyCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("phy");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 2);
            node.AddProperty(new DeviceTreeProperty("#phy-cells", bytes));

            Assert.Equal(2, SemanticPropertyParser.GetPhyCells(node));
        }

        [Fact]
        public void GetPhyCells_NullNode_ShouldReturnDefault0()
        {
            Assert.Equal(0, SemanticPropertyParser.GetPhyCells(null));
        }

        [Fact]
        public void GetResetCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("reset");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 1);
            node.AddProperty(new DeviceTreeProperty("#reset-cells", bytes));

            Assert.Equal(1, SemanticPropertyParser.GetResetCells(node));
        }

        [Fact]
        public void GetResetCells_NullNode_ShouldReturnDefault0()
        {
            Assert.Equal(0, SemanticPropertyParser.GetResetCells(null));
        }

        [Fact]
        public void GetMboxCells_WithProperty_ShouldReturnValue()
        {
            var node = new DeviceTreeNode("mbox");
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, 3);
            node.AddProperty(new DeviceTreeProperty("#mbox-cells", bytes));

            Assert.Equal(3, SemanticPropertyParser.GetMboxCells(node));
        }

        [Fact]
        public void GetMboxCells_NullNode_ShouldReturnDefault0()
        {
            Assert.Equal(0, SemanticPropertyParser.GetMboxCells(null));
        }

        #endregion

        #region Name Parsing

        [Fact]
        public void ParsePhyNames_WithProperty_ShouldReturnNames()
        {
            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("phy-names", "usb-phy\0sata-phy\0"u8.ToArray()));

            var names = node.ParsePhyNames();

            Assert.Equal(2, names.Count);
            Assert.Equal("usb-phy", names[0]);
            Assert.Equal("sata-phy", names[1]);
        }

        [Fact]
        public void ParsePhyNames_NoProperty_ShouldReturnEmpty()
        {
            var node = new DeviceTreeNode("device");
            var names = node.ParsePhyNames();
            Assert.Empty(names);
        }

        [Fact]
        public void ParsePhyNames_NullNode_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SemanticPropertyParser.ParsePhyNames(null!));
        }

        [Fact]
        public void ParseResetNames_WithProperty_ShouldReturnNames()
        {
            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("reset-names", "core\0bus\0"u8.ToArray()));

            var names = node.ParseResetNames();

            Assert.Equal(2, names.Count);
            Assert.Equal("core", names[0]);
            Assert.Equal("bus", names[1]);
        }

        [Fact]
        public void ParseResetNames_NoProperty_ShouldReturnEmpty()
        {
            var node = new DeviceTreeNode("device");
            var names = node.ParseResetNames();
            Assert.Empty(names);
        }

        [Fact]
        public void ParseResetNames_NullNode_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SemanticPropertyParser.ParseResetNames(null!));
        }

        [Fact]
        public void ParsePowerDomainNames_WithProperty_ShouldReturnNames()
        {
            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("power-domain-names", "pd-core\0pd-gpu\0"u8.ToArray()));

            var names = node.ParsePowerDomainNames();

            Assert.Equal(2, names.Count);
            Assert.Equal("pd-core", names[0]);
            Assert.Equal("pd-gpu", names[1]);
        }

        [Fact]
        public void ParsePowerDomainNames_NoProperty_ShouldReturnEmpty()
        {
            var node = new DeviceTreeNode("device");
            var names = node.ParsePowerDomainNames();
            Assert.Empty(names);
        }

        [Fact]
        public void ParsePowerDomainNames_NullNode_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SemanticPropertyParser.ParsePowerDomainNames(null!));
        }

        [Fact]
        public void ParseIommuNames_WithProperty_ShouldReturnNames()
        {
            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("iommu-names", "iommu0\0iommu1\0"u8.ToArray()));

            var names = node.ParseIommuNames();

            Assert.Equal(2, names.Count);
            Assert.Equal("iommu0", names[0]);
            Assert.Equal("iommu1", names[1]);
        }

        [Fact]
        public void ParseIommuNames_NoProperty_ShouldReturnEmpty()
        {
            var node = new DeviceTreeNode("device");
            var names = node.ParseIommuNames();
            Assert.Empty(names);
        }

        [Fact]
        public void ParseIommuNames_NullNode_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SemanticPropertyParser.ParseIommuNames(null!));
        }

        [Fact]
        public void ParseMboxNames_WithProperty_ShouldReturnNames()
        {
            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("mbox-names", "tx\0rx\0"u8.ToArray()));

            var names = node.ParseMboxNames();

            Assert.Equal(2, names.Count);
            Assert.Equal("tx", names[0]);
            Assert.Equal("rx", names[1]);
        }

        [Fact]
        public void ParseMboxNames_NoProperty_ShouldReturnEmpty()
        {
            var node = new DeviceTreeNode("device");
            var names = node.ParseMboxNames();
            Assert.Empty(names);
        }

        [Fact]
        public void ParseMboxNames_NullNode_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SemanticPropertyParser.ParseMboxNames(null!));
        }

        #endregion

        #region Struct Equality

        [Fact]
        public void PowerDomainSpecifier_Equality_ShouldWork()
        {
            var a = new PowerDomainSpecifier(1, new uint[] { 5 });
            var b = new PowerDomainSpecifier(1, new uint[] { 5 });
            var c = new PowerDomainSpecifier(2, new uint[] { 5 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
            Assert.True(a != c);
        }

        [Fact]
        public void PowerDomainSpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new PowerDomainSpecifier(1, new uint[] { 5 });
            var b = new PowerDomainSpecifier(1, new uint[] { 5 });

            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void PowerDomainSpecifier_ToString_ShouldFormat()
        {
            var spec = new PowerDomainSpecifier(1, new uint[] { 5 });
            var str = spec.ToString();
            Assert.Contains("1", str);
            Assert.Contains("0x5", str);
        }

        [Fact]
        public void PowerDomainSpecifier_EqualsObject_Null_ShouldReturnFalse()
        {
            var spec = new PowerDomainSpecifier(1, new uint[] { 5 });
            Assert.False(spec.Equals((object?)null));
        }

        [Fact]
        public void IommuSpecifier_Equality_ShouldWork()
        {
            var a = new IommuSpecifier(2, new uint[] { 10 });
            var b = new IommuSpecifier(2, new uint[] { 10 });
            var c = new IommuSpecifier(2, new uint[] { 20 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void IommuSpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new IommuSpecifier(2, new uint[] { 10 });
            var b = new IommuSpecifier(2, new uint[] { 10 });
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void IommuSpecifier_ToString_ShouldFormat()
        {
            var spec = new IommuSpecifier(2, new uint[] { 10 });
            var str = spec.ToString();
            Assert.Contains("2", str);
        }

        [Fact]
        public void PhySpecifier_Equality_ShouldWork()
        {
            var a = new PhySpecifier(3, new uint[] { 100 });
            var b = new PhySpecifier(3, new uint[] { 100 });
            var c = new PhySpecifier(3, new uint[] { 200 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void PhySpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new PhySpecifier(3, new uint[] { 100 });
            var b = new PhySpecifier(3, new uint[] { 100 });
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void PhySpecifier_ToString_ShouldFormat()
        {
            var spec = new PhySpecifier(3, new uint[] { 100 });
            var str = spec.ToString();
            Assert.Contains("3", str);
        }

        [Fact]
        public void ResetSpecifier_Equality_ShouldWork()
        {
            var a = new ResetSpecifier(4, new uint[] { 8 });
            var b = new ResetSpecifier(4, new uint[] { 8 });
            var c = new ResetSpecifier(4, new uint[] { 9 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void ResetSpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new ResetSpecifier(4, new uint[] { 8 });
            var b = new ResetSpecifier(4, new uint[] { 8 });
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void ResetSpecifier_ToString_ShouldFormat()
        {
            var spec = new ResetSpecifier(4, new uint[] { 8 });
            var str = spec.ToString();
            Assert.Contains("4", str);
        }

        [Fact]
        public void MboxSpecifier_Equality_ShouldWork()
        {
            var a = new MboxSpecifier(5, new uint[] { 2 });
            var b = new MboxSpecifier(5, new uint[] { 2 });
            var c = new MboxSpecifier(5, new uint[] { 3 });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
        }

        [Fact]
        public void MboxSpecifier_GetHashCode_ShouldBeConsistent()
        {
            var a = new MboxSpecifier(5, new uint[] { 2 });
            var b = new MboxSpecifier(5, new uint[] { 2 });
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void MboxSpecifier_ToString_ShouldFormat()
        {
            var spec = new MboxSpecifier(5, new uint[] { 2 });
            var str = spec.ToString();
            Assert.Contains("5", str);
        }

        [Fact]
        public void PowerDomainSpecifier_EqualsObject_DifferentType_ShouldReturnFalse()
        {
            var spec = new PowerDomainSpecifier(1, new uint[] { 5 });
            Assert.False(spec.Equals("not a specifier"));
        }

        [Fact]
        public void MboxSpecifier_EmptyCells_PropertiesReturnZero()
        {
            var spec = new MboxSpecifier(5, Array.Empty<uint>());
            Assert.Equal(0u, spec.MboxChannel);
        }

        [Fact]
        public void PhySpecifier_EmptyCells_PhyIdReturnsZero()
        {
            var spec = new PhySpecifier(3, Array.Empty<uint>());
            Assert.Equal(0u, spec.PhyId);
        }

        [Fact]
        public void ResetSpecifier_EmptyCells_ResetIdReturnsZero()
        {
            var spec = new ResetSpecifier(4, Array.Empty<uint>());
            Assert.Equal(0u, spec.ResetId);
        }

        [Fact]
        public void PowerDomainSpecifier_EmptyCells_PowerDomainIdReturnsZero()
        {
            var spec = new PowerDomainSpecifier(1, Array.Empty<uint>());
            Assert.Equal(0u, spec.PowerDomainId);
        }

        #endregion
    }
}
