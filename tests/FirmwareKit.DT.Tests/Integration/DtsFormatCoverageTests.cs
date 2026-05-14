namespace FirmwareKit.DT.Tests.Integration;

public class DtsFormatCoverageTests
{
    [Fact]
    public void Parse_DtsWithComplexStructure()
    {
        var dts = @"/dts-v1/;

/ {
    model = ""Test Board"";
    compatible = ""vendor,board"";
    #address-cells = <1>;
    #size-cells = <1>;

    soc {
        compatible = ""simple-bus"";
        #address-cells = <1>;
        #size-cells = <1>;

        uart@10000 {
            compatible = ""ns16550"";
            reg = <0x10000 0x100>;
            interrupts = <1>;
            status = ""okay"";
        };
    };
};";
        var tree = DtsFormat.Parse(dts);
        Assert.NotNull(tree);
        Assert.Equal("vendor,board", tree.Root.Property("compatible")?.AsString());
    }

    [Fact]
    public void Parse_DtsWithByteString()
    {
        var dts = @"/dts-v1/;

/ {
    mac-address = [00 11 22 33 44 55];
    local-mac-address = [AA BB CC DD EE FF];
};";
        var tree = DtsFormat.Parse(dts);
        Assert.NotNull(tree);
        var mac = tree.Root.Property("mac-address");
        Assert.NotNull(mac);
        Assert.Equal(6, mac.AsBytes().Length);
        Assert.Equal(0x00, mac.AsBytes()[0]);
        Assert.Equal(0x11, mac.AsBytes()[1]);
    }

    [Fact]
    public void Parse_DtsWithNodeNames()
    {
        var dts = @"/dts-v1/;

/ {
    interrupt-controller@1000 {
        compatible = ""arm,gic"";
        #interrupt-cells = <3>;
    };
};";
        var tree = DtsFormat.Parse(dts);
        Assert.NotNull(tree);
        var intc = tree.Root.FindChild("interrupt-controller@1000");
        Assert.NotNull(intc);
        Assert.Equal("arm,gic", intc.Property("compatible")?.AsString());
    }

    [Fact]
    public void Parse_DtsWithPhandleProperty()
    {
        var dts = @"/dts-v1/;

/ {
    clocks {
        clock@0 {
            compatible = ""fixed-clock"";
            #clock-cells = <0>;
            clock-frequency = <1000000>;
        };
    };
};";
        var tree = DtsFormat.Parse(dts);
        Assert.NotNull(tree);
        var clk = tree.Root.FindChild("clocks")?.FindChild("clock@0");
        Assert.NotNull(clk);
        Assert.Equal("fixed-clock", clk.Property("compatible")?.AsString());
    }

    [Fact]
    public void Parse_DtsWithMemReserve()
    {
        var dts = @"/dts-v1/;
/memreserve/ 0x10000000 0x1000;
/memreserve/ 0x20000000 0x2000;
/ {
    compatible = ""test"";
};";
        var tree = DtsFormat.Parse(dts);
        Assert.NotNull(tree);
        Assert.Equal(2, tree.MemoryReservations.Count);
    }

    [Fact]
    public void Parse_DtsWithEmptyProperty()
    {
        var dts = @"/dts-v1/;

/ {
    compatible;
    model = ""test"";
};";
        var tree = DtsFormat.Parse(dts);
        Assert.NotNull(tree);
        var compat = tree.Root.Property("compatible");
        Assert.NotNull(compat);
        Assert.Empty(compat.AsBytes());
    }

    [Fact]
    public void Parse_DtsWithPathReferences()
    {
        var dts = @"/dts-v1/;

/ {
    aliases {
        serial0 = ""/soc/uart@10000"";
    };

    soc {
        uart@10000 {
            compatible = ""ns16550"";
        };
    };
};";
        var tree = DtsFormat.Parse(dts);
        Assert.NotNull(tree);
        var aliases = tree.Root.FindChild("aliases");
        Assert.NotNull(aliases);
        Assert.Equal("/soc/uart@10000", aliases.Property("serial0")?.AsString());
    }

    [Fact]
    public void Write_ComplexTree()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
        tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));
        tree.Version = 17;

        var soc = tree.Root.AddChild("soc");
        soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
        soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

        var uart = soc.AddChild("uart", "10000");
        uart.AddProperty(DeviceTreeProperty.CreateString("compatible", "ns16550"));
        uart.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x10000, 0x100));
        uart.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "ns16550", "ns16550a"));

        var dts = DtsFormat.Write(tree);
        Assert.Contains("/dts-v1/", dts);
        Assert.Contains("vendor,board", dts);
        Assert.Contains("ns16550", dts);
    }

    [Fact]
    public void Parse_NullText_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => DtsFormat.Parse(null!));
    }
}
