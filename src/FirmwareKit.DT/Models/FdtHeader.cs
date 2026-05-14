namespace FirmwareKit.DT.Models;

/// <summary>
/// Represents the Flattened Device Tree (FDT) header structure.
/// <para>表示扁平设备树（FDT）头部结构。</para>
/// </summary>
public sealed class FdtHeader
{
    /// <summary>
    /// Gets or sets the magic number identifying this as a valid FDT.
    /// <para>获取或设置标识有效 FDT 的魔数。</para>
    /// </summary>
    public uint Magic { get; set; }

    /// <summary>
    /// Gets or sets the total size in bytes of the device tree blob.
    /// <para>获取或设置设备树 blob 的总大小（字节）。</para>
    /// </summary>
    public uint TotalSize { get; set; }

    /// <summary>
    /// Gets or sets the offset to the structure block from the beginning of the header.
    /// <para>获取或设置从头部开始到结构块的偏移量。</para>
    /// </summary>
    public uint OffsetDtStruct { get; set; }

    /// <summary>
    /// Gets or sets the offset to the strings block from the beginning of the header.
    /// <para>获取或设置从头部开始到字符串块的偏移量。</para>
    /// </summary>
    public uint OffsetDtStrings { get; set; }

    /// <summary>
    /// Gets or sets the offset to the memory reservation map from the beginning of the header.
    /// <para>获取或设置从头部开始到内存保留映射的偏移量。</para>
    /// </summary>
    public uint OffsetMemRsvmap { get; set; }

    /// <summary>
    /// Gets or sets the version of the device tree structure.
    /// <para>获取或设置设备树结构的版本。</para>
    /// </summary>
    public uint Version { get; set; }

    /// <summary>
    /// Gets or sets the last compatible version of the device tree structure.
    /// <para>获取或设置设备树结构的最后兼容版本。</para>
    /// </summary>
    public uint LastCompVersion { get; set; }

    /// <summary>
    /// Gets or sets the physical ID of the boot CPU.
    /// <para>获取或设置引导 CPU 的物理 ID。</para>
    /// </summary>
    public uint BootCpuidPhys { get; set; }

    /// <summary>
    /// Gets or sets the size in bytes of the strings block.
    /// <para>获取或设置字符串块的大小（字节）。</para>
    /// </summary>
    public uint SizeDtStrings { get; set; }

    /// <summary>
    /// Gets or sets the size in bytes of the structure block.
    /// <para>获取或设置结构块的大小（字节）。</para>
    /// </summary>
    public uint SizeDtStruct { get; set; }

    /// <summary>
    /// Gets a value indicating whether the magic number is valid.
    /// <para>获取一个值，指示魔数是否有效。</para>
    /// </summary>
    public bool IsValidMagic => Magic == FdtConstants.FdtMagic;

