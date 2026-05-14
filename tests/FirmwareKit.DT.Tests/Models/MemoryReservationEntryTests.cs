namespace FirmwareKit.DT.Tests.Models;

public class MemoryReservationEntryTests
{
    [Fact]
    public void FindMemoryReservation_ExistingAddress_ShouldReturnIndex()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);
        tree.AddMemoryReservation(0x2000, 0x200);

        var index = tree.FindMemoryReservation(0x2000);

        Assert.Equal(1, index);
    }

    [Fact]
    public void FindMemoryReservation_NonExistingAddress_ShouldReturnMinusOne()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);

        var index = tree.FindMemoryReservation(0x9999);

        Assert.Equal(-1, index);
    }

    [Fact]
    public void FindOverlappingMemoryReservation_OverlappingRange_ShouldReturnIndex()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);

        var index = tree.FindOverlappingMemoryReservation(0x1050, 0x100);

        Assert.Equal(0, index);
    }

    [Fact]
    public void FindOverlappingMemoryReservation_NonOverlappingRange_ShouldReturnMinusOne()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);

        var index = tree.FindOverlappingMemoryReservation(0x2000, 0x100);

        Assert.Equal(-1, index);
    }

    [Fact]
    public void FindOverlappingMemoryReservation_AdjacentRange_ShouldNotOverlap()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);

        var index = tree.FindOverlappingMemoryReservation(0x1100, 0x100);

        Assert.Equal(-1, index);
    }

    [Fact]
    public void RemoveMemoryReservationByAddress_ExistingAddress_ShouldRemove()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);
        tree.AddMemoryReservation(0x2000, 0x200);

        var result = tree.RemoveMemoryReservationByAddress(0x1000);

        Assert.True(result);
        Assert.Single(tree.MemoryReservations);
        Assert.Equal(0x2000ul, tree.MemoryReservations[0].Address);
    }

    [Fact]
    public void RemoveMemoryReservationByAddress_NonExistingAddress_ShouldReturnFalse()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);

        var result = tree.RemoveMemoryReservationByAddress(0x9999);

        Assert.False(result);
        Assert.Single(tree.MemoryReservations);
    }

    [Fact]
    public void UpdateMemoryReservation_ValidIndex_ShouldUpdate()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);

        var result = tree.UpdateMemoryReservation(0, 0x5000, 0x500);

        Assert.True(result);
        Assert.Equal(0x5000ul, tree.MemoryReservations[0].Address);
        Assert.Equal(0x500ul, tree.MemoryReservations[0].Size);
    }

    [Fact]
    public void UpdateMemoryReservation_InvalidIndex_ShouldReturnFalse()
    {
        var tree = new DeviceTree();
        tree.AddMemoryReservation(0x1000, 0x100);

        var result = tree.UpdateMemoryReservation(5, 0x5000, 0x500);

        Assert.False(result);
        Assert.Equal(0x1000ul, tree.MemoryReservations[0].Address);
    }

    [Fact]
    public void MemoryReservation_DtsRoundTrip_ShouldPreserveEntries()
    {
        var dts = """
            /dts-v1/;

            /memreserve/ 0x10000000 0x1000;
            /memreserve/ 0x20000000 0x2000;

            / {
            };
            """;

        var tree = DeviceTree.FromDts(dts);

        Assert.Equal(2, tree.MemoryReservations.Count);
        Assert.Equal(0x10000000ul, tree.MemoryReservations[0].Address);
        Assert.Equal(0x1000ul, tree.MemoryReservations[0].Size);
        Assert.Equal(0x20000000ul, tree.MemoryReservations[1].Address);
        Assert.Equal(0x2000ul, tree.MemoryReservations[1].Size);
    }
}
