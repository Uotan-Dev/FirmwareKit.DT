using FirmwareKit.DT.Models;
using System.Text;

namespace FirmwareKit.DT.Parsing
{
    /// <summary>
    /// Provides a sequential write API for constructing Flattened Device Tree blobs,
    /// equivalent to libfdt's fdt_create / fdt_begin_node / fdt_property / fdt_end_node / fdt_finish
    /// sequential write interface.
    /// <para>提供用于构造扁平设备树blob的顺序写入API，等效于libfdt的
    /// fdt_create / fdt_begin_node / fdt_property / fdt_end_node / fdt_finish顺序写入接口。</para>
    /// </summary>
    /// <remarks>
    /// This class follows the libfdt sequential write model:
    /// 1. Create a new FdtWriter with a buffer
    /// 2. Optionally add memory reservation entries
    /// 3. Call FinishReservemap() to end the reservemap
    /// 4. Write the root node with BeginNode/EndNode pairs
    /// 5. Add properties with Property methods
    /// 6. Call Finish() to complete the FDT blob
    /// <para>此类遵循libfdt顺序写入模型：
    /// 1. 使用缓冲区创建新的FdtWriter
    /// 2. 可选地添加内存保留条目
    /// 3. 调用FinishReservemap()结束保留映射
    /// 4. 使用BeginNode/EndNode对写入根节点
    /// 5. 使用Property方法添加属性
    /// 6. 调用Finish()完成FDT blob</para>
    /// </remarks>
    public sealed class FdtWriter : IDisposable
    {
        private byte[] _buffer;
        private int _offset;
        private int _structOffset;
        private int _stringsOffset;
        private int _structStart;
        private int _depth;
        private bool _finished;
        private bool _reservemapFinished;
        private readonly Dictionary<string, uint> _stringOffsets = new(StringComparer.Ordinal);
        private int _stringsDataOffset;
        private readonly uint _bootCpuidPhys;

        /// <summary>
        /// Gets the current state of the writer.
        /// <para>获取写入器的当前状态。</para>
        /// </summary>
        public FdtWriterState State { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="FdtWriter"/> class with the specified buffer size.
        /// <para>使用指定的缓冲区大小初始化<see cref="FdtWriter"/>类的新实例。</para>
        /// </summary>
        /// <param name="bufferSize">The initial buffer size in bytes.<para>初始缓冲区大小（字节）。</para></param>
        /// <param name="bootCpuidPhys">The boot CPU physical ID.<para>启动CPU物理ID。</para></param>
        public FdtWriter(int bufferSize = 4096, uint bootCpuidPhys = 0)
        {
            if (bufferSize < FdtConstants.MinCreateBufferSize)
                bufferSize = FdtConstants.MinCreateBufferSize;

            _buffer = new byte[bufferSize];
            _bootCpuidPhys = bootCpuidPhys;
            _offset = FdtConstants.HeaderSize;
            State = FdtWriterState.Created;
        }

        /// <summary>
        /// Adds a memory reservation entry to the reservemap.
        /// Equivalent to libfdt's fdt_add_reservemap_entry().
        /// <para>向保留映射添加内存保留条目。等效于libfdt的fdt_add_reservemap_entry()。</para>
        /// </summary>
        /// <param name="address">The physical address of the reserved region.<para>保留区域的物理地址。</para></param>
        /// <param name="size">The size of the reserved region.<para>保留区域的大小。</para></param>
        /// <exception cref="InvalidStateException">The reservemap has already been finished.<para>保留映射已完成。</para></exception>
        public void AddReservemapEntry(ulong address, ulong size)
        {
            if (_reservemapFinished || State == FdtWriterState.WritingNodes)
                throw new InvalidStateException("Cannot add reservemap entry after reservemap is finished");

            EnsureCapacity(FdtConstants.MemoryReservationEntrySize);
            AlignOffset(FdtConstants.MemoryReservationAlignment);

            BinaryPrimitives.WriteUInt64BigEndian(_buffer.AsSpan(_offset), address);
            _offset += 8;
            BinaryPrimitives.WriteUInt64BigEndian(_buffer.AsSpan(_offset), size);
            _offset += 8;

            State = FdtWriterState.WritingReservemap;
        }

        /// <summary>
        /// Finishes the memory reservation map and begins the structure block.
        /// Equivalent to libfdt's fdt_finish_reservemap().
        /// <para>完成内存保留映射并开始结构块。等效于libfdt的fdt_finish_reservemap()。</para>
        /// </summary>
        /// <exception cref="InvalidStateException">The reservemap has already been finished.<para>保留映射已完成。</para></exception>
        public void FinishReservemap()
        {
            if (_reservemapFinished)
                throw new InvalidStateException("Reservemap already finished");

            EnsureCapacity(FdtConstants.MemoryReservationEntrySize);
            AlignOffset(FdtConstants.MemoryReservationAlignment);

            BinaryPrimitives.WriteUInt64BigEndian(_buffer.AsSpan(_offset), 0);
            _offset += 8;
            BinaryPrimitives.WriteUInt64BigEndian(_buffer.AsSpan(_offset), 0);
            _offset += 8;

            _reservemapFinished = true;
            _structOffset = _offset;
            _structStart = _offset;
            State = FdtWriterState.WritingNodes;
        }

        /// <summary>
        /// Begins a new node in the structure block.
        /// Equivalent to libfdt's fdt_begin_node().
        /// <para>在结构块中开始新节点。等效于libfdt的fdt_begin_node()。</para>
        /// </summary>
        /// <param name="name">The node name (may include unit address, e.g. "serial@10000").<para>节点名称（可包含单元地址，例如"serial@10000"）。</para></param>
        /// <exception cref="InvalidStateException">The writer is not in a state that allows node creation.<para>写入器不在允许创建节点的状态。</para></exception>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para><paramref name="name"/>为null。</para></exception>
        public void BeginNode(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));

