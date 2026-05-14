namespace FirmwareKit.DT.Tests.Formatting;

public class DtsExpressionEvaluatorTests
{
    [Fact]
    public void Evaluate_SimpleAddition()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("1 + 2");
        Assert.Equal(3UL, result);
    }

    [Fact]
    public void Evaluate_SimpleMultiplication()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("1024 * 1024");
        Assert.Equal(1048576UL, result);
    }

    [Fact]
    public void Evaluate_HexLiteral()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("0xFF");
        Assert.Equal(255UL, result);
    }

    [Fact]
    public void Evaluate_BitwiseOr()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("0xF0 | 0x0F");
        Assert.Equal(0xFFUL, result);
    }

    [Fact]
    public void Evaluate_BitwiseAnd()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("0xFF & 0xF0");
        Assert.Equal(0xF0UL, result);
    }

    [Fact]
    public void Evaluate_BitwiseXor()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("0xFF ^ 0x0F");
        Assert.Equal(0xF0UL, result);
    }

    [Fact]
    public void Evaluate_ShiftLeft()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("1 << 8");
        Assert.Equal(256UL, result);
    }

    [Fact]
    public void Evaluate_ShiftRight()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("256 >> 4");
        Assert.Equal(16UL, result);
    }

    [Fact]
    public void Evaluate_ParenthesizedExpression()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("(10 + 5) * 3");
        Assert.Equal(45UL, result);
    }

    [Fact]
    public void Evaluate_UnaryMinus()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("-1");
        Assert.Equal(ulong.MaxValue, result);
    }

    [Fact]
    public void Evaluate_BitwiseNot()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("~0");
        Assert.Equal(ulong.MaxValue, result);
    }

    [Fact]
    public void Evaluate_Modulo()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("10 % 3");
        Assert.Equal(1UL, result);
    }

    [Fact]
    public void Evaluate_Division()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("100 / 4");
        Assert.Equal(25UL, result);
    }

    [Fact]
    public void Evaluate_ComplexExpression()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("(0x1000 + 0x100) * 2");
        Assert.Equal(0x2200UL, result);
    }

    [Fact]
    public void Evaluate_OperatorPrecedence()
    {
        ulong result = DtsExpressionEvaluator.Evaluate("2 + 3 * 4");
        Assert.Equal(14UL, result);
    }

    [Fact]
    public void TryEvaluate_ValidExpression_ShouldReturnTrue()
    {
        bool success = DtsExpressionEvaluator.TryEvaluate("0x100 + 0x10", out ulong result);
        Assert.True(success);
        Assert.Equal(0x110UL, result);
    }

    [Fact]
    public void TryEvaluate_InvalidExpression_ShouldReturnFalse()
    {
        bool success = DtsExpressionEvaluator.TryEvaluate("invalid", out ulong result);
        Assert.False(success);
        Assert.Equal(0UL, result);
    }

    [Fact]
    public void EvaluateCellList_CommaSeparated()
    {
        uint[] result = DtsExpressionEvaluator.EvaluateCellList("1, 2, 3");
        Assert.Equal(new uint[] { 1, 2, 3 }, result);
    }

    [Fact]
    public void EvaluateCellList_MixedExpressions()
    {
        uint[] result = DtsExpressionEvaluator.EvaluateCellList("0x100, 1024 * 2, 0xFF & 0x0F");
        Assert.Equal(new uint[] { 0x100, 2048, 0x0F }, result);
    }

    [Fact]
    public void TryEvaluateCellList_Invalid_ShouldReturnFalse()
    {
        bool success = DtsExpressionEvaluator.TryEvaluateCellList("bad", out uint[] cells);
        Assert.False(success);
        Assert.Empty(cells);
    }

    [Fact]
    public void Evaluate_DivisionByZero_ShouldThrow()
    {
        Assert.Throws<InvalidFormatException>(() => DtsExpressionEvaluator.Evaluate("1 / 0"));
    }

    [Fact]
    public void Evaluate_EmptyExpression_ShouldThrow()
    {
        Assert.Throws<InvalidFormatException>(() => DtsExpressionEvaluator.Evaluate(""));
    }
}
