using FirmwareKit.DT.Models;
using System.Buffers;
using System.Text;

namespace FirmwareKit.DT.Formatting
{
    /// <summary>
    /// Provides methods for reading and writing Device Tree Blob (DTB) binary format.
    /// <para>提供读取和写入设备树二进制（DTB）格式的方法。</para>
    /// </summary>
    public static class DtbFormat
    {
        /// <summary>
        /// Parses a Device Tree from a byte array in DTB format.
        /// <para>从DTB格式的字节数组解析设备树。</para>
        /// </summary>
        /// <param name="data">The binary DTB data.<para>二进制DTB数据。</para></param>
        /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
        /// <exception cref="InvalidFormatException">The data is not a valid DTB.<para>数据不是有效的DTB。</para></exception>
        public static DeviceTree Read(byte[] data)
        {
            if (data is null)
                throw new ArgumentNullException(nameof(data));

            return Read(data.AsSpan());
        }

        /// <summary>
        /// Parses a Device Tree from a span in DTB format.
        /// <para>从DTB格式的跨度解析设备树。</para>
        /// </summary>
        /// <param name="data">The binary DTB data.<para>二进制DTB数据。</para></param>
        /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
        /// <exception cref="InvalidFormatException">The data is not a valid DTB.<para>数据不是有效的DTB。</para></exception>
        public static DeviceTree Read(ReadOnlySpan<byte> data)
        {
            var header = FdtHeader.ReadFrom(data);

            if (!header.IsValidMagic)
                throw new InvalidFormatException($"Invalid FDT magic: 0x{header.Magic:X8} (expected 0x{FdtConstants.FdtMagic:X8})");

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

            tree.BeginBatchUpdate();
            tree.Root.SuppressIndexUpdates(true);
            try
            {
                var cursor = new DtbCursor(structBlock, stringsBlock);
                cursor.ParseIntoNode(tree.Root);
            }
            finally
            {
                tree.Root.SuppressIndexUpdates(false);
                tree.EndBatchUpdate();
            }

            return tree;
        }

        /// <summary>
        /// Serializes a Device Tree to binary DTB format.
        /// <para>将设备树序列化为二进制DTB格式。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to serialize.<para>要序列化的设备树。</para></param>
        /// <returns>The binary DTB data.<para>二进制DTB数据。</para></returns>
        public static byte[] Write(DeviceTree tree)
        {
            if (tree is null)
                throw new ArgumentNullException(nameof(tree));

            var stringsBuilder = new StringsBuilder();
            var structBuilder = new StructBuilder(stringsBuilder);

            structBuilder.WriteNode(tree.Root);

            var memRsvData = WriteMemoryReservations(tree);
            var structData = structBuilder.ToByteArray();
            var stringsData = stringsBuilder.ToByteArray();

            var memRsvOffset = AlignUp(FdtConstants.HeaderSize, FdtConstants.MemoryReservationAlignment);
            var structOffset = AlignUp(memRsvOffset + memRsvData.Length, FdtConstants.Alignment);
            var stringsOffset = structOffset + structData.Length;
            var totalSize = stringsOffset + stringsData.Length;

            var header = FdtHeader.CreateDefault();
            header.TotalSize = (uint)totalSize;
            header.OffsetMemRsvmap = (uint)memRsvOffset;
            header.OffsetDtStruct = (uint)structOffset;
            header.OffsetDtStrings = (uint)stringsOffset;
            header.SizeDtStruct = (uint)structData.Length;
            header.SizeDtStrings = (uint)stringsData.Length;
            header.BootCpuidPhys = tree.BootCpuId;

            var result = new byte[totalSize];
            header.WriteTo(result);

            memRsvData.CopyTo(result, memRsvOffset);
            structData.CopyTo(result, structOffset);
            stringsData.CopyTo(result, stringsOffset);

            return result;
        }

        private static void ReadMemoryReservations(ReadOnlySpan<byte> data, FdtHeader header, DeviceTree tree)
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

        private static int AlignUp(int value, int alignment)
        {
            return (value + alignment - 1) & ~(alignment - 1);
        }

        private sealed class DtbCursor
        {
            private readonly ReadOnlyMemory<byte> _structBlock;
            private readonly ReadOnlyMemory<byte> _stringsBlock;
            private int _offset;

            public DtbCursor(ReadOnlySpan<byte> structBlock, ReadOnlySpan<byte> stringsBlock)
            {
                _structBlock = structBlock.Length == 0 ? ReadOnlyMemory<byte>.Empty : structBlock.ToArray();
                _stringsBlock = stringsBlock.Length == 0 ? ReadOnlyMemory<byte>.Empty : stringsBlock.ToArray();
                _offset = 0;
            }

