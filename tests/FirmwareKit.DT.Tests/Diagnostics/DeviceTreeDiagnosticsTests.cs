namespace FirmwareKit.DT.Tests.Diagnostics
{
    public class DeviceTreeDiagnosticsTests
    {
        private readonly DeviceTreeDiagnostics _diagnostics;

        public DeviceTreeDiagnosticsTests()
        {
            _diagnostics = DeviceTreeDiagnostics.Instance;
            _diagnostics.Enabled = true;
            _diagnostics.Reset();
        }

        [Fact]
        public void Instance_ShouldReturnSingleton()
        {
            var instance1 = DeviceTreeDiagnostics.Instance;
            var instance2 = DeviceTreeDiagnostics.Instance;
            Assert.Same(instance1, instance2);
        }

        [Fact]
        public void Enabled_ShouldDefaultToTrue()
        {
            Assert.True(_diagnostics.Enabled);
        }

        [Fact]
        public void Uptime_ShouldBePositive()
        {
            Assert.True(_diagnostics.Uptime > TimeSpan.Zero);
        }

        [Fact]
        public void BeginOperation_ShouldReturnContext()
        {
            using var ctx = _diagnostics.BeginOperation("test-op");
            Assert.NotNull(ctx);
        }

        [Fact]
        public void RecordMetric_ShouldRecordOperation()
        {
            _diagnostics.RecordMetric("test-op", 5.0, true);
            var metrics = _diagnostics.GetMetrics("test-op");
            Assert.NotNull(metrics);
            Assert.Equal(1, metrics.TotalCalls);
            Assert.Equal(1, metrics.SuccessCount);
            Assert.Equal(0, metrics.FailureCount);
        }

        [Fact]
        public void RecordMetric_FailedOperation_ShouldRecordFailure()
        {
            _diagnostics.RecordMetric("fail-op", 10.0, false);
            var metrics = _diagnostics.GetMetrics("fail-op");
            Assert.NotNull(metrics);
            Assert.Equal(0, metrics.SuccessCount);
            Assert.Equal(1, metrics.FailureCount);
        }

        [Fact]
        public void RecordMetric_MultipleCalls_ShouldAggregate()
        {
            _diagnostics.RecordMetric("agg-op", 5.0, true);
            _diagnostics.RecordMetric("agg-op", 10.0, true);
            _diagnostics.RecordMetric("agg-op", 15.0, false);

            var metrics = _diagnostics.GetMetrics("agg-op");
            Assert.NotNull(metrics);
            Assert.Equal(3, metrics.TotalCalls);
            Assert.Equal(2, metrics.SuccessCount);
            Assert.Equal(1, metrics.FailureCount);
            Assert.Equal(10.0, metrics.AverageMilliseconds, 1);
            Assert.Equal(5.0, metrics.MinMilliseconds, 1);
            Assert.Equal(15.0, metrics.MaxMilliseconds, 1);
        }

        [Fact]
        public void RecordMetric_Disabled_ShouldNotRecord()
        {
            _diagnostics.Enabled = false;
            _diagnostics.RecordMetric("disabled-op", 5.0, true);
            _diagnostics.Enabled = true;

            var metrics = _diagnostics.GetMetrics("disabled-op");
            Assert.Null(metrics);
        }

        [Fact]
        public void RecordEvent_ShouldRecordCustomEvent()
        {
            _diagnostics.RecordEvent(DiagnosticEventType.Info, "test event");
            var events = _diagnostics.GetEvents(DiagnosticEventType.Info);
            Assert.NotEmpty(events);
        }

        [Fact]
        public void RecordEvent_Disabled_ShouldNotRecord()
        {
            _diagnostics.Enabled = false;
            _diagnostics.RecordEvent(DiagnosticEventType.Info, "disabled event");
            _diagnostics.Enabled = true;

            var events = _diagnostics.GetEvents(DiagnosticEventType.Info);
            Assert.Empty(events);
        }

        [Fact]
        public void GetMetrics_NotFound_ShouldReturnNull()
        {
            var metrics = _diagnostics.GetMetrics("nonexistent");
            Assert.Null(metrics);
        }

        [Fact]
        public void GetAllMetrics_ShouldReturnAllMetrics()
        {
            _diagnostics.RecordMetric("op1", 5.0, true);
            _diagnostics.RecordMetric("op2", 10.0, true);

            var all = _diagnostics.GetAllMetrics();
            Assert.Equal(2, all.Count);
        }

        [Fact]
        public void GetRecentEvents_ShouldReturnRecentEvents()
        {
            _diagnostics.RecordMetric("recent-op", 5.0, true);
            var events = _diagnostics.GetRecentEvents(10);
            Assert.NotEmpty(events);
        }

        [Fact]
        public void GetEvents_FilteredByType_ShouldReturnMatchingEvents()
        {
            _diagnostics.RecordMetric("success-op", 5.0, true);
            _diagnostics.RecordMetric("fail-op", 5.0, false);

            var completed = _diagnostics.GetEvents(DiagnosticEventType.OperationCompleted);
            var failed = _diagnostics.GetEvents(DiagnosticEventType.OperationFailed);
            Assert.NotEmpty(completed);
            Assert.NotEmpty(failed);
        }

        [Fact]
        public void Reset_ShouldClearAllData()
        {
            _diagnostics.RecordMetric("reset-op", 5.0, true);
            _diagnostics.Reset();

            var metrics = _diagnostics.GetMetrics("reset-op");
            Assert.Null(metrics);
            Assert.Empty(_diagnostics.GetAllMetrics());
        }

        [Fact]
        public void GenerateReport_ShouldReturnReport()
        {
            _diagnostics.RecordMetric("report-op", 5.0, true);
            var report = _diagnostics.GenerateReport();
            Assert.NotEmpty(report);
            Assert.Contains("Diagnostics Report", report);
        }

        [Fact]
        public void GenerateReport_NoMetrics_ShouldReturnEmptyReport()
        {
            _diagnostics.Reset();
            var report = _diagnostics.GenerateReport();
            Assert.Contains("No metrics recorded", report);
        }

        [Fact]
        public void OperationContext_Complete_ShouldRecordSuccess()
        {
            using (var ctx = _diagnostics.BeginOperation("ctx-complete"))
            {
                ctx.Complete();
            }

            var metrics = _diagnostics.GetMetrics("ctx-complete");
            Assert.NotNull(metrics);
            Assert.Equal(1, metrics.SuccessCount);
        }

        [Fact]
        public void OperationContext_CompleteWithMetadata_ShouldRecordSuccess()
        {
            using (var ctx = _diagnostics.BeginOperation("ctx-meta"))
            {
                ctx.Complete("test metadata");
            }

            var metrics = _diagnostics.GetMetrics("ctx-meta");
            Assert.NotNull(metrics);
            Assert.Equal(1, metrics.SuccessCount);
        }

        [Fact]
        public void OperationContext_Fail_ShouldRecordFailure()
        {
            using (var ctx = _diagnostics.BeginOperation("ctx-fail"))
            {
                ctx.Fail("error message");
            }

            var metrics = _diagnostics.GetMetrics("ctx-fail");
            Assert.NotNull(metrics);
            Assert.Equal(1, metrics.FailureCount);
        }

        [Fact]
        public void OperationContext_DisposeWithoutComplete_ShouldAutoComplete()
        {
            using (var ctx = _diagnostics.BeginOperation("ctx-auto"))
            {
            }

            var metrics = _diagnostics.GetMetrics("ctx-auto");
            Assert.NotNull(metrics);
            Assert.Equal(1, metrics.SuccessCount);
        }

        [Fact]
        public void OperationContext_Elapsed_ShouldReturnElapsedTime()
        {
            using var ctx = _diagnostics.BeginOperation("ctx-elapsed");
            var elapsed = ctx.Elapsed;
            Assert.True(elapsed >= TimeSpan.Zero);
        }

        [Fact]
        public void OperationMetrics_SuccessRate_ShouldCalculateCorrectly()
        {
            _diagnostics.RecordMetric("rate-op", 5.0, true);
            _diagnostics.RecordMetric("rate-op", 5.0, true);
            _diagnostics.RecordMetric("rate-op", 5.0, false);

            var metrics = _diagnostics.GetMetrics("rate-op");
            Assert.NotNull(metrics);
            Assert.Equal(2.0 / 3.0, metrics.SuccessRate, 3);
        }

        [Fact]
        public void OperationMetrics_MedianMilliseconds_ShouldCalculateCorrectly()
        {
            _diagnostics.RecordMetric("median-op", 1.0, true);
            _diagnostics.RecordMetric("median-op", 3.0, true);
            _diagnostics.RecordMetric("median-op", 5.0, true);

            var metrics = _diagnostics.GetMetrics("median-op");
            Assert.NotNull(metrics);
            Assert.Equal(3.0, metrics.MedianMilliseconds, 1);
        }

        [Fact]
        public void OperationMetrics_StandardDeviation_ShouldCalculateCorrectly()
        {
            _diagnostics.RecordMetric("stddev-op", 2.0, true);
            _diagnostics.RecordMetric("stddev-op", 4.0, true);
            _diagnostics.RecordMetric("stddev-op", 4.0, true);
            _diagnostics.RecordMetric("stddev-op", 4.0, true);
            _diagnostics.RecordMetric("stddev-op", 5.0, true);
            _diagnostics.RecordMetric("stddev-op", 5.0, true);
            _diagnostics.RecordMetric("stddev-op", 7.0, true);
            _diagnostics.RecordMetric("stddev-op", 9.0, true);

            var metrics = _diagnostics.GetMetrics("stddev-op");
            Assert.NotNull(metrics);
            Assert.True(metrics.StandardDeviation > 0);
        }

        [Fact]
        public void OperationMetrics_NoSamples_ShouldReturnZero()
        {
            var metrics = new OperationMetrics();
            Assert.Equal(0, metrics.AverageMilliseconds);
            Assert.Equal(0, metrics.MinMilliseconds);
            Assert.Equal(0, metrics.MaxMilliseconds);
            Assert.Equal(0, metrics.MedianMilliseconds);
            Assert.Equal(0, metrics.StandardDeviation);
            Assert.Equal(0, metrics.TotalCalls);
            Assert.Equal(0, metrics.SuccessRate);
        }

        [Fact]
        public void WithDiagnostics_ShouldTrackOperation()
        {
            var tree = new DeviceTree();
            var result = tree.WithDiagnostics("test-op", () => 42);
            Assert.Equal(42, result);

            var metrics = _diagnostics.GetMetrics("test-op");
            Assert.NotNull(metrics);
            Assert.Equal(1, metrics.SuccessCount);
        }

        [Fact]
        public void WithDiagnostics_FailingOperation_ShouldRecordFailure()
        {
            var tree = new DeviceTree();
            Assert.Throws<InvalidOperationException>(() =>
            {
                tree.WithDiagnostics("fail-op", () => throw new InvalidOperationException("test"));
            });

            var metrics = _diagnostics.GetMetrics("fail-op");
            Assert.NotNull(metrics);
            Assert.Equal(1, metrics.FailureCount);
        }

        [Fact]
        public void WithDiagnostics_Action_ShouldTrackOperation()
        {
            var tree = new DeviceTree();
            var executed = false;
            tree.WithDiagnostics("action-op", () => executed = true);
            Assert.True(executed);
        }

        [Fact]
        public void GetPerformanceTier_ShouldReturnCorrectTier()
        {
            _diagnostics.RecordMetric("tier-excellent", 0.5, true);
            _diagnostics.RecordMetric("tier-good", 3.0, true);
            _diagnostics.RecordMetric("tier-acceptable", 15.0, true);
            _diagnostics.RecordMetric("tier-slow", 50.0, true);
            _diagnostics.RecordMetric("tier-critical", 200.0, true);

            Assert.Equal(PerformanceTier.Excellent, _diagnostics.GetMetrics("tier-excellent")!.GetPerformanceTier());
            Assert.Equal(PerformanceTier.Good, _diagnostics.GetMetrics("tier-good")!.GetPerformanceTier());
            Assert.Equal(PerformanceTier.Acceptable, _diagnostics.GetMetrics("tier-acceptable")!.GetPerformanceTier());
            Assert.Equal(PerformanceTier.Slow, _diagnostics.GetMetrics("tier-slow")!.GetPerformanceTier());
            Assert.Equal(PerformanceTier.Critical, _diagnostics.GetMetrics("tier-critical")!.GetPerformanceTier());
        }

        [Fact]
        public void DiagnosticEvent_ShouldHaveProperties()
        {
            var evt = new DiagnosticEvent
            {
                Timestamp = DateTime.UtcNow,
                EventType = DiagnosticEventType.Info,
                OperationName = "test",
                Duration = TimeSpan.FromMilliseconds(5),
                Metadata = "meta"
            };
            Assert.Equal(DiagnosticEventType.Info, evt.EventType);
            Assert.Equal("test", evt.OperationName);
            Assert.Equal("meta", evt.Metadata);
        }
    }

}