            if (State == FdtWriterState.Created || State == FdtWriterState.WritingReservemap)
                FinishReservemap();

            if (State != FdtWriterState.WritingNodes && State != FdtWriterState.WritingProperties)
                throw new InvalidStateException("Cannot begin node in current state");

            EnsureCapacity(FdtConstants.TokenSize);
            BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(_offset), FdtConstants.FdtBeginNode);
            _offset += FdtConstants.TokenSize;

            var nameBytes = Encoding.UTF8.GetBytes(name);
            EnsureCapacity(nameBytes.Length + 1);
            nameBytes.CopyTo(_buffer.AsSpan(_offset));
            _offset += nameBytes.Length;
            _buffer[_offset++] = 0;
            AlignOffset(FdtConstants.StructureBlockAlignment);

            _depth++;
            State = FdtWriterState.WritingNodes;
        }

        /// <summary>
        /// Ends the current node in the structure block.
        /// Equivalent to libfdt's fdt_end_node().
        /// <para>在结构块中结束当前节点。等效于libfdt的fdt_end_node()。</para>
        /// </summary>
        /// <exception cref="InvalidStateException">No node is currently open.<para>当前没有打开的节点。</para></exception>
        public void EndNode()
        {
            if (_depth <= 0)
                throw new InvalidStateException("No open node to end");

            EnsureCapacity(FdtConstants.TokenSize);
            BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(_offset), FdtConstants.FdtEndNode);
            _offset += FdtConstants.TokenSize;

            _depth--;
            State = FdtWriterState.WritingNodes;
        }

        /// <summary>
        /// Adds a property to the current node with raw byte data.
        /// Equivalent to libfdt's fdt_property().
        /// <para>向当前节点添加具有原始字节数据的属性。等效于libfdt的fdt_property()。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="data">The property value data.<para>属性值数据。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para><paramref name="name"/>为null。</para></exception>
        /// <exception cref="InvalidStateException">No node is currently open.<para>当前没有打开的节点。</para></exception>
        public void Property(string name, ReadOnlySpan<byte> data)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));

            if (State != FdtWriterState.WritingNodes && State != FdtWriterState.WritingProperties)
                throw new InvalidStateException("Cannot add property in current state");

            if (_depth <= 0)
                throw new InvalidStateException("Cannot add property outside of a node");

            var nameOffset = GetOrAddString(name);

            EnsureCapacity(FdtConstants.TokenSize + FdtConstants.PropertyHeaderSize + data.Length);
            BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(_offset), FdtConstants.FdtProp);
            _offset += FdtConstants.TokenSize;

            BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(_offset), (uint)data.Length);
            _offset += 4;
            BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(_offset), nameOffset);
            _offset += 4;

            data.CopyTo(_buffer.AsSpan(_offset));
            _offset += data.Length;
            AlignOffset(FdtConstants.StructureBlockAlignment);

            State = FdtWriterState.WritingProperties;
        }

        /// <summary>
        /// Adds a property with a null-terminated string value.
        /// Equivalent to libfdt's fdt_property_string().
        /// <para>添加具有以null结尾的字符串值的属性。等效于libfdt的fdt_property_string()。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="value">The string value.<para>字符串值。</para></param>
        public void PropertyString(string name, string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            var bytes = Encoding.UTF8.GetBytes(value);
            var withNull = new byte[bytes.Length + 1];
            Array.Copy(bytes, withNull, bytes.Length);
            Property(name, withNull);
        }

        /// <summary>
        /// Adds a property with a string list value.
        /// Equivalent to libfdt's fdt_property_stringlist().
        /// <para>添加具有字符串列表值的属性。等效于libfdt的fdt_property_stringlist()。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="values">The string values.<para>字符串值。</para></param>
        public void PropertyStringList(string name, params string[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));

            int totalLen = 0;
            foreach (var v in values)
                totalLen += Encoding.UTF8.GetByteCount(v) + 1;

            var data = new byte[totalLen];
            int off = 0;
            foreach (var v in values)
            {
                var bytes = Encoding.UTF8.GetBytes(v);
                Array.Copy(bytes, 0, data, off, bytes.Length);
                off += bytes.Length;
                data[off++] = 0;
            }

            Property(name, data);
        }

        /// <summary>
        /// Adds a property with 32-bit cell values.
        /// Equivalent to libfdt's fdt_property_cell() for single cells.
        /// <para>添加具有32位单元格值的属性。等效于libfdt的fdt_property_cell()用于单个单元格。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="cells">The cell values.<para>单元格值。</para></param>
        public void PropertyCells(string name, params uint[] cells)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            var data = new byte[cells.Length * 4];
            for (int i = 0; i < cells.Length; i++)
                BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(i * 4), cells[i]);
            Property(name, data);
        }

        /// <summary>
        /// Adds a property with a 64-bit unsigned integer value.
        /// <para>添加具有64位无符号整数值的属性。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="value">The 64-bit value.<para>64位值。</para></param>
        public void PropertyU64(string name, ulong value)
        {
            var data = new byte[8];
            BinaryPrimitives.WriteUInt64BigEndian(data, value);
            Property(name, data);
        }

        /// <summary>
        /// Adds an empty property (flag property with no value).
        /// <para>添加空属性（无值的标志属性）。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        public void PropertyEmpty(string name)
        {
            Property(name, ReadOnlySpan<byte>.Empty);
        }

        /// <summary>
        /// Adds an FDT_NOP token to the structure block.
        /// Equivalent to libfdt's fdt_nop_() - NOP tokens are ignored by parsers.
        /// <para>向结构块添加FDT_NOP标记。等效于libfdt的fdt_nop_()——NOP标记被解析器忽略。</para>
        /// </summary>
        public void Nop()
        {
            EnsureCapacity(FdtConstants.TokenSize);
            BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(_offset), FdtConstants.FdtNop);
            _offset += FdtConstants.TokenSize;
        }

        /// <summary>
        /// Finishes the FDT blob and returns the completed data.
        /// Equivalent to libfdt's fdt_finish().
        /// <para>完成FDT blob并返回完成的数据。等效于libfdt的fdt_finish()。</para>
        /// </summary>
        /// <returns>The completed FDT blob data.<para>完成的FDT blob数据。</para></returns>
        /// <exception cref="InvalidStateException">The writer has already been finished or no root node was created.<para>写入器已完成或未创建根节点。</para></exception>
        public byte[] Finish()
        {
            if (_finished)
                throw new InvalidStateException("Writer has already been finished");

            if (State == FdtWriterState.Created)
                FinishReservemap();

            if (_depth != 0)
                throw new InvalidStateException($"Unclosed nodes: depth={_depth}. All BeginNode calls must have matching EndNode calls.");

            EnsureCapacity(FdtConstants.TokenSize);
            BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(_offset), FdtConstants.FdtEnd);
            _offset += FdtConstants.TokenSize;

            var structSize = _offset - _structOffset;

            _stringsOffset = _offset;
            _stringsDataOffset = 0;

            foreach (var kvp in _stringOffsets)
            {
                var strBytes = Encoding.UTF8.GetBytes(kvp.Key);
                EnsureCapacity(strBytes.Length + 1);
                strBytes.CopyTo(_buffer.AsSpan(_offset));
                _offset += strBytes.Length;
                _buffer[_offset++] = 0;
            }

            var totalSize = _offset;

            var header = new FdtHeader
            {
                Magic = FdtConstants.FdtMagic,
                TotalSize = (uint)totalSize,
                OffsetDtStruct = (uint)_structOffset,
                OffsetDtStrings = (uint)_stringsOffset,
                OffsetMemRsvmap = (uint)FdtConstants.HeaderSize,
                Version = FdtConstants.FdtVersion,
                LastCompVersion = FdtConstants.FdtLastCompVersion,
                BootCpuidPhys = _bootCpuidPhys,
                SizeDtStrings = (uint)(_offset - _stringsOffset),
                SizeDtStruct = (uint)structSize
            };

            header.WriteTo(_buffer.AsSpan(0, FdtConstants.HeaderSize));

            _finished = true;
            State = FdtWriterState.Finished;

            var result = new byte[totalSize];
            Array.Copy(_buffer, result, totalSize);
            return result;
        }

        private uint GetOrAddString(string s)
        {
            if (_stringOffsets.TryGetValue(s, out var offset))
                return offset;

            offset = (uint)_stringsDataOffset;
            _stringOffsets[s] = offset;
            _stringsDataOffset += Encoding.UTF8.GetByteCount(s) + 1;
            return offset;
        }

        private void EnsureCapacity(int additionalBytes)
        {
            if (_offset + additionalBytes > _buffer.Length)
            {
                int newSize = Math.Max(_buffer.Length * 2, _offset + additionalBytes);
                Array.Resize(ref _buffer, newSize);
            }
        }

        private void AlignOffset(int alignment)
        {
            int padding = (alignment - (_offset % alignment)) % alignment;
            if (padding > 0)
            {
                EnsureCapacity(padding);
                for (int i = 0; i < padding; i++)
                    _buffer[_offset++] = 0;
            }
        }

        /// <summary>
        /// Releases the buffer used by this writer.
        /// <para>释放此写入器使用的缓冲区。</para>
        /// </summary>
        public void Dispose()
        {
            _buffer = Array.Empty<byte>();
        }
    }

    /// <summary>
    /// Specifies the state of an <see cref="FdtWriter"/>.
    /// <para>指定<see cref="FdtWriter"/>的状态。</para>
    /// </summary>
    public enum FdtWriterState
    {
        /// <summary>
        /// The writer has been created but no data has been written yet.
        /// <para>写入器已创建但尚未写入任何数据。</para>
        /// </summary>
        Created = 0,

        /// <summary>
        /// Memory reservation entries are being written.
        /// <para>正在写入内存保留条目。</para>
        /// </summary>
        WritingReservemap = 1,

        /// <summary>
        /// Node structures are being written.
        /// <para>正在写入节点结构。</para>
        /// </summary>
        WritingNodes = 2,

        /// <summary>
        /// Properties are being written to the current node.
        /// <para>正在向当前节点写入属性。</para>
        /// </summary>
        WritingProperties = 3,

        /// <summary>
        /// The FDT blob has been finished.
        /// <para>FDT blob已完成。</para>
        /// </summary>
        Finished = 4
    }

    /// <summary>
    /// Provides comprehensive validation of a Flattened Device Tree blob,
    /// equivalent to libfdt's fdt_check_full() function.
    /// Performs deep validation of the FDT structure including header, memory reservations,
    /// structure block tokens, node nesting, property format, and strings block integrity.
    /// <para>提供扁平设备树blob的综合验证，等效于libfdt的fdt_check_full()函数。
    /// 执行FDT结构的深度验证，包括头部、内存保留、结构块标记、节点嵌套、属性格式和字符串块完整性。</para>
    /// </summary>
    public static class FdtChecker
    {
        /// <summary>
        /// Performs a comprehensive validation of the FDT blob.
        /// Equivalent to libfdt's fdt_check_full().
        /// <para>执行FDT blob的综合验证。等效于libfdt的fdt_check_full()。</para>
        /// </summary>
        /// <param name="data">The FDT blob data to validate.<para>要验证的FDT blob数据。</para></param>
        /// <returns>A validation result indicating any issues found.<para>指示发现的任何问题的验证结果。</para></returns>
        public static FdtCheckResult CheckFull(ReadOnlySpan<byte> data)
        {
            var result = new FdtCheckResult();

            if (data.Length < FdtConstants.V1HeaderSize)
            {
                result.AddError(FdtErrorCode.Truncated, "Data too small for FDT header");
                return result;
            }

            var magic = BinaryPrimitives.ReadUInt32BigEndian(data);
            if (magic != FdtConstants.FdtMagic)
            {
                result.AddError(FdtErrorCode.BadMagic, $"Invalid FDT magic: 0x{magic:X8}");
                return result;
            }

            var header = FdtHeader.ReadFrom(data);

            ValidateHeader(header, data.Length, result);
            if (!result.IsValid)
                return result;

            ValidateMemoryReservations(data, header, result);
            ValidateStructureBlock(data, header, result);
            ValidateStringsBlock(data, header, result);

            return result;
        }

        private static void ValidateHeader(FdtHeader header, int dataLength, FdtCheckResult result)
        {
            if (header.TotalSize < FdtConstants.HeaderSize)
            {
                result.AddError(FdtErrorCode.Truncated, $"Total size ({header.TotalSize}) is smaller than minimum header size");
                return;
            }

            if (header.TotalSize > dataLength)
            {
                result.AddError(FdtErrorCode.Truncated, $"Total size ({header.TotalSize}) exceeds data length ({dataLength})");
                return;
            }

            if (!FdtVersionCompatibility.IsVersionSupported(header.Version))
            {
                result.AddError(FdtErrorCode.BadVersion, $"Unsupported FDT version: {header.Version}");
                return;
            }

            var expectedHeaderSize = (uint)FdtConstants.GetHeaderSize(header.Version);
            if (header.OffsetMemRsvmap < expectedHeaderSize)
            {
                result.AddError(FdtErrorCode.BadLayout, $"Memory reservation map offset ({header.OffsetMemRsvmap}) overlaps with header (size {expectedHeaderSize})");
            }

            if (header.Version >= 17 && header.SizeDtStruct == 0)
            {
                result.AddError(FdtErrorCode.BadStructure, "Structure block size is zero (v17+ requires non-zero size_dt_struct)");
            }
        }

        private static void ValidateMemoryReservations(ReadOnlySpan<byte> data, FdtHeader header, FdtCheckResult result)
        {
            var offset = (int)header.OffsetMemRsvmap;
            var endOffset = (int)header.TotalSize;

            if (offset > endOffset)
            {
                result.AddError(FdtErrorCode.BadOffset, $"Memory reservation map offset ({offset}) exceeds total size ({endOffset})");
                return;
            }

            while (offset + FdtConstants.MemoryReservationEntrySize <= endOffset)
            {
                var address = BinaryPrimitives.ReadUInt64BigEndian(data.Slice(offset));
                var size = BinaryPrimitives.ReadUInt64BigEndian(data.Slice(offset + 8));

                if (address == 0 && size == 0)
                    break;

                offset += FdtConstants.MemoryReservationEntrySize;
            }

            if (offset + FdtConstants.MemoryReservationEntrySize > endOffset)
            {
                result.AddError(FdtErrorCode.Truncated, "Memory reservation map is not properly terminated");
            }
        }

        private static void ValidateStructureBlock(ReadOnlySpan<byte> data, FdtHeader header, FdtCheckResult result)
        {
            var structOffset = (int)header.OffsetDtStruct;
            var structSize = header.Version >= 17 ? (int)header.SizeDtStruct : 0;

            if (structOffset > data.Length)
            {
                result.AddError(FdtErrorCode.BadOffset, $"Structure block offset ({structOffset}) exceeds data length");
                return;
            }

            var structEnd = structSize > 0 ? structOffset + structSize : data.Length;
            if (structEnd > data.Length)
            {
                result.AddError(FdtErrorCode.Truncated, "Structure block extends beyond data");
                return;
            }

            int offset = structOffset;
            int depth = 0;
            bool foundEnd = false;
            var stringsOffset = (int)header.OffsetDtStrings;
            var stringsSize = header.Version >= 3 ? (int)header.SizeDtStrings : 0;
            var stringsEnd = stringsOffset + stringsSize;

            while (offset + FdtConstants.TokenSize <= structEnd)
            {
                var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.TokenSize;

                if (token == FdtConstants.FdtEnd)
                {
                    foundEnd = true;
                    break;
                }

                if (token == FdtConstants.FdtNop)
                    continue;

                if (token == FdtConstants.FdtBeginNode)
                {
                    depth++;
                    while (offset < structEnd && data[offset] != 0)
                        offset++;
                    if (offset >= structEnd)
                    {
                        result.AddError(FdtErrorCode.Truncated, "Node name extends beyond structure block");
                        return;
                    }
                    offset++;
                    offset = Align4(offset);
                    continue;
                }

                if (token == FdtConstants.FdtEndNode)
                {
                    depth--;
                    if (depth < 0)
                    {
                        result.AddError(FdtErrorCode.BadStructure, "Unmatched FDT_END_NODE token");
                        return;
                    }
                    continue;
                }

                if (token == FdtConstants.FdtProp)
                {
                    if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    {
                        result.AddError(FdtErrorCode.Truncated, "Property header extends beyond structure block");
                        return;
                    }

                    var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                    var nameoff = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset + 4));
                    offset += FdtConstants.PropertyHeaderSize;

                    if (offset + len > structEnd)
                    {
                        result.AddError(FdtErrorCode.Truncated, $"Property data (len={len}) extends beyond structure block");
                        return;
                    }

                    offset += len;
                    offset = Align4(offset);

                    if (stringsSize > 0 && nameoff >= stringsSize)
                    {
                        result.AddError(FdtErrorCode.BadOffset, $"Property name offset ({nameoff}) exceeds strings block size ({stringsSize})");
                        continue;
                    }

                    if (stringsOffset + nameoff >= data.Length)
                    {
                        result.AddError(FdtErrorCode.BadOffset, $"Property name offset ({nameoff}) points beyond data");
                        continue;
                    }

                    int strEnd = stringsOffset + nameoff;
                    bool foundNull = false;
                    while (strEnd < data.Length)
                    {
                        if (data[strEnd] == 0)
                        {
                            foundNull = true;
                            break;
                        }
                        strEnd++;
                    }

                    if (!foundNull)
                    {
                        result.AddError(FdtErrorCode.BadValue, $"Property name at offset {nameoff} is not null-terminated");
                    }

                    continue;
                }

                result.AddError(FdtErrorCode.BadStructure, $"Unknown token 0x{token:X8} at offset {offset - 4}");
            }

            if (!foundEnd)
            {
                result.AddError(FdtErrorCode.Truncated, "Structure block does not end with FDT_END token");
            }

            if (depth != 0)
            {
                result.AddError(FdtErrorCode.BadStructure, $"Unbalanced node nesting: depth={depth} (expected 0)");
            }
        }

        private static void ValidateStringsBlock(ReadOnlySpan<byte> data, FdtHeader header, FdtCheckResult result)
        {
            if (header.Version < 3)
                return;

            if (header.SizeDtStrings == 0)
                return;

            var stringsOffset = (int)header.OffsetDtStrings;
            var stringsSize = (int)header.SizeDtStrings;

            if (stringsOffset + stringsSize > data.Length)
            {
                result.AddError(FdtErrorCode.Truncated, "Strings block extends beyond data");
                return;
            }

            if (stringsSize > 0 && data[stringsOffset + stringsSize - 1] != 0)
            {
                result.AddError(FdtErrorCode.BadValue, "Strings block does not end with a null terminator");
            }
        }

        private static int Align4(int offset)
        {
            return (offset + 3) & ~3;
        }
    }

    /// <summary>
    /// Represents the result of an FDT blob validation check.
    /// <para>表示FDT blob验证检查的结果。</para>
    /// </summary>
    public sealed class FdtCheckResult
    {
        private readonly List<(FdtErrorCode Code, string Message)> _errors = new();
        private readonly List<(FdtErrorCode Code, string Message)> _warnings = new();

        /// <summary>
        /// Gets a value indicating whether the FDT blob passed validation with no errors.
        /// <para>获取一个值，指示FDT blob是否通过验证且无错误。</para>
        /// </summary>
        public bool IsValid => _errors.Count == 0;

        /// <summary>
        /// Gets the collection of validation errors.
        /// <para>获取验证错误集合。</para>
        /// </summary>
        public IReadOnlyList<(FdtErrorCode Code, string Message)> Errors => _errors;

        /// <summary>
        /// Gets the collection of validation warnings.
        /// <para>获取验证警告集合。</para>
        /// </summary>
        public IReadOnlyList<(FdtErrorCode Code, string Message)> Warnings => _warnings;

        internal void AddError(FdtErrorCode code, string message)
        {
            _errors.Add((code, message));
        }

        internal void AddWarning(FdtErrorCode code, string message)
        {
            _warnings.Add((code, message));
        }
    }
}
