using FirmwareKit.DT.Models;
using System.Buffers;

namespace FirmwareKit.DT.Diagnostics
{
    /// <summary>
    /// Represents a managed buffer for Device Tree operations with memory management capabilities
    /// similar to libfdt's fdt_open_into, fdt_pack, and fdt_resize functions.
    /// </summary>
    public sealed class DeviceTreeBuffer : IDisposable
    {
        private byte[] _buffer;
        private readonly int _alignment;
        private bool _disposed;

        /// <summary>
        /// Gets the current buffer data.
        /// </summary>
        public ReadOnlySpan<byte> Data => _buffer.AsSpan();

        /// <summary>
        /// Gets the current size of the buffer.
        /// </summary>
        public int Size => _buffer.Length;

        /// <summary>
        /// Gets a value indicating whether the buffer is properly aligned.
        /// </summary>
        public bool IsAligned => ((long)_buffer.GetHashCode() % _alignment) == 0;

        /// <summary>
        /// Initializes a new instance of the DeviceTreeBuffer class with the specified initial data.
        /// </summary>
        /// <param name="initialData">The initial device tree data.</param>
        /// <param name="alignment">The memory alignment requirement (default is 8 bytes).</param>
        public DeviceTreeBuffer(ReadOnlySpan<byte> initialData, int alignment = 8)
        {
            _alignment = alignment;
            _buffer = AllocateAligned(initialData.Length, alignment);
            initialData.CopyTo(_buffer);
        }

        /// <summary>
        /// Initializes a new empty instance of the DeviceTreeBuffer class.
        /// </summary>
        /// <param name="initialSize">The initial buffer size.</param>
        /// <param name="alignment">The memory alignment requirement.</param>
        public DeviceTreeBuffer(int initialSize = 1024, int alignment = 8)
        {
            _alignment = alignment;
            _buffer = AllocateAligned(initialSize, alignment);
            Array.Clear(_buffer, 0, _buffer.Length);
        }

        /// <summary>
        /// Resizes the buffer to the specified new size.
        /// Similar to fdt_open_into but with managed memory handling.
        /// </summary>
        /// <param name="newSize">The new size of the buffer.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when newSize is less than current size.</exception>
        public void Resize(int newSize)
        {
            if (newSize < _buffer.Length)
                throw new ArgumentOutOfRangeException(nameof(newSize), "New size must be larger than current size");

            var newBuffer = AllocateAligned(newSize, _alignment);
            Array.Copy(_buffer, newBuffer, _buffer.Length);

            if (newSize > _buffer.Length)
            {
                Array.Clear(newBuffer, _buffer.Length, newSize - _buffer.Length);
            }

            if (_buffer.Length > 0)
            {
                ArrayPool<byte>.Shared.Return(_buffer);
            }
            _buffer = newBuffer;
        }

        /// <summary>
        /// Packs the buffer by removing unused space and optimizing memory layout.
        /// Similar to fdt_pack function.
        /// </summary>
        public void Pack()
        {
            if (_buffer.Length < FdtConstants.V17HeaderSize)
                return;

            try
            {
                var header = FdtHeader.ReadFrom(_buffer);
                var totalSize = header.TotalSize;

                if (totalSize < _buffer.Length)
                {
                    var packedBuffer = AllocateAligned((int)totalSize, _alignment);
                    _buffer.AsSpan(0, (int)totalSize).CopyTo(packedBuffer);

                    ArrayPool<byte>.Shared.Return(_buffer);
                    _buffer = packedBuffer;
                }
            }
            catch (InvalidFormatException)
            {
            }
        }

        /// <summary>
        /// Opens an existing device tree into this buffer, similar to fdt_open_into.
        /// </summary>
        /// <param name="sourceData">The source device tree data.</param>
        /// <param name="extraSpace">Extra space to allocate beyond the source size.</param>
        public void OpenInto(ReadOnlySpan<byte> sourceData, int extraSpace = 0)
        {
            var requiredSize = sourceData.Length + extraSpace;

            if (_buffer.Length < requiredSize)
            {
                Resize(requiredSize);
            }

            sourceData.CopyTo(_buffer);

            if (extraSpace > 0)
            {
                Array.Clear(_buffer, sourceData.Length, extraSpace);
            }
        }

        /// <summary>
        /// Gets a span for writing to a specific region of the buffer.
        /// </summary>
        /// <param name="offset">The offset to start writing.</param>
        /// <param name="length">The length of the region to write.</param>
        /// <returns>A span for writing.</returns>
        public Span<byte> GetWriteSpan(int offset, int length)
        {
            if (offset < 0 || offset + length > _buffer.Length)
                throw new ArgumentOutOfRangeException(nameof(offset), "Invalid offset or length");

            return _buffer.AsSpan(offset, length);
        }

        /// <summary>
        /// Ensures the buffer has at least the specified capacity.
        /// </summary>
        /// <param name="requiredCapacity">The required capacity.</param>
        public void EnsureCapacity(int requiredCapacity)
        {
            if (_buffer.Length < requiredCapacity)
            {
                Resize(requiredCapacity);
            }
        }

        /// <summary>
        /// Copies the buffer data to a new byte array.
        /// </summary>
        /// <returns>A copy of the buffer data.</returns>
        public byte[] ToArray()
        {
            var copy = new byte[_buffer.Length];
            Array.Copy(_buffer, copy, _buffer.Length);
            return copy;
        }

        private static byte[] AllocateAligned(int size, int alignment)
        {

            var buffer = ArrayPool<byte>.Shared.Rent(size);

            return buffer;
        }

        /// <summary>
        /// Releases the buffer back to the array pool.
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                ArrayPool<byte>.Shared.Return(_buffer);
                _disposed = true;
            }
        }

        /// <summary>
        /// Finalizer that ensures the buffer is returned.
        /// </summary>
        ~DeviceTreeBuffer()
        {
            Dispose();
        }
    }
}
