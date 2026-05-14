namespace FirmwareKit.DT.Models;

/// <summary>
/// Provides endianness conversion functions similar to libfdt's fdt32_to_cpu and cpu_to_fdt32.
/// FDT format uses big-endian (network byte order) for all multi-byte values.
/// <para>提供类似于libfdt的fdt32_to_cpu和cpu_to_fdt32的字节序转换函数。</para>
/// <para>FDT格式对所有多字节值使用大端序（网络字节序）。</para>
/// </summary>
public static class Endianness
{
    /// <summary>
    /// Converts a 32-bit value from FDT (big-endian) to host byte order.
    /// Similar to fdt32_to_cpu in libfdt.
    /// <para>将32位值从FDT（大端序）转换为主机字节序。</para>
    /// <para>类似于libfdt中的fdt32_to_cpu。</para>
    /// </summary>
    /// <param name="value">The big-endian value to convert.<para>要转换的大端序值。</para></param>
    /// <returns>The value in host byte order.<para>主机字节序的值。</para></returns>
    public static uint Fdt32ToCpu(uint value)
    {
        if (BitConverter.IsLittleEndian)
        {
            var bytes = BitConverter.GetBytes(value);
            Array.Reverse(bytes);
            return BitConverter.ToUInt32(bytes, 0);
        }
        return value;
    }

    /// <summary>
    /// Converts a 32-bit value from host byte order to FDT (big-endian).
    /// Similar to cpu_to_fdt32 in libfdt.
    /// <para>将32位值从主机字节序转换为FDT（大端序）。</para>
    /// <para>类似于libfdt中的cpu_to_fdt32。</para>
    /// </summary>
    /// <param name="value">The host byte order value to convert.<para>要转换的主机字节序值。</para></param>
    /// <returns>The value in big-endian order.<para>大端序的值。</para></returns>
    public static uint CpuToFdt32(uint value)
    {
        if (BitConverter.IsLittleEndian)
        {
            var bytes = BitConverter.GetBytes(value);
            Array.Reverse(bytes);
            return BitConverter.ToUInt32(bytes, 0);
        }
        return value;
    }

    /// <summary>
    /// Converts a 64-bit value from FDT (big-endian) to host byte order.
    /// <para>将64位值从FDT（大端序）转换为主机字节序。</para>
    /// </summary>
    /// <param name="value">The big-endian value to convert.<para>要转换的大端序值。</para></param>
    /// <returns>The value in host byte order.<para>主机字节序的值。</para></returns>
    public static ulong Fdt64ToCpu(ulong value)
    {
        if (BitConverter.IsLittleEndian)
        {
            var bytes = BitConverter.GetBytes(value);
            Array.Reverse(bytes);
            return BitConverter.ToUInt64(bytes, 0);
        }
        return value;
    }

    /// <summary>
    /// Converts a 64-bit value from host byte order to FDT (big-endian).
    /// <para>将64位值从主机字节序转换为FDT（大端序）。</para>
    /// </summary>
    /// <param name="value">The host byte order value to convert.<para>要转换的主机字节序值。</para></param>
    /// <returns>The value in big-endian order.<para>大端序的值。</para></returns>
    public static ulong CpuToFdt64(ulong value)
    {
        if (BitConverter.IsLittleEndian)
        {
            var bytes = BitConverter.GetBytes(value);
            Array.Reverse(bytes);
            return BitConverter.ToUInt64(bytes, 0);
        }
        return value;
    }

