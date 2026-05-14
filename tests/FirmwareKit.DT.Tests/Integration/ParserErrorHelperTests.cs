namespace FirmwareKit.DT.Tests.Integration;

public class ParserErrorHelperTests
{
    [Fact]
    public void GetLineAndColumn_ShouldReturnCorrectPosition()
    {
        var text = "line1\nline2\nline3";
        var (line, col) = ParserErrorHelper.GetLineAndColumn(text, 6);
        Assert.Equal(2, line);
        Assert.Equal(1, col);
    }

    [Fact]
    public void GetLineAndColumn_FirstLine_ShouldReturn1()
    {
        var text = "hello world";
        var (line, col) = ParserErrorHelper.GetLineAndColumn(text, 0);
        Assert.Equal(1, line);
        Assert.Equal(1, col);
    }

    [Fact]
    public void GetLineAndColumn_NegativePosition_ShouldReturn1()
    {
        var text = "hello";
        var (line, col) = ParserErrorHelper.GetLineAndColumn(text, -1);
        Assert.Equal(1, line);
        Assert.Equal(1, col);
    }

    [Fact]
    public void GetLineAndColumn_PositionBeyondLength_ShouldReturn1()
    {
        var text = "hello";
        var (line, col) = ParserErrorHelper.GetLineAndColumn(text, 100);
        Assert.Equal(1, line);
        Assert.Equal(1, col);
    }

    [Fact]
    public void GetLineAndColumn_CRLF_ShouldHandle()
    {
        var text = "line1\r\nline2";
        var (line, col) = ParserErrorHelper.GetLineAndColumn(text, 7);
        Assert.Equal(2, line);
        Assert.Equal(1, col);
    }

    [Fact]
    public void GetSourceFragment_ShouldReturnFragment()
    {
        var text = "hello world this is a test";
        var fragment = ParserErrorHelper.GetSourceFragment(text, 12);
        Assert.NotEmpty(fragment);
    }

    [Fact]
    public void GetSourceFragment_NegativePosition_ShouldReturnEmpty()
    {
        var text = "hello";
        var fragment = ParserErrorHelper.GetSourceFragment(text, -1);
        Assert.Equal(string.Empty, fragment);
    }

    [Fact]
    public void GetSourceFragment_PositionBeyondLength_ShouldReturnEmpty()
    {
        var text = "hello";
        var fragment = ParserErrorHelper.GetSourceFragment(text, 100);
        Assert.Equal(string.Empty, fragment);
    }
}
