namespace FirmwareKit.DT.Tests.Integration;

public class DtsParseErrorTests
{
    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        var error = new DtsParseError("test error", 10, 5, DtsParseErrorSeverity.Warning);

        Assert.Equal("test error", error.Message);
        Assert.Equal(10, error.Line);
        Assert.Equal(5, error.Column);
        Assert.Equal(DtsParseErrorSeverity.Warning, error.Severity);
    }

    [Fact]
    public void Constructor_DefaultSeverity_ShouldBeError()
    {
        var error = new DtsParseError("test error", 10, 5);

        Assert.Equal(DtsParseErrorSeverity.Error, error.Severity);
    }

    [Fact]
    public void Constructor_NullMessage_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => new DtsParseError(null!, 10, 5));
    }

    [Fact]
    public void ToString_ShouldFormatCorrectly()
    {
        var error = new DtsParseError("test error", 10, 5, DtsParseErrorSeverity.Fatal);

        var result = error.ToString();

        Assert.Contains("[Fatal]", result);
        Assert.Contains("Line 10", result);
        Assert.Contains("Col 5", result);
        Assert.Contains("test error", result);
    }
}

public class DtsParseResultTests
{
    [Fact]
    public void Constructor_WithTree_ShouldSetProperties()
    {
        var tree = new DeviceTree();
        var errors = new List<DtsParseError> { new DtsParseError("err", 1, 1) };

        var result = new DtsParseResult(tree, errors);

        Assert.Same(tree, result.Tree);
        Assert.Single(result.Errors);
        Assert.False(result.IsSuccess);
        Assert.True(result.HasPartialTree);
    }

    [Fact]
    public void Constructor_NullTree_ShouldSetNull()
    {
        var errors = new List<DtsParseError> { new DtsParseError("err", 1, 1) };

        var result = new DtsParseResult(null, errors);

        Assert.Null(result.Tree);
        Assert.False(result.HasPartialTree);
    }

    [Fact]
    public void Constructor_NullErrors_ShouldUseEmptyList()
    {
        var tree = new DeviceTree();

        var result = new DtsParseResult(tree, null!);

        Assert.NotNull(result.Errors);
        Assert.Empty(result.Errors);
        Assert.True(result.IsSuccess);
        Assert.False(result.HasPartialTree);
    }

    [Fact]
    public void IsSuccess_NoErrors_ShouldBeTrue()
    {
        var tree = new DeviceTree();

        var result = new DtsParseResult(tree, new List<DtsParseError>());

        Assert.True(result.IsSuccess);
        Assert.False(result.HasPartialTree);
    }
}

public class OverlayExceptionTests
{
    [Fact]
    public void OverlayCompilationException_Constructor_WithMessage_ShouldSetMessage()
    {
        var ex = new OverlayCompilationException("test message");

        Assert.Equal("test message", ex.Message);
        Assert.IsType<OverlayCompilationException>(ex);
    }

    [Fact]
    public void OverlayCompilationException_Constructor_WithInnerException_ShouldSetBoth()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new OverlayCompilationException("test message", inner);

        Assert.Equal("test message", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void OverlayException_Constructor_WithMessage_ShouldSetMessage()
    {
        var ex = new OverlayException("test message");

        Assert.Equal("test message", ex.Message);
        Assert.IsType<OverlayException>(ex);
    }

    [Fact]
    public void OverlayException_Constructor_WithInnerException_ShouldSetBoth()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new OverlayException("test message", inner);

        Assert.Equal("test message", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }
}

public class DeviceTreeExceptionExtendedTests
{
    [Fact]
    public void GetDefaultMessage_AllCodes_ShouldReturnNonEmpty()
    {
        foreach (FdtErrorCode code in Enum.GetValues(typeof(FdtErrorCode)))
        {
            var message = DeviceTreeException.GetDefaultMessage(code);
            Assert.False(string.IsNullOrEmpty(message), $"Message for {code} should not be empty");
        }
    }

    [Fact]
    public void Constructor_WithErrorCode_ShouldSetCode()
    {
        var ex = new DeviceTreeException("test", FdtErrorCode.BadMagic);

        Assert.Equal(FdtErrorCode.BadMagic, ex.ErrorCode);
        Assert.Equal("test", ex.Message);
    }

    [Fact]
    public void Constructor_WithInnerException_ShouldSetBoth()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new DeviceTreeException("test", inner);

        Assert.Equal("test", ex.Message);
        Assert.Same(inner, ex.InnerException);
        Assert.Equal(FdtErrorCode.Unknown, ex.ErrorCode);
    }

    [Fact]
    public void Constructor_WithAllParams_ShouldSetAll()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new DeviceTreeException("test", FdtErrorCode.BadOverlay, inner);

        Assert.Equal("test", ex.Message);
        Assert.Same(inner, ex.InnerException);
        Assert.Equal(FdtErrorCode.BadOverlay, ex.ErrorCode);
    }
}
