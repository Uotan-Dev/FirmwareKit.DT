using FirmwareKit.DT.Models;
using System.Text;

namespace FirmwareKit.DT.Formatting
{
    /// <summary>
    /// Writes Device Tree data to a stream in DTB (Flattened Device Tree) binary format
    /// with minimal memory overhead, suitable for large device trees.
    /// <para>将设备树数据以DTB（扁平设备树）二进制格式写入流，内存开销最小，适用于大型设备树。</para>
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="DtbFormat.Write(DeviceTree)"/> which builds the entire DTB in memory
    /// before returning it as a byte array, <see cref="DtbStreamWriter"/> writes data incrementally
    /// to a stream. This reduces peak memory usage for large device trees.
    /// <para>与<see cref="DtbFormat.Write(DeviceTree)"/>在内存中构建整个DTB然后返回字节数组不同，
    /// <see cref="DtbStreamWriter"/>将数据增量写入流。这减少了大型设备树的峰值内存使用。</para>
    /// <example>
    /// <code>
    /// var tree = new DeviceTree();
    /// tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
    ///
    /// using var stream = File.Create("output.dtb");
    /// using var writer = new DtbStreamWriter(stream);
    /// writer.Write(tree);
    /// </code>
    /// </example>
    /// </remarks>
    public sealed class DtbStreamWriter : IDisposable
    {
        private readonly Stream _stream;
        private readonly bool _leaveOpen;
        private bool _disposed;
        private long _headerPosition;
        private readonly Dictionary<string, uint> _stringOffsets = new(StringComparer.Ordinal);
        private readonly List<byte> _stringsBuffer = new();
        private readonly byte[] _uint32Buffer = new byte[4];
        private readonly byte[] _uint64Buffer = new byte[8];

        /// <summary>
        /// Initializes a new instance of the <see cref="DtbStreamWriter"/> class
        /// that writes DTB data to the specified stream.
        /// <para>初始化<see cref="DtbStreamWriter"/>类的新实例，将DTB数据写入指定流。</para>
        /// </summary>
        /// <param name="stream">The stream to write DTB data to. The stream must be writable and seekable.
        /// <para>要写入DTB数据的流。流必须可写且可查找。</para></param>
        /// <param name="leaveOpen">If <c>true</c>, the stream is left open after the writer is disposed;
        /// otherwise, the stream is closed. The default is <c>false</c>.
        /// <para>如果为<c>true</c>，则在写入器释放后流保持打开；否则关闭流。默认为<c>false</c>。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <c>null</c>.
        /// <para><paramref name="stream"/>为<c>null</c>。</para></exception>
        /// <exception cref="ArgumentException">The stream is not writable or not seekable.
        /// <para>流不可写或不可查找。</para></exception>
        public DtbStreamWriter(Stream stream, bool leaveOpen = false)
        {
            _stream = stream ?? throw new ArgumentNullException(nameof(stream));

            if (!stream.CanWrite)
                throw new ArgumentException("Stream must be writable", nameof(stream));

            if (!stream.CanSeek)
                throw new ArgumentException("Stream must be seekable", nameof(stream));

            _leaveOpen = leaveOpen;
        }

        /// <summary>
        /// Writes the entire device tree to the stream in DTB binary format.
        /// <para>将整个设备树以DTB二进制格式写入流。</para>
        /// </summary>
        /// <param name="tree">The device tree to write.
        /// <para>要写入的设备树。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is <c>null</c>.
        /// <para><paramref name="tree"/>为<c>null</c>。</para></exception>
        /// <exception cref="ObjectDisposedException">The writer has been disposed.
        /// <para>写入器已被释放。</para></exception>
        public void Write(DeviceTree tree)
        {
            if (tree is null)
                throw new ArgumentNullException(nameof(tree));

            ThrowIfDisposed();

            CollectStrings(tree.Root);

            _stream.Seek(0, SeekOrigin.Begin);

            WriteHeaderPlaceholder();

            WriteMemoryReservations(tree);

            var structOffset = _stream.Position;
            WriteStructureBlock(tree.Root);
            WriteEndToken();
            var structEnd = _stream.Position;

            WriteStringsBlock();

            var totalSize = _stream.Position;

            WriteHeader(tree, (uint)structOffset, (uint)(structEnd - structOffset), (uint)totalSize);
        }

        /// <summary>
        /// Releases the resources used by the <see cref="DtbStreamWriter"/>,
        /// optionally leaving the underlying stream open.
        /// <para>释放<see cref="DtbStreamWriter"/>使用的资源，可选择保持底层流打开。</para>
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            if (!_leaveOpen)
                _stream.Dispose();

