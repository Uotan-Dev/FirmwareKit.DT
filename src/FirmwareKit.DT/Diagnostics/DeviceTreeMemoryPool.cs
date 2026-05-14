using FirmwareKit.DT.Models;
using System.Buffers;
using System.Collections.Concurrent;

namespace FirmwareKit.DT.Diagnostics
{
    /// <summary>
    /// Provides a memory pool for efficient Device Tree operations.
    /// This reduces memory allocation overhead for frequent operations.
    /// <para>提供用于高效设备树操作的内存池。减少频繁操作的内存分配开销。</para>
    /// </summary>
    public static class DeviceTreeMemoryPool
    {
        private static readonly ConcurrentDictionary<int, ConcurrentBag<byte[]>> _bufferPools = new();
        private static readonly ConcurrentDictionary<int, ConcurrentBag<uint[]>> _uintArrayPools = new();
        private static readonly ConcurrentDictionary<int, ConcurrentBag<string[]>> _stringArrayPools = new();

        /// <summary>
        /// Rents a byte array of the specified size from the pool.
        /// <para>从池中租用指定大小的字节数组。</para>
        /// </summary>
        /// <param name="size">The size of the byte array to rent.<para>要租用的字节数组大小。</para></param>
        /// <returns>A byte array from the pool.<para>来自池的字节数组。</para></returns>
        public static byte[] RentByteArray(int size)
        {
            var pool = _bufferPools.GetOrAdd(size, _ => new ConcurrentBag<byte[]>());

            if (pool.TryTake(out var buffer))
            {
                Array.Clear(buffer, 0, buffer.Length);
                return buffer;
            }

            return ArrayPool<byte>.Shared.Rent(size);
        }

