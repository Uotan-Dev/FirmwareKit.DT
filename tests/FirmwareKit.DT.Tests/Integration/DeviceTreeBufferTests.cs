namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeBufferTests
{
    [Fact]
    public void Buffer_AllocatesCorrectSize()
    {
        var buffer = new DeviceTreeBuffer(1024);
        Assert.Equal(1024, buffer.Size);
    }

    [Fact]
    public void Buffer_GetWriteSpanAndRead()
    {
        var buffer = new DeviceTreeBuffer(256);
        var data = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        var span = buffer.GetWriteSpan(0, 4);
        data.CopyTo(span);
        var read = buffer.Data.Slice(0, 4).ToArray();
        Assert.Equal(data, read);
    }

    [Fact]
    public void Buffer_Resize()
    {
        var buffer = new DeviceTreeBuffer(256);
        buffer.Resize(512);
        Assert.Equal(512, buffer.Size);
    }

    [Fact]
    public void Buffer_ToArray()
    {
        var buffer = new DeviceTreeBuffer(256);
        var arr = buffer.ToArray();
        Assert.NotNull(arr);
    }

    [Fact]
    public void Buffer_Pack()
    {
        var buffer = new DeviceTreeBuffer(256);
        buffer.Pack();
    }

    [Fact]
    public void Buffer_EnsureCapacity()
    {
        var buffer = new DeviceTreeBuffer(256);
        buffer.EnsureCapacity(512);
        Assert.True(buffer.Size >= 256);
    }
}
