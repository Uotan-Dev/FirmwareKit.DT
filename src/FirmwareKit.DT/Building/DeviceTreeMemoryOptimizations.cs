using FirmwareKit.DT.Models;
using System.Buffers;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text;

namespace FirmwareKit.DT.Building
{
    internal static class MemoryPoolHelper
    {
        private static readonly ArrayPool<byte> _bytePool = ArrayPool<byte>.Create();
        private static readonly ConcurrentQueue<DeviceTreeProperty> _propertyPool = new();
        private static readonly ConcurrentQueue<DeviceTreeNode> _nodePool = new();
        private const int MaxPoolSize = 1024;

        public static byte[] Rent(int minimumLength) => _bytePool.Rent(minimumLength);

        public static void Return(byte[] array) => _bytePool.Return(array);

        public static DeviceTreeProperty RentProperty()
        {
            if (_propertyPool.TryDequeue(out var prop))
                return prop;
            return new DeviceTreeProperty();
        }

        public static void ReturnProperty(DeviceTreeProperty property)
        {
            if (_propertyPool.Count < MaxPoolSize)
                _propertyPool.Enqueue(property);
        }

        public static DeviceTreeNode RentNode()
        {
            if (_nodePool.TryDequeue(out var node))
                return node;
            return new DeviceTreeNode();
        }

        public static void ReturnNode(DeviceTreeNode node)
        {
            if (_nodePool.Count < MaxPoolSize)
                _nodePool.Enqueue(node);
        }
    }

    /// <summary>
    /// Provides extension methods for working with spans of bytes.
    /// </summary>
    public static class SpanExtensions
    {
        /// <summary>
        /// Determines whether the span starts with the specified big-endian uint32 value.
        /// </summary>
        /// <param name="span">The span to check.</param>
        /// <param name="value">The uint32 value to compare against.</param>
        /// <returns>true if the span starts with the value; otherwise, false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool StartsWith(this ReadOnlySpan<byte> span, uint value)
        {
            if (span.Length < 4) return false;
            return BinaryPrimitives.ReadUInt32BigEndian(span) == value;
        }

        /// <summary>
        /// Determines whether the span starts with the specified prefix.
        /// </summary>
        /// <param name="span">The span to check.</param>
        /// <param name="prefix">The prefix to compare against.</param>
        /// <returns>true if the span starts with the prefix; otherwise, false.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool StartsWith(this ReadOnlySpan<byte> span, ReadOnlySpan<byte> prefix)
        {
            if (span.Length < prefix.Length) return false;
            return span.Slice(0, prefix.Length).SequenceEqual(prefix);
        }

        /// <summary>
        /// Reads a big-endian uint32 from the span.
        /// </summary>
        /// <param name="span">The span to read from.</param>
        /// <returns>The uint32 value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint ReadUInt32BE(this ReadOnlySpan<byte> span)
        {
            return BinaryPrimitives.ReadUInt32BigEndian(span);
        }

        /// <summary>
        /// Reads a big-endian uint64 from the span.
        /// </summary>
        /// <param name="span">The span to read from.</param>
        /// <returns>The uint64 value.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong ReadUInt64BE(this ReadOnlySpan<byte> span)
        {
            return BinaryPrimitives.ReadUInt64BigEndian(span);
        }

        /// <summary>
        /// Writes a big-endian uint32 to the span.
        /// </summary>
        /// <param name="span">The span to write to.</param>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteUInt32BE(this Span<byte> span, uint value)
        {
            BinaryPrimitives.WriteUInt32BigEndian(span, value);
        }

        /// <summary>
        /// Writes a big-endian uint64 to the span.
        /// </summary>
        /// <param name="span">The span to write to.</param>
        /// <param name="value">The value to write.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteUInt64BE(this Span<byte> span, ulong value)
        {
            BinaryPrimitives.WriteUInt64BigEndian(span, value);
        }

        /// <summary>
        /// Finds the index of the first null byte in the span.
        /// </summary>
        /// <param name="span">The span to search.</param>
        /// <param name="startIndex">The starting index for the search.</param>
        /// <returns>The index of the first null byte, or -1 if not found.</returns>
        public static int IndexOfNull(this ReadOnlySpan<byte> span, int startIndex = 0)
        {
            for (int i = startIndex; i < span.Length; i++)
            {
                if (span[i] == 0)
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Finds the index of the last null byte in the span.
        /// </summary>
        /// <param name="span">The span to search.</param>
        /// <returns>The index of the last null byte, or -1 if not found.</returns>
        public static int LastIndexOfNull(this ReadOnlySpan<byte> span)
        {
            for (int i = span.Length - 1; i >= 0; i--)
            {
                if (span[i] == 0)
                    return i;
            }
            return -1;
        }
    }

    /// <summary>
    /// Provides a cached StringBuilder for efficient string building operations.
    /// </summary>
    public static class StringBuilderCache
    {
        [ThreadStatic]
        private static StringBuilder? _cachedInstance;

        /// <summary>
        /// Acquires a StringBuilder with the specified capacity.
        /// </summary>
        /// <param name="capacity">The initial capacity of the StringBuilder.</param>
        /// <returns>A StringBuilder instance.</returns>
        public static StringBuilder Acquire(int capacity = 1024)
        {
            var sb = _cachedInstance;
            if (sb != null)
            {
                _cachedInstance = null;
                sb.Clear();
                if (sb.Capacity < capacity)
                    sb.Capacity = capacity;
                return sb;
            }
            return new StringBuilder(capacity);
        }

        /// <summary>
        /// Releases a StringBuilder back to the cache.
        /// </summary>
        /// <param name="sb">The StringBuilder to release.</param>
        public static void Release(StringBuilder sb)
        {
            if (sb.Capacity <= 1024)
            {
                _cachedInstance = sb;
            }
        }

        /// <summary>
        /// Gets the string from the StringBuilder and releases it back to the cache.
        /// </summary>
        /// <param name="sb">The StringBuilder to get the string from.</param>
        /// <returns>The string built by the StringBuilder.</returns>
        public static string GetStringAndRelease(StringBuilder sb)
        {
            string result = sb.ToString();
            Release(sb);
            return result;
        }
    }
}
