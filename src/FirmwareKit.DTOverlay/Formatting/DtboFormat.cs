using FirmwareKit.DT.Formatting;
using FirmwareKit.DT.Models;
using FirmwareKit.DTOverlay.Models;
using System.Text;

namespace FirmwareKit.DTOverlay.Formatting
{
    /// <summary>
    /// Provides methods for reading and writing Device Tree Blob Overlay (DTBO) format.
    /// <para>提供读取和写入设备树二进制叠加层（DTBO）格式的方法。</para>
    /// </summary>
    public static class DtboFormat
    {
        /// <summary>
        /// The magic number for DTBO format.
        /// <para>DTBO 格式的魔数。</para>
        /// </summary>
        public const uint DtboMagic = 0xD00DFEED;

        /// <summary>
        /// The size of the DTBO header in bytes.
        /// <para>DTBO 头部的大小（字节）。</para>
        /// </summary>
        public const int DtboHeaderSize = 40;

        /// <summary>
        /// The default DTBO version.
        /// <para>默认 DTBO 版本。</para>
        /// </summary>
        public const uint DtboVersion = 17;

        /// <summary>
        /// Reads a Device Tree from a DTBO byte array.
        /// <para>从 DTBO 字节数组读取设备树。</para>
        /// </summary>
        /// <param name="data">The DTBO data.<para>DTBO 数据。</para></param>
        /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
        public static DeviceTree Read(byte[] data)
        {
            return Read(data.AsSpan());
        }

        /// <summary>
        /// Reads a Device Tree from a DTBO byte span.
        /// <para>从 DTBO 字节跨度读取设备树。</para>
        /// </summary>
        /// <param name="data">The DTBO data.<para>DTBO 数据。</para></param>
        /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when the DTBO format is invalid.<para>当 DTBO 格式无效时抛出。</para></exception>
        public static DeviceTree Read(ReadOnlySpan<byte> data)
        {
            var header = DtboHeader.ReadFrom(data);

            if (!header.IsValidMagic)
                throw new InvalidFormatException($"Invalid DTBO magic: 0x{header.Magic:X8} (expected 0x{DtboMagic:X8})");

            if (header.TotalSize > data.Length)
                throw new InvalidFormatException($"Data size ({data.Length}) is smaller than declared total size ({header.TotalSize})");

            var tree = new DeviceTree
            {
                BootCpuId = header.BootCpuidPhys,
                Version = header.Version
            };

            ReadMemoryReservations(data, header, tree);

            var stringsBlock = data.Slice((int)header.OffsetDtStrings, (int)header.SizeDtStrings);
            var structBlock = data.Slice((int)header.OffsetDtStruct, (int)header.SizeDtStruct);

            var cursor = new DtboCursor(structBlock, stringsBlock);
            var root = cursor.ReadNode(null);

            if (root is null)
                throw new InvalidFormatException("Failed to parse root node from structure block");

            tree.Root.Name = root.Name;
            tree.Root.UnitAddress = root.UnitAddress;

            foreach (var prop in root.Properties)
                tree.Root.AddProperty(prop);

            foreach (var child in root.Children)
                tree.Root.AddChild(child);

            ValidateOverlayStructure(tree);

            return tree;
        }

        /// <summary>
        /// Writes a Device Tree to DTBO format using the tree's version.
        /// <para>使用树的版本将设备树写入 DTBO 格式。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to write.<para>要写入的设备树。</para></param>
        /// <returns>The DTBO binary data.<para>DTBO 二进制数据。</para></returns>
        public static byte[] Write(DeviceTree tree)
        {
            return Write(tree, tree.Version);
        }

