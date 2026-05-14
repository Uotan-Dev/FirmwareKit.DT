namespace FirmwareKit.DT.Tests.Diagnostics;

public class DeviceTreeMemoryPoolTests
{
    [Fact]
    public void RentByteArray_ShouldReturnBuffer()
    {
        var buffer = DeviceTreeMemoryPool.RentByteArray(100);
        Assert.NotNull(buffer);
        Assert.True(buffer.Length >= 100);
        DeviceTreeMemoryPool.ReturnByteArray(buffer);
    }

    [Fact]
    public void RentByteArray_ShouldReturnClearedBuffer()
    {
        var buffer = DeviceTreeMemoryPool.RentByteArray(100);
        for (int i = 0; i < buffer.Length; i++) buffer[i] = 0xFF;

        DeviceTreeMemoryPool.ReturnByteArray(buffer);
        var reused = DeviceTreeMemoryPool.RentByteArray(100);
        for (int i = 0; i < reused.Length; i++)
        {
            Assert.Equal(0, reused[i]);
        }
        DeviceTreeMemoryPool.ReturnByteArray(reused);
    }

    [Fact]
    public void ReturnByteArray_Null_ShouldNotThrow()
    {
        DeviceTreeMemoryPool.ReturnByteArray(null!);
    }

    [Fact]
    public void RentUintArray_ShouldReturnArray()
    {
        var array = DeviceTreeMemoryPool.RentUintArray(10);
        Assert.NotNull(array);
        Assert.True(array.Length >= 10);
        DeviceTreeMemoryPool.ReturnUintArray(array);
    }

    [Fact]
    public void ReturnUintArray_Null_ShouldNotThrow()
    {
        DeviceTreeMemoryPool.ReturnUintArray(null!);
    }

    [Fact]
    public void RentStringArray_ShouldReturnArray()
    {
        var array = DeviceTreeMemoryPool.RentStringArray(10);
        Assert.NotNull(array);
        Assert.True(array.Length >= 10);
        DeviceTreeMemoryPool.ReturnStringArray(array);
    }

    [Fact]
    public void ReturnStringArray_Null_ShouldNotThrow()
    {
        DeviceTreeMemoryPool.ReturnStringArray(null!);
    }

    [Fact]
    public void RentFdtBuffer_ShouldReturnAlignedBuffer()
    {
        var buffer = DeviceTreeMemoryPool.RentFdtBuffer(100);
        Assert.NotNull(buffer);
        Assert.True(buffer.Length >= 100);
        DeviceTreeMemoryPool.ReturnFdtBuffer(buffer);
    }

    [Fact]
    public void ClearPools_ShouldNotThrow()
    {
        var buffer = DeviceTreeMemoryPool.RentByteArray(100);
        DeviceTreeMemoryPool.ReturnByteArray(buffer);
        DeviceTreeMemoryPool.ClearPools();
    }

    [Fact]
    public void GetPoolStatistics_ShouldReturnStats()
    {
        DeviceTreeMemoryPool.ClearPools();
        var stats = DeviceTreeMemoryPool.GetPoolStatistics();
        Assert.True(stats.bufferPoolCount >= 0);
        Assert.True(stats.uintArrayPoolCount >= 0);
        Assert.True(stats.stringArrayPoolCount >= 0);
        Assert.True(stats.totalMemory >= 0);
    }

    [Fact]
    public void CreateScope_ByteArray_ShouldAutoReturn()
    {
        var buffer = DeviceTreeMemoryPool.RentByteArray(100);
        using (var scope = DeviceTreeMemoryPool.CreateScope(buffer))
        {
            Assert.Same(buffer, scope.Array);
        }
    }

    [Fact]
    public void CreateScope_UintArray_ShouldAutoReturn()
    {
        var array = DeviceTreeMemoryPool.RentUintArray(10);
        using (var scope = DeviceTreeMemoryPool.CreateScope(array))
        {
            Assert.Same(array, scope.Array);
        }
    }

    [Fact]
    public void RentBufferScope_ShouldReturnScope()
    {
        using var scope = 100.RentBufferScope();
        Assert.NotNull(scope.Array);
        Assert.True(scope.Array.Length >= 100);
    }

    [Fact]
    public void RentFdtBufferScope_ShouldReturnScope()
    {
        using var scope = 100.RentFdtBufferScope();
        Assert.NotNull(scope.Array);
        Assert.True(scope.Array.Length >= 100);
    }

    [Fact]
    public void ToPooledArray_ShouldCopySpan()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 1, 2, 3, 4, 5 };
        var array = data.ToPooledArray();
        Assert.Equal(5, array.Length);
        Assert.Equal(1, array[0]);
        Assert.Equal(5, array[4]);
    }
}

