namespace FirmwareKit.DT.Tests.Integration;

public class ErrorHandlingTests
{
    [Fact]
    public void ExecuteWithRecovery_Success_ShouldReturnResult()
    {
        var result = ErrorHandling.ExecuteWithRecovery(() => 42);
        Assert.Equal(42, result);
    }

    [Fact]
    public void ExecuteWithRecovery_Failure_ShouldReturnDefault()
    {
        var result = ErrorHandling.ExecuteWithRecovery<int>(() => throw new Exception("test"));
        Assert.Equal(0, result);
    }

    [Fact]
    public void ExecuteWithRecovery_Failure_ShouldCallErrorHandler()
    {
        Exception? caught = null;
        ErrorHandling.ExecuteWithRecovery<int>(() => throw new InvalidOperationException("test"),
            ex => caught = ex);
        Assert.NotNull(caught);
        Assert.IsType<InvalidOperationException>(caught);
    }

    [Fact]
    public void ExecuteWithRecovery_Failure_ShouldCallRecoveryAction()
    {
        bool recovered = false;
        ErrorHandling.ExecuteWithRecovery<int>(() => throw new Exception("test"),
            recoveryAction: () => recovered = true);
        Assert.True(recovered);
    }

    [Fact]
    public void ExecuteWithRecovery_Action_Success_ShouldNotThrow()
    {
        bool executed = false;
        ErrorHandling.ExecuteWithRecovery(() => executed = true);
        Assert.True(executed);
    }

    [Fact]
    public void ExecuteWithRecovery_Action_Failure_ShouldCallErrorHandler()
    {
        Exception? caught = null;
        ErrorHandling.ExecuteWithRecovery(() => throw new Exception("test"),
            ex => caught = ex);
        Assert.NotNull(caught);
    }

    [Fact]
    public void ConvertErrorCodeToException_NotFound_ShouldReturnNodeNotFoundException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.NotFound, "/soc/uart");
        Assert.IsType<NodeNotFoundException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_Exists_ShouldReturnAlreadyExistsException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.Exists, "node");
        Assert.IsType<AlreadyExistsException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_NoSpace_ShouldReturnInsufficientSpaceException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.NoSpace);
        Assert.IsType<InsufficientSpaceException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_BadOffset_ShouldReturnInvalidOffsetException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadOffset);
        Assert.IsType<InvalidOffsetException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_BadPath_ShouldReturnInvalidPathException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadPath);
        Assert.IsType<InvalidPathException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_BadPhandle_ShouldReturnPhandleException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadPhandle);
        Assert.IsType<PhandleException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_BadState_ShouldReturnInvalidStateException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadState);
        Assert.IsType<InvalidStateException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_Truncated_ShouldReturnTruncatedException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.Truncated);
        Assert.IsType<TruncatedException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_BadMagic_ShouldReturnBadMagicException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadMagic);
        Assert.IsType<BadMagicException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_BadVersion_ShouldReturnVersionException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadVersion);
        Assert.IsType<VersionException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_BadStructure_ShouldReturnInvalidFormatException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadStructure);
        Assert.IsType<InvalidFormatException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_BadOverlay_ShouldReturnDeviceTreeException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadOverlay);
        Assert.IsType<DeviceTreeException>(ex);
    }

    [Fact]
    public void ConvertErrorCodeToException_Unknown_ShouldReturnDeviceTreeException()
    {
        var ex = ErrorHandling.ConvertErrorCodeToException((FdtErrorCode)99);
        Assert.IsType<DeviceTreeException>(ex);
    }

    [Fact]
    public void ThrowException_ShouldThrow()
    {
        Assert.Throws<VersionException>(() =>
            ErrorHandling.ThrowException(FdtErrorCode.BadVersion, "test"));
    }

    [Fact]
    public void Validate_True_ShouldNotThrow()
    {
        ErrorHandling.Validate(true, FdtErrorCode.BadValue, "should not throw");
    }

    [Fact]
    public void Validate_False_ShouldThrow()
    {
        Assert.Throws<PropertyValueException>(() =>
            ErrorHandling.Validate(false, FdtErrorCode.BadValue, "should throw"));
    }

    [Fact]
    public void ValidateNotNull_Null_ShouldThrow()
    {
        Assert.Throws<PropertyValueException>(() =>
            ErrorHandling.ValidateNotNull(null, "param"));
    }

    [Fact]
    public void ValidateNotNull_NotNull_ShouldNotThrow()
    {
        ErrorHandling.ValidateNotNull("value", "param");
    }

    [Fact]
    public void ValidateNotNullOrEmpty_Null_ShouldThrow()
    {
        Assert.Throws<PropertyValueException>(() =>
            ErrorHandling.ValidateNotNullOrEmpty(null, "param"));
    }

    [Fact]
    public void ValidateNotNullOrEmpty_Empty_ShouldThrow()
    {
        Assert.Throws<PropertyValueException>(() =>
            ErrorHandling.ValidateNotNullOrEmpty("", "param"));
    }

    [Fact]
    public void ValidateNotNullOrEmpty_NotEmpty_ShouldNotThrow()
    {
        ErrorHandling.ValidateNotNullOrEmpty("value", "param");
    }

    [Fact]
    public void CreateTransactionScope_Commit_ShouldSucceed()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        using var scope = ErrorHandling.CreateTransactionScope(tree);
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "board"));
        scope.Commit();
        Assert.Equal("board", tree.Root.Property("model")?.AsString());
    }

    [Fact]
    public void CreateTransactionScope_DisposeWithoutCommit_ShouldRollback()
    {
        var tree = new DeviceTree();
        tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
        using (var scope = ErrorHandling.CreateTransactionScope(tree))
        {
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "board"));
        }
        Assert.Null(tree.Root.Property("model"));
    }
}
