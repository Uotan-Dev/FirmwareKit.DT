namespace FirmwareKit.DT.Tests.Models;

public class FdtTokenTests
{
    [Fact]
    public void FdtBeginNode_ShouldHaveCorrectValue()
    {
        Assert.Equal(0x00000001u, (uint)FdtToken.FDT_BEGIN_NODE);
    }

    [Fact]
    public void FdtEndNode_ShouldHaveCorrectValue()
    {
        Assert.Equal(0x00000002u, (uint)FdtToken.FDT_END_NODE);
    }

    [Fact]
    public void FdtProp_ShouldHaveCorrectValue()
    {
        Assert.Equal(0x00000003u, (uint)FdtToken.FDT_PROP);
    }

    [Fact]
    public void FdtNop_ShouldHaveCorrectValue()
    {
        Assert.Equal(0x00000004u, (uint)FdtToken.FDT_NOP);
    }

    [Fact]
    public void FdtEnd_ShouldHaveCorrectValue()
    {
        Assert.Equal(0x00000009u, (uint)FdtToken.FDT_END);
    }
}
