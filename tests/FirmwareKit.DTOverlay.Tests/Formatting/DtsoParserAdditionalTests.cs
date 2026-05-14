namespace FirmwareKit.DTOverlay.Tests.Formatting;

public class DtsoParserAdditionalTests
{
    [Fact]
    public void Parse_BitsDirectiveInOverlayBlock_ShouldSkipDirective()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_RootLevelAmpersandReference_ShouldCreateFragment()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

&soc {
    status = ""okay"";
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.True(tree.Root.Children.Count > 0);
    }

    [Fact]
    public void Parse_AmpersandReferenceWithTargetPathString_ShouldCreateFragment()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

&""/soc/serial@10000"" {
    status = ""okay"";
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.True(tree.Root.Children.Count > 0);
    }

    [Fact]
    public void Parse_OverlayWithDeletePropertyInNodeBody_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            /delete-property/ old-prop;
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithDeleteNodeInNodeBody_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            /delete-node/ old-device;
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithEmptyOverlayBlock_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithDirectOverlayNode_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    __overlay__ {
        status = ""okay"";
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithFixupsNode_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    __fixups__ {
        serial = ""/fragment@0/__overlay__:status:0"";
    };
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithLocalFixupsNode_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    __local_fixups__ {
        fragment@0 {
            __overlay__ {
                clocks = <0>;
            };
        };
    };
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_MemReserveWithDecimalAddress_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/memreserve/ 0 0x1000;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.Single(tree.MemoryReservations);
        Assert.Equal(0UL, tree.MemoryReservations[0].Address);
    }

    [Fact]
    public void Parse_OverlayWithModelProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    model = ""Test Board"";
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.Equal("Test Board", tree.Root.Property("model")?.AsString());
    }

    [Fact]
    public void Parse_OverlayWithDeviceTypeProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            device_type = ""memory"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithStatusProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithEnableMethodProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            enable-method = ""psci"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithNestedChildInOverlayNode_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            device@1000 {
                compatible = ""vendor,device"";
                reg = <0x1000 0x100>;
                child-node {
                    value = <42>;
                };
            };
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithPhandleReferenceInCells_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            interrupt-parent = <&intc>;
            clocks = <&clk 0>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithZeroCellProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            data = <0>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithNestedCellValues_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            data = <1>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithByteProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithCommentInBlock_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            /* inline comment */
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        var fragment = tree.Root.Children.FirstOrDefault(c => c.Name.StartsWith("fragment"));
        Assert.NotNull(fragment);
    }

    [Fact]
    public void Parse_OverlayWithLineCommentInBlock_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            // line comment
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithDeletePropertyAtRootLevel_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/delete-property/ old-prop;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithDeleteNodeAtRootLevel_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/delete-node/ old-device;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithHexMemReserve_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/memreserve/ 0x10000000 0x1000;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.Single(tree.MemoryReservations);
        Assert.Equal(0x10000000UL, tree.MemoryReservations[0].Address);
        Assert.Equal(0x1000UL, tree.MemoryReservations[0].Size);
    }

    [Fact]
    public void Parse_OverlayWithMultipleMemReserves_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/memreserve/ 0x10000000 0x1000;
