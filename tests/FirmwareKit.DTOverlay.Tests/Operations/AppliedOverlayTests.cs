namespace FirmwareKit.DTOverlay.Tests.Operations
{
    public class AppliedOverlayTests
    {
        [Fact]
        public void AppliedOverlay_DefaultProperties_ShouldHaveDefaults()
        {
            var overlay = new AppliedOverlay();
            Assert.Equal(string.Empty, overlay.Name);
            Assert.Null(overlay.Tree);
            Assert.Null(overlay.AppliedAt);
            Assert.False(overlay.IsApplied);
            Assert.Null(overlay.Modifications);
        }

        [Fact]
        public void AppliedOverlay_WithName_ShouldSetName()
        {
            var overlay = new AppliedOverlay { Name = "test-overlay" };
            Assert.Equal("test-overlay", overlay.Name);
        }

        [Fact]
        public void AppliedOverlay_WithTree_ShouldSetTree()
        {
            var tree = new DeviceTree();
            var overlay = new AppliedOverlay { Tree = tree };
            Assert.Same(tree, overlay.Tree);
        }

        [Fact]
        public void AppliedOverlay_WhenApplied_ShouldSetProperties()
        {
            var now = DateTime.UtcNow;
            var overlay = new AppliedOverlay
            {
                Name = "test",
                Tree = new DeviceTree(),
                AppliedAt = now,
                IsApplied = true,
                Modifications = new List<OverlayModification>()
            };
            Assert.Equal("test", overlay.Name);
            Assert.Equal(now, overlay.AppliedAt);
            Assert.True(overlay.IsApplied);
            Assert.NotNull(overlay.Modifications);
        }

        [Fact]
        public void AppliedOverlay_ToString_Applied_ShouldShowApplied()
        {
            var overlay = new AppliedOverlay
            {
                Name = "test-overlay",
                IsApplied = true,
                AppliedAt = DateTime.UtcNow
            };
            var str = overlay.ToString();
            Assert.Contains("test-overlay", str);
            Assert.Contains("applied", str);
        }

        [Fact]
        public void AppliedOverlay_ToString_NotApplied_ShouldShowNotApplied()
        {
            var overlay = new AppliedOverlay
            {
                Name = "test-overlay",
                IsApplied = false
            };
            var str = overlay.ToString();
            Assert.Contains("test-overlay", str);
            Assert.Contains("not applied", str);
        }

        [Fact]
        public void OverlayManagementException_WithMessage_ShouldSetMessage()
        {
            var ex = new OverlayManagementException("test error");
            Assert.Equal("test error", ex.Message);
        }

        [Fact]
        public void OverlayManagementException_WithInnerException_ShouldSetInner()
        {
            var inner = new InvalidOperationException("inner");
            var ex = new OverlayManagementException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Same(inner, ex.InnerException);
        }

        [Fact]
        public void OverlayValidationException_WithMessage_ShouldSetMessage()
        {
            var ex = new OverlayValidationException("validation error");
            Assert.Equal("validation error", ex.Message);
        }

        [Fact]
        public void OverlayValidationException_WithInnerException_ShouldSetInner()
        {
            var inner = new InvalidOperationException("inner");
            var ex = new OverlayValidationException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Same(inner, ex.InnerException);
        }
    }

}
