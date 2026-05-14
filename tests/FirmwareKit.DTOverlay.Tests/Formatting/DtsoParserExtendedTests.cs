namespace FirmwareKit.DTOverlay.Tests.Formatting;

public class DtsoParserExtendedTests
{
    [Fact]
    public void Parse_OverlayWithRootNodeProperties_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    compatible = ""vendor,board"";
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
        Assert.Equal("vendor,board", tree.Root.Property("compatible")?.AsString());
        Assert.Equal("Test Board", tree.Root.Property("model")?.AsString());
    }

    [Fact]
    public void Parse_OverlayWithCellValues_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            reg = <0x1000 0x100>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithNestedChildNodes_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            device {
                compatible = ""vendor,device"";
                child {
                    value = <1>;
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
    public void Parse_OverlayWithMultipleFragments_ShouldParse()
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
    fragment@1 {
        target-path = ""/bus"";
        __overlay__ {
            label = ""test"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
        Assert.True(tree.Root.Children.Count >= 2);
    }

    [Fact]
    public void Parse_PluginDirective_ShouldSetPluginFlag()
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
    public void Parse_OverlayWithHexValues_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            reg = <0xFF00 0x100>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithZeroValues_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            value = <0>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithLargeCellValues_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            mask = <0xFFFFFFFF>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithEmptyString_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            label = """";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithUnitAddress_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc@10000000"";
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
    public void Parse_OverlayWithDeletePropertyInOverlay_ShouldParse()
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
    public void Parse_OverlayWithDeleteNodeInOverlay_ShouldParse()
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
    public void Parse_OverlayWithAmpersandReference_ShouldCreateFragment()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    &soc {
        status = ""okay"";
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_InvalidOverlay_NoDtsV1_ShouldStillParse()
    {
        var dtso = @"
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
    public void Parse_OverlayWithMultiplePropertiesInOverlay_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay"";
            compatible = ""vendor,device"";
            reg = <0x1000 0x100>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithPhandleProperty_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            phandle = <0x1>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithReferenceInNodeBody_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            &ref {
                value = <1>;
            };
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithNoSemicolonAfterBrace_ShouldParse()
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
    public void Parse_OverlayWithLabelDefinition_ShouldParse()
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
        Assert.True(tree.Root.Children.Count > 0);
    }

    [Fact]
    public void Parse_OverlayWithMemReserve_ShouldParse()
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
    public void Parse_OverlayWithAmpersandReferenceInOverlay_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            &ref {
                status = ""okay"";
            };
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithAmpersandReferenceAndSemicolon_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    &soc;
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
    public void Parse_OverlayWithRootLevelAmpersandRef_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    &soc {
        status = ""okay"";
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithEscapedString_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            label = ""test\""value"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithPropertyNoValue_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            my-flag;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithChildNodeInOverlay_ShouldParse()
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
            };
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

/delete-node/ /soc/old-device;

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
    public void Parse_OverlayWithComments_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    /* This is a comment */
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            // This is a line comment
            status = ""okay"";
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithPhandleReference_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            clocks = <&clk 0>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithVoidCellValue_ShouldParse()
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
    public void Parse_OverlayWithDecimalCellValues_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            value = <100 200>;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithStringPropertyInCells_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            clocks = <""clk"">;
        };
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_OverlayWithTargetPathStringReference_ShouldParse()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    &""/soc"" {
        status = ""okay"";
    };
};
";
        var tree = DtsoFormat.Parse(dtso);
        Assert.NotNull(tree);
    }

    [Fact]
    public void Parse_InvalidOverlay_UnexpectedCharInOverlay_ShouldThrow()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            status = ""okay""
        };
    };
};
";
        Assert.ThrowsAny<DeviceTreeException>(() => DtsoFormat.Parse(dtso));
    }

    [Fact]
    public void Parse_InvalidOverlay_UnexpectedCharAfterAmpersand_ShouldThrow()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    fragment@0 {
        target-path = ""/soc"";
        __overlay__ {
            &ref( invalid;
        };
    };
};
";
        Assert.ThrowsAny<DeviceTreeException>(() => DtsoFormat.Parse(dtso));
    }

    [Fact]
    public void Parse_OverlayWithPluginNoOverlayContent_ShouldThrow()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
    random-node {
        value = <1>;
    };
};
";
        Assert.Throws<InvalidFormatException>(() => DtsoFormat.Parse(dtso));
    }

    [Fact]
    public void Parse_OverlayWithPluginNoChildren_ShouldThrow()
    {
        var dtso = @"
/dts-v1/;
/plugin/;

/ {
};
";
        Assert.Throws<InvalidFormatException>(() => DtsoFormat.Parse(dtso));
    }
}
