namespace FirmwareKit.DT.Tests.Formatting;

public class DtsPreprocessorTests
{
    [Fact]
    public void Process_SimpleDefine_ExpandsMacro()
    {
        var source = @"
#define FOO 42
/ {
    prop = <FOO>;
};";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("<42>", result);
        Assert.DoesNotContain("FOO", result);
    }

    [Fact]
    public void Process_MultipleDefines_ExpandsAll()
    {
        var source = @"
#define ADDR 0x1000
#define SIZE 0x200
/ {
    reg = <ADDR SIZE>;
};";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("<0x1000 0x200>", result);
    }

    [Fact]
    public void Process_DefineWithoutValue_DefaultsToOne()
    {
        var source = @"
#define ENABLED
/ {
    status = <ENABLED>;
};";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("<1>", result);
    }

    [Fact]
    public void Process_IfdefDefined_IncludesContent()
    {
        var source = @"
#define FEATURE_X
#ifdef FEATURE_X
/ {
    feature-x = ""enabled"";
};
#endif";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("feature-x", result);
    }

    [Fact]
    public void Process_IfdefNotDefined_ExcludesContent()
    {
        var source = @"
#ifdef FEATURE_Y
/ {
    feature-y = ""enabled"";
};
#endif";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.DoesNotContain("feature-y", result);
    }

    [Fact]
    public void Process_IfndefDefined_ExcludesContent()
    {
        var source = @"
#define FEATURE_Z
#ifndef FEATURE_Z
/ {
    feature-z = ""enabled"";
};
#endif";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.DoesNotContain("feature-z", result);
    }

    [Fact]
    public void Process_IfndefNotDefined_IncludesContent()
    {
        var source = @"
#ifndef FEATURE_W
/ {
    feature-w = ""enabled"";
};
#endif";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("feature-w", result);
    }

    [Fact]
    public void Process_IfdefElse_SelectsCorrectBranch()
    {
        var source = @"
#define MODE_A
#ifdef MODE_A
/ {
    mode = ""A"";
};
#else
/ {
    mode = ""B"";
};
#endif";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains(@"""A""", result);
        Assert.DoesNotContain(@"""B""", result);
    }

    [Fact]
    public void Process_IfdefElseNotDefined_SelectsElseBranch()
    {
        var source = @"
#ifdef MODE_C
/ {
    mode = ""C"";
};
#else
/ {
    mode = ""D"";
};
#endif";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.DoesNotContain(@"""C""", result);
        Assert.Contains(@"""D""", result);
    }

    [Fact]
    public void Process_NestedConditionals_HandlesCorrectly()
    {
        var source = @"
#define OUTER
#define INNER
#ifdef OUTER
/ {
    outer = ""yes"";
#ifdef INNER
    inner = ""yes"";
#endif
};
#endif";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("outer", result);
        Assert.Contains("inner", result);
    }

    [Fact]
    public void Process_PredefinedDefines_AreAvailable()
    {
        var source = @"
/ {
    value = <MY_VAL>;
};";

        var defines = new Dictionary<string, string> { ["MY_VAL"] = "99" };
        var preprocessor = new DtsPreprocessor(defines: defines);
        var result = preprocessor.Process(source);

        Assert.Contains("<99>", result);
    }

    [Fact]
    public void Process_Undef_RemovesDefinition()
    {
        var source = @"
#define TEMP 5
#undef TEMP
/ {
    val = <TEMP>;
};";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("TEMP", result);
        Assert.DoesNotContain("<5>", result);
    }

    [Fact]
    public void Process_EmptySource_ReturnsEmpty()
    {
        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(string.Empty);

        Assert.Empty(result.Trim());
    }

    [Fact]
    public void Process_NoDirectives_PassesThrough()
    {
        var source = @"/ {
    compatible = ""test"";
};";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("compatible", result);
        Assert.Contains("test", result);
    }

    [Fact]
    public void Process_UnclosedConditional_ThrowsException()
    {
        var source = @"
#ifdef MISSING_ENDIF
/ {
    node {};
};";

        var preprocessor = new DtsPreprocessor();
        Assert.Throws<InvalidFormatException>(() => preprocessor.Process(source));
    }

    [Fact]
    public void Process_ElseWithoutIf_ThrowsException()
    {
        var source = @"
#else
/ {
    node {};
};
#endif";

        var preprocessor = new DtsPreprocessor();
        Assert.Throws<InvalidFormatException>(() => preprocessor.Process(source));
    }

    [Fact]
    public void Process_DefineWithSpaces_ParsesCorrectly()
    {
        var source = @"
#define   WIDTH   800
/ {
    width = <WIDTH>;
};";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains("<800>", result);
    }

    [Fact]
    public void Process_MacroInString_NotExpanded()
    {
        var source = @"
#define NAME test
/ {
    label = ""NAME"";
};";

        var preprocessor = new DtsPreprocessor();
        var result = preprocessor.Process(source);

        Assert.Contains(@"""NAME""", result);
    }

    [Fact]
    public void Parse_WithPreprocessor_ProducesValidTree()
    {
        var source = @"
#define COMPAT ""vendor,device""
#define ADDR 0x1000
#define SIZE 0x100

/dts-v1/;

/ {
    compatible = COMPAT;
    #address-cells = <1>;
    #size-cells = <1>;

    device@ADDR {
        compatible = COMPAT;
        reg = <ADDR SIZE>;
    };
};";

        var tree = DtsFormat.Parse(source, includePaths: null);
        Assert.NotNull(tree);

        var device = tree.FindNode("/device@0x1000");
        Assert.NotNull(device);
        Assert.True(device!.IsCompatible("vendor,device"));

        var reg = device.Property("reg");
        Assert.NotNull(reg);
        Assert.Equal(8, reg!.Length);
    }
}
