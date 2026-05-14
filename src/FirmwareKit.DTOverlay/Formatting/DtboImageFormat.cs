using FirmwareKit.DT.Models;

namespace FirmwareKit.DTOverlay.Formatting
{
    /// <summary>
    /// Provides methods for reading and writing Android DTBO Image format.
    /// <para>提供读取和写入 Android DTBO 镜像格式的方法。</para>
    /// </summary>
    /// <remarks>
    /// Android DTBO Image format uses the magic number 0xD7B7AB1E and contains
    /// a table header followed by multiple DTB/DTBO entries. This format is used
    /// on Android devices with dedicated dtb/dtbo partitions.
    /// <para>Android DTBO 镜像格式使用魔数 0xD7B7AB1E，包含一个表头和多个 DTB/DTBO 条目。
    /// 此格式用于具有专用 dtb/dtbo 分区的 Android 设备。</para>
    /// </remarks>
    public static class DtboImageFormat
    {
        /// <summary>
        /// The magic number for Android DTBO Image format.
        /// <para>Android DTBO 镜像格式的魔数。</para>
        /// </summary>
        public const uint DtTableMagic = 0xD7B7AB1E;

        /// <summary>
        /// The size of the DT table header in bytes.
        /// <para>DT 表头的大小（字节）。</para>
        /// </summary>
        public const int DtTableHeaderSize = 32;

        /// <summary>
        /// The size of a DT table entry in bytes.
        /// <para>DT 表条目的大小（字节）。</para>
        /// </summary>
        public const int DtTableEntrySize = 32;

        /// <summary>
        /// Reads all Device Tree entries from an Android DTBO Image byte array.
        /// <para>从 Android DTBO 镜像字节数组读取所有设备树条目。</para>
        /// </summary>
        /// <param name="data">The Android DTBO Image data.<para>Android DTBO 镜像数据。</para></param>
        /// <returns>A list of parsed Device Trees.<para>解析后的设备树列表。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when the image format is invalid.<para>当镜像格式无效时抛出。</para></exception>
        public static List<DeviceTree> ReadAll(byte[] data)
        {
            return ReadAll(data.AsSpan());
        }

        /// <summary>
        /// Reads all Device Tree entries from an Android DTBO Image byte span.
        /// <para>从 Android DTBO 镜像字节跨度读取所有设备树条目。</para>
        /// </summary>
        /// <param name="data">The Android DTBO Image data.<para>Android DTBO 镜像数据。</para></param>
        /// <returns>A list of parsed Device Trees.<para>解析后的设备树列表。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when the image format is invalid.<para>当镜像格式无效时抛出。</para></exception>
        public static List<DeviceTree> ReadAll(ReadOnlySpan<byte> data)
        {
            var header = ReadHeader(data);
            var entries = ReadEntries(data, header);
            var result = new List<DeviceTree>();

            foreach (var entry in entries)
            {
                if (entry.DtOffset + entry.DtSize > data.Length)
                    throw new InvalidFormatException(
                        $"DT entry offset ({entry.DtOffset}) + size ({entry.DtSize}) exceeds image data length ({data.Length})");

                var entryData = data.Slice((int)entry.DtOffset, (int)entry.DtSize);
                var tree = DeviceTree.FromDtb(entryData.ToArray());
                result.Add(tree);
            }

            return result;
        }

        /// <summary>
        /// Reads the header of an Android DTBO Image.
        /// <para>读取 Android DTBO 镜像的头部信息。</para>
        /// </summary>
        /// <param name="data">The Android DTBO Image data.<para>Android DTBO 镜像数据。</para></param>
        /// <returns>The parsed DT table header.<para>解析后的 DT 表头。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when the image format is invalid.<para>当镜像格式无效时抛出。</para></exception>
        public static DtTableHeader ReadHeader(byte[] data)
        {
            return ReadHeader(data.AsSpan());
        }