        /// <summary>
        /// Writes a Device Tree to DTBO format with the specified version.
        /// <para>使用指定版本将设备树写入 DTBO 格式。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to write.<para>要写入的设备树。</para></param>
        /// <param name="version">The DTBO version.<para>DTBO 版本。</para></param>
        /// <returns>The DTBO binary data.<para>DTBO 二进制数据。</para></returns>
        public static byte[] Write(DeviceTree tree, uint version)
        {
            var stringsBuilder = new DtboStringsBuilder();
            var structBuilder = new DtboStructBuilder(stringsBuilder);

            structBuilder.WriteNode(tree.Root);

            var memRsvData = WriteMemoryReservations(tree);
            var structData = structBuilder.ToByteArray();
            var stringsData = stringsBuilder.ToByteArray();

            var memRsvOffset = AlignUp(DtboHeaderSize, FdtConstants.MemoryReservationAlignment);
            var structOffset = AlignUp(memRsvOffset + memRsvData.Length, FdtConstants.Alignment);
            var stringsOffset = structOffset + structData.Length;
            var totalSize = stringsOffset + stringsData.Length;

            var header = DtboHeader.CreateDefault();
            header.TotalSize = (uint)totalSize;
            header.OffsetMemRsvmap = (uint)memRsvOffset;
            header.OffsetDtStruct = (uint)structOffset;
            header.OffsetDtStrings = (uint)stringsOffset;
            header.SizeDtStruct = (uint)structData.Length;
            header.SizeDtStrings = (uint)stringsData.Length;
            header.BootCpuidPhys = tree.BootCpuId;
            header.Version = version;

            var result = new byte[totalSize];
            header.WriteTo(result);

            memRsvData.CopyTo(result, memRsvOffset);
            structData.CopyTo(result, structOffset);
            stringsData.CopyTo(result, stringsOffset);

            return result;
        }

        /// <summary>
        /// Applies a DTBO overlay to a base DTB binary, returning the merged DTB binary.
        /// This is equivalent to the libfdt fdt_overlay_apply() function.
        /// <para>将DTBO叠加层应用到基础DTB二进制数据，返回合并后的DTB二进制数据。这等效于libfdt的fdt_overlay_apply()函数。</para>
        /// </summary>
        /// <param name="baseDtb">The base DTB binary data.<para>基础DTB二进制数据。</para></param>
        /// <param name="overlayDtbo">The overlay DTBO binary data.<para>叠加层DTBO二进制数据。</para></param>
        /// <returns>The merged DTB binary data.<para>合并后的DTB二进制数据。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="baseDtb"/> or <paramref name="overlayDtbo"/> is null.<para><paramref name="baseDtb"/>或<paramref name="overlayDtbo"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The DTB or DTBO data is invalid.<para>DTB或DTBO数据无效。</para></exception>
        public static byte[] ApplyOverlay(byte[] baseDtb, byte[] overlayDtbo)
        {
            if (baseDtb is null) throw new ArgumentNullException(nameof(baseDtb));
            if (overlayDtbo is null) throw new ArgumentNullException(nameof(overlayDtbo));

            var baseTree = DeviceTree.FromDtb(baseDtb);
            var overlayTree = Read(overlayDtbo);

            var modifications = new List<OverlayModification>();
            DeviceTreeOverlay.Apply(baseTree, overlayTree, modifications);

            return DtbFormat.Write(baseTree);
        }

        /// <summary>
        /// Applies multiple DTBO overlays to a base DTB binary in sequence, returning the merged DTB binary.
        /// <para>按顺序将多个DTBO叠加层应用到基础DTB二进制数据，返回合并后的DTB二进制数据。</para>
        /// </summary>
        /// <param name="baseDtb">The base DTB binary data.<para>基础DTB二进制数据。</para></param>
        /// <param name="overlays">The overlay DTBO binary data arrays to apply in order.<para>要按顺序应用的叠加层DTBO二进制数据数组。</para></param>
        /// <returns>The merged DTB binary data after all overlays are applied.<para>应用所有叠加层后的合并DTB二进制数据。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="baseDtb"/> or <paramref name="overlays"/> is null.<para><paramref name="baseDtb"/>或<paramref name="overlays"/>为null。</para></exception>
        public static byte[] ApplyOverlays(byte[] baseDtb, IEnumerable<byte[]> overlays)
        {
            if (baseDtb is null) throw new ArgumentNullException(nameof(baseDtb));
            if (overlays is null) throw new ArgumentNullException(nameof(overlays));

            var baseTree = DeviceTree.FromDtb(baseDtb);

            foreach (var overlayData in overlays)
            {
                if (overlayData is null) continue;
                var overlayTree = Read(overlayData);
                DeviceTreeOverlay.Apply(baseTree, overlayTree);
            }

            return DtbFormat.Write(baseTree);
        }