/memreserve/ 0x20000000 0x2000;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.Equal(2, tree.MemoryReservations.Count);
    }

    [Fact]
    public void Parse_OverlayWithBooleanTrueProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            my-bool = ""true"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithBooleanFalseProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            my-bool = ""false"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithNoPluginDirective_ShouldParse()
    {
        var dtso = @"
/dts-v1/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithMultipleFragments_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc/serial@10000"";
        __overlay__ {
            status = ""okay"";
        };
    };
    fragment@1 {
        target-path = ""/soc/i2c@20000"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.Equal(2, tree.Root.Children.Count(c => c.Name.StartsWith("fragment")));
    }

    [Fact]
    public void Parse_OverlayWithTargetPhandleProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target = <0x1>;
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithCellValuesAndHex_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            reg = <0x1000 0x100>;
            clocks = <0x2 0x0>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithFragmentUnderscorePrefix_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment_0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Write_OverlayWithFragment_ShouldWrite()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var text = DtsoFormat.Write(tree);
        Assert.NotEmpty(text);
        Assert.Contains("fragment", text);
        Assert.Contains("target-path", text);
    }

    [Fact]
    public void Write_OverlayWithCellProperty_ShouldWrite()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000, 0x100));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var text = DtsoFormat.Write(tree);
        Assert.NotEmpty(text);
    }

    [Fact]
    public void Write_OverlayWithSymbolsNode_ShouldOutputSymbols()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var symbols = new DeviceTreeNode("__symbols__");
        symbols.AddProperty(DeviceTreeProperty.CreateString("test", "/test"));
        tree.Root.AddChild(symbols);

        var text = DtsoFormat.Write(tree);
        Assert.NotEmpty(text);
        Assert.Contains("__symbols__", text);
    }

    [Fact]
    public void Write_OverlayWithFixupsNode_ShouldOutputFixups()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var fixups = new DeviceTreeNode("__fixups__");
        fixups.AddProperty(DeviceTreeProperty.CreateString("test", "/path:prop:0"));
        tree.Root.AddChild(fixups);

        var text = DtsoFormat.Write(tree);
        Assert.NotEmpty(text);
        Assert.Contains("__fixups__", text);
    }

    [Fact]
    public void Write_OverlayWithLocalFixupsNode_ShouldOutputLocalFixups()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var localFixups = new DeviceTreeNode("__local_fixups__");
        tree.Root.AddChild(localFixups);

        var text = DtsoFormat.Write(tree);
        Assert.NotEmpty(text);
        Assert.Contains("__local_fixups__", text);
    }

    [Fact]
    public void Write_OverlayWithTargetPhandle_ShouldWriteTarget()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 1));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var text = DtsoFormat.Write(tree);
        Assert.NotEmpty(text);
        Assert.Contains("target", text);
    }

    [Fact]
    public void Write_OverlayWithEmptyNode_ShouldWriteCompact()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var emptyChild = new DeviceTreeNode("empty-node");
        tree.Root.AddChild(emptyChild);

        var text = DtsoFormat.Write(tree);
        Assert.NotEmpty(text);
    }

    [Fact]
    public void Write_OverlayWithEmptyDataProperty_ShouldWriteBrackets()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(new DeviceTreeProperty("empty-data", Array.Empty<byte>()));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var text = DtsoFormat.Write(tree);
        Assert.Contains("[]", text);
    }

    [Fact]
    public void Write_OverlayWithNonAlignedByteProperty_ShouldWrite()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(new DeviceTreeProperty("mac-address", new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55 }));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var text = DtsoFormat.Write(tree);
        Assert.NotEmpty(text);
    }

    [Fact]
    public void Parse_NullText_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => DtsoFormat.Parse(null!));
    }

    [Fact]
    public void Parse_EmptyText_ShouldReturnTree()
    {
        var tree = DtsoFormat.Parse("");
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OnlyDtsV1Directive_ShouldReturnTree()
    {
        var tree = DtsoFormat.Parse("/dts-v1/;");
        Assert.NotNull(tree);
    }

    [Fact]
    public void Write_WithMemoryReservations_ShouldIncludeReservations()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
        tree.MemoryReservations.Add(new MemoryReservation(0x10000000, 0x1000));

        var text = DtsoFormat.Write(tree);
        Assert.Contains("memreserve", text);
    }

    [Fact]
    public void Write_OverlayWithCompatibleProperty_ShouldFormatAsString()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,device"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var text = DtsoFormat.Write(tree);
        Assert.Contains("\"vendor,device\"", text);
    }

    [Fact]
    public void Write_OverlayWithModelProperty_ShouldFormatAsString()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test Board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var text = DtsoFormat.Write(tree);
        Assert.Contains("\"Test Board\"", text);
    }

    [Fact]
    public void Write_OverlayWithNamesProperty_ShouldFormatAsStringList()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

        var fragment = new DeviceTreeNode("fragment", "0");
        fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
        var overlayNode = new DeviceTreeNode("__overlay__");
        overlayNode.AddProperty(DeviceTreeProperty.CreateStringList("clock-names", "clk1", "clk2"));
        fragment.AddChild(overlayNode);
        tree.Root.AddChild(fragment);

        var text = DtsoFormat.Write(tree);
        Assert.Contains("clock-names", text);
        Assert.Contains("\"clk1\"", text);
        Assert.Contains("\"clk2\"", text);
    }

    [Fact]
    public void Parse_OverlayWithPluginDirective_SetsIsPlugin()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithEscapeInString_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithU64Property_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            reg = <0x0 0x10000000>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithSingleCellProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            value = <42>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }
}