        /// <summary>
        /// Reads the header of an Android DTBO Image.
        /// <para>读取 Android DTBO 镜像的头部信息。</para>
        /// </summary>
        /// <param name="data">The Android DTBO Image data.<para>Android DTBO 镜像数据。</para></param>
        /// <returns>The parsed DT table header.<para>解析后的 DT 表头。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when the image format is invalid.<para>当镜像格式无效时抛出。</para></exception>
        public static DtTableHeader ReadHeader(ReadOnlySpan<byte> data)
        {
            if (data.Length < DtTableHeaderSize)
                throw new InvalidFormatException(
                    $"Data too small for DT table header: {data.Length} bytes (minimum {DtTableHeaderSize})");

            var header = new DtTableHeader
            {
                Magic = BinaryPrimitives.ReadUInt32BigEndian(data),
                TotalSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(4)),
                HeaderSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(8)),
                DtEntrySize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(12)),
                DtEntryCount = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(16)),
                DtEntriesOffset = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20)),
                PageSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(24)),
                Version = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(28))
            };

            if (header.Magic != DtTableMagic)
                throw new InvalidFormatException(
                    $"Invalid DT table magic: 0x{header.Magic:X8} (expected 0x{DtTableMagic:X8})");

            return header;
        }

        /// <summary>
        /// Reads all DT table entries from an Android DTBO Image.
        /// <para>从 Android DTBO 镜像读取所有 DT 表条目。</para>
        /// </summary>
        /// <param name="data">The Android DTBO Image data.<para>Android DTBO 镜像数据。</para></param>
        /// <param name="header">The DT table header.<para>DT 表头。</para></param>
        /// <returns>A list of DT table entries.<para>DT 表条目列表。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when the entry data is invalid.<para>当条目数据无效时抛出。</para></exception>
        public static List<DtTableEntry> ReadEntries(ReadOnlySpan<byte> data, DtTableHeader header)
        {
            var entries = new List<DtTableEntry>();

            if (header.DtEntryCount == 0)
                return entries;

            var entriesOffset = (int)header.DtEntriesOffset;
            var entrySize = (int)header.DtEntrySize;

            for (int i = 0; i < header.DtEntryCount; i++)
            {
                var entryOffset = entriesOffset + i * entrySize;

                if (entryOffset + DtTableEntrySize > data.Length)
                    throw new InvalidFormatException(
                        $"DT table entry {i} extends beyond image data (offset {entryOffset}, data length {data.Length})");

                var entrySlice = data.Slice(entryOffset, DtTableEntrySize);
                var entry = new DtTableEntry
                {
                    DtSize = BinaryPrimitives.ReadUInt32BigEndian(entrySlice),
                    DtOffset = BinaryPrimitives.ReadUInt32BigEndian(entrySlice.Slice(4)),
                    Id = BinaryPrimitives.ReadUInt32BigEndian(entrySlice.Slice(8)),
                    Rev = BinaryPrimitives.ReadUInt32BigEndian(entrySlice.Slice(12)),
                    Custom0 = BinaryPrimitives.ReadUInt32BigEndian(entrySlice.Slice(16)),
                    Custom1 = BinaryPrimitives.ReadUInt32BigEndian(entrySlice.Slice(20)),
                    Custom2 = BinaryPrimitives.ReadUInt32BigEndian(entrySlice.Slice(24)),
                    Custom3 = BinaryPrimitives.ReadUInt32BigEndian(entrySlice.Slice(28))
                };

                entries.Add(entry);
            }

            return entries;
        }

        /// <summary>
        /// Reads a specific DT entry from an Android DTBO Image by index.
        /// <para>按索引从 Android DTBO 镜像读取指定的 DT 条目。</para>
        /// </summary>
        /// <param name="data">The Android DTBO Image data.<para>Android DTBO 镜像数据。</para></param>
        /// <param name="index">The zero-based index of the entry to read.<para>要读取的条目的从零开始的索引。</para></param>
        /// <returns>The parsed Device Tree at the specified index.<para>指定索引处解析后的设备树。</para></returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of range.<para>当索引超出范围时抛出。</para></exception>
        /// <exception cref="InvalidFormatException">Thrown when the image format is invalid.<para>当镜像格式无效时抛出。</para></exception>
        public static DeviceTree ReadEntry(byte[] data, int index)
        {
            return ReadEntry(data.AsSpan(), index);
        }

        /// <summary>
        /// Reads a specific DT entry from an Android DTBO Image by index.
        /// <para>按索引从 Android DTBO 镜像读取指定的 DT 条目。</para>
        /// </summary>
        /// <param name="data">The Android DTBO Image data.<para>Android DTBO 镜像数据。</para></param>
        /// <param name="index">The zero-based index of the entry to read.<para>要读取的条目的从零开始的索引。</para></param>
        /// <returns>The parsed Device Tree at the specified index.<para>指定索引处解析后的设备树。</para></returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the index is out of range.<para>当索引超出范围时抛出。</para></exception>
        /// <exception cref="InvalidFormatException">Thrown when the image format is invalid.<para>当镜像格式无效时抛出。</para></exception>
        public static DeviceTree ReadEntry(ReadOnlySpan<byte> data, int index)
        {
            var header = ReadHeader(data);
            var entries = ReadEntries(data, header);

            if (index < 0 || index >= entries.Count)
                throw new ArgumentOutOfRangeException(nameof(index),
                    $"Index {index} is out of range (0-{entries.Count - 1})");

            var entry = entries[index];

            if (entry.DtOffset + entry.DtSize > data.Length)
                throw new InvalidFormatException(
                    $"DT entry {index} data extends beyond image data");

            var entryData = data.Slice((int)entry.DtOffset, (int)entry.DtSize);
            return DeviceTree.FromDtb(entryData.ToArray());
        }

        /// <summary>
        /// Writes a list of Device Trees into an Android DTBO Image format.
        /// <para>将设备树列表写入 Android DTBO 镜像格式。</para>
        /// </summary>
        /// <param name="trees">The Device Trees to include in the image.<para>要包含在镜像中的设备树列表。</para></param>
        /// <param name="pageSize">The page size for alignment (default 2048).<para>对齐的页面大小（默认 2048）。</para></param>
        /// <returns>The Android DTBO Image binary data.<para>Android DTBO 镜像二进制数据。</para></returns>
        /// <exception cref="ArgumentNullException">Thrown when trees is null.<para>当 trees 为 null 时抛出。</para></exception>
        /// <exception cref="ArgumentException">Thrown when trees is empty.<para>当 trees 为空时抛出。</para></exception>
        public static byte[] Write(List<DeviceTree> trees, uint pageSize = 2048)
        {
            if (trees is null)
                throw new ArgumentNullException(nameof(trees));

            if (trees.Count == 0)
                throw new ArgumentException("At least one Device Tree is required", nameof(trees));

            var dtbDataList = new List<byte[]>();
            foreach (var tree in trees)
            {
                var dtbData = DtboFormat.Write(tree);
                dtbDataList.Add(dtbData);
            }

            var entriesOffset = DtTableHeaderSize;
            var dtDataOffset = AlignUp(entriesOffset + DtTableEntrySize * trees.Count, (int)pageSize);

            var totalSize = dtDataOffset;
            foreach (var dtbData in dtbDataList)
            {
                totalSize += AlignUp(dtbData.Length, (int)pageSize);
            }

            var result = new byte[totalSize];

            var header = new DtTableHeader
            {
                Magic = DtTableMagic,
                TotalSize = (uint)totalSize,
                HeaderSize = DtTableHeaderSize,
                DtEntrySize = DtTableEntrySize,
                DtEntryCount = (uint)trees.Count,
                DtEntriesOffset = (uint)entriesOffset,
                PageSize = pageSize,
                Version = 0
            };

            WriteHeader(result, header);

            var currentDtOffset = (uint)dtDataOffset;
            for (int i = 0; i < trees.Count; i++)
            {
                var entry = new DtTableEntry
                {
                    DtSize = (uint)dtbDataList[i].Length,
                    DtOffset = currentDtOffset,
                    Id = 0,
                    Rev = 0,
                    Custom0 = 0,
                    Custom1 = 0,
                    Custom2 = 0,
                    Custom3 = 0
                };

                WriteEntry(result, entriesOffset + i * DtTableEntrySize, entry);
                Array.Copy(dtbDataList[i], 0, result, (int)currentDtOffset, dtbDataList[i].Length);
                currentDtOffset += (uint)AlignUp(dtbDataList[i].Length, (int)pageSize);
            }

            return result;
        }

        /// <summary>
        /// Checks whether the given data starts with the Android DTBO Image magic number.
        /// <para>检查给定数据是否以 Android DTBO 镜像魔数开头。</para>
        /// </summary>
        /// <param name="data">The data to check.<para>要检查的数据。</para></param>
        /// <returns><c>true</c> if the data is an Android DTBO Image; otherwise, <c>false</c>.<para>如果数据是 Android DTBO 镜像则为 <c>true</c>；否则为 <c>false</c>。</para></returns>
        public static bool IsDtboImage(byte[] data)
        {
            if (data is null || data.Length < 4)
                return false;

            var magic = BinaryPrimitives.ReadUInt32BigEndian(data);
            return magic == DtTableMagic;
        }

        /// <summary>
        /// Checks whether the given data starts with the Android DTBO Image magic number.
        /// <para>检查给定数据是否以 Android DTBO 镜像魔数开头。</para>
        /// </summary>
        /// <param name="data">The data to check.<para>要检查的数据。</para></param>
        /// <returns><c>true</c> if the data is an Android DTBO Image; otherwise, <c>false</c>.<para>如果数据是 Android DTBO 镜像则为 <c>true</c>；否则为 <c>false</c>。</para></returns>
        public static bool IsDtboImage(ReadOnlySpan<byte> data)
        {
            if (data.Length < 4)
                return false;

            var magic = BinaryPrimitives.ReadUInt32BigEndian(data);
            return magic == DtTableMagic;
        }

        private static void WriteHeader(Span<byte> destination, DtTableHeader header)
        {
            BinaryPrimitives.WriteUInt32BigEndian(destination, header.Magic);
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(4), header.TotalSize);
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(8), header.HeaderSize);
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(12), header.DtEntrySize);
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(16), header.DtEntryCount);
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(20), header.DtEntriesOffset);
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(24), header.PageSize);
            BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(28), header.Version);
        }

        private static void WriteEntry(Span<byte> destination, int offset, DtTableEntry entry)
        {
            var slice = destination.Slice(offset);
            BinaryPrimitives.WriteUInt32BigEndian(slice, entry.DtSize);
            BinaryPrimitives.WriteUInt32BigEndian(slice.Slice(4), entry.DtOffset);
            BinaryPrimitives.WriteUInt32BigEndian(slice.Slice(8), entry.Id);
            BinaryPrimitives.WriteUInt32BigEndian(slice.Slice(12), entry.Rev);
            BinaryPrimitives.WriteUInt32BigEndian(slice.Slice(16), entry.Custom0);
            BinaryPrimitives.WriteUInt32BigEndian(slice.Slice(20), entry.Custom1);
            BinaryPrimitives.WriteUInt32BigEndian(slice.Slice(24), entry.Custom2);
            BinaryPrimitives.WriteUInt32BigEndian(slice.Slice(28), entry.Custom3);
        }

        private static int AlignUp(int value, int alignment)
        {
            if (alignment == 0)
                return value;
            return (value + alignment - 1) & ~(alignment - 1);
        }
    }

    /// <summary>
    /// Represents the header of an Android DTBO Image.
    /// <para>表示 Android DTBO 镜像的头部信息。</para>
    /// </summary>
    public sealed class DtTableHeader
    {
        /// <summary>
        /// Gets or sets the magic number (should be 0xD7B7AB1E).
        /// <para>获取或设置魔数（应为 0xD7B7AB1E）。</para>
        /// </summary>
        public uint Magic { get; set; }

        /// <summary>
        /// Gets or sets the total size of the image including header, entries, and all DTB/DTBO data.
        /// <para>获取或设置镜像的总大小，包括头部、条目和所有 DTB/DTBO 数据。</para>
        /// </summary>
        public uint TotalSize { get; set; }

        /// <summary>
        /// Gets or sets the size of the DT table header in bytes.
        /// <para>获取或设置 DT 表头的大小（字节）。</para>
        /// </summary>
        public uint HeaderSize { get; set; }

        /// <summary>
        /// Gets or sets the size of each DT table entry in bytes.
        /// <para>获取或设置每个 DT 表条目的大小（字节）。</para>
        /// </summary>
        public uint DtEntrySize { get; set; }

        /// <summary>
        /// Gets or sets the number of DT table entries.
        /// <para>获取或设置 DT 表条目的数量。</para>
        /// </summary>
        public uint DtEntryCount { get; set; }

        /// <summary>
        /// Gets or sets the offset to the first DT table entry from the beginning of the header.
        /// <para>获取或设置从头部开始到第一个 DT 表条目的偏移量。</para>
        /// </summary>
        public uint DtEntriesOffset { get; set; }

        /// <summary>
        /// Gets or sets the flash page size assumption.
        /// <para>获取或设置的闪存页面大小假设。</para>
        /// </summary>
        public uint PageSize { get; set; }

        /// <summary>
        /// Gets or sets the DTBO image version (current version is 0).
        /// <para>获取或设置 DTBO 镜像版本（当前版本为 0）。</para>
        /// </summary>
        public uint Version { get; set; }

        /// <summary>
        /// Gets a value indicating whether the magic number is valid.
        /// <para>获取一个值，指示魔数是否有效。</para>
        /// </summary>
        public bool IsValidMagic => Magic == DtboImageFormat.DtTableMagic;
    }

    /// <summary>
    /// Represents a single entry in an Android DTBO Image table.
    /// <para>表示 Android DTBO 镜像表中的单个条目。</para>
    /// </summary>
    public sealed class DtTableEntry
    {
        /// <summary>
        /// Gets or sets the size of the DTB/DTBO data in bytes.
        /// <para>获取或设置 DTB/DTBO 数据的大小（字节）。</para>
        /// </summary>
        public uint DtSize { get; set; }

        /// <summary>
        /// Gets or sets the offset of the DTB/DTBO data from the beginning of the header.
        /// <para>获取或设置从头部开始到 DTB/DTBO 数据的偏移量。</para>
        /// </summary>
        public uint DtOffset { get; set; }

        /// <summary>
        /// Gets or sets the optional hardware identifier (must be zero if unused).
        /// <para>获取或设置可选的硬件标识符（未使用时必须为零）。</para>
        /// </summary>
        public uint Id { get; set; }

        /// <summary>
        /// Gets or sets the optional hardware revision (must be zero if unused).
        /// <para>获取或设置可选的硬件修订版本（未使用时必须为零）。</para>
        /// </summary>
        public uint Rev { get; set; }

        /// <summary>
        /// Gets or sets the first custom field (must be zero if unused).
        /// <para>获取或设置第一个自定义字段（未使用时必须为零）。</para>
        /// </summary>
        public uint Custom0 { get; set; }

        /// <summary>
        /// Gets or sets the second custom field (must be zero if unused).
        /// <para>获取或设置第二个自定义字段（未使用时必须为零）。</para>
        /// </summary>
        public uint Custom1 { get; set; }

        /// <summary>
        /// Gets or sets the third custom field (must be zero if unused).
        /// <para>获取或设置第三个自定义字段（未使用时必须为零）。</para>
        /// </summary>
        public uint Custom2 { get; set; }

        /// <summary>
        /// Gets or sets the fourth custom field (must be zero if unused).
        /// <para>获取或设置第四个自定义字段（未使用时必须为零）。</para>
        /// </summary>
        public uint Custom3 { get; set; }
    }
}
