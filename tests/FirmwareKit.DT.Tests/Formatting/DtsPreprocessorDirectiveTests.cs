namespace FirmwareKit.DT.Tests.Formatting;

public class DtsPreprocessorEnhancedTests
{
    [Fact]
    public void IfDirective_TrueCondition_ShouldInclude()
    {
        var source = """
            #define FEATURE 1
            #if FEATURE
            included = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("included = \"yes\";", result);
    }

    [Fact]
    public void IfDirective_FalseCondition_ShouldExclude()
    {
        var source = """
            #define FEATURE 0
            #if FEATURE
            excluded = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.DoesNotContain("excluded = \"yes\";", result);
    }

    [Fact]
    public void IfElifElse_ShouldSelectCorrectBranch()
    {
        var source = """
            #define LEVEL 2
            #if LEVEL == 1
            level1 = "yes";
            #elif LEVEL == 2
            level2 = "yes";
            #else
            other = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.DoesNotContain("level1", result);
        Assert.Contains("level2 = \"yes\";", result);
        Assert.DoesNotContain("other", result);
    }

    [Fact]
    public void IfDefined_ShouldWork()
    {
        var source = """
            #define HAS_UART
            #if defined(HAS_UART)
            uart = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("uart = \"yes\";", result);
    }

    [Fact]
    public void IfNotDefined_ShouldWork()
    {
        var source = """
            #if defined(MISSING_FEATURE)
            missing = "yes";
            #else
            present = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.DoesNotContain("missing", result);
        Assert.Contains("present = \"yes\";", result);
    }

    [Fact]
    public void IfComparisonOperators_ShouldWork()
    {
        var source = """
            #define VERSION 3
            #if VERSION >= 2
            ge2 = "yes";
            #endif
            #if VERSION > 3
            gt3 = "yes";
            #endif
            #if VERSION <= 3
            le3 = "yes";
            #endif
            #if VERSION < 2
            lt2 = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("ge2", result);
        Assert.DoesNotContain("gt3", result);
        Assert.Contains("le3", result);
        Assert.DoesNotContain("lt2", result);
    }

    [Fact]
    public void IfLogicalOr_ShouldWork()
    {
        var source = """
            #define A 1
            #if A || 0
            result = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("result = \"yes\";", result);
    }

    [Fact]
    public void IfLogicalAnd_ShouldWork()
    {
        var source = """
            #define A 1
            #define B 0
            #if A && B
            result = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.DoesNotContain("result = \"yes\";", result);
    }

    [Fact]
    public void IfNotOperator_ShouldWork()
    {
        var source = """
            #if !0
            result = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("result = \"yes\";", result);
    }

    [Fact]
    public void EvaluateExpression_DefinedSymbol_ShouldReturnTrue()
    {
        var pp = new DtsPreprocessor();
        pp.Define("MY_FEATURE");

        Assert.True(pp.EvaluateExpression("defined(MY_FEATURE)"));
    }

    [Fact]
    public void EvaluateExpression_UndefinedSymbol_ShouldReturnFalse()
    {
        var pp = new DtsPreprocessor();

        Assert.False(pp.EvaluateExpression("defined(MY_FEATURE)"));
    }

    [Fact]
    public void EvaluateExpression_Comparison_ShouldWork()
    {
        var pp = new DtsPreprocessor();
        pp.Define("VERSION", "3");

        Assert.True(pp.EvaluateExpression("VERSION == 3"));
        Assert.True(pp.EvaluateExpression("VERSION != 4"));
        Assert.True(pp.EvaluateExpression("VERSION >= 2"));
        Assert.False(pp.EvaluateExpression("VERSION < 2"));
    }

    [Fact]
    public void IsDefined_ShouldReturnCorrectResult()
    {
        var pp = new DtsPreprocessor();
        pp.Define("FEATURE_A");

        Assert.True(pp.IsDefined("FEATURE_A"));
        Assert.False(pp.IsDefined("FEATURE_B"));
    }

    [Fact]
    public void GetMacroValue_ShouldReturnValue()
    {
        var pp = new DtsPreprocessor();
        pp.Define("VERSION", "42");

        Assert.Equal("42", pp.GetMacroValue("VERSION"));
    }

    [Fact]
    public void GetMacroValue_Undefined_ShouldReturnNull()
    {
        var pp = new DtsPreprocessor();

        Assert.Null(pp.GetMacroValue("UNDEFINED"));
    }

    [Fact]
    public void Define_FlagMacro_ShouldHaveValueOne()
    {
        var pp = new DtsPreprocessor();
        pp.Define("FEATURE");

        Assert.Equal("1", pp.GetMacroValue("FEATURE"));
        Assert.True(pp.IsDefined("FEATURE"));
    }

    [Fact]
    public void Undefine_ShouldRemoveMacro()
    {
        var pp = new DtsPreprocessor();
        pp.Define("FEATURE");
        Assert.True(pp.IsDefined("FEATURE"));

        var result = pp.Undefine("FEATURE");

        Assert.True(result);
        Assert.False(pp.IsDefined("FEATURE"));
    }

    [Fact]
    public void Undefine_UndefinedMacro_ShouldReturnFalse()
    {
        var pp = new DtsPreprocessor();
        var result = pp.Undefine("NONEXISTENT");

        Assert.False(result);
    }

    [Fact]
    public void DefinedMacros_ShouldReturnAllDefinedNames()
    {
        var pp = new DtsPreprocessor();
        pp.Define("A", "1");
        pp.Define("B", "2");

        Assert.Equal(2, pp.DefinedMacros.Count);
        Assert.Contains("A", pp.DefinedMacros);
        Assert.Contains("B", pp.DefinedMacros);
    }

    [Fact]
    public void MacroExpansion_InPropertyValues_ShouldExpand()
    {
        var source = """
            #define CLK_FREQ 48000000
            clock-frequency = <CLK_FREQ>;
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("48000000", result);
    }

