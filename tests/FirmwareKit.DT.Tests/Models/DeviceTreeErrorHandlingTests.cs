namespace FirmwareKit.DT.Tests.Models
{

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
            var result = ErrorHandling.ExecuteWithRecovery<int>(() => throw new InvalidOperationException("test"));
            Assert.Equal(0, result);
        }

        [Fact]
        public void ExecuteWithRecovery_Failure_ShouldCallErrorHandler()
        {
            Exception? caughtEx = null;
            ErrorHandling.ExecuteWithRecovery<int>(
                () => throw new InvalidOperationException("test"),
                ex => caughtEx = ex);
            Assert.NotNull(caughtEx);
            Assert.Equal("test", caughtEx!.Message);
        }

        [Fact]
        public void ExecuteWithRecovery_Failure_ShouldCallRecoveryAction()
        {
            bool recoveryCalled = false;
            ErrorHandling.ExecuteWithRecovery<int>(
                () => throw new InvalidOperationException("test"),
                recoveryAction: () => recoveryCalled = true);
            Assert.True(recoveryCalled);
        }

        [Fact]
        public void ExecuteWithRecovery_Action_Success_ShouldNotThrow()
        {
            bool called = false;
            ErrorHandling.ExecuteWithRecovery(() => called = true);
            Assert.True(called);
        }

        [Fact]
        public void ExecuteWithRecovery_Action_Failure_ShouldCallErrorHandler()
        {
            Exception? caughtEx = null;
            ErrorHandling.ExecuteWithRecovery(
                () => throw new InvalidOperationException("test"),
                ex => caughtEx = ex);
            Assert.NotNull(caughtEx);
        }

        [Fact]
        public void ConvertErrorCodeToException_NotFound_ShouldReturnNodeNotFoundException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.NotFound, "test path");
            Assert.IsType<NodeNotFoundException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_NotFound_WithPathInfo_ShouldUsePath()
        {
            var info = new Dictionary<string, object> { { "Path", "/soc/serial" } };
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.NotFound, "default", info);
            var nodeEx = Assert.IsType<NodeNotFoundException>(ex);
            Assert.Equal("/soc/serial", nodeEx.NodePath);
        }

        [Fact]
        public void ConvertErrorCodeToException_Exists_ShouldReturnAlreadyExistsException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.Exists, "already exists");
            Assert.IsType<AlreadyExistsException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_NoSpace_ShouldReturnInsufficientSpaceException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.NoSpace, "no space");
            Assert.IsType<InsufficientSpaceException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadOffset_ShouldReturnInvalidOffsetException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadOffset, "bad offset");
            Assert.IsType<InvalidOffsetException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadOffset_WithOffsetInfo_ShouldUseOffset()
        {
            var info = new Dictionary<string, object> { { "Offset", 42 } };
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadOffset, "bad offset", info);
            var offsetEx = Assert.IsType<InvalidOffsetException>(ex);
            Assert.Equal(42, offsetEx.Offset);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadPath_ShouldReturnInvalidPathException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadPath, "bad path");
            Assert.IsType<InvalidPathException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadPath_WithPathInfo_ShouldUsePath()
        {
            var info = new Dictionary<string, object> { { "Path", "/invalid/path" } };
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadPath, "default", info);
            var pathEx = Assert.IsType<InvalidPathException>(ex);
            Assert.Equal("/invalid/path", pathEx.Path);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadPhandle_ShouldReturnPhandleException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadPhandle, "bad phandle");
            Assert.IsType<PhandleException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadState_ShouldReturnInvalidStateException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadState, "bad state");
            Assert.IsType<InvalidStateException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_Truncated_ShouldReturnTruncatedException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.Truncated, "truncated");
            Assert.IsType<TruncatedException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadMagic_WithMagicInfo_ShouldUseMagic()
        {
            var info = new Dictionary<string, object> { { "ActualMagic", 0xDEADu }, { "ExpectedMagic", FdtConstants.FdtMagic } };
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadMagic, "bad magic", info);
            var magicEx = Assert.IsType<BadMagicException>(ex);
            Assert.Equal(0xDEADu, magicEx.ActualMagic);
            Assert.Equal(FdtConstants.FdtMagic, magicEx.ExpectedMagic);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadVersion_ShouldReturnVersionException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadVersion, "bad version");
            Assert.IsType<VersionException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadStructure_ShouldReturnInvalidFormatException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadStructure, "bad structure");
            Assert.IsType<InvalidFormatException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadLayout_ShouldReturnBadLayoutException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadLayout, "bad layout");
            Assert.IsType<BadLayoutException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_Internal_ShouldReturnInternalException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.Internal, "internal error");
            Assert.IsType<InternalException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadNCells_ShouldReturnBadNCellsException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadNCells, "bad ncells");
            Assert.IsType<BadNCellsException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadValue_ShouldReturnPropertyValueException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadValue, "bad value");
            Assert.IsType<PropertyValueException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadOverlay_ShouldReturnDeviceTreeException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadOverlay, "bad overlay");
            Assert.IsType<DeviceTreeException>(ex);
            Assert.Equal(FdtErrorCode.BadOverlay, ((DeviceTreeException)ex).ErrorCode);
        }

        [Fact]
        public void ConvertErrorCodeToException_NoPhandles_ShouldReturnNoPhandlesException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.NoPhandles, "no phandles");
            Assert.IsType<NoPhandlesException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_BadFlags_ShouldReturnBadFlagsException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.BadFlags, "bad flags");
            Assert.IsType<BadFlagsException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_Alignment_ShouldReturnAlignmentException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.Alignment, "alignment error");
            Assert.IsType<AlignmentException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_InvalidPropertyType_ShouldReturnInvalidPropertyTypeException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.InvalidPropertyType, "invalid prop type");
            Assert.IsType<InvalidPropertyTypeException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_NotSupported_ShouldReturnNotSupportedException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException(FdtErrorCode.NotSupported, "not supported");
            Assert.IsType<NotSupportedException>(ex);
        }

        [Fact]
        public void ConvertErrorCodeToException_UnknownCode_ShouldReturnDeviceTreeException()
        {
            var ex = ErrorHandling.ConvertErrorCodeToException((FdtErrorCode)9999, "unknown");
            Assert.IsType<DeviceTreeException>(ex);
        }

        [Fact]
        public void ThrowException_ShouldThrow()
        {
            Assert.Throws<NodeNotFoundException>(() =>
                ErrorHandling.ThrowException(FdtErrorCode.NotFound, "test"));
        }

        [Fact]
        public void Validate_True_ShouldNotThrow()
        {
            ErrorHandling.Validate(true, FdtErrorCode.NotFound, "should not throw");
        }

        [Fact]
        public void Validate_False_ShouldThrow()
        {
            Assert.Throws<NodeNotFoundException>(() =>
                ErrorHandling.Validate(false, FdtErrorCode.NotFound, "should throw"));
        }

        [Fact]
        public void ValidateNotNull_NonNull_ShouldNotThrow()
        {
            ErrorHandling.ValidateNotNull(new object(), "param");
        }

        [Fact]
        public void ValidateNotNull_Null_ShouldThrow()
        {
            Assert.Throws<PropertyValueException>(() =>
                ErrorHandling.ValidateNotNull(null, "param"));
        }

        [Fact]
        public void ValidateNotNullOrEmpty_NonEmpty_ShouldNotThrow()
        {
            ErrorHandling.ValidateNotNullOrEmpty("test", "param");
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
        public void TransactionScope_Commit_ShouldPreserveChanges()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("original", "value"));

            using (var scope = ErrorHandling.CreateTransactionScope(tree))
            {
                tree.Root.AddProperty(DeviceTreeProperty.CreateString("added", "new"));
                scope.Commit();
            }

            Assert.Equal("new", tree.Root.Property("added")?.AsString());
        }

        [Fact]
        public void TransactionScope_Rollback_ShouldRevertChanges()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("original", "value"));

            using (var scope = ErrorHandling.CreateTransactionScope(tree))
            {
                tree.Root.AddProperty(DeviceTreeProperty.CreateString("added", "new"));
            }

            Assert.Null(tree.Root.Property("added"));
            Assert.Equal("value", tree.Root.Property("original")?.AsString());
        }

        [Fact]
        public void TransactionScope_CommitAfterDispose_ShouldThrow()
        {
            var tree = new DeviceTree();
            var scope = ErrorHandling.CreateTransactionScope(tree);
            scope.Dispose();

            Assert.Throws<ObjectDisposedException>(() => scope.Commit());
        }
    }

}