            _disposed = true;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(DtbStreamWriter));
        }

        private void WriteHeaderPlaceholder()
        {
            _headerPosition = _stream.Position;

            var placeholder = new byte[FdtConstants.HeaderSize];
            _stream.Write(placeholder, 0, placeholder.Length);
        }

        private void WriteHeader(DeviceTree tree, uint structOffset, uint structSize, uint totalSize)
        {
            var memRsvOffset = (uint)AlignUp(FdtConstants.HeaderSize, FdtConstants.MemoryReservationAlignment);
            var stringsSize = (uint)_stringsBuffer.Count;
            var stringsOffset = structOffset + structSize;

            var header = FdtHeader.CreateDefault();
            header.TotalSize = totalSize;
            header.OffsetMemRsvmap = memRsvOffset;
            header.OffsetDtStruct = structOffset;
            header.OffsetDtStrings = stringsOffset;
            header.SizeDtStruct = structSize;
            header.SizeDtStrings = stringsSize;
            header.BootCpuidPhys = tree.BootCpuId;

            var headerData = new byte[FdtConstants.HeaderSize];
            header.WriteTo(headerData);

            _stream.Seek(_headerPosition, SeekOrigin.Begin);
            _stream.Write(headerData, 0, headerData.Length);
        }

        private void WriteMemoryReservations(DeviceTree tree)
        {
            AlignTo8Bytes();

            foreach (var entry in tree.MemoryReservations)
            {
                BinaryPrimitives.WriteUInt64BigEndian(_uint64Buffer, entry.Address);
                _stream.Write(_uint64Buffer, 0, 8);

                BinaryPrimitives.WriteUInt64BigEndian(_uint64Buffer, entry.Size);
                _stream.Write(_uint64Buffer, 0, 8);
            }

            BinaryPrimitives.WriteUInt64BigEndian(_uint64Buffer, 0);
            _stream.Write(_uint64Buffer, 0, 8);
            BinaryPrimitives.WriteUInt64BigEndian(_uint64Buffer, 0);
            _stream.Write(_uint64Buffer, 0, 8);
        }

        private void WriteStructureBlock(DeviceTreeNode node)
        {
            WriteNodeStart(node);

            foreach (var prop in node.Properties)
            {
                WriteProperty(prop);
            }

            foreach (var child in node.Children)
            {
                WriteStructureBlock(child);
            }

            WriteNodeEnd();
        }

        private void WriteNodeStart(DeviceTreeNode node)
        {
            if (node.IsNop)
            {
                WriteUInt32(FdtConstants.FdtNop);
                return;
            }

            WriteUInt32(FdtConstants.FdtBeginNode);

            var name = string.IsNullOrEmpty(node.Name) ? string.Empty : node.FullName;
            var nameBytes = Encoding.UTF8.GetBytes(name);
            _stream.Write(nameBytes, 0, nameBytes.Length);
            _stream.WriteByte(0);

            AlignTo4Bytes();
        }

        private void WriteNodeEnd()
        {
            WriteUInt32(FdtConstants.FdtEndNode);
        }

        private void WriteProperty(DeviceTreeProperty prop)
        {
            if (prop.IsNop)
            {
                WriteUInt32(FdtConstants.FdtNop);
                return;
            }

            WriteUInt32(FdtConstants.FdtProp);

            var nameOffset = _stringOffsets[prop.Name];
            var value = prop.Value;

            WriteUInt32((uint)value.Length);
            WriteUInt32(nameOffset);

            if (value.Length > 0)
            {
                var valueArray = value.ToArray();
                _stream.Write(valueArray, 0, valueArray.Length);
                AlignTo4Bytes();
            }
        }

        private void WriteEndToken()
        {
            WriteUInt32(FdtConstants.FdtEnd);
        }

        private void WriteStringsBlock()
        {
            if (_stringsBuffer.Count > 0)
            {
                var data = _stringsBuffer.ToArray();
                _stream.Write(data, 0, data.Length);
            }
        }

        private void AlignTo4Bytes()
        {
            var position = _stream.Position;
            var padding = (int)((4 - (position % 4)) % 4);
            for (int i = 0; i < padding; i++)
                _stream.WriteByte(0);
        }

        private void AlignTo8Bytes()
        {
            var position = _stream.Position;
            var padding = (int)((8 - (position % 8)) % 8);
            for (int i = 0; i < padding; i++)
                _stream.WriteByte(0);
        }

        private void WriteUInt32(uint value)
        {
            BinaryPrimitives.WriteUInt32BigEndian(_uint32Buffer, value);
            _stream.Write(_uint32Buffer, 0, 4);
        }

        private uint AddString(string s)
        {
            if (_stringOffsets.TryGetValue(s, out var offset))
                return offset;

            offset = (uint)_stringsBuffer.Count;
            _stringOffsets[s] = offset;

            var bytes = Encoding.UTF8.GetBytes(s);
            foreach (var b in bytes)
                _stringsBuffer.Add(b);
            _stringsBuffer.Add(0);

            return offset;
        }

        private void CollectStrings(DeviceTreeNode node)
        {
            if (node.IsNop)
                return;

            foreach (var prop in node.Properties)
            {
                if (!prop.IsNop)
                    AddString(prop.Name);
            }

            foreach (var child in node.Children)
                CollectStrings(child);
        }

        private static long AlignUp(long value, int alignment)
        {
            return (value + alignment - 1) & ~(alignment - 1);
        }
    }
}
