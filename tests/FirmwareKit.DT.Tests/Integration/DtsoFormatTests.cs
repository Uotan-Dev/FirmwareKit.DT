namespace FirmwareKit.DT.Tests.Integration;

public class DtsoFormatTests
{
    [Fact]
    public void Parse_PluginOverlayWithFragmentReference()
    {
        var dtso = @"/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            test-device {
                compatible = ""test,device"";
                status = ""okay"";
            };
        };
    };
};";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        var fragment = tree.Root.FindChild("fragment@0");
        Assert.NotNull(fragment);
        var overlay = fragment.FindChild("__overlay__");
        Assert.NotNull(overlay);
        var testDevice = overlay.FindChild("test-device");
        Assert.NotNull(testDevice);
        Assert.Equal("test,device", testDevice.Property("compatible")?.AsString());
    }

    [Fact]
    public void Parse_OverlayWithMemReserve()
    {
        var dtso = @"/dts-v1/;
/memreserve/ 0x10000000 0x1000;
/ {
    fragment@0 {
        target-path = ""/"";
        __overlay__ {
            reserved-memory {
                reg = <0x10000000 0x1000>;
            };
        };
    };
};";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.Single(tree.MemoryReservations);
        Assert.Equal((ulong)0x10000000, tree.MemoryReservations[0].Address);
        Assert.Equal((ulong)0x1000, tree.MemoryReservations[0].Size);
    }

    [Fact]
    public void Parse_PluginWithReferenceTarget()
    {
        var dtso = @"/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            new-device {
                compatible = ""vendor,new"";
            };
        };
    };
};";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Write_OverlayTree()
    {
        var tree = new DeviceTree();
        var fragment = tree.Root.AddChild("fragment@0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlay = fragment.AddChild("__overlay__");
        overlay.AddChild("test-device").AddProperty(DeviceTreeProperty.CreateString("compatible", "test,dev"));

        var dtso = DtsoFormat.Write(tree);
        Assert.Contains("fragment@0", dtso);
        Assert.Contains("__overlay__", dtso);
        Assert.Contains("test,dev", dtso);
    }

    [Fact]
    public void Parse_MultipleFragments()
    {
        var dtso = @"/dts-v1/;
/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            device0 { status = ""okay""; };
        };
    };
    fragment@1 {
        target-path = ""/memory"";
        __overlay__ {
            device1 { status = ""disabled""; };
        };
    };
};";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.Equal(2, tree.Root.Children.Count(n => n.Name.StartsWith("fragment")));
    }

    [Fact]
    public void Parse_OverlayWithNestedNodes()
    {
        var dtso = @"/dts-v1/;
/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            interrupt-controller {
                compatible = ""arm,gic-400"";
                #interrupt-cells = <3>;
            };
        };
    };
};";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        var fragment = tree.Root.FindChild("fragment@0");
        Assert.NotNull(fragment);
        var overlay = fragment.FindChild("__overlay__");
        Assert.NotNull(overlay);
        var intc = overlay.FindChild("interrupt-controller");
        Assert.NotNull(intc);
        Assert.Equal("arm,gic-400", intc.Property("compatible")?.AsString());
    }

    [Fact]
    public void Parse_DeleteNodeDirective()
    {
        var dtso = @"/dts-v1/;
/delete-node/ &old_node;
/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            new-node { status = ""okay""; };
        };
    };
};";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_DeletePropertyDirective()
    {
        var dtso = @"/dts-v1/;
/delete-property/ old-prop;
/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            new-prop = ""value"";
        };
    };
};";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_PluginWithoutOverlayContent_Throws()
    {
        var dtso = @"/dts-v1/;
/plugin/;
/ {
};";
        Assert.Throws<InvalidFormatException>(() => DtsoFormat.Parse(dtso));
    }

    [Fact]
    public void Parse_InvalidDtso_ReturnsEmptyTree()
    {
        var result = DtsoFormat.Parse("invalid content!!!");
        Assert.NotNull(result);
    }

    [Fact]
    public void Parse_NullText_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => DtsoFormat.Parse(null!));
    }
}