    /// <summary>
    /// Reads a 32-bit big-endian value from a span and converts it to host byte order.
    /// <para>从跨度中读取32位大端序值并将其转换为主机字节序。</para>
    /// </summary>
    /// <param name="data">The span containing the big-endian data.<para>包含大端序数据的跨度。</para></param>
    /// <param name="offset">The offset to read from.<para>读取的偏移量。</para></param>
    /// <returns>The converted 32-bit value.<para>转换后的32位值。</para></returns>
    public static uint ReadFdt32(ReadOnlySpan<byte> data, int offset)
    {
        var value = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4));
        return Fdt32ToCpu(value);
    }

    /// <summary>
    /// Writes a 32-bit value as big-endian to a span.
    /// <para>将32位值以大端序写入跨度。</para>
    /// </summary>
    /// <param name="data">The span to write to.<para>要写入的跨度。</para></param>
    /// <param name="offset">The offset to write at.<para>写入的偏移量。</para></param>
    /// <param name="value">The value to write (in host byte order).<para>要写入的值（主机字节序）。</para></param>
    public static void WriteFdt32(Span<byte> data, int offset, uint value)
    {
        var bigEndianValue = CpuToFdt32(value);
        BinaryPrimitives.WriteUInt32BigEndian(data.Slice(offset, 4), bigEndianValue);
    }

    /// <summary>
    /// Reads a 64-bit big-endian value from a span and converts it to host byte order.
    /// <para>从跨度中读取64位大端序值并将其转换为主机字节序。</para>
    /// </summary>
    /// <param name="data">The span containing the big-endian data.<para>包含大端序数据的跨度。</para></param>
    /// <param name="offset">The offset to read from.<para>读取的偏移量。</para></param>
    /// <returns>The converted 64-bit value.<para>转换后的64位值。</para></returns>
    public static ulong ReadFdt64(ReadOnlySpan<byte> data, int offset)
    {
        var value = BinaryPrimitives.ReadUInt64BigEndian(data.Slice(offset, 8));
        return Fdt64ToCpu(value);
    }

    /// <summary>
    /// Writes a 64-bit value as big-endian to a span.
    /// <para>将64位值以大端序写入跨度。</para>
    /// </summary>
    /// <param name="data">The span to write to.<para>要写入的跨度。</para></param>
    /// <param name="offset">The offset to write at.<para>写入的偏移量。</para></param>
    /// <param name="value">The value to write (in host byte order).<para>要写入的值（主机字节序）。</para></param>
    public static void WriteFdt64(Span<byte> data, int offset, ulong value)
    {
        var bigEndianValue = CpuToFdt64(value);
        BinaryPrimitives.WriteUInt64BigEndian(data.Slice(offset, 8), bigEndianValue);
    }

    /// <summary>
    /// Converts an array of 32-bit values from FDT (big-endian) to host byte order.
    /// Useful for properties like 'reg' and 'interrupts'.
    /// <para>将32位值数组从FDT（大端序）转换为主机字节序。</para>
    /// <para>适用于'reg'和'interrupts'等属性。</para>
    /// </summary>
    /// <param name="data">The span containing big-endian 32-bit values.<para>包含大端序32位值的跨度。</para></param>
    /// <returns>An array of values in host byte order.<para>主机字节序的值数组。</para></returns>
    /// <exception cref="ArgumentException">Data length must be a multiple of 4.<para>数据长度必须是4的倍数。</para></exception>
    public static uint[] ConvertFdt32Array(ReadOnlySpan<byte> data)
    {
        if (data.Length % 4 != 0)
            throw new ArgumentException("Data length must be a multiple of 4", nameof(data));

        var result = new uint[data.Length / 4];

        for (int i = 0; i < result.Length; i++)
        {
            result[i] = ReadFdt32(data, i * 4);
        }

        return result;
    }

    /// <summary>
    /// Converts an array of 32-bit values from host byte order to FDT (big-endian).
    /// <para>将32位值数组从主机字节序转换为FDT（大端序）。</para>
    /// </summary>
    /// <param name="values">The values in host byte order.<para>主机字节序的值。</para></param>
    /// <returns>A byte array containing the values in big-endian order.<para>包含大端序值的字节数组。</para></returns>
    public static byte[] ConvertToFdt32Array(uint[] values)
    {
        var result = new byte[values.Length * 4];

        for (int i = 0; i < values.Length; i++)
        {
            WriteFdt32(result, i * 4, values[i]);
        }

        return result;
    }

    /// <summary>
    /// Checks if the current system is big-endian.
    /// <para>检查当前系统是否为大端序。</para>
    /// </summary>
    public static bool IsBigEndian => !BitConverter.IsLittleEndian;

    /// <summary>
    /// Ensures that a property value is properly byte-swapped if needed.
    /// This is important for cross-platform compatibility.
    /// <para>确保属性值在需要时正确进行字节交换。</para>
    /// <para>这对跨平台兼容性很重要。</para>
    /// </summary>
    /// <param name="propertyValue">The property value to check and convert.<para>要检查和转换的属性值。</para></param>
    /// <param name="expectedFormat">The expected format of the value.<para>值的预期格式。</para></param>
    /// <returns>The properly byte-ordered value.<para>正确字节序的值。</para></returns>
    public static byte[] EnsureProperEndianness(byte[] propertyValue, PropertyValueFormat expectedFormat)
    {
        if (propertyValue == null || propertyValue.Length == 0)
            return propertyValue!;

        return expectedFormat switch
        {
            PropertyValueFormat.Cell or PropertyValueFormat.CellArray =>
                ConvertToFdt32Array(ConvertFdt32Array(propertyValue)),
            _ => propertyValue
        };
    }
}

/// <summary>
/// Specifies the format of property values for endianness handling.
/// <para>指定用于字节序处理的属性值格式。</para>
/// </summary>
public enum PropertyValueFormat
{
    /// <summary>
    /// String format (no endianness conversion needed).
    /// <para>字符串格式（无需字节序转换）。</para>
    /// </summary>
    String,

    /// <summary>
    /// Single 32-bit cell value.
    /// <para>单个32位单元格值。</para>
    /// </summary>
    Cell,

    /// <summary>
    /// Array of 32-bit cell values.
    /// <para>32位单元格值数组。</para>
    /// </summary>
    CellArray,

    /// <summary>
    /// Raw binary data (endianness depends on usage).
    /// <para>原始二进制数据（字节序取决于用途）。</para>
    /// </summary>
    Binary,

    /// <summary>
    /// 64-bit value.
    /// <para>64位值。</para>
    /// </summary>
    U64
}
