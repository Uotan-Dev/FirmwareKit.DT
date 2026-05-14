namespace FirmwareKit.DT.Tests.Models;

public class MemoryReservationTests
{
    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        var mr = new MemoryReservation(0x10000000, 0x1000);

        Assert.Equal(0x10000000ul, mr.Address);
        Assert.Equal(0x1000ul, mr.Size);
    }

    [Fact]
    public void IsTerminator_ZeroEntry_ShouldReturnTrue()
    {
        var mr = new MemoryReservation(0, 0);
        Assert.True(mr.IsTerminator);
    }

    [Fact]
    public void IsTerminator_NonZeroEntry_ShouldReturnFalse()
    {
        var mr = new MemoryReservation(0x1000, 0);
        Assert.False(mr.IsTerminator);
    }

    [Fact]
    public void Equals_SameValues_ShouldBeEqual()
    {
        var mr1 = new MemoryReservation(0x1000, 0x2000);
        var mr2 = new MemoryReservation(0x1000, 0x2000);

        Assert.Equal(mr1, mr2);
        Assert.True(mr1 == mr2);
        Assert.False(mr1 != mr2);
    }

    [Fact]
    public void Equals_DifferentValues_ShouldNotBeEqual()
    {
        var mr1 = new MemoryReservation(0x1000, 0x2000);
        var mr2 = new MemoryReservation(0x1000, 0x3000);

        Assert.NotEqual(mr1, mr2);
        Assert.False(mr1 == mr2);
        Assert.True(mr1 != mr2);
    }

    [Fact]
    public void GetHashCode_SameValues_ShouldBeSame()
    {
        var mr1 = new MemoryReservation(0x1000, 0x2000);
        var mr2 = new MemoryReservation(0x1000, 0x2000);

        Assert.Equal(mr1.GetHashCode(), mr2.GetHashCode());
    }

    [Fact]
    public void ToString_ShouldFormatAsHex()
    {
        var mr = new MemoryReservation(0x10000000, 0x1000);
        var str = mr.ToString();

        Assert.Contains("10000000", str);
        Assert.Contains("1000", str);
    }

    [Fact]
    public void Equals_NullObject_ShouldReturnFalse()
    {
        var mr = new MemoryReservation(0x1000, 0x2000);
        Assert.False(mr.Equals(null));
    }

    [Fact]
    public void Equals_DifferentType_ShouldReturnFalse()
    {
        var mr = new MemoryReservation(0x1000, 0x2000);
        Assert.False(mr.Equals("not a reservation"));
    }
}
