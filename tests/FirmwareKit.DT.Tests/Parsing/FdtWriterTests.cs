using System.Text;

namespace FirmwareKit.DT.Tests.Parsing;

public class FdtWriterTests
{
    [Fact]
    public void Create_ShouldInitializeWriter()
    {
        using var writer = new FdtWriter(4096);
        Assert.Equal(FdtWriterState.Created, writer.State);
    }

    [Fact]
    public void BeginNode_ShouldChangeToWritingNodesState()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        Assert.Equal(FdtWriterState.WritingNodes, writer.State);
    }

    [Fact]
    public void EndNode_ShouldStayInWritingNodesState()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.EndNode();
        Assert.Equal(FdtWriterState.WritingNodes, writer.State);
    }

    [Fact]
    public void Property_InNode_ShouldChangeToWritingPropertiesState()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.Property("compatible", Encoding.UTF8.GetBytes("vendor,board"));
        Assert.Equal(FdtWriterState.WritingProperties, writer.State);
        writer.EndNode();
    }

    [Fact]
    public void Finish_AfterRootNode_ShouldReturnValidDtb()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.Property("compatible", Encoding.UTF8.GetBytes("vendor,board"));
        writer.EndNode();
        var data = writer.Finish();

        Assert.True(data.Length > 0);
        Assert.Equal(FdtWriterState.Finished, writer.State);

        var magic = BitConverter.ToUInt32(new byte[] { data[3], data[2], data[1], data[0] }, 0);
        Assert.Equal(0xD00DFEEDu, magic);
    }

    [Fact]
    public void Finish_ComplexTree_ShouldReturnValidDtb()
    {
        using var writer = new FdtWriter(8192);
        writer.BeginNode("");
        writer.PropertyCells("#address-cells", 1);
        writer.PropertyCells("#size-cells", 1);

        writer.BeginNode("memory@40000000");
        writer.PropertyString("device_type", "memory");
        writer.Property("reg", new byte[] { 0x40, 0x00, 0x00, 0x00, 0x00, 0x10, 0x00, 0x00 });
        writer.EndNode();

        writer.BeginNode("serial@10000");
        writer.PropertyString("compatible", "ns16550");
        writer.Property("reg", new byte[] { 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00 });
        writer.EndNode();

        writer.EndNode();
        var data = writer.Finish();

        Assert.True(data.Length > 0);

        var tree = DeviceTree.FromDtb(data);
        Assert.NotNull(tree);
        Assert.NotNull(tree.Root.FindChild("memory@40000000"));
        Assert.NotNull(tree.Root.FindChild("serial@10000"));
    }

    [Fact]
    public void Finish_WithMemoryReservations_ShouldIncludeReservations()
    {
        using var writer = new FdtWriter(4096);
        writer.AddReservemapEntry(0x10000000, 0x1000);
        writer.BeginNode("");
        writer.EndNode();
        var data = writer.Finish();

        var tree = DeviceTree.FromDtb(data);
        Assert.Single(tree.MemoryReservations);
        Assert.Equal(0x10000000ul, tree.MemoryReservations[0].Address);
        Assert.Equal(0x1000ul, tree.MemoryReservations[0].Size);
    }

    [Fact]
    public void PropertyString_ShouldWriteNullTerminatedString()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.PropertyString("compatible", "vendor,board");
        writer.EndNode();
        var data = writer.Finish();

        var tree = DeviceTree.FromDtb(data);
        var compatible = tree.Root.Property("compatible")?.AsString();
        Assert.Equal("vendor,board", compatible?.TrimEnd('\0'));
    }

    [Fact]
    public void PropertyCells_ShouldWriteBigEndianCells()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.PropertyCells("#address-cells", 2);
        writer.PropertyCells("#size-cells", 1);
        writer.EndNode();
        var data = writer.Finish();

        var tree = DeviceTree.FromDtb(data);
        Assert.Equal(2u, tree.Root.Property("#address-cells")?.AsUInt32());
        Assert.Equal(1u, tree.Root.Property("#size-cells")?.AsUInt32());
    }

    [Fact]
    public void PropertyEmpty_ShouldWriteFlagProperty()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.PropertyEmpty("gpio-controller");
        writer.EndNode();
        var data = writer.Finish();

        var tree = DeviceTree.FromDtb(data);
        var prop = tree.Root.Property("gpio-controller");
        Assert.NotNull(prop);
        Assert.Equal(0, prop.Length);
    }

    [Fact]
    public void PropertyStringList_ShouldWriteMultipleStrings()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.PropertyStringList("compatible", "vendor,board", "vendor,soc");
        writer.EndNode();
        var data = writer.Finish();

        var tree = DeviceTree.FromDtb(data);
        var compatList = tree.Root.Property("compatible")?.AsStringList().ToList();
        Assert.NotNull(compatList);
        Assert.Equal(2, compatList.Count);
        Assert.Equal("vendor,board", compatList[0]);
        Assert.Equal("vendor,soc", compatList[1]);
    }

    [Fact]
    public void Finish_UnclosedNode_ShouldThrow()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        Assert.Throws<InvalidStateException>(() => writer.Finish());
    }

    [Fact]
    public void Finish_AlreadyFinished_ShouldThrow()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.EndNode();
        writer.Finish();
        Assert.Throws<InvalidStateException>(() => writer.Finish());
    }

    [Fact]
    public void Nop_ShouldAddNopToken()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.EndNode();
        writer.Nop();
    }

    [Fact]
    public void Dispose_ShouldNotThrow()
    {
        var writer = new FdtWriter(4096);
        writer.Dispose();
        writer.Dispose();
    }

    [Fact]
    public void Finish_RoundTrip_ShouldPreserveData()
    {
        using var writer = new FdtWriter(8192);
        writer.BeginNode("");
        writer.PropertyString("compatible", "test-device");
        writer.PropertyCells("#address-cells", 2);
        writer.PropertyCells("#size-cells", 1);

        writer.BeginNode("child@1000");
        writer.Property("reg", new byte[] { 0, 0, 0x10, 0, 0, 0, 0x10 });
        writer.EndNode();

        writer.EndNode();
        var data = writer.Finish();

        var tree = DeviceTree.FromDtb(data);
        Assert.Equal("test-device", tree.Root.Property("compatible")!.AsString().TrimEnd('\0'));
        Assert.NotNull(tree.Root.FindChild("child@1000"));
    }

    [Fact]
    public void AddReservemapEntry_AfterNodeStarted_ShouldThrow()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        Assert.Throws<InvalidStateException>(() => writer.AddReservemapEntry(0x1000, 0x100));
    }

    [Fact]
    public void PropertyU64_ShouldWrite64BitValue()
    {
        using var writer = new FdtWriter(4096);
        writer.BeginNode("");
        writer.PropertyU64("reg", 0x123456789ABCDEF0ul);
        writer.EndNode();
        var data = writer.Finish();

        var tree = DeviceTree.FromDtb(data);
        var reg = tree.Root.Property("reg");
        Assert.NotNull(reg);
        Assert.Equal(8, reg.Length);
    }
}