    [Fact]
    public void NestedIf_ShouldWork()
    {
        var source = """
            #define A 1
            #define B 1
            #if A
            #if B
            both = "yes";
            #endif
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("both = \"yes\";", result);
    }

    [Fact]
    public void NestedIf_OuterFalse_ShouldSkipInner()
    {
        var source = """
            #define A 0
            #define B 1
            #if A
            #if B
            both = "yes";
            #endif
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.DoesNotContain("both", result);
    }

    [Fact]
    public void PredefinedDefines_ShouldBeAvailable()
    {
        var defines = new Dictionary<string, string>
        {
            { "BOARD", "rpi4" },
            { "SOC", "bcm2711" }
        };

        var pp = new DtsPreprocessor(defines: defines);

        Assert.True(pp.IsDefined("BOARD"));
        Assert.Equal("rpi4", pp.GetMacroValue("BOARD"));
        Assert.Equal("bcm2711", pp.GetMacroValue("SOC"));
    }

    [Fact]
    public void UndefDirective_ShouldRemoveDefinition()
    {
        var source = """
            #define FEATURE 1
            value = <FEATURE>;
            #undef FEATURE
            #if defined(FEATURE)
            after_defined = "yes";
            #else
            after_undefined = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("<1>", result);
        Assert.DoesNotContain("after_defined", result);
        Assert.Contains("after_undefined", result);
    }

    [Fact]
    public void EvaluateExpression_NullExpression_ShouldThrow()
    {
        var pp = new DtsPreprocessor();
        Assert.Throws<ArgumentNullException>(() => pp.EvaluateExpression(null!));
    }

    [Fact]
    public void EvaluateExpression_EmptyExpression_ShouldReturnFalse()
    {
        var pp = new DtsPreprocessor();
        Assert.False(pp.EvaluateExpression(""));
    }

    [Fact]
    public void IfdefElseEndif_ShouldWork()
    {
        var source = """
            #ifdef FEATURE
            has_feature = "yes";
            #else
            no_feature = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.DoesNotContain("has_feature", result);
        Assert.Contains("no_feature", result);
    }

    [Fact]
    public void IfndefElseEndif_ShouldWork()
    {
        var source = """
            #ifndef FEATURE
            no_feature = "yes";
            #else
            has_feature = "yes";
            #endif
            """;

        var pp = new DtsPreprocessor();
        var result = pp.Process(source);

        Assert.Contains("no_feature", result);
        Assert.DoesNotContain("has_feature", result);
    }
}
