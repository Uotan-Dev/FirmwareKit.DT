using FirmwareKit.DT.Models;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace FirmwareKit.DT.Diagnostics
{
    /// <summary>
    /// Provides performance monitoring and diagnostics capabilities for Device Tree operations.
    /// <para>提供设备树操作的性能监控和诊断功能。</para>
    /// </summary>
    public sealed class DeviceTreeDiagnostics : IDisposable
    {
        private static readonly Lazy<DeviceTreeDiagnostics> _instance = new(() => new DeviceTreeDiagnostics());
        private readonly ConcurrentDictionary<string, OperationMetrics> _metrics = new();
        private readonly ConcurrentQueue<DiagnosticEvent> _events = new();
        private readonly Stopwatch _uptime = Stopwatch.StartNew();
        private bool _enabled = true;
        private readonly int _maxEvents = 10000;
#pragma warning disable CS0414
        private readonly int _maxMetricsEntries = 100;
#pragma warning restore CS0414

        private DeviceTreeDiagnostics() { }

        /// <summary>
        /// Gets the singleton instance of the diagnostics provider.
        /// <para>获取诊断提供程序的单例实例。</para>
        /// </summary>
        public static DeviceTreeDiagnostics Instance => _instance.Value;

        /// <summary>
        /// Gets or sets whether diagnostics collection is enabled.
        /// <para>获取或设置是否启用诊断收集。</para>
        /// </summary>
        public bool Enabled
        {
            get => _enabled;
            set => _enabled = value;
        }

        /// <summary>
        /// Gets the uptime of the diagnostics system.
        /// <para>获取诊断系统的运行时间。</para>
        /// </summary>
        public TimeSpan Uptime => _uptime.Elapsed;

        /// <summary>
        /// Records the start of an operation.
        /// <para>记录操作的开始。</para>
        /// </summary>
        /// <param name="operationName">The operation name.<para>操作名称。</para></param>
        /// <returns>An operation context for recording completion.<para>用于记录完成状态的操作上下文。</para></returns>
        public OperationContext BeginOperation(string operationName)
        {
            return new OperationContext(this, operationName);
        }

        /// <summary>
        /// Records an operation metric.
        /// <para>记录操作指标。</para>
        /// </summary>
        /// <param name="operationName">The operation name.<para>操作名称。</para></param>
        /// <param name="elapsedMilliseconds">The elapsed time in milliseconds.<para>经过的时间（毫秒）。</para></param>
        /// <param name="success">Whether the operation succeeded.<para>操作是否成功。</para></param>
        /// <param name="metadata">Optional metadata about the operation.<para>关于操作的可选元数据。</para></param>
        public void RecordMetric(string operationName, double elapsedMilliseconds, bool success, string? metadata = null)
        {
            if (!_enabled) return;

            _metrics.AddOrUpdate(
                operationName,
                _ =>
                {
                    var m = new OperationMetrics { Name = operationName };
                    m.Record(elapsedMilliseconds, success);
                    return m;
                },
                (_, metrics) =>
                {
                    metrics.Record(elapsedMilliseconds, success);
                    return metrics;
                });

            var evt = new DiagnosticEvent
            {
                Timestamp = DateTime.UtcNow,
                EventType = success ? DiagnosticEventType.OperationCompleted : DiagnosticEventType.OperationFailed,
                OperationName = operationName,
                Duration = TimeSpan.FromMilliseconds(elapsedMilliseconds),
                Metadata = metadata
            };

            EnqueueEvent(evt);
        }

        /// <summary>
        /// Records a custom diagnostic event.
        /// <para>记录自定义诊断事件。</para>
        /// </summary>
        /// <param name="eventType">The event type.<para>事件类型。</para></param>
        /// <param name="message">The event message.<para>事件消息。</para></param>
        /// <param name="metadata">Optional metadata.<para>可选元数据。</para></param>
        public void RecordEvent(DiagnosticEventType eventType, string message, string? metadata = null)
        {
            if (!_enabled) return;

            EnqueueEvent(new DiagnosticEvent
            {
                Timestamp = DateTime.UtcNow,
                EventType = eventType,
                OperationName = message,
                Metadata = metadata
            });
        }

        /// <summary>
        /// Gets metrics for a specific operation.
        /// <para>获取特定操作的指标。</para>
        /// </summary>
        /// <param name="operationName">The operation name.<para>操作名称。</para></param>
        /// <returns>The metrics, or null if not found.<para>指标，如果未找到则为null。</para></returns>
        public OperationMetrics? GetMetrics(string operationName)
        {
            return _metrics.TryGetValue(operationName, out var metrics) ? metrics : null;
        }

        /// <summary>
        /// Gets all recorded metrics.
        /// <para>获取所有已记录的指标。</para>
        /// </summary>
        /// <returns>A collection of all metrics.<para>所有指标的集合。</para></returns>
        public IReadOnlyCollection<OperationMetrics> GetAllMetrics()
        {
            return _metrics.Values.ToList();
        }

        /// <summary>
        /// Gets recent diagnostic events.
        /// <para>获取最近的诊断事件。</para>
        /// </summary>
        /// <param name="count">The maximum number of events to return.<para>要返回的最大事件数。</para></param>
        /// <returns>A list of recent events.<para>最近事件的列表。</para></returns>
        public IReadOnlyList<DiagnosticEvent> GetRecentEvents(int count = 100)
        {
            return _events.Reverse().Take(count).ToList();
        }

        /// <summary>
        /// Gets events filtered by type.
        /// <para>获取按类型筛选的事件。</para>
        /// </summary>
        /// <param name="eventType">The event type to filter by.<para>要筛选的事件类型。</para></param>
        /// <param name="count">The maximum number of events to return.<para>要返回的最大事件数。</para></param>
        /// <returns>A list of matching events.<para>匹配事件的列表。</para></returns>
        public IReadOnlyList<DiagnosticEvent> GetEvents(DiagnosticEventType eventType, int count = 100)
        {
            return _events.Where(e => e.EventType == eventType).Reverse().Take(count).ToList();
        }

        /// <summary>
        /// Resets all diagnostics data.
        /// <para>重置所有诊断数据。</para>
        /// </summary>
        public void Reset()
        {
            _metrics.Clear();
            while (_events.TryDequeue(out _)) { }
            _uptime.Restart();
        }

        /// <summary>
        /// Generates a diagnostic report.
        /// <para>生成诊断报告。</para>
        /// </summary>
        /// <returns>A formatted diagnostic report string.<para>格式化的诊断报告字符串。</para></returns>
        public string GenerateReport()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine("           Device Tree Diagnostics Report");
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            sb.AppendLine($"Uptime: {_uptime.Elapsed:hh\\:mm\\:ss}");
            sb.AppendLine($"Diagnostics Enabled: {_enabled}");
            sb.AppendLine();

            sb.AppendLine("─── Operation Metrics ────────────────────────────────────────────");
            var metrics = _metrics.Values.OrderByDescending(m => m.TotalCalls).ToList();
            if (metrics.Count == 0)
            {
                sb.AppendLine("  No metrics recorded.");
            }
            else
            {
                sb.AppendLine($"  {"Operation",-30} {"Calls",-8} {"Avg(ms)",-10} {"Min(ms)",-10} {"Max(ms)",-10} {"Success %",-10}");
                sb.AppendLine($"  {"─".PadRight(30, '─'),-30} {"─".PadRight(8, '─'),-8} {"─".PadRight(10, '─'),-10} {"─".PadRight(10, '─'),-10} {"─".PadRight(10, '─'),-10} {"─".PadRight(10, '─'),-10}");
                foreach (var m in metrics.Take(20))
                {
                    sb.AppendLine($"  {m.Name,-30} {m.TotalCalls,-8} {m.AverageMilliseconds:F3,-10} {m.MinMilliseconds:F3,-10} {m.MaxMilliseconds:F3,-10} {m.SuccessRate:P1,-10}");
                }
            }

            sb.AppendLine();
            sb.AppendLine("─── Recent Events ─────────────────────────────────────────────────");
            var events = _events.Reverse().Take(10).ToList();
            if (events.Count == 0)
            {
                sb.AppendLine("  No events recorded.");
            }
            else
            {
                foreach (var evt in events)
                {
                    var icon = evt.EventType switch
                    {
                        DiagnosticEventType.OperationCompleted => "✓",
                        DiagnosticEventType.OperationFailed => "✗",
                        DiagnosticEventType.Warning => "⚠",
                        DiagnosticEventType.Info => "ℹ",
                        _ => "•"
                    };
                    sb.AppendLine($"  {icon} [{evt.Timestamp:HH:mm:ss.fff}] {evt.OperationName} ({evt.Duration.TotalMilliseconds:F3}ms)");
                }
            }

            sb.AppendLine();
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            return sb.ToString();
        }

        private void EnqueueEvent(DiagnosticEvent evt)
        {
            _events.Enqueue(evt);
            while (_events.Count > _maxEvents && _events.TryDequeue(out _)) { }
        }

        /// <summary>
        /// Disables diagnostics and releases resources.
        /// <para>禁用诊断并释放资源。</para>
        /// </summary>
        public void Dispose()
        {
            _enabled = false;
        }
    }

    /// <summary>
    /// Represents an ongoing operation for timing purposes.
    /// <para>表示用于计时的正在进行的操作。</para>
    /// </summary>
    public sealed class OperationContext : IDisposable
    {
        private readonly DeviceTreeDiagnostics _diagnostics;
        private readonly string _operationName;
        private readonly Stopwatch _stopwatch;
        private bool _disposed;

        internal OperationContext(DeviceTreeDiagnostics diagnostics, string operationName)
        {
            _diagnostics = diagnostics;
            _operationName = operationName;
            _stopwatch = Stopwatch.StartNew();
        }

        /// <summary>
        /// Marks the operation as completed successfully.
        /// <para>将操作标记为成功完成。</para>
        /// </summary>
        public void Complete()
        {
            Complete(null);
        }

        /// <summary>
        /// Marks the operation as completed with optional metadata.
        /// <para>将操作标记为完成，附带可选元数据。</para>
        /// </summary>
        /// <param name="metadata">Optional metadata about the operation.<para>关于操作的可选元数据。</para></param>
        public void Complete(string? metadata)
        {
            if (_disposed) return;
            _disposed = true;
            _stopwatch.Stop();
            _diagnostics.RecordMetric(_operationName, _stopwatch.Elapsed.TotalMilliseconds, true, metadata);
        }

        /// <summary>
        /// Marks the operation as failed.
        /// <para>将操作标记为失败。</para>
        /// </summary>
        /// <param name="errorMessage">The error message.<para>错误消息。</para></param>
        public void Fail(string? errorMessage = null)
        {
            if (_disposed) return;
            _disposed = true;
            _stopwatch.Stop();
            _diagnostics.RecordMetric(_operationName, _stopwatch.Elapsed.TotalMilliseconds, false, errorMessage);
        }

        /// <summary>
        /// Gets the elapsed time so far.
        /// <para>获取到目前为止经过的时间。</para>
        /// </summary>
        public TimeSpan Elapsed => _stopwatch.Elapsed;

        /// <summary>
        /// Completes the operation and records metrics.
        /// <para>完成操作并记录指标。</para>
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                Complete();
            }
        }
    }

    /// <summary>
    /// Represents metrics for a specific operation.
    /// <para>表示特定操作的指标。</para>
    /// </summary>
    public sealed class OperationMetrics
    {
        private readonly object _lock = new();
        private readonly List<double> _samples = new();
        private int _successCount;
        private int _failureCount;

        /// <summary>
        /// Gets or sets the name of the operation.
        /// <para>获取或设置操作名称。</para>
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets the total number of calls.
        /// <para>获取总调用次数。</para>
        /// </summary>
        public int TotalCalls => _successCount + _failureCount;

        /// <summary>
        /// Gets the number of successful calls.
        /// <para>获取成功调用次数。</para>
        /// </summary>
        public int SuccessCount => _successCount;

        /// <summary>
        /// Gets the number of failed calls.
        /// <para>获取失败调用次数。</para>
        /// </summary>
        public int FailureCount => _failureCount;

        /// <summary>
        /// Gets the success rate as a value between 0 and 1.
        /// <para>获取成功率，值在0到1之间。</para>
        /// </summary>
        public double SuccessRate => TotalCalls > 0 ? (double)_successCount / TotalCalls : 0;

        /// <summary>
        /// Gets the average duration in milliseconds.
        /// <para>获取平均持续时间（毫秒）。</para>
        /// </summary>
        public double AverageMilliseconds
        {
            get
            {
                lock (_lock)
                {
                    return _samples.Count > 0 ? _samples.Average() : 0;
                }
            }
        }

        /// <summary>
        /// Gets the minimum duration in milliseconds.
        /// <para>获取最小持续时间（毫秒）。</para>
        /// </summary>
        public double MinMilliseconds
        {
            get
            {
                lock (_lock)
                {
                    return _samples.Count > 0 ? _samples.Min() : 0;
                }
            }
        }

        /// <summary>
        /// Gets the maximum duration in milliseconds.
        /// <para>获取最大持续时间（毫秒）。</para>
        /// </summary>
        public double MaxMilliseconds
        {
            get
            {
                lock (_lock)
                {
                    return _samples.Count > 0 ? _samples.Max() : 0;
                }
            }
        }

        /// <summary>
        /// Gets the median duration in milliseconds.
        /// <para>获取中位数持续时间（毫秒）。</para>
        /// </summary>
        public double MedianMilliseconds
        {
            get
            {
                lock (_lock)
                {
                    if (_samples.Count == 0) return 0;
                    var sorted = _samples.OrderBy(x => x).ToList();
                    int mid = sorted.Count / 2;
                    return sorted.Count % 2 == 0 ? (sorted[mid - 1] + sorted[mid]) / 2 : sorted[mid];
                }
            }
        }

        /// <summary>
        /// Gets the standard deviation of durations in milliseconds.
        /// <para>获取持续时间的标准差（毫秒）。</para>
        /// </summary>
        public double StandardDeviation
        {
            get
            {
                lock (_lock)
                {
                    if (_samples.Count <= 1) return 0;
                    var avg = _samples.Average();
                    var sumOfSquares = _samples.Sum(x => (x - avg) * (x - avg));
                    return Math.Sqrt(sumOfSquares / _samples.Count);
                }
            }
        }

        internal void Record(double milliseconds, bool success)
        {
            lock (_lock)
            {
                _samples.Add(milliseconds);
                if (_samples.Count > 1000)
                {
                    _samples.RemoveAt(0);
                }
                if (success)
                    _successCount++;
                else
                    _failureCount++;
            }
        }
    }

    /// <summary>
    /// Represents a diagnostic event.
    /// <para>表示诊断事件。</para>
    /// </summary>
    public sealed class DiagnosticEvent
    {
        /// <summary>
        /// Gets or sets the timestamp of the event.
        /// <para>获取或设置事件的时间戳。</para>
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Gets or sets the type of the event.
        /// <para>获取或设置事件的类型。</para>
        /// </summary>
        public DiagnosticEventType EventType { get; set; }

        /// <summary>
        /// Gets or sets the name of the operation.
        /// <para>获取或设置操作名称。</para>
        /// </summary>
        public string OperationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the duration of the operation.
        /// <para>获取或设置操作的持续时间。</para>
        /// </summary>
        public TimeSpan Duration { get; set; }

        /// <summary>
        /// Gets or sets optional metadata for the event.
        /// <para>获取或设置事件的可选元数据。</para>
        /// </summary>
        public string? Metadata { get; set; }
    }

    /// <summary>
    /// Specifies the type of diagnostic event.
    /// <para>指定诊断事件的类型。</para>
    /// </summary>
    public enum DiagnosticEventType
    {
        /// <summary>
        /// An operation completed successfully.
        /// <para>操作成功完成。</para>
        /// </summary>
        OperationCompleted,

        /// <summary>
        /// An operation failed.
        /// <para>操作失败。</para>
        /// </summary>
        OperationFailed,

        /// <summary>
        /// A warning event.
        /// <para>警告事件。</para>
        /// </summary>
        Warning,

        /// <summary>
        /// An informational event.
        /// <para>信息事件。</para>
        /// </summary>
        Info,

        /// <summary>
        /// Memory was allocated.
        /// <para>内存已分配。</para>
        /// </summary>
        MemoryAllocated,

        /// <summary>
        /// A cache hit occurred.
        /// <para>发生缓存命中。</para>
        /// </summary>
        CacheHit,

        /// <summary>
        /// A cache miss occurred.
        /// <para>发生缓存未命中。</para>
        /// </summary>
        CacheMiss
    }

    /// <summary>
    /// Provides extension methods for integrating diagnostics with Device Tree operations.
    /// <para>提供将诊断与设备树操作集成的扩展方法。</para>
    /// </summary>
    public static class DeviceTreeDiagnosticsExtensions
    {
        /// <summary>
        /// Executes an operation with diagnostics tracking.
        /// <para>执行带有诊断跟踪的操作。</para>
        /// </summary>
        /// <typeparam name="T">The return type.<para>返回类型。</para></typeparam>
        /// <param name="tree">The Device Tree (unused, for extension method syntax).<para>设备树（未使用，用于扩展方法语法）。</para></param>
        /// <param name="operationName">The operation name.<para>操作名称。</para></param>
        /// <param name="func">The function to execute.<para>要执行的函数。</para></param>
        /// <returns>The result of the function.<para>函数的结果。</para></returns>
        public static T WithDiagnostics<T>(this DeviceTree tree, string operationName, Func<T> func)
        {
            using var ctx = DeviceTreeDiagnostics.Instance.BeginOperation(operationName);
            try
            {
                var result = func();
                ctx.Complete();
                return result;
            }
            catch (Exception ex)
            {
                ctx.Fail(ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Executes an operation with diagnostics tracking.
        /// <para>执行带有诊断跟踪的操作。</para>
        /// </summary>
        /// <param name="tree">The Device Tree (unused, for extension method syntax).<para>设备树（未使用，用于扩展方法语法）。</para></param>
        /// <param name="operationName">The operation name.<para>操作名称。</para></param>
        /// <param name="action">The action to execute.<para>要执行的操作。</para></param>
        public static void WithDiagnostics(this DeviceTree tree, string operationName, Action action)
        {
            using var ctx = DeviceTreeDiagnostics.Instance.BeginOperation(operationName);
            try
            {
                action();
                ctx.Complete();
            }
            catch (Exception ex)
            {
                ctx.Fail(ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Gets the performance tier for an operation based on its average execution time.
        /// <para>根据平均执行时间获取操作的性能等级。</para>
        /// </summary>
        /// <param name="metrics">The operation metrics.<para>操作指标。</para></param>
        /// <returns>The performance tier.<para>性能等级。</para></returns>
        public static PerformanceTier GetPerformanceTier(this OperationMetrics metrics)
        {
            var avg = metrics.AverageMilliseconds;
            return avg switch
            {
                < 1 => PerformanceTier.Excellent,
                < 5 => PerformanceTier.Good,
                < 20 => PerformanceTier.Acceptable,
                < 100 => PerformanceTier.Slow,
                _ => PerformanceTier.Critical
            };
        }
    }

    /// <summary>
    /// Specifies the performance tier for an operation.
    /// <para>指定操作的性能等级。</para>
    /// </summary>
    public enum PerformanceTier
    {
        /// <summary>
        /// Excellent performance.
        /// <para>优秀性能。</para>
        /// </summary>
        Excellent,

        /// <summary>
        /// Good performance.
        /// <para>良好性能。</para>
        /// </summary>
        Good,

        /// <summary>
        /// Acceptable performance.
        /// <para>可接受性能。</para>
        /// </summary>
        Acceptable,

        /// <summary>
        /// Slow performance.
        /// <para>较慢性能。</para>
        /// </summary>
        Slow,

        /// <summary>
        /// Critical performance issue.
        /// <para>严重性能问题。</para>
        /// </summary>
        Critical
    }

}
