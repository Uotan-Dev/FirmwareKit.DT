namespace FirmwareKit.DTOverlay.Tests.Models;

public class AppliedOverlayExtendedTests
{
    [Fact]
    public void OverlayModification_DefaultProperties_HaveDefaults()
    {
        var mod = new OverlayModification();
        Assert.Equal(OverlayModificationType.PropertyAdded, mod.Type);
        Assert.Empty(mod.NodePath);
        Assert.Null(mod.PropertyName);
        Assert.Null(mod.OriginalValue);
        Assert.Null(mod.NewValue);
        Assert.Null(mod.ParentPath);
    }

    [Fact]
    public void OverlayModification_PropertyAdded_SetsProperties()
    {
        var mod = new OverlayModification
        {
            Type = OverlayModificationType.PropertyAdded,
            NodePath = "/soc/serial@10000",
            PropertyName = "status",
            NewValue = new byte[] { 1, 2, 3 }
        };

        Assert.Equal(OverlayModificationType.PropertyAdded, mod.Type);
        Assert.Equal("/soc/serial@10000", mod.NodePath);
        Assert.Equal("status", mod.PropertyName);
        Assert.Null(mod.OriginalValue);
        Assert.Equal(new byte[] { 1, 2, 3 }, mod.NewValue);
    }

    [Fact]
    public void OverlayModification_PropertyModified_SetsOriginalAndNewValue()
    {
        var mod = new OverlayModification
        {
            Type = OverlayModificationType.PropertyModified,
            NodePath = "/soc/serial@10000",
            PropertyName = "status",
            OriginalValue = new byte[] { 0 },
            NewValue = new byte[] { 1 }
        };

        Assert.Equal(OverlayModificationType.PropertyModified, mod.Type);
        Assert.NotNull(mod.OriginalValue);
        Assert.NotNull(mod.NewValue);
    }

    [Fact]
    public void OverlayModification_NodeAdded_SetsParentPath()
    {
        var mod = new OverlayModification
        {
            Type = OverlayModificationType.NodeAdded,
            NodePath = "/soc/new-device",
            ParentPath = "/soc"
        };

        Assert.Equal(OverlayModificationType.NodeAdded, mod.Type);
        Assert.Equal("/soc", mod.ParentPath);
    }

    [Fact]
    public void OverlayModificationType_Values_AreDefined()
    {
        var values = Enum.GetValues(typeof(OverlayModificationType))
            .Cast<OverlayModificationType>().ToList();

        Assert.Contains(OverlayModificationType.PropertyAdded, values);
        Assert.Contains(OverlayModificationType.PropertyModified, values);
        Assert.Contains(OverlayModificationType.NodeAdded, values);
        Assert.Contains(OverlayModificationType.PropertyRemoved, values);
        Assert.Contains(OverlayModificationType.NodeRemoved, values);
        Assert.Equal(5, values.Count);
    }

    [Fact]
    public void OverlayReapplyError_Properties_AreSet()
    {
        var error = new OverlayReapplyError("test-overlay", "reapply failed");

        Assert.Equal("test-overlay", error.OverlayName);
        Assert.Equal("reapply failed", error.ErrorMessage);
    }