        /// <summary>
        /// Returns a byte array to the pool.
        /// <para>将字节数组归还到池中。</para>
        /// </summary>
        /// <param name="buffer">The buffer to return.<para>要归还的缓冲区。</para></param>
        public static void ReturnByteArray(byte[] buffer)
        {
            if (buffer == null)
                return;

            var size = buffer.Length;
            var pool = _bufferPools.GetOrAdd(size, _ => new ConcurrentBag<byte[]>());

            if (pool.Count < 10)
            {
                pool.Add(buffer);
            }
            else
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        /// <summary>
        /// Rents a uint array of the specified size from the pool.
        /// <para>从池中租用指定大小的uint数组。</para>
        /// </summary>
        /// <param name="size">The size of the uint array to rent.<para>要租用的uint数组大小。</para></param>
        /// <returns>A uint array from the pool.<para>来自池的uint数组。</para></returns>
        public static uint[] RentUintArray(int size)
        {
            var pool = _uintArrayPools.GetOrAdd(size, _ => new ConcurrentBag<uint[]>());

            if (pool.TryTake(out var array))
            {
                Array.Clear(array, 0, array.Length);
                return array;
            }

            return new uint[size];
        }

        /// <summary>
        /// Returns a uint array to the pool.
        /// <para>将uint数组归还到池中。</para>
        /// </summary>
        /// <param name="array">The array to return.<para>要归还的数组。</para></param>
        public static void ReturnUintArray(uint[] array)
        {
            if (array == null)
                return;

            var size = array.Length;
            var pool = _uintArrayPools.GetOrAdd(size, _ => new ConcurrentBag<uint[]>());

            if (pool.Count < 10)
            {
                pool.Add(array);
            }
        }

        /// <summary>
        /// Rents a string array of the specified size from the pool.
        /// <para>从池中租用指定大小的字符串数组。</para>
        /// </summary>
        /// <param name="size">The size of the string array to rent.<para>要租用的字符串数组大小。</para></param>
        /// <returns>A string array from the pool.<para>来自池的字符串数组。</para></returns>
        public static string[] RentStringArray(int size)
        {
            var pool = _stringArrayPools.GetOrAdd(size, _ => new ConcurrentBag<string[]>());

            if (pool.TryTake(out var array))
            {
                Array.Clear(array, 0, array.Length);
                return array;
            }

            return new string[size];
        }

        /// <summary>
        /// Returns a string array to the pool.
        /// <para>将字符串数组归还到池中。</para>
        /// </summary>
        /// <param name="array">The array to return.<para>要归还的数组。</para></param>
        public static void ReturnStringArray(string[] array)
        {
            if (array == null)
                return;

            var size = array.Length;
            var pool = _stringArrayPools.GetOrAdd(size, _ => new ConcurrentBag<string[]>());

            if (pool.Count < 10)
            {
                pool.Add(array);
            }
        }

        /// <summary>
        /// Rents a buffer specifically sized for FDT operations.
        /// <para>租用专门为FDT操作设置大小的缓冲区。</para>
        /// </summary>
        /// <param name="size">The required buffer size.<para>所需的缓冲区大小。</para></param>
        /// <param name="alignment">The required alignment.<para>所需的对齐方式。</para></param>
        /// <returns>An aligned buffer from the pool.<para>来自池的对齐缓冲区。</para></returns>
        public static byte[] RentFdtBuffer(int size, int alignment = FdtConstants.OverallAlignment)
        {
            var alignedSize = MemoryAlignment.AlignUp(size, alignment);
            var buffer = RentByteArray(alignedSize);

            var offset = MemoryAlignment.CalculateAlignmentOffset(buffer, alignment);
            if (offset > 0)
            {

                var alignedBuffer = new byte[size];
                Array.Copy(buffer, offset, alignedBuffer, 0, size);
                ReturnByteArray(buffer);
                return alignedBuffer;
            }

            return buffer;
        }

        /// <summary>
        /// Returns an FDT buffer to the pool.
        /// <para>将FDT缓冲区归还到池中。</para>
        /// </summary>
        /// <param name="buffer">The buffer to return.<para>要归还的缓冲区。</para></param>
        public static void ReturnFdtBuffer(byte[] buffer)
        {
            ReturnByteArray(buffer);
        }

        /// <summary>
        /// Clears all memory pools, releasing all pooled memory.
        /// <para>清除所有内存池，释放所有池化内存。</para>
        /// </summary>
        public static void ClearPools()
        {
            foreach (var pool in _bufferPools.Values)
            {
                while (pool.TryTake(out _)) { }
            }
            _bufferPools.Clear();

            foreach (var pool in _uintArrayPools.Values)
            {
                while (pool.TryTake(out _)) { }
            }
            _uintArrayPools.Clear();

            foreach (var pool in _stringArrayPools.Values)
            {
                while (pool.TryTake(out _)) { }
            }
            _stringArrayPools.Clear();
        }

        /// <summary>
        /// Gets statistics about the memory pool usage.
        /// <para>获取内存池使用统计信息。</para>
        /// </summary>
        /// <returns>A tuple containing pool statistics.<para>包含池统计信息的元组。</para></returns>
        public static (int bufferPoolCount, int uintArrayPoolCount, int stringArrayPoolCount, long totalMemory) GetPoolStatistics()
        {
            var bufferCount = _bufferPools.Sum(p => p.Value.Count);
            var uintArrayCount = _uintArrayPools.Sum(p => p.Value.Count);
            var stringArrayCount = _stringArrayPools.Sum(p => p.Value.Count);

            var totalMemory = _bufferPools.Sum(p => p.Key * p.Value.Count) +
                             _uintArrayPools.Sum(p => p.Key * sizeof(uint) * p.Value.Count) +
                             _stringArrayPools.Sum(p => p.Key * IntPtr.Size * p.Value.Count);

            return (bufferCount, uintArrayCount, stringArrayCount, totalMemory);
        }

        /// <summary>
        /// Creates a disposable scope that automatically returns rented arrays to the pool.
        /// <para>创建一个可释放的作用域，自动将租用的数组归还到池中。</para>
        /// </summary>
        /// <typeparam name="T">The type of array.<para>数组类型。</para></typeparam>
        /// <param name="array">The array to manage.<para>要管理的数组。</para></param>
        /// <returns>A disposable scope.<para>可释放的作用域。</para></returns>
        public static PoolScope<T> CreateScope<T>(T[] array) where T : struct
        {
            return new PoolScope<T>(array);
        }

        /// <summary>
        /// Disposable scope for automatic pool management.
        /// <para>用于自动池管理的可释放作用域。</para>
        /// </summary>
        /// <typeparam name="T">The type of array.<para>数组类型。</para></typeparam>
        public readonly struct PoolScope<T> : IDisposable where T : struct
        {
            private readonly T[] _array;

            /// <summary>
            /// Initializes a new instance of the <see cref="PoolScope{T}"/> struct.
            /// <para>初始化<see cref="PoolScope{T}"/>结构的新实例。</para>
            /// </summary>
            /// <param name="array">The pooled array.<para>池化的数组。</para></param>
            public PoolScope(T[] array)
            {
                _array = array;
            }

            /// <summary>
            /// Gets the pooled array.
            /// <para>获取池化的数组。</para>
            /// </summary>
            public T[] Array => _array;

            /// <summary>
            /// Returns the array to the pool.
            /// <para>将数组归还到池中。</para>
            /// </summary>
            public void Dispose()
            {
                if (_array is byte[] byteArray)
                {
                    ReturnByteArray(byteArray);
                }
                else if (_array is uint[] uintArray)
                {
                    ReturnUintArray(uintArray);
                }
            }
        }
    }

