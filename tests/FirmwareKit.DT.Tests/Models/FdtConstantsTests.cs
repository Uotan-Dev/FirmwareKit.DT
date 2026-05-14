namespace FirmwareKit.DT.Tests.Models;

public class FdtConstantsTests
{
    [Fact]
    public void FdtMagic_ShouldBeD00DFEED()
    {
        Assert.Equal(0xD00DFEEDu, FdtConstants.FdtMagic);
    }

    [Fact]
    public void HeaderSize_ShouldBe40()
    {
        Assert.Equal(40, FdtConstants.HeaderSize);
    }

    [Fact]
    public void FdtVersion_ShouldBe17()
    {
        Assert.Equal(17u, FdtConstants.FdtVersion);
    }

    [Fact]
    public void FdtLastCompVersion_ShouldBe16()
    {
        Assert.Equal(16u, FdtConstants.FdtLastCompVersion);
    }

    [Fact]
    public void Alignment_ShouldBe4()
    {
        Assert.Equal(4, FdtConstants.Alignment);
    }

    [Fact]
    public void MemoryReservationAlignment_ShouldBe8()
    {
        Assert.Equal(8, FdtConstants.MemoryReservationAlignment);
    }

    [Fact]
    public void MemoryReservationEntrySize_ShouldBe16()
    {
        Assert.Equal(16, FdtConstants.MemoryReservationEntrySize);
    }
}