        /// <summary>
        /// Validates whether the given binary data is a valid DTBO overlay.
        /// <para>验证给定的二进制数据是否为有效的DTBO叠加层。</para>
        /// </summary>
        /// <param name="data">The binary data to validate.<para>要验证的二进制数据。</para></param>
        /// <returns>true if the data is a valid DTBO; otherwise, false.<para>如果数据是有效的DTBO则返回true，否则返回false。</para></returns>
        public static bool IsValidDtbo(byte[] data)
        {
            if (data is null || data.Length < DtboHeaderSize)
                return false;

            var magic = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan());
            return magic == DtboMagic || magic == FdtConstants.FdtMagic;
        }

        private static void ReadMemoryReservations(ReadOnlySpan<byte> data, DtboHeader header, DeviceTree tree)
        {
            var offset = (int)header.OffsetMemRsvmap;
            while (offset + FdtConstants.MemoryReservationEntrySize <= data.Length)
            {
                var address = BinaryPrimitives.ReadUInt64BigEndian(data.Slice(offset));
                var size = BinaryPrimitives.ReadUInt64BigEndian(data.Slice(offset + 8));

                if (address == 0 && size == 0)
                    break;

                tree.MemoryReservations.Add(new MemoryReservation(address, size));
                offset += FdtConstants.MemoryReservationEntrySize;
            }
        }

        private static byte[] WriteMemoryReservations(DeviceTree tree)
        {
            var size = (tree.MemoryReservations.Count + 1) * FdtConstants.MemoryReservationEntrySize;
            var data = new byte[size];
            var offset = 0;

            foreach (var entry in tree.MemoryReservations)
            {
                BinaryPrimitives.WriteUInt64BigEndian(data.AsSpan(offset), entry.Address);
                BinaryPrimitives.WriteUInt64BigEndian(data.AsSpan(offset + 8), entry.Size);
                offset += FdtConstants.MemoryReservationEntrySize;
            }

            return data;
        }

        private static void ValidateOverlayStructure(DeviceTree tree)
        {
            bool hasFragments = false;
            bool hasDirectOverlayContent = false;

            foreach (var node in tree.AllNodes)
            {
                if (node.Name == "fragment" || node.Name.StartsWith("fragment@") || node.Name.StartsWith("fragment_"))
                    hasFragments = true;

                if (node.Name == "__symbols__")
                {
                    var symbolsNode = node;
                    if (symbolsNode.Parent == tree.Root)
                        hasDirectOverlayContent = true;
                }
            }

            if (hasFragments && hasDirectOverlayContent)
                throw new InvalidFormatException("Overlay contains both fragment-based and direct overlay content, which is not allowed");
        }

        private static int AlignUp(int value, int alignment)
        {
            return (value + alignment - 1) & ~(alignment - 1);
        }

        internal sealed class DtboHeader
        {
            public uint Magic { get; set; }
            public uint TotalSize { get; set; }
            public uint OffsetDtStruct { get; set; }
            public uint OffsetDtStrings { get; set; }
            public uint OffsetMemRsvmap { get; set; }
            public uint Version { get; set; }
            public uint LastCompVersion { get; set; }
            public uint BootCpuidPhys { get; set; }
            public uint SizeDtStrings { get; set; }
            public uint SizeDtStruct { get; set; }

            public bool IsValidMagic => Magic == DtboMagic || Magic == FdtConstants.FdtMagic;