    /// <summary>
    /// Extension methods for memory pool operations.
    /// <para>内存池操作的扩展方法。</para>
    /// </summary>
    public static class MemoryPoolExtensions
    {
        /// <summary>
        /// Rents a buffer and returns it as a memory pool scope.
        /// <para>租用缓冲区并将其作为内存池作用域返回。</para>
        /// </summary>
        /// <param name="size">The size of the buffer to rent.<para>要租用的缓冲区大小。</para></param>
        /// <returns>A disposable scope containing the rented buffer.<para>包含租用缓冲区的可释放作用域。</para></returns>
        public static DeviceTreeMemoryPool.PoolScope<byte> RentBufferScope(this int size)
        {
            var buffer = DeviceTreeMemoryPool.RentByteArray(size);
            return DeviceTreeMemoryPool.CreateScope(buffer);
        }

        /// <summary>
        /// Rents an FDT buffer and returns it as a memory pool scope.
        /// <para>租用FDT缓冲区并将其作为内存池作用域返回。</para>
        /// </summary>
        /// <param name="size">The size of the buffer to rent.<para>要租用的缓冲区大小。</para></param>
        /// <param name="alignment">The required alignment.<para>所需的对齐方式。</para></param>
        /// <returns>A disposable scope containing the rented buffer.<para>包含租用缓冲区的可释放作用域。</para></returns>
        public static DeviceTreeMemoryPool.PoolScope<byte> RentFdtBufferScope(this int size, int alignment = FdtConstants.OverallAlignment)
        {
            var buffer = DeviceTreeMemoryPool.RentFdtBuffer(size, alignment);
            return DeviceTreeMemoryPool.CreateScope(buffer);
        }

        /// <summary>
        /// Converts a span to a pooled array.
        /// <para>将跨度转换为池化数组。</para>
        /// </summary>
        /// <typeparam name="T">The type of elements.<para>元素类型。</para></typeparam>
        /// <param name="span">The span to convert.<para>要转换的跨度。</para></param>
        /// <returns>A pooled array containing the span data.<para>包含跨度数据的池化数组。</para></returns>
        public static T[] ToPooledArray<T>(this ReadOnlySpan<T> span) where T : struct
        {
            var array = new T[span.Length];
            span.CopyTo(array);
            return array;
        }
    }
}