            private ReadOnlySpan<byte> StructSpan => _structBlock.Span;
            private ReadOnlySpan<byte> StringsSpan => _stringsBlock.Span;

            public DeviceTreeNode? ReadNode(DeviceTreeNode? parent)
            {
                var token = ReadToken();

                while (token == FdtToken.FDT_NOP)
                    token = ReadToken();

                if (token != FdtToken.FDT_BEGIN_NODE)
                    throw new InvalidFormatException($"Expected FDT_BEGIN_NODE token, got {token} at offset {_offset - 4}");

                var name = ReadNodeName();
                var (nodeName, unitAddress) = ParseNodeName(name);

                var node = new DeviceTreeNode(nodeName, unitAddress);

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
                if (phandleProp != null)
                {
                    node.Phandle = phandleProp.AsUInt32();
                }

                return node;
            }

            public void ParseIntoNode(DeviceTreeNode node)
            {
                var token = ReadToken();

                while (token == FdtToken.FDT_NOP)
                    token = ReadToken();

                if (token != FdtToken.FDT_BEGIN_NODE)
                    throw new InvalidFormatException($"Expected FDT_BEGIN_NODE token, got {token} at offset {_offset - 4}");

                var name = ReadNodeName();
                var (nodeName, unitAddress) = ParseNodeName(name);

                node.Name = nodeName;
                node.UnitAddress = unitAddress;

                while (true)
                {
                    token = ReadToken();

                    if (token == FdtToken.FDT_NOP)
                        continue;

                    if (token == FdtToken.FDT_PROP)
                    {
                        var property = ReadProperty();
                        node.AddPropertyDirect(property);
                    }
                    else if (token == FdtToken.FDT_BEGIN_NODE)
                    {
                        _offset -= 4;
                        var child = node.AddChildDirect("temp", null);
                        ParseIntoNode(child);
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

            }

            private FdtToken ReadToken()
            {
                if (_offset + 4 > StructSpan.Length)
                    throw new InvalidFormatException("Unexpected end of structure block");

                var value = BinaryPrimitives.ReadUInt32BigEndian(StructSpan.Slice(_offset));
                _offset += 4;
                return (FdtToken)value;
            }

            private string ReadNodeName()
            {
                var span = StructSpan;
                int start = _offset;
                while (_offset < span.Length && span[_offset] != 0)
                    _offset++;

                var name = Encoding.UTF8.GetString(span.Slice(start, _offset - start).ToArray());
                _offset++;

                _offset = AlignUp(_offset, FdtConstants.Alignment);
                return name;
            }

            private DeviceTreeProperty ReadProperty()
            {
                var structSpan = StructSpan;
                if (_offset + 8 > structSpan.Length)
                    throw new InvalidFormatException("Unexpected end of structure block while reading property header");

                var len = BinaryPrimitives.ReadUInt32BigEndian(structSpan.Slice(_offset));
                var nameOff = BinaryPrimitives.ReadUInt32BigEndian(structSpan.Slice(_offset + 4));
                _offset += 8;

                var stringsSpan = StringsSpan;
                if (nameOff >= stringsSpan.Length)
                    throw new InvalidFormatException($"Property name offset {nameOff} is out of strings block bounds");

                var name = ReadString(nameOff, stringsSpan);

                if (_offset + len > structSpan.Length)
                    throw new InvalidFormatException($"Property '{name}' data extends beyond structure block");

                var value = new byte[len];
                structSpan.Slice(_offset, (int)len).CopyTo(value);
                _offset += (int)len;

                _offset = AlignUp(_offset, FdtConstants.Alignment);

                return new DeviceTreeProperty(name, value);
            }

            private string ReadString(uint offset, ReadOnlySpan<byte> span)
            {
                int start = (int)offset;
                int end = start;
                while (end < span.Length && span[end] != 0)
                    end++;

                return Encoding.UTF8.GetString(span.Slice(start, end - start).ToArray());
            }

            private static (string name, string? unitAddress) ParseNodeName(string fullName)
            {
                var atIndex = fullName.IndexOf('@');
                if (atIndex < 0)
                    return (fullName, null);

                return (fullName.Substring(0, atIndex), fullName.Substring(atIndex + 1));
            }

            private static int AlignUp(int value, int alignment)
            {
                return (value + alignment - 1) & ~(alignment - 1);
            }
        }

        private sealed class StringsBuilder
        {
            private readonly Dictionary<string, uint> _stringOffsets = new();
            private byte[] _buffer;
            private int _bufferOffset;
            private bool _rented;

            public StringsBuilder()
            {
                _buffer = ArrayPool<byte>.Shared.Rent(4096);
                _rented = true;
            }

            public uint GetOrAdd(string s)
            {
                if (_stringOffsets.TryGetValue(s, out var offset))
                    return offset;

                offset = (uint)_bufferOffset;
                _stringOffsets[s] = offset;

                int byteCount = Encoding.UTF8.GetByteCount(s);
                if (_bufferOffset + byteCount + 1 > _buffer.Length)
                {
                    int newSize = Math.Max(_buffer.Length * 2, _bufferOffset + byteCount + 1);
                    var newBuffer = ArrayPool<byte>.Shared.Rent(newSize);
                    Array.Copy(_buffer, newBuffer, _bufferOffset);
                    if (_rented)
                        ArrayPool<byte>.Shared.Return(_buffer);
                    _buffer = newBuffer;
                    _rented = true;
                }

                int written = Encoding.UTF8.GetBytes(s, 0, s.Length, _buffer, _bufferOffset);
                _bufferOffset += written;
                _buffer[_bufferOffset++] = 0;

                return offset;
            }

            public byte[] ToByteArray()
            {
                var result = new byte[_bufferOffset];
                Array.Copy(_buffer, result, _bufferOffset);
                if (_rented)
                {
                    ArrayPool<byte>.Shared.Return(_buffer);
                    _rented = false;
                }
                return result;
            }
        }

        private sealed class StructBuilder
        {
            private readonly StringsBuilder _strings;
            private byte[] _buffer;
            private int _bufferOffset;
            private readonly byte[] _uint32Buffer = new byte[4];
            private bool _rented;

            public StructBuilder(StringsBuilder strings)
            {
                _strings = strings;
                _buffer = ArrayPool<byte>.Shared.Rent(8192);
                _rented = true;
            }

            public void WriteNode(DeviceTreeNode node)
            {
                if (node.IsNop)
                {
                    WriteToken(FdtToken.FDT_NOP);
                    return;
                }

                WriteToken(FdtToken.FDT_BEGIN_NODE);

                var name = string.IsNullOrEmpty(node.Name) ? string.Empty : node.FullName;
                WriteString(name);
                AlignTo4();

                foreach (var prop in node.Properties)
                {
                    WriteProperty(prop);
                }

                foreach (var child in node.Children)
                {
                    WriteNode(child);
                }

                WriteToken(FdtToken.FDT_END_NODE);
            }

            private void WriteProperty(DeviceTreeProperty property)
            {
                if (property.IsNop)
                {
                    WriteToken(FdtToken.FDT_NOP);
                    return;
                }

                WriteToken(FdtToken.FDT_PROP);

                var nameOffset = _strings.GetOrAdd(property.Name);
                var value = property.Value;

                WriteUInt32((uint)value.Length);
                WriteUInt32(nameOffset);

                if (value.Length > 0)
                {
                    EnsureCapacity(value.Length);
                    value.CopyTo(_buffer.AsSpan(_bufferOffset));
                    _bufferOffset += value.Length;
                    AlignTo4();
                }
            }

            private void WriteToken(FdtToken token)
            {
                WriteUInt32((uint)token);
            }

            private void WriteUInt32(uint value)
            {
                BinaryPrimitives.WriteUInt32BigEndian(_uint32Buffer, value);
                EnsureCapacity(4);
                _uint32Buffer.CopyTo(_buffer.AsSpan(_bufferOffset));
                _bufferOffset += 4;
            }

            private void WriteString(string s)
            {
                int byteCount = Encoding.UTF8.GetByteCount(s);
                EnsureCapacity(byteCount + 1);
                int written = Encoding.UTF8.GetBytes(s, 0, s.Length, _buffer, _bufferOffset);
                _bufferOffset += written;
                _buffer[_bufferOffset++] = 0;
            }

            private void AlignTo4()
            {
                int padding = (4 - (_bufferOffset % 4)) % 4;
                EnsureCapacity(padding);
                for (int i = 0; i < padding; i++)
                    _buffer[_bufferOffset++] = 0;
            }

            private void EnsureCapacity(int additionalBytes)
            {
                if (_bufferOffset + additionalBytes > _buffer.Length)
                {
                    int newSize = Math.Max(_buffer.Length * 2, _bufferOffset + additionalBytes);
                    var newBuffer = ArrayPool<byte>.Shared.Rent(newSize);
                    Array.Copy(_buffer, newBuffer, _bufferOffset);
                    if (_rented)
                        ArrayPool<byte>.Shared.Return(_buffer);
                    _buffer = newBuffer;
                    _rented = true;
                }
            }

            public byte[] ToByteArray()
            {
                WriteToken(FdtToken.FDT_END);
                var result = new byte[_bufferOffset];
                Array.Copy(_buffer, result, _bufferOffset);
                if (_rented)
                {
                    ArrayPool<byte>.Shared.Return(_buffer);
                    _rented = false;
                }
                return result;
            }
        }
    }

}
