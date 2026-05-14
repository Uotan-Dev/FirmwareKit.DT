using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Semantics
{
    /// <summary>
    /// Provides property type inference capabilities for Device Tree properties.
    /// Infers the semantic type of a property based on its name and value,
    /// following the conventions defined in the Device Tree Specification.
    /// <para>提供设备树属性的类型推断功能。根据属性名称和值推断属性的语义类型，
    /// 遵循设备树规范中定义的约定。</para>
    /// </summary>
    public static class PropertyTypeInferrer
    {
        private static readonly Dictionary<string, PropertyType> WellKnownTypes = new(StringComparer.OrdinalIgnoreCase)
            {
                { "compatible", PropertyType.StringList },
                { "model", PropertyType.String },
                { "status", PropertyType.String },
                { "reg", PropertyType.Reg },
                { "ranges", PropertyType.Ranges },
                { "#address-cells", PropertyType.UInt32 },
                { "#size-cells", PropertyType.UInt32 },
                { "#interrupt-cells", PropertyType.UInt32 },
                { "#clock-cells", PropertyType.UInt32 },
                { "#reset-cells", PropertyType.UInt32 },
                { "#dma-cells", PropertyType.UInt32 },
                { "#phy-cells", PropertyType.UInt32 },
                { "#power-domain-cells", PropertyType.UInt32 },
                { "#iommu-cells", PropertyType.UInt32 },
                { "#mbox-cells", PropertyType.UInt32 },
                { "#gpio-cells", PropertyType.UInt32 },
                { "#pinctrl-single,gpio-range-cells", PropertyType.UInt32 },
                { "phandle", PropertyType.Phandle },
                { "linux,phandle", PropertyType.Phandle },
                { "interrupt-parent", PropertyType.PhandleReference },
                { "interrupts", PropertyType.Interrupts },
                { "interrupts-extended", PropertyType.PhandleWithArgs },
                { "clocks", PropertyType.PhandleWithArgs },
                { "resets", PropertyType.PhandleWithArgs },
                { "dmas", PropertyType.PhandleWithArgs },
                { "phys", PropertyType.PhandleWithArgs },
                { "power-domains", PropertyType.PhandleWithArgs },
                { "iommu", PropertyType.PhandleWithArgs },
                { "mboxes", PropertyType.PhandleWithArgs },
                { "msi-parent", PropertyType.PhandleReference },
                { "device_type", PropertyType.String },
                { "label", PropertyType.String },
                { "clock-names", PropertyType.StringList },
                { "reset-names", PropertyType.StringList },
                { "dma-names", PropertyType.StringList },
                { "phy-names", PropertyType.StringList },
                { "power-domain-names", PropertyType.StringList },
                { "iommu-names", PropertyType.StringList },
                { "mbox-names", PropertyType.StringList },
                { "interrupt-names", PropertyType.StringList },
                { "gpio-names", PropertyType.StringList },
                { "reg-names", PropertyType.StringList },
                { "clock-frequency", PropertyType.UInt32 },
                { "current-speed", PropertyType.UInt32 },
                { "bus-width", PropertyType.UInt32 },
                { "address-cells", PropertyType.UInt32 },
                { "size-cells", PropertyType.UInt32 },
                { "virtual-reg", PropertyType.UInt32 },
                { "cache-line-size", PropertyType.UInt32 },
                { "cache-size", PropertyType.UInt32 },
                { "cache-sets", PropertyType.UInt32 },
                { "cache-block-size", PropertyType.UInt32 },
                { "timebase-frequency", PropertyType.UInt32 },
                { "clock-latency", PropertyType.UInt32 },
                { "spi-max-frequency", PropertyType.UInt32 },
                { "spi-cpol", PropertyType.Bool },
                { "spi-cpha", PropertyType.Bool },
                { "spi-cs-high", PropertyType.Bool },
                { "spi-3wire", PropertyType.Bool },
                { "spi-lsb-first", PropertyType.Bool },
                { "enable-method", PropertyType.String },
                { "cpu-release-addr", PropertyType.UInt64 },
                { "entry-method", PropertyType.String },
                { "memory-region", PropertyType.PhandleReference },
                { "dma-coherent", PropertyType.Bool },
                { "dma-ranges", PropertyType.Ranges },
                { "iommus", PropertyType.PhandleWithArgs },
            };

        /// <summary>
        /// Infers the semantic type of a property based on its name and value.
        /// <para>根据属性名称和值推断属性的语义类型。</para>
        /// </summary>
        /// <param name="property">The property to infer the type of.<para>要推断类型的属性。</para></param>
        /// <returns>The inferred property type.<para>推断的属性类型。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> is null.<para><paramref name="property"/>为null。</para></exception>
        public static PropertyType InferType(DeviceTreeProperty property)
        {
            if (property is null) throw new ArgumentNullException(nameof(property));

            if (WellKnownTypes.TryGetValue(property.Name, out var knownType))
                return knownType;

            if (property.Name.StartsWith("#") && property.Name.EndsWith("-cells"))
                return PropertyType.UInt32;

            if (property.Name.EndsWith("-phandle", StringComparison.OrdinalIgnoreCase) ||
                property.Name.EndsWith(",phandle", StringComparison.OrdinalIgnoreCase))
                return PropertyType.PhandleReference;

            if (property.Name.EndsWith("-names", StringComparison.OrdinalIgnoreCase) ||
                property.Name.EndsWith("-gpios", StringComparison.OrdinalIgnoreCase))
                return PropertyType.StringList;

            if (property.Name.EndsWith("-gpio", StringComparison.OrdinalIgnoreCase))
                return PropertyType.PhandleWithArgs;

            return InferFromValue(property);
        }

        /// <summary>
        /// Gets a human-readable description of a property type.
        /// <para>获取属性类型的可读描述。</para>
        /// </summary>
        /// <param name="type">The property type.<para>属性类型。</para></param>
        /// <returns>A description string.<para>描述字符串。</para></returns>
        public static string GetTypeDescription(PropertyType type)
        {
            return type switch
            {
                PropertyType.Unknown => "Unknown type",
                PropertyType.Bool => "Boolean flag (presence = true)",
                PropertyType.String => "Null-terminated UTF-8 string",
                PropertyType.StringList => "Null-separated list of UTF-8 strings",
                PropertyType.UInt8 => "8-bit unsigned integer (byte)",
                PropertyType.UInt16 => "16-bit big-endian unsigned integer",
                PropertyType.UInt32 => "32-bit big-endian unsigned integer (cell)",
                PropertyType.UInt64 => "64-bit big-endian unsigned integer",
                PropertyType.CellList => "List of 32-bit big-endian unsigned integers",
                PropertyType.Phandle => "Phandle value (32-bit reference identifier)",
                PropertyType.PhandleReference => "Phandle reference (32-bit value pointing to another node)",
                PropertyType.PhandleWithArgs => "Phandle with arguments (phandle followed by specifier cells)",
                PropertyType.Reg => "Register entries (address-size pairs)",
                PropertyType.Ranges => "Address range mappings (child-parent-size triplets)",
                PropertyType.Interrupts => "Interrupt specifier cells",
                PropertyType.Bytestring => "Raw byte sequence",
                _ => "Unknown type"
            };
        }

        /// <summary>
        /// Attempts to format a property value according to its inferred type.
        /// <para>尝试根据推断的类型格式化属性值。</para>
        /// </summary>
        /// <param name="property">The property to format.<para>要格式化的属性。</para></param>
        /// <returns>A formatted string representation of the property value.<para>属性值的格式化字符串表示。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> is null.<para><paramref name="property"/>为null。</para></exception>
        public static string FormatByType(DeviceTreeProperty property)
        {
            if (property is null) throw new ArgumentNullException(nameof(property));

            var type = InferType(property);

            try
            {
                return type switch
                {
                    PropertyType.Bool => property.IsEmpty ? "true" : $"true ({property.Length} bytes)",
                    PropertyType.String => $"\"{property.AsString()}\"",
                    PropertyType.StringList => string.Join(", ", property.AsStringList().Select(s => $"\"{s}\"")),
                    PropertyType.UInt8 => $"0x{property.AsByte():X2}",
                    PropertyType.UInt16 => $"0x{property.AsUInt16():X4}",
                    PropertyType.UInt32 => $"0x{property.AsUInt32():X8}",
                    PropertyType.UInt64 => $"0x{property.AsUInt64():X16}",
                    PropertyType.CellList => "<" + string.Join(" ", property.AsCellList().Select(c => $"0x{c:X8}")) + ">",
                    PropertyType.Phandle => $"<0x{property.AsUInt32():X8}>",
                    PropertyType.PhandleReference => $"<&phandle 0x{property.AsUInt32():X8}>",
                    PropertyType.Reg => FormatRegProperty(property),
                    PropertyType.Ranges => FormatRangesProperty(property),
                    _ => property.FormatValue()
                };
            }
            catch (InvalidFormatException)
            {
                return property.FormatValue();
            }
        }

        private static PropertyType InferFromValue(DeviceTreeProperty property)
        {
            var data = property.AsBytes();

            if (data.Length == 0)
                return PropertyType.Bool;

            if (IsPrintableString(data))
                return PropertyType.String;

            if (IsStringList(data))
                return PropertyType.StringList;

            if (data.Length == 1)
                return PropertyType.UInt8;

            if (data.Length == 2)
                return PropertyType.UInt16;

            if (data.Length == 4)
                return PropertyType.UInt32;

            if (data.Length == 8)
                return PropertyType.UInt64;

            if (data.Length % 4 == 0)
                return PropertyType.CellList;

            return PropertyType.Bytestring;
        }

        private static bool IsPrintableString(byte[] data)
        {
            if (data.Length == 0) return false;
            if (data[data.Length - 1] != 0) return false;

            for (int i = 0; i < data.Length - 1; i++)
            {
                byte b = data[i];
                if (b == 0)
                {
                    if (i + 1 < data.Length - 1 && data[i + 1] == 0)
                        return false;
                    continue;
                }
                if (b < 0x20 || b > 0x7E)
                    return false;
            }

            return true;
        }

        private static bool IsStringList(byte[] data)
        {
            if (data.Length < 2) return false;
            if (data[data.Length - 1] != 0) return false;

            int nullCount = 0;
            bool hasContent = false;

            for (int i = 0; i < data.Length; i++)
            {
                if (data[i] == 0)
                {
                    nullCount++;
                }
                else if (data[i] >= 0x20 && data[i] <= 0x7E)
                {
                    hasContent = true;
                }
                else
                {
                    return false;
                }
            }

            return hasContent && nullCount >= 2;
        }

        private static string FormatRegProperty(DeviceTreeProperty property)
        {
            return $"<reg data, {property.Length} bytes>";
        }

        private static string FormatRangesProperty(DeviceTreeProperty property)
        {
            if (property.Length == 0)
                return "<identity mapping>";
            return $"<ranges data, {property.Length} bytes>";
        }
    }

    /// <summary>
    /// Specifies the semantic type of a Device Tree property.
    /// <para>指定设备树属性的语义类型。</para>
    /// </summary>
    public enum PropertyType
    {
        /// <summary>
        /// The property type could not be determined.
        /// <para>无法确定属性类型。</para>
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// A boolean flag property (presence = true, absence = false).
        /// <para>布尔标志属性（存在=true，不存在=false）。</para>
        /// </summary>
        Bool = 1,

        /// <summary>
        /// A null-terminated UTF-8 string.
        /// <para>以null结尾的UTF-8字符串。</para>
        /// </summary>
        String = 2,

        /// <summary>
        /// A null-separated list of UTF-8 strings.
        /// <para>以null分隔的UTF-8字符串列表。</para>
        /// </summary>
        StringList = 3,

        /// <summary>
        /// An 8-bit unsigned integer.
        /// <para>8位无符号整数。</para>
        /// </summary>
        UInt8 = 4,

        /// <summary>
        /// A 16-bit big-endian unsigned integer.
        /// <para>16位大端无符号整数。</para>
        /// </summary>
        UInt16 = 5,

        /// <summary>
        /// A 32-bit big-endian unsigned integer (one cell).
        /// <para>32位大端无符号整数（一个单元格）。</para>
        /// </summary>
        UInt32 = 6,

        /// <summary>
        /// A 64-bit big-endian unsigned integer.
        /// <para>64位大端无符号整数。</para>
        /// </summary>
        UInt64 = 7,

        /// <summary>
        /// A list of 32-bit big-endian unsigned integers.
        /// <para>32位大端无符号整数列表。</para>
        /// </summary>
        CellList = 8,

        /// <summary>
        /// A phandle value (32-bit reference identifier).
        /// <para>phandle值（32位引用标识符）。</para>
        /// </summary>
        Phandle = 9,

        /// <summary>
        /// A phandle reference pointing to another node.
        /// <para>指向另一个节点的phandle引用。</para>
        /// </summary>
        PhandleReference = 10,

        /// <summary>
        /// A phandle followed by argument cells.
        /// <para>phandle后跟参数单元格。</para>
        /// </summary>
        PhandleWithArgs = 11,

        /// <summary>
        /// Register entries (address-size pairs).
        /// <para>寄存器条目（地址-大小对）。</para>
        /// </summary>
        Reg = 12,

        /// <summary>
        /// Address range mappings (child-parent-size triplets).
        /// <para>地址范围映射（子-父-大小三元组）。</para>
        /// </summary>
        Ranges = 13,

        /// <summary>
        /// Interrupt specifier cells.
        /// <para>中断说明符单元格。</para>
        /// </summary>
        Interrupts = 14,

        /// <summary>
        /// Raw byte sequence with no specific structure.
        /// <para>没有特定结构的原始字节序列。</para>
        /// </summary>
        Bytestring = 15,
    }

}
