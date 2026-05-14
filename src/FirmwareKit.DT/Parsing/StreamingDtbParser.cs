using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Parsing
{
    /// <summary>
    /// Provides streaming parsing capabilities for large Device Tree Blob files.
    /// This implementation reduces memory usage by processing data in chunks.
    /// <para>提供大型设备树二进制文件的流式解析功能。此实现通过分块处理数据来减少内存使用。</para>
    /// </summary>
    public class StreamingDtbParser : IDisposable, IAsyncDisposable
    {
        private readonly Stream _stream;
        private readonly bool _leaveOpen;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the StreamingDtbParser class.
        /// <para>初始化 StreamingDtbParser 类的新实例。</para>
        /// </summary>
        /// <param name="stream">The stream containing the DTB data.<para>包含 DTB 数据的流。</para></param>
        /// <param name="leaveOpen">True to leave the stream open after disposal.<para>是否在释放后保持流打开。</para></param>
        public StreamingDtbParser(Stream stream, bool leaveOpen = false)
        {
            _stream = stream ?? throw new ArgumentNullException(nameof(stream));
            _leaveOpen = leaveOpen;

            if (!stream.CanRead)
                throw new ArgumentException("Stream must be readable", nameof(stream));
        }

        /// <summary>
        /// Parses the DTB stream asynchronously.
        /// <para>异步解析 DTB 流。</para>
        /// </summary>
        /// <returns>The parsed DeviceTree.<para>解析后的设备树。</para></returns>
        public async Task<DeviceTree> ParseAsync()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(StreamingDtbParser));

            var headerBuffer = new byte[FdtConstants.HeaderSize];
            var bytesRead = await _stream.ReadAsync(headerBuffer, 0, headerBuffer.Length);

            if (bytesRead != FdtConstants.HeaderSize)
                throw new InvalidFormatException("Incomplete FDT header");

            var header = FdtHeader.ReadFrom(headerBuffer);

            if (!header.IsValidMagic)
                throw new InvalidFormatException($"Invalid FDT magic: 0x{header.Magic:X8}");

            FdtVersionCompatibility.ValidateHeader(header);

            var tree = new DeviceTree
            {
                BootCpuId = header.BootCpuidPhys,
                Version = header.Version
            };

            await ParseMemoryReservationsAsync(tree, header);

            await ParseStructureAndStringsAsync(tree, header);

            return tree;
        }

        /// <summary>
        /// Validates the DTB header without parsing the entire tree.
        /// <para>验证 DTB 头部而不解析整棵树。</para>
        /// </summary>
        /// <returns>A validation result containing header information and any errors.<para>包含头部信息和任何错误的验证结果。</para></returns>
        public async Task<StreamingDtbValidationResult> ValidateHeaderAsync()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(StreamingDtbParser));

            var result = new StreamingDtbValidationResult();

            try
            {
                _stream.Seek(0, SeekOrigin.Begin);

                var headerBuffer = new byte[FdtConstants.HeaderSize];
                var bytesRead = await _stream.ReadAsync(headerBuffer, 0, headerBuffer.Length);

                if (bytesRead != FdtConstants.HeaderSize)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Incomplete FDT header: read {bytesRead} bytes, expected {FdtConstants.HeaderSize}");
                    return result;
                }

                var header = FdtHeader.ReadFrom(headerBuffer);
                result.Header = header;

                if (!header.IsValidMagic)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Invalid FDT magic: 0x{header.Magic:X8} (expected 0x{FdtConstants.FdtMagic:X8})");
                }

                if (header.Version < FdtConstants.FdtFirstSupportedVersion || header.Version > FdtConstants.FdtLastSupportedVersion)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Unsupported FDT version: {header.Version} (supported: {FdtConstants.FdtFirstSupportedVersion}-{FdtConstants.FdtLastSupportedVersion})");
                }

                if (header.Version < header.LastCompVersion)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Version ({header.Version}) is less than last compatible version ({header.LastCompVersion})");
                }

                if (header.OffsetMemRsvmap != 0 && header.OffsetMemRsvmap < FdtConstants.HeaderSize)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Memory reservation map offset (0x{header.OffsetMemRsvmap:X}) overlaps with header");
                }

                if (header.OffsetDtStruct != 0 && header.OffsetDtStruct < FdtConstants.HeaderSize)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Structure block offset (0x{header.OffsetDtStruct:X}) overlaps with header");
                }

                if (header.OffsetDtStrings != 0 && header.OffsetDtStrings < FdtConstants.HeaderSize)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Strings block offset (0x{header.OffsetDtStrings:X}) overlaps with header");
                }

                if (header.TotalSize == 0)
                {
                    result.IsValid = false;
                    result.Errors.Add("Total size is zero");
                }

                if (result.Errors.Count == 0)
                    result.IsValid = true;
            }
            catch (Exception ex)
            {
                result.IsValid = false;
                result.Errors.Add($"Error reading header: {ex.Message}");
            }

            return result;
        }

        /// <summary>
        /// Parses the DTB stream synchronously.
        /// <para>同步解析 DTB 流。</para>
        /// </summary>
        /// <returns>The parsed DeviceTree.<para>解析后的设备树。</para></returns>
        public DeviceTree Parse()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(StreamingDtbParser));

            var headerBuffer = new byte[FdtConstants.HeaderSize];
            var bytesRead = _stream.Read(headerBuffer, 0, headerBuffer.Length);

            if (bytesRead != FdtConstants.HeaderSize)
                throw new InvalidFormatException("Incomplete FDT header");

            var header = FdtHeader.ReadFrom(headerBuffer);

            if (!header.IsValidMagic)
                throw new InvalidFormatException($"Invalid FDT magic: 0x{header.Magic:X8}");

            FdtVersionCompatibility.ValidateHeader(header);

            var tree = new DeviceTree
            {
                BootCpuId = header.BootCpuidPhys,
                Version = header.Version
            };

            ParseMemoryReservations(tree, header);

            ParseStructureAndStrings(tree, header);

            return tree;
        }

        private async Task ParseMemoryReservationsAsync(DeviceTree tree, FdtHeader header)
        {
            if (header.OffsetMemRsvmap == 0 || header.SizeDtStruct == 0)
                return;

            _stream.Seek(header.OffsetMemRsvmap, SeekOrigin.Begin);

            var buffer = new byte[FdtConstants.MemoryReservationEntrySize];

            while (true)
            {
                var bytesRead = await _stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead != buffer.Length)
                    throw new InvalidFormatException("Incomplete memory reservation entry");

                var address = BinaryPrimitives.ReadUInt64BigEndian(buffer);
                var size = BinaryPrimitives.ReadUInt64BigEndian(buffer.AsSpan(8));

                if (address == 0 && size == 0)
                    break;

                tree.MemoryReservations.Add(new MemoryReservation(address, size));
            }
        }

        private void ParseMemoryReservations(DeviceTree tree, FdtHeader header)
        {
            if (header.OffsetMemRsvmap == 0 || header.SizeDtStruct == 0)
                return;

            _stream.Seek(header.OffsetMemRsvmap, SeekOrigin.Begin);

            var buffer = new byte[FdtConstants.MemoryReservationEntrySize];

            while (true)
            {
                var bytesRead = _stream.Read(buffer, 0, buffer.Length);
                if (bytesRead != buffer.Length)
                    throw new InvalidFormatException("Incomplete memory reservation entry");

                var address = BinaryPrimitives.ReadUInt64BigEndian(buffer);
                var size = BinaryPrimitives.ReadUInt64BigEndian(buffer.AsSpan(8));

                if (address == 0 && size == 0)
                    break;

                tree.MemoryReservations.Add(new MemoryReservation(address, size));
            }
        }

        private async Task ParseStructureAndStringsAsync(DeviceTree tree, FdtHeader header)
        {

            _stream.Seek(header.OffsetDtStrings, SeekOrigin.Begin);
            var stringsBuffer = new byte[header.SizeDtStrings];
            int totalRead = 0;
            while (totalRead < stringsBuffer.Length)
            {
                int read = await _stream.ReadAsync(stringsBuffer, totalRead, stringsBuffer.Length - totalRead);
                if (read == 0) break;
                totalRead += read;
            }

            _stream.Seek(header.OffsetDtStruct, SeekOrigin.Begin);

            var structBuffer = new byte[Math.Min((int)header.SizeDtStruct, 4096)];
            var bytesRemaining = (int)header.SizeDtStruct;

            tree.BeginBatchUpdate();
            tree.Root.SuppressIndexUpdates(true);

            try
            {
                var cursor = new StreamingDtbCursor(_stream, structBuffer, stringsBuffer);
                bytesRemaining = await cursor.ReadRootNodeAsync(tree.Root, bytesRemaining);
                await cursor.ParseIntoNodeAsync(tree.Root, bytesRemaining);
            }
            finally
            {
                tree.Root.SuppressIndexUpdates(false);
                tree.EndBatchUpdate();
            }
        }

        private void ParseStructureAndStrings(DeviceTree tree, FdtHeader header)
        {

            _stream.Seek(header.OffsetDtStrings, SeekOrigin.Begin);
            var stringsBuffer = new byte[header.SizeDtStrings];
            int totalRead = 0;
            while (totalRead < stringsBuffer.Length)
            {
                int read = _stream.Read(stringsBuffer, totalRead, stringsBuffer.Length - totalRead);
                if (read == 0) break;
                totalRead += read;
            }

            _stream.Seek(header.OffsetDtStruct, SeekOrigin.Begin);

            var structBuffer = new byte[Math.Min((int)header.SizeDtStruct, 4096)];
            var bytesRemaining = (int)header.SizeDtStruct;

            tree.BeginBatchUpdate();
            tree.Root.SuppressIndexUpdates(true);

            try
            {
                var cursor = new StreamingDtbCursor(_stream, structBuffer, stringsBuffer);
                bytesRemaining = cursor.ReadRootNode(tree.Root, bytesRemaining);
                cursor.ParseIntoNode(tree.Root, bytesRemaining);
            }
            finally
            {
                tree.Root.SuppressIndexUpdates(false);
                tree.EndBatchUpdate();
            }
        }

        /// <summary>
        /// Releases the resources used by the <see cref="StreamingDtbParser"/>.
        /// <para>释放<see cref="StreamingDtbParser"/>使用的资源。</para>
        /// </summary>
        public void Dispose()
        {
            if (!_disposed && !_leaveOpen)
            {
                _stream?.Dispose();
                _disposed = true;
            }
        }

        /// <summary>
        /// Asynchronously releases the resources used by the <see cref="StreamingDtbParser"/>.
        /// <para>异步释放<see cref="StreamingDtbParser"/>使用的资源。</para>
        /// </summary>
        /// <returns>A task representing the async dispose operation.<para>表示异步释放操作的任务。</para></returns>
        public async ValueTask DisposeAsync()
        {
            if (!_disposed && !_leaveOpen)
            {
                if (_stream is IAsyncDisposable asyncDisposable)
                    await asyncDisposable.DisposeAsync().ConfigureAwait(false);
                else
                    _stream?.Dispose();
                _disposed = true;
            }
        }
    }

    /// <summary>
    /// Cursor for streaming DTB structure block parsing.
    /// <para>用于流式 DTB 结构块解析的游标。</para>
    /// </summary>
    internal class StreamingDtbCursor
    {
        private readonly Stream _stream;
        private readonly byte[] _buffer;
        private readonly byte[] _stringsBuffer;
        private int _bufferOffset;
        private int _bufferLength;

        public StreamingDtbCursor(Stream stream, byte[] buffer, byte[] stringsBuffer)
        {
            _stream = stream;
            _buffer = buffer;
            _stringsBuffer = stringsBuffer;
        }

        public int ReadRootNode(DeviceTreeNode root, int bytesRemaining)
        {
            EnsureBytes(4);
            var tag = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_bufferOffset, 4));
            _bufferOffset += 4;
            bytesRemaining -= 4;

            if (tag != FdtConstants.FdtBeginNode)
                throw new InvalidFormatException($"Expected FDT_BEGIN_NODE token, got 0x{tag:X8}");

            var name = ReadString(bytesRemaining);
            var paddedNameLen = GetPaddedLength(name.Length + 1);
            var actualNameLen = name.Length + 1;
            var paddingToSkip = paddedNameLen - actualNameLen;

            for (int i = 0; i < paddingToSkip; i++)
            {
                EnsureBytes(1);
                _bufferOffset++;
            }

            bytesRemaining -= paddedNameLen;

            if (!string.IsNullOrEmpty(name))
            {
                var parts = name.Split(new[] { '@' }, 2);
                root.Name = parts[0];
                root.UnitAddress = parts.Length > 1 ? parts[1] : null;
            }

            return bytesRemaining;
        }

        /// <summary>
        /// Reads the root node from the DTB stream asynchronously.
        /// <para>异步从 DTB 流中读取根节点。</para>
        /// </summary>
        /// <param name="root">The root node to populate.<para>要填充的根节点。</para></param>
        /// <param name="bytesRemaining">The number of bytes remaining in the structure block.<para>结构块中剩余的字节数。</para></param>
        /// <returns>The number of bytes remaining after reading.<para>读取后剩余的字节数。</para></returns>
        public async Task<int> ReadRootNodeAsync(DeviceTreeNode root, int bytesRemaining)
        {
            await EnsureBytesAsync(4);
            var tag = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_bufferOffset, 4));
            _bufferOffset += 4;
            bytesRemaining -= 4;

            if (tag != FdtConstants.FdtBeginNode)
                throw new InvalidFormatException($"Expected FDT_BEGIN_NODE token, got 0x{tag:X8}");

            var name = await ReadStringAsync(bytesRemaining);
            var paddedNameLen = GetPaddedLength(name.Length + 1);
            var actualNameLen = name.Length + 1;
            var paddingToSkip = paddedNameLen - actualNameLen;

            for (int i = 0; i < paddingToSkip; i++)
            {
                await EnsureBytesAsync(1);
                _bufferOffset++;
            }

            bytesRemaining -= paddedNameLen;

            if (!string.IsNullOrEmpty(name))
            {
                var parts = name.Split(new[] { '@' }, 2);
                root.Name = parts[0];
                root.UnitAddress = parts.Length > 1 ? parts[1] : null;
            }

            return bytesRemaining;
        }

        /// <summary>
        /// Parses child nodes into the specified parent node asynchronously.
        /// <para>异步将子节点解析到指定的父节点中。</para>
        /// </summary>
        /// <param name="parent">The parent node to add children to.<para>要添加子节点的父节点。</para></param>
        /// <param name="bytesRemaining">The number of bytes remaining in the structure block.<para>结构块中剩余的字节数。</para></param>
        /// <returns>The number of bytes remaining after parsing.<para>解析后剩余的字节数。</para></returns>
        public async Task<int> ParseIntoNodeAsync(DeviceTreeNode parent, int bytesRemaining)
        {
            while (bytesRemaining > 0)
            {
                await EnsureBytesAsync(4);

                var tag = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_bufferOffset, 4));
                _bufferOffset += 4;
                bytesRemaining -= 4;

                switch (tag)
                {
                    case FdtConstants.FdtBeginNode:
                        bytesRemaining = await ParseNodeAsync(parent, bytesRemaining);
                        break;
                    case FdtConstants.FdtEndNode:
                        return bytesRemaining;
                    case FdtConstants.FdtProp:
                        bytesRemaining = await ParsePropertyAsync(parent, bytesRemaining);
                        break;
                    case FdtConstants.FdtNop:
                        break;
                    case FdtConstants.FdtEnd:
                        return bytesRemaining;
                    default:
                        throw new InvalidFormatException($"Unknown FDT tag: 0x{tag:X8}");
                }
            }

            return bytesRemaining;
        }

        public int ParseIntoNode(DeviceTreeNode parent, int bytesRemaining)
        {
            while (bytesRemaining > 0)
            {
                EnsureBytes(4);

                var tag = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_bufferOffset, 4));
                _bufferOffset += 4;
                bytesRemaining -= 4;

                switch (tag)
                {
                    case FdtConstants.FdtBeginNode:
                        bytesRemaining = ParseNode(parent, bytesRemaining);
                        break;
                    case FdtConstants.FdtEndNode:
                        return bytesRemaining;
                    case FdtConstants.FdtProp:
                        bytesRemaining = ParseProperty(parent, bytesRemaining);
                        break;
                    case FdtConstants.FdtNop:
                        break;
                    case FdtConstants.FdtEnd:
                        return bytesRemaining;
                    default:
                        throw new InvalidFormatException($"Unknown FDT tag: 0x{tag:X8}");
                }
            }

            return bytesRemaining;
        }

        private async Task<int> ParseNodeAsync(DeviceTreeNode parent, int bytesRemaining)
        {
            var name = await ReadStringAsync(bytesRemaining);
            var paddedNameLen = GetPaddedLength(name.Length + 1);
            var actualNameLen = name.Length + 1;
            var paddingToSkip = paddedNameLen - actualNameLen;

            for (int i = 0; i < paddingToSkip; i++)
            {
                await EnsureBytesAsync(1);
                _bufferOffset++;
            }

            bytesRemaining -= paddedNameLen;

            string nodeName = name;
            string? unitAddress = null;
            var atIndex = name.IndexOf('@');
            if (atIndex >= 0)
            {
                nodeName = name.Substring(0, atIndex);
                unitAddress = name.Substring(atIndex + 1);
            }

            var node = new DeviceTreeNode { Name = nodeName, UnitAddress = unitAddress, Parent = parent };
            parent.AddChild(node);

            bytesRemaining = await ParseIntoNodeAsync(node, bytesRemaining);
            return bytesRemaining;
        }

        private int ParseNode(DeviceTreeNode parent, int bytesRemaining)
        {
            var name = ReadString(bytesRemaining);
            var paddedNameLen = GetPaddedLength(name.Length + 1);
            var actualNameLen = name.Length + 1;
            var paddingToSkip = paddedNameLen - actualNameLen;

            for (int i = 0; i < paddingToSkip; i++)
            {
                EnsureBytes(1);
                _bufferOffset++;
            }

            bytesRemaining -= paddedNameLen;

            string nodeName = name;
            string? unitAddress = null;
            var atIndex = name.IndexOf('@');
            if (atIndex >= 0)
            {
                nodeName = name.Substring(0, atIndex);
                unitAddress = name.Substring(atIndex + 1);
            }

            var node = new DeviceTreeNode { Name = nodeName, UnitAddress = unitAddress, Parent = parent };
            parent.AddChild(node);

            bytesRemaining = ParseIntoNode(node, bytesRemaining);
            return bytesRemaining;
        }

        private async Task<int> ParsePropertyAsync(DeviceTreeNode parent, int bytesRemaining)
        {
            await EnsureBytesAsync(8);

            var len = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_bufferOffset, 4));
            _bufferOffset += 4;
            bytesRemaining -= 4;

            var nameoff = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_bufferOffset, 4));
            _bufferOffset += 4;
            bytesRemaining -= 4;

            var name = GetStringFromTable(nameoff);
            var value = await ReadBytesAsync((int)len, bytesRemaining);

            var paddedLen = GetPaddedLength((int)len);
            var paddingToSkip = paddedLen - (int)len;
            for (int i = 0; i < paddingToSkip; i++)
            {
                await EnsureBytesAsync(1);
                _bufferOffset++;
            }

            bytesRemaining -= paddedLen;

            parent.SetProperty(name, value);
            return bytesRemaining;
        }

        private int ParseProperty(DeviceTreeNode parent, int bytesRemaining)
        {
            EnsureBytes(8);

            var len = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_bufferOffset, 4));
            _bufferOffset += 4;
            bytesRemaining -= 4;

            var nameoff = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_bufferOffset, 4));
            _bufferOffset += 4;
            bytesRemaining -= 4;

            var name = GetStringFromTable(nameoff);
            var value = ReadBytes((int)len, bytesRemaining);

            var paddedLen = GetPaddedLength((int)len);
            var paddingToSkip = paddedLen - (int)len;
            for (int i = 0; i < paddingToSkip; i++)
            {
                EnsureBytes(1);
                _bufferOffset++;
            }

            bytesRemaining -= paddedLen;

            parent.SetProperty(name, value);
            return bytesRemaining;
        }

        private async Task FillBufferAsync(int bytesRemaining)
        {
            var bytesToRead = Math.Min(_buffer.Length, bytesRemaining);
            _bufferLength = await _stream.ReadAsync(_buffer, 0, bytesToRead);
            _bufferOffset = 0;
        }

        private void FillBuffer(int bytesRemaining)
        {
            var bytesToRead = Math.Min(_buffer.Length, bytesRemaining);
            _bufferLength = _stream.Read(_buffer, 0, bytesToRead);
            _bufferOffset = 0;
        }

        private async Task<string> ReadStringAsync(int bytesRemaining)
        {
            var buffer = new byte[256];
            var index = 0;

            while (bytesRemaining > 0 && index < buffer.Length)
            {
                await EnsureBytesAsync(1);

                buffer[index] = _buffer[_bufferOffset];
                _bufferOffset++;
                bytesRemaining--;

                if (buffer[index] == 0)
                    break;

                index++;
            }

            return System.Text.Encoding.UTF8.GetString(buffer, 0, index);
        }

        private string ReadString(int bytesRemaining)
        {
            var buffer = new byte[256];
            var index = 0;

            while (bytesRemaining > 0 && index < buffer.Length)
            {
                EnsureBytes(1);

                buffer[index] = _buffer[_bufferOffset];
                _bufferOffset++;
                bytesRemaining--;

                if (buffer[index] == 0)
                    break;

                index++;
            }

            return System.Text.Encoding.UTF8.GetString(buffer, 0, index);
        }

        private async Task<byte[]> ReadBytesAsync(int length, int bytesRemaining)
        {
            var result = new byte[length];
            var bytesRead = 0;

            while (bytesRead < length && bytesRemaining > 0)
            {
                await EnsureBytesAsync(1);

                var bytesToCopy = Math.Min(length - bytesRead, _bufferLength - _bufferOffset);
                Array.Copy(_buffer, _bufferOffset, result, bytesRead, bytesToCopy);

                bytesRead += bytesToCopy;
                _bufferOffset += bytesToCopy;
                bytesRemaining -= bytesToCopy;
            }

            return result;
        }

        private byte[] ReadBytes(int length, int bytesRemaining)
        {
            var result = new byte[length];
            var bytesRead = 0;

            while (bytesRead < length && bytesRemaining > 0)
            {
                EnsureBytes(1);

                var bytesToCopy = Math.Min(length - bytesRead, _bufferLength - _bufferOffset);
                Array.Copy(_buffer, _bufferOffset, result, bytesRead, bytesToCopy);

                bytesRead += bytesToCopy;
                _bufferOffset += bytesToCopy;
                bytesRemaining -= bytesToCopy;
            }

            return result;
        }

        private string GetStringFromTable(uint offset)
        {
            if (offset >= _stringsBuffer.Length)
            {

                return string.Empty;
            }

            var end = offset;
            while (end < _stringsBuffer.Length && _stringsBuffer[end] != 0)
            {
                end++;
            }

            return System.Text.Encoding.UTF8.GetString(_stringsBuffer, (int)offset, (int)(end - offset));
        }

        private static int GetPaddedLength(int length)
        {
            return (length + 3) & ~3;
        }

        private void EnsureBytes(int count)
        {
            if (_bufferOffset + count <= _bufferLength)
                return;

            var remaining = _bufferLength - _bufferOffset;
            if (remaining > 0)
            {
                Array.Copy(_buffer, _bufferOffset, _buffer, 0, remaining);
            }

            _bufferOffset = 0;
            _bufferLength = remaining;

            while (_bufferLength < count)
            {
                var bytesRead = _stream.Read(_buffer, _bufferLength, _buffer.Length - _bufferLength);
                if (bytesRead == 0)
                    break;
                _bufferLength += bytesRead;
            }
        }

        private async Task EnsureBytesAsync(int count)
        {
            if (_bufferOffset + count <= _bufferLength)
                return;

            var remaining = _bufferLength - _bufferOffset;
            if (remaining > 0)
            {
                Array.Copy(_buffer, _bufferOffset, _buffer, 0, remaining);
            }

            _bufferOffset = 0;
            _bufferLength = remaining;

            while (_bufferLength < count)
            {
                var bytesRead = await _stream.ReadAsync(_buffer, _bufferLength, _buffer.Length - _bufferLength);
                if (bytesRead == 0)
                    break;
                _bufferLength += bytesRead;
            }
        }
    }

    /// <summary>
    /// Represents the result of a streaming DTB header validation.
    /// <para>表示流式 DTB 头部验证的结果。</para>
    /// </summary>
    public sealed class StreamingDtbValidationResult
    {
        /// <summary>
        /// Gets a value indicating whether the DTB header is valid.
        /// <para>获取一个值，指示 DTB 头部是否有效。</para>
        /// </summary>
        public bool IsValid { get; internal set; }

        /// <summary>
        /// Gets the parsed FDT header, or null if the header could not be read.
        /// <para>获取解析后的 FDT 头部，如果无法读取则为null。</para>
        /// </summary>
        public FdtHeader? Header { get; internal set; }

        /// <summary>
        /// Gets the list of validation errors.
        /// <para>获取验证错误列表。</para>
        /// </summary>
        public List<string> Errors { get; } = new List<string>();

        /// <summary>
        /// Returns a string representation of the validation result.
        /// <para>返回验证结果的字符串表示。</para>
        /// </summary>
        public override string ToString()
        {
            if (IsValid)
                return "Valid DTB header";

            return $"Invalid DTB header: {string.Join("; ", Errors)}";
        }
    }
}