    [Fact]
    public void PartialRollbackResult_DefaultProperties_HaveDefaults()
    {
        var result = new PartialRollbackResult();

        Assert.False(result.Success);
        Assert.Null(result.TargetOverlay);
        Assert.Empty(result.DependentOverlays);
        Assert.Empty(result.RevertedDependents);
        Assert.Empty(result.ReappliedDependents);
        Assert.Empty(result.ReapplyErrors);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void PartialRollbackResult_AllProperties_CanBeSet()
    {
        var overlay = new AppliedOverlay { Name = "test" };
        var dependent = new AppliedOverlay { Name = "dep" };

        var result = new PartialRollbackResult
        {
            Success = true,
            TargetOverlay = overlay,
            ErrorMessage = null
        };
        result.DependentOverlays.Add(dependent);
        result.RevertedDependents.Add(dependent);
        result.ReappliedDependents.Add(dependent);
        result.ReapplyErrors.Add(new OverlayReapplyError("dep", "error"));

        Assert.True(result.Success);
        Assert.Same(overlay, result.TargetOverlay);
        Assert.Single(result.DependentOverlays);
        Assert.Single(result.RevertedDependents);
        Assert.Single(result.ReappliedDependents);
        Assert.Single(result.ReapplyErrors);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void OverlayApplyResult_DefaultProperties_HaveDefaults()
    {
        var result = new OverlayApplyResult();

        Assert.False(result.Success);
        Assert.Null(result.AppliedOverlay);
        Assert.Null(result.ErrorMessage);
        Assert.Equal(OverlayErrorType.None, result.ErrorType);
    }

    [Fact]
    public void OverlayApplyResult_AllProperties_CanBeSet()
    {
        var applied = new AppliedOverlay { Name = "test" };
        var result = new OverlayApplyResult
        {
            Success = true,
            AppliedOverlay = applied,
            ErrorMessage = null,
            ErrorType = OverlayErrorType.None
        };

        Assert.True(result.Success);
        Assert.Same(applied, result.AppliedOverlay);
        Assert.Null(result.ErrorMessage);
        Assert.Equal(OverlayErrorType.None, result.ErrorType);
    }

    [Fact]
    public void OverlayApplyResult_FailureProperties_CanBeSet()
    {
        var result = new OverlayApplyResult
        {
            Success = false,
            AppliedOverlay = null,
            ErrorMessage = "validation failed",
            ErrorType = OverlayErrorType.ValidationError
        };

        Assert.False(result.Success);
        Assert.Null(result.AppliedOverlay);
        Assert.Equal("validation failed", result.ErrorMessage);
        Assert.Equal(OverlayErrorType.ValidationError, result.ErrorType);
    }

    [Fact]
    public void OverlayErrorType_AllValues_AreDefined()
    {
        var values = Enum.GetValues(typeof(OverlayErrorType))
            .Cast<OverlayErrorType>().ToList();

        Assert.Contains(OverlayErrorType.None, values);
        Assert.Contains(OverlayErrorType.ValidationError, values);
        Assert.Contains(OverlayErrorType.ManagementError, values);
        Assert.Contains(OverlayErrorType.ApplyError, values);
        Assert.Contains(OverlayErrorType.ResolveError, values);
        Assert.Equal(5, values.Count);
    }

    [Fact]
    public void AppliedOverlay_Modifications_CanBeSet()
    {
        var mods = new List<OverlayModification>
        {
            new OverlayModification
            {
                Type = OverlayModificationType.PropertyAdded,
                NodePath = "/test",
                PropertyName = "prop"
            }
        };

        var overlay = new AppliedOverlay
        {
            Name = "test",
            Tree = new DeviceTree(),
            Modifications = mods
        };

        Assert.NotNull(overlay.Modifications);
        Assert.Single(overlay.Modifications);
        Assert.Equal(OverlayModificationType.PropertyAdded, overlay.Modifications[0].Type);
    }

    [Fact]
    public void AppliedOverlay_Modifications_CanBeSetToNull()
    {
        var overlay = new AppliedOverlay
        {
            Name = "test",
            Tree = new DeviceTree(),
            Modifications = new List<OverlayModification>(),
            IsApplied = true
        };

        overlay.Modifications = null;
        Assert.Null(overlay.Modifications);
    }

    [Fact]
    public void AppliedOverlay_AppliedAt_CanBeSet()
    {
        var now = DateTime.UtcNow;
        var overlay = new AppliedOverlay
        {
            Name = "test",
            Tree = new DeviceTree(),
            AppliedAt = now
        };

        Assert.Equal(now, overlay.AppliedAt);
    }

    [Fact]
    public void AppliedOverlay_AppliedAt_CanBeNull()
    {
        var overlay = new AppliedOverlay
        {
            Name = "test",
            Tree = new DeviceTree(),
            AppliedAt = null
        };

        Assert.Null(overlay.AppliedAt);
    }

    [Fact]
    public void OverlayManagementException_IsDeviceTreeException()
    {
        var ex = new OverlayManagementException("test");
        Assert.IsAssignableFrom<DeviceTreeException>(ex);
    }

    [Fact]
    public void OverlayValidationException_IsDeviceTreeException()
    {
        var ex = new OverlayValidationException("test");
        Assert.IsAssignableFrom<DeviceTreeException>(ex);
    }

    [Fact]
    public void OverlayException_IsDeviceTreeException()
    {
        var ex = new OverlayException("test");
        Assert.IsAssignableFrom<DeviceTreeException>(ex);
    }

    [Fact]
    public void OverlayException_WithInnerException_PreservesInner()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new OverlayException("outer", inner);
        Assert.Equal("outer", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void OverlayCompilationException_IsDeviceTreeException()
    {
        var ex = new OverlayCompilationException("test");
        Assert.IsAssignableFrom<DeviceTreeException>(ex);
    }

    [Fact]
    public void OverlayCompilationException_WithInnerException_PreservesInner()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new OverlayCompilationException("outer", inner);
        Assert.Equal("outer", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void CompilationResult_DefaultProperties_HaveDefaults()
    {
        var result = new CompilationResult();
        Assert.False(result.Success);
        Assert.Null(result.CompiledTree);
        Assert.Null(result.DtboData);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void CompilationError_DefaultProperties_HaveDefaults()
    {
        var error = new CompilationError();
        Assert.Null(error.Message);
        Assert.Equal(CompilationErrorType.SyntaxError, error.ErrorType);
    }

    [Fact]
    public void CompilationErrorType_AllValues_AreDefined()
    {
        var values = Enum.GetValues(typeof(CompilationErrorType))
            .Cast<CompilationErrorType>().ToList();

        Assert.Contains(CompilationErrorType.SyntaxError, values);
        Assert.Contains(CompilationErrorType.SemanticError, values);
        Assert.Contains(CompilationErrorType.ValidationError, values);
        Assert.Contains(CompilationErrorType.UnknownError, values);
        Assert.Equal(4, values.Count);
    }
}