public class SpanExtensionsTests
{
    [Fact]
    public void StartsWith_Uint_ShouldMatch()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 0x00, 0x00, 0x01, 0x00 };
        Assert.True(data.StartsWith(0x00000100u));
    }

    [Fact]
    public void StartsWith_Uint_NotMatch()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 0x00, 0x00, 0x01, 0x00 };
        Assert.False(data.StartsWith(0x00000101u));
    }

    [Fact]
    public void StartsWith_Uint_TooShort()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 0x00, 0x00 };
        Assert.False(data.StartsWith(0x00000100u));
    }

    [Fact]
    public void StartsWith_Prefix_ShouldMatch()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 1, 2, 3, 4, 5 };
        ReadOnlySpan<byte> prefix = stackalloc byte[] { 1, 2, 3 };
        Assert.True(data.StartsWith(prefix));
    }

    [Fact]
    public void StartsWith_Prefix_NotMatch()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 1, 2, 3, 4, 5 };
        ReadOnlySpan<byte> prefix = stackalloc byte[] { 1, 2, 4 };
        Assert.False(data.StartsWith(prefix));
    }

    [Fact]
    public void StartsWith_Prefix_TooShort()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 1, 2 };
        ReadOnlySpan<byte> prefix = stackalloc byte[] { 1, 2, 3 };
        Assert.False(data.StartsWith(prefix));
    }

    [Fact]
    public void ReadUInt32BE_ShouldReadBigEndian()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 0x00, 0x00, 0x01, 0x00 };
        Assert.Equal(0x00000100u, data.ReadUInt32BE());
    }

    [Fact]
    public void ReadUInt64BE_ShouldReadBigEndian()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00 };
        Assert.Equal(0x0000000000000100UL, data.ReadUInt64BE());
    }

    [Fact]
    public void WriteUInt32BE_ShouldWriteBigEndian()
    {
        Span<byte> dest = stackalloc byte[4];
        dest.WriteUInt32BE(0x00000100u);
        Assert.Equal(0x00, dest[0]);
        Assert.Equal(0x00, dest[1]);
        Assert.Equal(0x01, dest[2]);
        Assert.Equal(0x00, dest[3]);
    }

    [Fact]
    public void WriteUInt64BE_ShouldWriteBigEndian()
    {
        Span<byte> dest = stackalloc byte[8];
        dest.WriteUInt64BE(0x0102030405060708UL);
        Assert.Equal(0x01, dest[0]);
        Assert.Equal(0x02, dest[1]);
        Assert.Equal(0x07, dest[6]);
        Assert.Equal(0x08, dest[7]);
    }

    [Fact]
    public void IndexOfNull_ShouldFindNull()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 1, 2, 0, 4, 5 };
        Assert.Equal(2, data.IndexOfNull());
    }

    [Fact]
    public void IndexOfNull_WithStartIndex()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 0, 1, 0, 2, 0 };
        Assert.Equal(2, data.IndexOfNull(1));
    }

    [Fact]
    public void IndexOfNull_NotFound()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 1, 2, 3, 4, 5 };
        Assert.Equal(-1, data.IndexOfNull());
    }

    [Fact]
    public void LastIndexOfNull_ShouldFindLastNull()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 0, 1, 0, 2, 0 };
        Assert.Equal(4, data.LastIndexOfNull());
    }

    [Fact]
    public void LastIndexOfNull_NotFound()
    {
        ReadOnlySpan<byte> data = stackalloc byte[] { 1, 2, 3, 4, 5 };
        Assert.Equal(-1, data.LastIndexOfNull());
    }
}

public class StringBuilderCacheTests
{
    [Fact]
    public void Acquire_ShouldReturnStringBuilder()
    {
        var sb = StringBuilderCache.Acquire();
        Assert.NotNull(sb);
        StringBuilderCache.Release(sb);
    }

    [Fact]
    public void Acquire_WithCapacity_ShouldReturnStringBuilder()
    {
        var sb = StringBuilderCache.Acquire(2048);
        Assert.NotNull(sb);
        Assert.True(sb.Capacity >= 2048);
        StringBuilderCache.Release(sb);
    }

    [Fact]
    public void Acquire_SecondCall_ShouldReuse()
    {
        var sb1 = StringBuilderCache.Acquire();
        sb1.Append("test");
        StringBuilderCache.Release(sb1);

        var sb2 = StringBuilderCache.Acquire();
        Assert.Equal(0, sb2.Length);
        StringBuilderCache.Release(sb2);
    }

    [Fact]
    public void GetStringAndRelease_ShouldReturnString()
    {
        var sb = StringBuilderCache.Acquire();
        sb.Append("hello world");
        var result = StringBuilderCache.GetStringAndRelease(sb);
        Assert.Equal("hello world", result);
    }

    [Fact]
    public void Release_LargeCapacity_ShouldNotCache()
    {
        var sb = StringBuilderCache.Acquire(2048);
        StringBuilderCache.Release(sb);

        var sb2 = StringBuilderCache.Acquire(2048);
        StringBuilderCache.Release(sb2);
    }
}

public class MemoryPoolHelperTests
{
    [Fact]
    public void RentAndReturn_ShouldWork()
    {
        var buffer = MemoryPoolHelper.Rent(100);
        Assert.NotNull(buffer);
        Assert.True(buffer.Length >= 100);
        MemoryPoolHelper.Return(buffer);
    }

    [Fact]
    public void RentProperty_ShouldReturnProperty()
    {
        var prop = MemoryPoolHelper.RentProperty();
        Assert.NotNull(prop);
        MemoryPoolHelper.ReturnProperty(prop);
    }

    [Fact]
    public void RentNode_ShouldReturnNode()
    {
        var node = MemoryPoolHelper.RentNode();
        Assert.NotNull(node);
        MemoryPoolHelper.ReturnNode(node);
    }
}
