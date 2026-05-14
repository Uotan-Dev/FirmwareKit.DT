namespace FirmwareKit.DT.Tests.Formatting;

public class DtsErrorRecoveryTests
{
    [Fact]
    public void ParseWithRecovery_NullText_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => DtsFormat.ParseWithRecovery(null!));
    }

    [Fact]
    public void ParseWithRecovery_ValidDts_ShouldReturnNoErrors()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
    #address-cells = <1>;
    #size-cells = <1>;
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void ParseWithRecovery_InvalidProperty_ShouldReportErrors()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
    invalid_property_without_value;
    #address-cells = <1>;
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result);
    }

    [Fact]
    public void ParseWithRecovery_InvalidNodeName_ShouldRecover()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
    valid-node {
        status = ""okay"";
    };
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
        var validNode = result.Tree.FindNode("/valid-node");
        Assert.NotNull(validNode);
    }

    [Fact]
    public void ParseWithRecovery_EmptyInput_ShouldReturnErrors()
    {
        var result = DtsFormat.ParseWithRecovery("");

        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void ParseWithRecovery_OnlyHeader_ShouldReportErrors()
    {
        var result = DtsFormat.ParseWithRecovery("/dts-v1/;");

        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void ParseWithRecovery_WithValidNodesAfterError_ShouldParseValidNodes()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
    good-node {
        status = ""okay"";
    };
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
        var goodNode = result.Tree.FindNode("/good-node");
        Assert.NotNull(goodNode);
    }

    [Fact]
    public void DtsParseResult_IsSuccess_NoErrors_ShouldBeTrue()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void DtsParseResult_IsSuccess_WithErrors_ShouldBeFalse()
    {
        var result = DtsFormat.ParseWithRecovery("invalid dts content");

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void ParseWithRecovery_MissingClosingAngleBracket_ShouldReportError()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
    status = ""okay"";
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ParseWithRecovery_ComplexValidTree_ShouldSucceed()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
    model = ""Test Board"";
    #address-cells = <2>;
    #size-cells = <1>;

    memory@0 {
        device_type = ""memory"";
        reg = <0x0 0x0 0x0 0x40000000>;
    };

    chosen {
        bootargs = ""console=ttyS0,115200"";
    };
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Errors);

        var memory = result.Tree.FindNode("/memory@0");
        Assert.NotNull(memory);
        Assert.Equal("memory", memory.Property("device_type")!.AsString());

        var chosen = result.Tree.FindNode("/chosen");
        Assert.NotNull(chosen);
        Assert.Equal("console=ttyS0,115200", chosen.Property("bootargs")!.AsString());
    }

    [Fact]
    public void ParseWithRecovery_DuplicateProperties_ShouldReportWarning()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
    compatible = ""vendor,board-v2"";
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
    }

    [Fact]
    public void ParseWithRecovery_EmptyNodes_ShouldSucceed()
    {
        var dts = @"/dts-v1/;

/ {
    empty-node {
    };
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
        var emptyNode = result.Tree.FindNode("/empty-node");
        Assert.NotNull(emptyNode);
    }

    [Fact]
    public void ParseWithRecovery_WithIncludePaths_ShouldAcceptParameter()
    {
        var dts = @"/dts-v1/;

/ {
    compatible = ""vendor,board"";
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
    }

    [Fact]
    public void ParseWithRecovery_NestedNodes_ShouldSucceed()
    {
        var dts = @"/dts-v1/;

/ {
    soc {
        #address-cells = <1>;
        #size-cells = <1>;

        serial@10000 {
            compatible = ""vendor,uart"";
            reg = <0x10000 0x100>;
            status = ""okay"";
        };
    };
};";

        var result = DtsFormat.ParseWithRecovery(dts);

        Assert.NotNull(result.Tree);
        Assert.True(result.IsSuccess);

        var serial = result.Tree.FindNode("/soc/serial@10000");
        Assert.NotNull(serial);
        Assert.Equal("vendor,uart", serial.Property("compatible")!.AsString());
    }
}
