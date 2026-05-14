namespace FirmwareKit.DT.Tests.Models;

public class EndiannessTests
{
    [Fact]
    public void Fdt32ToCpu_ShouldConvert()
    {
        uint bigEndian = 0x01020304;
        var result = Endianness.Fdt32ToCpu(bigEndian);
        if (BitConverter.IsLittleEndian)
            Assert.Equal(0x04030201u, result);
        else
            Assert.Equal(0x01020304u, result);
    }

    [Fact]
    public void CpuToFdt32_ShouldConvert()
    {
        uint hostOrder = 0x01020304;
        var result = Endianness.CpuToFdt32(hostOrder);
        if (BitConverter.IsLittleEndian)
            Assert.Equal(0x04030201u, result);
        else
            Assert.Equal(0x01020304u, result);
    }

    [Fact]
    public void Fdt64ToCpu_ShouldConvert()
    {
        ulong bigEndian = 0x0102030405060708;
        var result = Endianness.Fdt64ToCpu(bigEndian);
        if (BitConverter.IsLittleEndian)
            Assert.Equal(0x0807060504030201ul, result);
        else
            Assert.Equal(0x0102030405060708ul, result);
    }

    [Fact]
    public void CpuToFdt64_ShouldConvert()
    {
        ulong hostOrder = 0x0102030405060708;
        var result = Endianness.CpuToFdt64(hostOrder);
        if (BitConverter.IsLittleEndian)
            Assert.Equal(0x0807060504030201ul, result);
        else
            Assert.Equal(0x0102030405060708ul, result);
    }

    [Fact]
    public void ReadFdt32_WriteFdt32_RoundTrip_ShouldPreserveValue()
    {
        var data = new byte[4];
        uint original = 0x12345678;
        Endianness.WriteFdt32(data, 0, original);
        var result = Endianness.ReadFdt32(data, 0);
        Assert.Equal(original, result);
    }

    [Fact]
    public void ReadFdt64_RoundTrip_ShouldPreserveValue()
    {
        var data = new byte[8];
        ulong original = 0x0102030405060708;
        Endianness.WriteFdt64(data, 0, original);
        var result = Endianness.ReadFdt64(data, 0);
        Assert.Equal(original, result);
    }

    [Fact]
    public void ConvertFdt32Array_RoundTrip_ShouldPreserveValues()
    {
        uint[] original = { 0x12345678, 0xAABBCCDD };
        var bytes = Endianness.ConvertToFdt32Array(original);
        var result = Endianness.ConvertFdt32Array(bytes);
        Assert.Equal(original, result);
    }

    [Fact]
    public void ConvertFdt32Array_InvalidLength_ShouldThrow()
    {
        byte[] data = { 0x00, 0x00, 0x01 };
        Assert.Throws<ArgumentException>(() => Endianness.ConvertFdt32Array(data));
    }

    [Fact]
    public void ConvertToFdt32Array_ShouldReturnCorrectLength()
    {
        uint[] values = { 0x00000100, 0x00000200 };
        var result = Endianness.ConvertToFdt32Array(values);
        Assert.Equal(8, result.Length);
    }

    [Fact]
    public void IsBigEndian_ShouldReturnConsistentValue()
    {
        Assert.Equal(!BitConverter.IsLittleEndian, Endianness.IsBigEndian);
    }

    [Fact]
    public void EnsureProperEndianness_CellFormat_ShouldConvert()
    {
        byte[] data = { 0x00, 0x00, 0x01, 0x00 };
        var result = Endianness.EnsureProperEndianness(data, PropertyValueFormat.Cell);
        Assert.Equal(4, result.Length);
    }

    [Fact]
    public void EnsureProperEndianness_CellArrayFormat_ShouldConvert()
    {
        byte[] data = { 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x02, 0x00 };
        var result = Endianness.EnsureProperEndianness(data, PropertyValueFormat.CellArray);
        Assert.Equal(8, result.Length);
    }

    [Fact]
    public void EnsureProperEndianness_StringFormat_ShouldNotConvert()
    {
        byte[] data = { 0x01, 0x02, 0x03 };
        var result = Endianness.EnsureProperEndianness(data, PropertyValueFormat.String);
        Assert.Equal(data, result);
    }

    [Fact]
    public void EnsureProperEndianness_NullValue_ShouldReturnNull()
    {
        byte[]? data = null;
        var result = Endianness.EnsureProperEndianness(data!, PropertyValueFormat.String);
        Assert.Null(result);
    }

    [Fact]
    public void EnsureProperEndianness_EmptyValue_ShouldReturnEmpty()
    {
        var data = Array.Empty<byte>();
        var result = Endianness.EnsureProperEndianness(data, PropertyValueFormat.String);
        Assert.Empty(result);
    }
}