    /// <summary>
    /// Reads an FDT header from a byte span.
    /// <para>从字节跨度读取 FDT 头部。</para>
    /// </summary>
    /// <param name="data">The byte span containing the header data.<para>包含头部数据的字节跨度。</para></param>
    /// <returns>A new <see cref="FdtHeader"/> instance.<para>新的<see cref="FdtHeader"/>实例。</para></returns>
    /// <exception cref="InvalidFormatException">Thrown when the data is too small.<para>当数据太小时抛出。</para></exception>
    public static FdtHeader ReadFrom(ReadOnlySpan<byte> data)
    {
        if (data.Length < FdtConstants.V1HeaderSize)
            throw new InvalidFormatException($"Data too small for FDT header: {data.Length} bytes (minimum {FdtConstants.V1HeaderSize})", FdtErrorCode.Truncated);

        var magic = BinaryPrimitives.ReadUInt32BigEndian(data);
        if (magic != FdtConstants.FdtMagic)
            throw new InvalidFormatException($"Invalid FDT magic: 0x{magic:X8} (expected 0x{FdtConstants.FdtMagic:X8})", FdtErrorCode.BadMagic);

        var totalSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(4));
        var offDtStruct = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(8));
        var offDtStrings = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(12));
        var offMemRsvmap = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(16));
        var version = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20));
        var lastCompVersion = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(24));

        var headerSize = FdtConstants.GetHeaderSize(version);
        if (data.Length < headerSize)
            throw new InvalidFormatException($"Data too small for FDT v{version} header: {data.Length} bytes (minimum {headerSize})", FdtErrorCode.Truncated);

        uint bootCpuidPhys = 0;
        if (version >= 2 && data.Length >= FdtConstants.V2HeaderSize)
            bootCpuidPhys = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(28));

        uint sizeDtStrings = 0;
        if (version >= 3 && data.Length >= FdtConstants.V3HeaderSize)
            sizeDtStrings = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(32));

        uint sizeDtStruct = 0;
        if (version >= 17 && data.Length >= FdtConstants.V17HeaderSize)
            sizeDtStruct = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(36));

        return new FdtHeader
        {
            Magic = magic,
            TotalSize = totalSize,
            OffsetDtStruct = offDtStruct,
            OffsetDtStrings = offDtStrings,
            OffsetMemRsvmap = offMemRsvmap,
            Version = version,
            LastCompVersion = lastCompVersion,
            BootCpuidPhys = bootCpuidPhys,
            SizeDtStrings = sizeDtStrings,
            SizeDtStruct = sizeDtStruct
        };
    }

    /// <summary>
    /// Validates the header fields for consistency and supported versions.
    /// <para>验证头部字段的一致性和支持的版本。</para>
    /// </summary>
    /// <param name="dataLength">The total length of the data buffer.<para>数据缓冲区的总长度。</para></param>
    /// <exception cref="InvalidFormatException">Thrown when the header is invalid.<para>当头部无效时抛出。</para></exception>
    /// <exception cref="VersionException">Thrown when the version is unsupported.<para>当版本不受支持时抛出。</para></exception>
    public void Validate(int dataLength)
    {
        if (!IsValidMagic)
            throw new InvalidFormatException($"Invalid FDT magic: 0x{Magic:X8} (expected 0x{FdtConstants.FdtMagic:X8})", FdtErrorCode.BadMagic);

        if (TotalSize > int.MaxValue || TotalSize < FdtConstants.HeaderSize)
            throw new InvalidFormatException($"Invalid total size: {TotalSize}", FdtErrorCode.Truncated);

        if (dataLength < 0 || TotalSize > (uint)dataLength)
            throw new InvalidFormatException($"Data size ({dataLength}) is smaller than declared total size ({TotalSize})", FdtErrorCode.Truncated);

        if (Version < FdtConstants.FdtFirstSupportedVersion)
            throw new VersionException($"Unsupported FDT version: {Version} (minimum supported: {FdtConstants.FdtFirstSupportedVersion})");

        if (LastCompVersion > FdtConstants.FdtLastSupportedVersion)
            throw new VersionException($"Unsupported last compatible version: {LastCompVersion} (maximum supported: {FdtConstants.FdtLastSupportedVersion})");

        if (Version < LastCompVersion)
            throw new VersionException($"Version ({Version}) cannot be less than last compatible version ({LastCompVersion})");

        ValidateBlockOffsets();
    }

    private void ValidateBlockOffsets()
    {
        var headerSize = (uint)GetHeaderSizeForVersion(Version);

        if (!IsOffsetValid(headerSize, TotalSize, OffsetMemRsvmap))
            throw new InvalidFormatException($"Memory reservation map offset {OffsetMemRsvmap} is out of bounds", FdtErrorCode.Truncated);

        if (Version >= 17)
        {
            if (!IsBlockValid(headerSize, TotalSize, OffsetDtStruct, SizeDtStruct))
                throw new InvalidFormatException($"Structure block offset/size is invalid", FdtErrorCode.Truncated);
        }
        else
        {
            if (!IsOffsetValid(headerSize, TotalSize, OffsetDtStruct))
                throw new InvalidFormatException($"Structure block offset {OffsetDtStruct} is out of bounds", FdtErrorCode.Truncated);
        }

        if (!IsBlockValid(headerSize, TotalSize, OffsetDtStrings, SizeDtStrings))
            throw new InvalidFormatException($"Strings block offset/size is invalid", FdtErrorCode.Truncated);
    }

    private static bool IsOffsetValid(uint headerSize, uint totalSize, uint offset)
    {
        return offset >= headerSize && offset <= totalSize;
    }

    private static bool IsBlockValid(uint headerSize, uint totalSize, uint offset, uint size)
    {
        if (offset < headerSize) return false;
        if (offset > totalSize) return false;
        if (size > totalSize) return false;
        if (offset + size < offset) return false;
        if (offset + size > totalSize) return false;
        return true;
    }

    /// <summary>
    /// Gets the header size for a given FDT version.
    /// <para>获取给定 FDT 版本的头部大小。</para>
    /// </summary>
    /// <param name="version">The FDT version.<para>FDT版本。</para></param>
    /// <returns>The header size in bytes.<para>头部大小（字节）。</para></returns>
    public static int GetHeaderSizeForVersion(uint version)
    {
        return FdtConstants.GetHeaderSize(version);
    }

    /// <summary>
    /// Writes the header to a destination span.
    /// <para>将头部写入目标跨度。</para>
    /// </summary>
    /// <param name="destination">The destination span.<para>目标跨度。</para></param>
    public void WriteTo(Span<byte> destination)
    {
        var headerSize = FdtConstants.GetHeaderSize(Version);

        BinaryPrimitives.WriteUInt32BigEndian(destination, Magic);
        BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(4), TotalSize);
        BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(8), OffsetDtStruct);
        BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(12), OffsetDtStrings);
        BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(16), OffsetMemRsvmap);
        BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(20), Version);
        BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(24), LastCompVersion);

        if (Version >= 2 && headerSize >= FdtConstants.V2HeaderSize)
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(28), BootCpuidPhys);

        if (Version >= 3 && headerSize >= FdtConstants.V3HeaderSize)
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(32), SizeDtStrings);

        if (Version >= 17 && headerSize >= FdtConstants.V17HeaderSize)
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(36), SizeDtStruct);
    }

    /// <summary>
    /// Creates a default FDT header with standard values.
    /// <para>创建具有标准值的默认 FDT 头部。</para>
    /// </summary>
    /// <returns>A new <see cref="FdtHeader"/> with default values.<para>具有默认值的新 <see cref="FdtHeader"/> 实例。</para></returns>
    public static FdtHeader CreateDefault()
    {
        return new FdtHeader
        {
            Magic = FdtConstants.FdtMagic,
            Version = FdtConstants.FdtVersion,
            LastCompVersion = FdtConstants.FdtLastCompVersion,
            BootCpuidPhys = 0
        };
    }
}

internal static class BinaryPrimitives
{
    public static uint ReadUInt32BigEndian(ReadOnlySpan<byte> data)
    {
        return (uint)(data[0] << 24 | data[1] << 16 | data[2] << 8 | data[3]);
    }

    public static void WriteUInt32BigEndian(Span<byte> destination, uint value)
    {
        destination[0] = (byte)(value >> 24);
        destination[1] = (byte)(value >> 16);
        destination[2] = (byte)(value >> 8);
        destination[3] = (byte)value;
    }

    public static ulong ReadUInt64BigEndian(ReadOnlySpan<byte> data)
    {
        return ((ulong)ReadUInt32BigEndian(data) << 32) | ReadUInt32BigEndian(data.Slice(4));
    }

    public static void WriteUInt64BigEndian(Span<byte> destination, ulong value)
    {
        WriteUInt32BigEndian(destination, (uint)(value >> 32));
        WriteUInt32BigEndian(destination.Slice(4), (uint)value);
    }
}