            public static DtboHeader ReadFrom(ReadOnlySpan<byte> data)
            {
                if (data.Length < DtboHeaderSize)
                    throw new InvalidFormatException($"Data too small for DTBO header: {data.Length} bytes (minimum {DtboHeaderSize})");

                return new DtboHeader
                {
                    Magic = BinaryPrimitives.ReadUInt32BigEndian(data),
                    TotalSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(4)),
                    OffsetDtStruct = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(8)),
                    OffsetDtStrings = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(12)),
                    OffsetMemRsvmap = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(16)),
                    Version = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20)),
                    LastCompVersion = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(24)),
                    BootCpuidPhys = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(28)),
                    SizeDtStrings = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(32)),
                    SizeDtStruct = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(36))
                };
            }

            public void WriteTo(Span<byte> destination)
            {
                BinaryPrimitives.WriteUInt32BigEndian(destination, Magic);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(4), TotalSize);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(8), OffsetDtStruct);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(12), OffsetDtStrings);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(16), OffsetMemRsvmap);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(20), Version);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(24), LastCompVersion);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(28), BootCpuidPhys);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(32), SizeDtStrings);
                BinaryPrimitives.WriteUInt32BigEndian(destination.Slice(36), SizeDtStruct);
            }

            public static DtboHeader CreateDefault()
            {
                return new DtboHeader
                {
                    Magic = DtboMagic,
                    Version = DtboVersion,
                    LastCompVersion = FdtConstants.FdtLastCompVersion,
                    BootCpuidPhys = 0
                };
            }
        }

        private sealed class DtboCursor
        {
            private readonly byte[] _structBlock;
            private readonly byte[] _stringsBlock;
            private int _offset;

            public DtboCursor(ReadOnlySpan<byte> structBlock, ReadOnlySpan<byte> stringsBlock)
            {
                _structBlock = structBlock.ToArray();
                _stringsBlock = stringsBlock.ToArray();
                _offset = 0;
            }

            public DeviceTreeNode? ReadNode(DeviceTreeNode? parent)
            {
                var token = ReadToken();

                while (token == FdtToken.FDT_NOP)
                    token = ReadToken();

                if (token != FdtToken.FDT_BEGIN_NODE)
                    throw new InvalidFormatException($"Expected FDT_BEGIN_NODE token, got {token} at offset {_offset - 4}");

                var name = ReadNodeName();
                var (nodeName, unitAddress) = ParseNodeName(name);

                var node = new DeviceTreeNode(nodeName, unitAddress) { Parent = parent };

                while (true)
                {
                    token = ReadToken();

                    if (token == FdtToken.FDT_NOP)
                        continue;

                    if (token == FdtToken.FDT_PROP)
                    {
                        var property = ReadProperty();
                        node.AddProperty(property);
                    }
                    else if (token == FdtToken.FDT_BEGIN_NODE)
                    {
                        _offset -= 4;
                        var child = ReadNode(node);
                        if (child is not null)
                            node.AddChild(child);
                    }
                    else if (token == FdtToken.FDT_END_NODE)
                    {
                        break;
                    }
                    else if (token == FdtToken.FDT_END)
                    {
                        break;
                    }
                    else
                    {
                        throw new InvalidFormatException($"Unexpected token {token} at offset {_offset - 4}");
                    }
                }

                var phandleProp = node.Property("phandle") ?? node.Property("linux,phandle");
                if (phandleProp is not null)
                {
                    node.Phandle = phandleProp.AsUInt32();
                }

                return node;
            }

            private FdtToken ReadToken()
            {
                if (_offset + 4 > _structBlock.Length)
                    throw new InvalidFormatException("Unexpected end of structure block");

                var value = BinaryPrimitives.ReadUInt32BigEndian(_structBlock.AsSpan(_offset));
                _offset += 4;
                return (FdtToken)value;
            }

            private string ReadNodeName()
            {
                int start = _offset;
                while (_offset < _structBlock.Length && _structBlock[_offset] != 0)
                    _offset++;

                var name = Encoding.UTF8.GetString(_structBlock, start, _offset - start);
                _offset++;

                _offset = AlignUp(_offset, FdtConstants.Alignment);
                return name;
            }

            private DeviceTreeProperty ReadProperty()
            {
                if (_offset + 8 > _structBlock.Length)
                    throw new InvalidFormatException("Unexpected end of structure block while reading property header");

                var len = BinaryPrimitives.ReadUInt32BigEndian(_structBlock.AsSpan(_offset));
                var nameOff = BinaryPrimitives.ReadUInt32BigEndian(_structBlock.AsSpan(_offset + 4));
                _offset += 8;

                if (nameOff >= _stringsBlock.Length)
                    throw new InvalidFormatException($"Property name offset {nameOff} is out of strings block bounds");

                var name = ReadString(nameOff);

                if (_offset + len > _structBlock.Length)
                    throw new InvalidFormatException($"Property '{name}' data extends beyond structure block");

                var value = new byte[len];
                Array.Copy(_structBlock, _offset, value, 0, (int)len);
                _offset += (int)len;

                _offset = AlignUp(_offset, FdtConstants.Alignment);

                return new DeviceTreeProperty(name, value);
            }

            private string ReadString(uint offset)
            {
                int start = (int)offset;
                int end = start;
                while (end < _stringsBlock.Length && _stringsBlock[end] != 0)
                    end++;

                return Encoding.UTF8.GetString(_stringsBlock, start, end - start);
            }

            private static (string name, string? unitAddress) ParseNodeName(string fullName)
            {
                var atIndex = fullName.IndexOf('@');
                if (atIndex < 0)
                    return (fullName, null);

                return (fullName.Substring(0, atIndex), fullName.Substring(atIndex + 1));
            }
        }

        private sealed class DtboStringsBuilder
        {
            private readonly Dictionary<string, uint> _stringOffsets = new();
            private readonly List<byte> _data = new();

            public uint GetOrAdd(string s)
            {
                if (_stringOffsets.TryGetValue(s, out var offset))
                    return offset;

                offset = (uint)_data.Count;
                _stringOffsets[s] = offset;

                var bytes = Encoding.UTF8.GetBytes(s);
                _data.AddRange(bytes);
                _data.Add(0);

                return offset;
            }

            public byte[] ToByteArray()
            {
                return _data.ToArray();
            }
        }

        private sealed class DtboStructBuilder
        {
            private readonly List<byte> _data = new();
            private readonly DtboStringsBuilder _strings;

            public DtboStructBuilder(DtboStringsBuilder strings)
            {
                _strings = strings;
            }

            public void WriteNode(DeviceTreeNode node)
            {
                WriteToken(FdtToken.FDT_BEGIN_NODE);
                WriteString(node.FullName);

                foreach (var prop in node.Properties)
                    WriteProperty(prop);

                foreach (var child in node.Children)
                    WriteNode(child);

                WriteToken(FdtToken.FDT_END_NODE);
            }

            private void WriteProperty(DeviceTreeProperty prop)
            {
                WriteToken(FdtToken.FDT_PROP);

                var value = prop.AsBytes();
                var nameOff = _strings.GetOrAdd(prop.Name);

                WriteUInt32((uint)value.Length);
                WriteUInt32(nameOff);
                WriteBytes(value);

                var alignPadding = (4 - (value.Length % 4)) % 4;
                for (int i = 0; i < alignPadding; i++)
                    _data.Add(0);
            }

            private void WriteToken(FdtToken token)
            {
                WriteUInt32((uint)token);
            }

            private void WriteString(string s)
            {
                var bytes = Encoding.UTF8.GetBytes(s);
                _data.AddRange(bytes);
                _data.Add(0);

                var alignPadding = (4 - ((bytes.Length + 1) % 4)) % 4;
                for (int i = 0; i < alignPadding; i++)
                    _data.Add(0);
            }

            private void WriteUInt32(uint value)
            {
                _data.Add((byte)(value >> 24));
                _data.Add((byte)(value >> 16));
                _data.Add((byte)(value >> 8));
                _data.Add((byte)value);
            }

            private void WriteBytes(byte[] bytes)
            {
                _data.AddRange(bytes);
            }

            public byte[] ToByteArray()
            {
                _data.Add(0);
                _data.Add(0);
                _data.Add(0);
                _data.Add(0);
                WriteToken(FdtToken.FDT_END);
                return _data.ToArray();
            }
        }
    }
}
