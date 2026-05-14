namespace FirmwareKit.DT.Tests.Models;

public class DeviceTreeExceptionTests
{
    [Fact]
    public void Constructor_WithMessageAndErrorCode_ShouldSetProperties()
    {
        var ex = new DeviceTreeException("test error", FdtErrorCode.NotFound);
        Assert.Equal("test error", ex.Message);
        Assert.Equal(FdtErrorCode.NotFound, ex.ErrorCode);
    }

    [Fact]
    public void Constructor_WithMessageOnly_ShouldSetUnknownErrorCode()
    {
        var ex = new DeviceTreeException("test error");
        Assert.Equal("test error", ex.Message);
        Assert.Equal(FdtErrorCode.Unknown, ex.ErrorCode);
    }

    [Fact]
    public void Constructor_WithInnerException_ShouldSetProperties()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new DeviceTreeException("test error", inner);
        Assert.Equal("test error", ex.Message);
        Assert.Same(inner, ex.InnerException);
        Assert.Equal(FdtErrorCode.Unknown, ex.ErrorCode);
    }
}

public class ExceptionClassesTests
{
    [Fact]
    public void InvalidFormatException_ShouldSetErrorCode()
    {
        var ex = new InvalidFormatException("bad format");
        Assert.Equal(FdtErrorCode.BadStructure, ex.ErrorCode);
    }

    [Fact]
    public void InvalidFormatException_WithErrorCode_ShouldSetCustomErrorCode()
    {
        var ex = new InvalidFormatException("bad format", FdtErrorCode.BadValue);
        Assert.Equal(FdtErrorCode.BadValue, ex.ErrorCode);
    }

    [Fact]
    public void InvalidFormatException_WithInnerException_ShouldSet()
    {
        var inner = new Exception("inner");
        var ex = new InvalidFormatException("bad format", inner);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void OverlayException_ShouldSetErrorCode()
    {
        var ex = new OverlayException("overlay error");
        Assert.Equal(FdtErrorCode.BadOverlay, ex.ErrorCode);
    }

    [Fact]
    public void PhandleException_ShouldSetErrorCode()
    {
        var ex = new PhandleException("phandle error");
        Assert.Equal(FdtErrorCode.BadPhandle, ex.ErrorCode);
    }

    [Fact]
    public void VersionException_ShouldSetErrorCode()
    {
        var ex = new VersionException("version error");
        Assert.Equal(FdtErrorCode.BadVersion, ex.ErrorCode);
    }

    [Fact]
    public void InsufficientSpaceException_ShouldSetErrorCode()
    {
        var ex = new InsufficientSpaceException("no space");
        Assert.Equal(FdtErrorCode.NoSpace, ex.ErrorCode);
    }

    [Fact]
    public void AlignmentException_ShouldSetErrorCode()
    {
        var ex = new AlignmentException("alignment error");
        Assert.Equal(FdtErrorCode.Alignment, ex.ErrorCode);
    }

    [Fact]
    public void NotSupportedException_ShouldSetErrorCode()
    {
        var ex = new NotSupportedException("not supported");
        Assert.Equal(FdtErrorCode.NotSupported, ex.ErrorCode);
    }

    [Fact]
    public void InvalidPropertyTypeException_ShouldSetErrorCode()
    {
        var ex = new InvalidPropertyTypeException("bad prop type");
        Assert.Equal(FdtErrorCode.InvalidPropertyType, ex.ErrorCode);
    }

    [Fact]
    public void AlreadyExistsException_ShouldSetErrorCode()
    {
        var ex = new AlreadyExistsException("node1");
        Assert.Equal(FdtErrorCode.Exists, ex.ErrorCode);
        Assert.Equal("node1", ex.Name);
    }

    [Fact]
    public void InvalidOffsetException_ShouldSetErrorCode()
    {
        var ex = new InvalidOffsetException(42);
        Assert.Equal(FdtErrorCode.BadOffset, ex.ErrorCode);
        Assert.Equal(42, ex.Offset);
    }

    [Fact]
    public void InvalidStateException_ShouldSetErrorCode()
    {
        var ex = new InvalidStateException("bad state");
        Assert.Equal(FdtErrorCode.BadState, ex.ErrorCode);
    }

    [Fact]
    public void TruncatedException_ShouldSetErrorCode()
    {
        var ex = new TruncatedException("truncated");
        Assert.Equal(FdtErrorCode.Truncated, ex.ErrorCode);
    }

    [Fact]
    public void BadMagicException_ShouldSetErrorCode()
    {
        var ex = new BadMagicException(0xDEADBEEF);
        Assert.Equal(FdtErrorCode.BadMagic, ex.ErrorCode);
        Assert.Equal(0xDEADBEEFu, ex.ActualMagic);
    }

    [Fact]
    public void BadLayoutException_ShouldSetErrorCode()
    {
        var ex = new BadLayoutException("bad layout");
        Assert.Equal(FdtErrorCode.BadLayout, ex.ErrorCode);
    }

    [Fact]
    public void InternalException_ShouldSetErrorCode()
    {
        var ex = new InternalException("internal error");
        Assert.Equal(FdtErrorCode.Internal, ex.ErrorCode);
    }

    [Fact]
    public void BadNCellsException_ShouldSetErrorCode()
    {
        var ex = new BadNCellsException("bad ncells");
        Assert.Equal(FdtErrorCode.BadNCells, ex.ErrorCode);
    }

    [Fact]
    public void BadFlagsException_ShouldSetErrorCode()
    {
        var ex = new BadFlagsException("bad flags");
        Assert.Equal(FdtErrorCode.BadFlags, ex.ErrorCode);
    }

    [Fact]
    public void NoPhandlesException_ShouldSetErrorCode()
    {
        var ex = new NoPhandlesException("no phandles");
        Assert.Equal(FdtErrorCode.NoPhandles, ex.ErrorCode);
    }

    [Fact]
    public void ParsingException_ShouldSetProperties()
    {
        var ex = new ParsingException("parse error", 10, 5, 100);
        Assert.Equal(10, ex.Line);
        Assert.Equal(5, ex.Column);
        Assert.Equal(100, ex.Position);
    }

    [Fact]
    public void ParsingException_WithSourceFragment_ShouldSet()
    {
        var ex = new ParsingException("parse error", 10, 5, 100, "fragment");
        Assert.Equal("fragment", ex.SourceFragment);
    }

    [Fact]
    public void ParsingException_WithInnerException_ShouldSet()
    {
        var inner = new Exception("inner");
        var ex = new ParsingException("parse error", 10, 5, 100, inner);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void ParsingException_GetDetailedMessage_ShouldIncludeFragment()
    {
        var ex = new ParsingException("parse error", 10, 5, 100, "fragment");
        var msg = ex.GetDetailedMessage();
        Assert.Contains("fragment", msg);
    }

    [Fact]
    public void SyntaxException_ShouldSetProperties()
    {
        var ex = new SyntaxException("syntax error", 5, 3, 50);
        Assert.Equal(5, ex.Line);
        Assert.Equal(3, ex.Column);
    }

    [Fact]
    public void ValidationException_ShouldSetProperties()
    {
        var ex = new ValidationException("validation error", 1, 1, 1);
        Assert.Equal(1, ex.Line);
    }
}
