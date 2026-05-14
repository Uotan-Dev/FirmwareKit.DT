namespace FirmwareKit.DT.Tests.Query;

public class PathUtilityTests
{
    [Fact]
    public void NormalizePath_RootPath()
    {
        Assert.Equal("/", PathUtility.NormalizePath("/"));
    }

    [Fact]
    public void NormalizePath_SimplePath()
    {
        Assert.Equal("/soc@0/serial@10000", PathUtility.NormalizePath("/soc@0/serial@10000"));
    }

    [Fact]
    public void NormalizePath_DoubleSlashes()
    {
        Assert.Equal("/soc@0/serial@10000", PathUtility.NormalizePath("/soc@0//serial@10000"));
    }

    [Fact]
    public void NormalizePath_DotSegments()
    {
        Assert.Equal("/soc@0/serial@10000", PathUtility.NormalizePath("/soc@0/./serial@10000"));
    }

    [Fact]
    public void NormalizePath_DotDotSegments()
    {
        Assert.Equal("/soc@0", PathUtility.NormalizePath("/soc@0/serial@10000/.."));
    }

    [Fact]
    public void NormalizePath_DotDotGoesAboveRoot_Throws()
    {
        Assert.Throws<InvalidPathException>(() => PathUtility.NormalizePath("/.."));
    }

    [Fact]
    public void NormalizePath_RelativePath_Throws()
    {
        Assert.Throws<InvalidPathException>(() => PathUtility.NormalizePath("soc@0"));
    }

    [Fact]
    public void NormalizePath_NullPath_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PathUtility.NormalizePath(null!));
    }

    [Fact]
    public void NormalizePath_EmptyPath_ReturnsRoot()
    {
        Assert.Equal("/", PathUtility.NormalizePath(""));
    }

    [Fact]
    public void ValidatePath_ValidPath()
    {
        var result = PathUtility.ValidatePath("/soc@0/serial@10000");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidatePath_RootPath()
    {
        var result = PathUtility.ValidatePath("/");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidatePath_RelativePath_Invalid()
    {
        var result = PathUtility.ValidatePath("soc@0");
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ValidatePath_TrailingSlash_Invalid()
    {
        var result = PathUtility.ValidatePath("/soc@0/");
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ValidatePath_NullPath_Invalid()
    {
        var result = PathUtility.ValidatePath(null!);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ValidatePathSegment_ValidName()
    {
        var result = PathUtility.ValidatePathSegment("serial@10000");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidatePathSegment_NameWithoutUnitAddr()
    {
        var result = PathUtility.ValidatePathSegment("memory");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidatePathSegment_EmptySegment_Invalid()
    {
        var result = PathUtility.ValidatePathSegment("");
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ValidatePathSegment_TooLongSegment_Invalid()
    {
        var result = PathUtility.ValidatePathSegment(new string('a', 32));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Combine_BaseAndRelative()
    {
        Assert.Equal("/soc@0/serial@10000", PathUtility.Combine("/soc@0", "serial@10000"));
    }

    [Fact]
    public void Combine_AbsoluteRelativeOverrides()
    {
        Assert.Equal("/other", PathUtility.Combine("/soc@0", "/other"));
    }

    [Fact]
    public void Combine_RootBase()
    {
        Assert.Equal("/serial@10000", PathUtility.Combine("/", "serial@10000"));
    }

    [Fact]
    public void Combine_NullBase_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PathUtility.Combine(null!, "test"));
    }

    [Fact]
    public void GetParentPath_RootReturnsRoot()
    {
        Assert.Equal("/", PathUtility.GetParentPath("/"));
    }

    [Fact]
    public void GetParentPath_ChildNode()
    {
        Assert.Equal("/soc@0", PathUtility.GetParentPath("/soc@0/serial@10000"));
    }

    [Fact]
    public void GetParentPath_DirectChild()
    {
        Assert.Equal("/", PathUtility.GetParentPath("/soc@0"));
    }

    [Fact]
    public void GetNodeName_WithUnitAddr()
    {
        Assert.Equal("serial", PathUtility.GetNodeName("/soc@0/serial@10000"));
    }

    [Fact]
    public void GetNodeName_WithoutUnitAddr()
    {
        Assert.Equal("memory", PathUtility.GetNodeName("/memory"));
    }

    [Fact]
    public void GetNodeName_Root()
    {
        Assert.Equal("", PathUtility.GetNodeName("/"));
    }

    [Fact]
    public void GetUnitAddress_WithUnitAddr()
    {
        Assert.Equal("10000", PathUtility.GetUnitAddress("/soc@0/serial@10000"));
    }

    [Fact]
    public void GetUnitAddress_WithoutUnitAddr()
    {
        Assert.Null(PathUtility.GetUnitAddress("/memory"));
    }

    [Fact]
    public void GetUnitAddress_Root()
    {
        Assert.Null(PathUtility.GetUnitAddress("/"));
    }

    [Fact]
    public void SplitPath_MultiLevel()
    {
        var segments = PathUtility.SplitPath("/soc@0/serial@10000");
        Assert.Equal(2, segments.Length);
        Assert.Equal("soc@0", segments[0]);
        Assert.Equal("serial@10000", segments[1]);
    }

    [Fact]
    public void SplitPath_Root()
    {
        var segments = PathUtility.SplitPath("/");
        Assert.Empty(segments);
    }

    [Fact]
    public void IsAbsolutePath_Absolute()
    {
        Assert.True(PathUtility.IsAbsolutePath("/soc@0"));
    }

    [Fact]
    public void IsAbsolutePath_Relative()
    {
        Assert.False(PathUtility.IsAbsolutePath("soc@0"));
    }

    [Fact]
    public void IsRootPath_Root()
    {
        Assert.True(PathUtility.IsRootPath("/"));
    }

    [Fact]
    public void IsRootPath_NonRoot()
    {
        Assert.False(PathUtility.IsRootPath("/soc@0"));
    }

    [Fact]
    public void PathValidationResult_Success()
    {
        var result = PathValidationResult.Success();
        Assert.True(result.IsValid);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void PathValidationResult_Failure()
    {
        var result = PathValidationResult.Failure("test error");
        Assert.False(result.IsValid);
        Assert.Equal("test error", result.ErrorMessage);
    }

    [Fact]
    public void PathValidationResult_ToString()
    {
        var success = PathValidationResult.Success();
        Assert.Equal("Valid", success.ToString());

        var failure = PathValidationResult.Failure("bad");
        Assert.Contains("bad", failure.ToString());
    }
}
