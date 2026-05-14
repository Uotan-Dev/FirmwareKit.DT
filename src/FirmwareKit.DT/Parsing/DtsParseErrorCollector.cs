using System.Text;

namespace FirmwareKit.DT.Parsing
{
    /// <summary>
    /// Specifies the severity level of a DTS parse error.
    /// <para>指定DTS解析错误的严重级别。</para>
    /// </summary>
    public enum DtsParseErrorSeverity
    {
        /// <summary>
        /// An error that prevents successful parsing.
        /// <para>阻止成功解析的错误。</para>
        /// </summary>
        Error = 0,

        /// <summary>
        /// A warning that indicates a potential issue but does not prevent parsing.
        /// <para>指示潜在问题但不阻止解析的警告。</para>
        /// </summary>
        Warning = 1,

        /// <summary>
        /// An informational message that does not indicate a problem.
        /// <para>不指示问题的信息性消息。</para>
        /// </summary>
        Info = 2
    }

    /// <summary>
    /// Represents a single parse error encountered during DTS source parsing.
    /// <para>表示在DTS源码解析期间遇到的单个解析错误。</para>
    /// </summary>
    public sealed class DtsParseError
    {
        /// <summary>
        /// Gets the line number where the error occurred (1-based).
        /// <para>获取错误发生的行号（从1开始）。</para>
        /// </summary>
        public int Line { get; }

        /// <summary>
        /// Gets the column number where the error occurred (1-based).
        /// <para>获取错误发生的列号（从1开始）。</para>
        /// </summary>
        public int Column { get; }

        /// <summary>
        /// Gets the error message describing the parse error.
        /// <para>获取描述解析错误的错误消息。</para>
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Gets the severity level of the parse error.
        /// <para>获取解析错误的严重级别。</para>
        /// </summary>
        public DtsParseErrorSeverity Severity { get; }

        /// <summary>
        /// Gets the source file path where the error occurred, or null if not available.
        /// <para>获取错误发生的源文件路径，如果不可用则为null。</para>
        /// </summary>
        public string? SourcePath { get; }

        /// <summary>
        /// Gets the source context surrounding the error, or null if not available.
        /// <para>获取错误周围的源码上下文，如果不可用则为null。</para>
        /// </summary>
        public string? Context { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DtsParseError"/> class.
        /// <para>初始化<see cref="DtsParseError"/>类的新实例。</para>
        /// </summary>
        /// <param name="line">The line number where the error occurred (1-based).<para>错误发生的行号（从1开始）。</para></param>
        /// <param name="column">The column number where the error occurred (1-based).<para>错误发生的列号（从1开始）。</para></param>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="severity">The severity level of the error.<para>错误的严重级别。</para></param>
        /// <param name="sourcePath">The source file path, or null if not available.<para>源文件路径，如果不可用则为null。</para></param>
        /// <param name="context">The source context surrounding the error, or null if not available.<para>错误周围的源码上下文，如果不可用则为null。</para></param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> is less than 1 or <paramref name="column"/> is less than 1.<para><paramref name="line"/>小于1或<paramref name="column"/>小于1。</para></exception>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null.<para><paramref name="message"/>为null。</para></exception>
        public DtsParseError(int line, int column, string message, DtsParseErrorSeverity severity = DtsParseErrorSeverity.Error, string? sourcePath = null, string? context = null)
        {
            if (line < 1)
                throw new ArgumentOutOfRangeException(nameof(line), "Line number must be at least 1");
            if (column < 1)
                throw new ArgumentOutOfRangeException(nameof(column), "Column number must be at least 1");
            if (message is null)
                throw new ArgumentNullException(nameof(message));

            Line = line;
            Column = column;
            Message = message;
            Severity = severity;
            SourcePath = sourcePath;
            Context = context;
        }

        /// <summary>
        /// Returns a string representation of the parse error.
        /// <para>返回解析错误的字符串表示。</para>
        /// </summary>
        /// <returns>A formatted string containing the error details.<para>包含错误详细信息的格式化字符串。</para></returns>
        public override string ToString()
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(SourcePath))
                sb.Append(SourcePath).Append(':');

            sb.Append(Line).Append(':').Append(Column).Append(": ");

            sb.Append(Severity switch
            {
                DtsParseErrorSeverity.Error => "error",
                DtsParseErrorSeverity.Warning => "warning",
                DtsParseErrorSeverity.Info => "info",
                _ => Severity.ToString()
            });

            sb.Append(": ").Append(Message);

            if (!string.IsNullOrEmpty(Context))
                sb.Append(" [").Append(Context).Append(']');

            return sb.ToString();
        }
    }

    /// <summary>
    /// Collects and aggregates parse errors encountered during DTS source parsing,
    /// supporting error recovery and batch error reporting.
    /// <para>收集和聚合在DTS源码解析期间遇到的解析错误，支持错误恢复和批量错误报告。</para>
    /// </summary>
    /// <example>
    /// <code>
    /// var collector = new DtsParseErrorCollector();
    /// collector.AddError(10, 5, "Missing semicolon");
    /// collector.AddWarning(20, 1, "Deprecated syntax");
    /// if (collector.HasErrors)
    ///     Console.WriteLine(collector.GetSummary());
    /// </code>
    /// </example>
    public sealed class DtsParseErrorCollector
    {
        private readonly List<DtsParseError> _errors = new();

        /// <summary>
        /// Gets the read-only list of all collected parse errors, warnings, and info messages.
        /// <para>获取所有已收集的解析错误、警告和信息消息的只读列表。</para>
        /// </summary>
        public IReadOnlyList<DtsParseError> Errors => _errors;

        /// <summary>
        /// Gets a value indicating whether any errors with <see cref="DtsParseErrorSeverity.Error"/> severity have been collected.
        /// <para>获取一个值，指示是否已收集任何严重级别为<see cref="DtsParseErrorSeverity.Error"/>的错误。</para>
        /// </summary>
        public bool HasErrors => _errors.Exists(e => e.Severity == DtsParseErrorSeverity.Error);

        /// <summary>
        /// Gets a value indicating whether any warnings have been collected.
        /// <para>获取一个值，指示是否已收集任何警告。</para>
        /// </summary>
        public bool HasWarnings => _errors.Exists(e => e.Severity == DtsParseErrorSeverity.Warning);

        /// <summary>
        /// Gets the number of errors with <see cref="DtsParseErrorSeverity.Error"/> severity.
        /// <para>获取严重级别为<see cref="DtsParseErrorSeverity.Error"/>的错误数量。</para>
        /// </summary>
        public int ErrorCount => _errors.Count(e => e.Severity == DtsParseErrorSeverity.Error);

        /// <summary>
        /// Gets the number of warnings collected.
        /// <para>获取已收集的警告数量。</para>
        /// </summary>
        public int WarningCount => _errors.Count(e => e.Severity == DtsParseErrorSeverity.Warning);

        /// <summary>
        /// Adds a parse error with the specified details.
        /// <para>添加具有指定详细信息的解析错误。</para>
        /// </summary>
        /// <param name="line">The line number where the error occurred (1-based).<para>错误发生的行号（从1开始）。</para></param>
        /// <param name="column">The column number where the error occurred (1-based).<para>错误发生的列号（从1开始）。</para></param>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="severity">The severity level. Defaults to <see cref="DtsParseErrorSeverity.Error"/>.<para>严重级别。默认为<see cref="DtsParseErrorSeverity.Error"/>。</para></param>
        /// <param name="sourcePath">The source file path, or null if not available.<para>源文件路径，如果不可用则为null。</para></param>
        /// <param name="context">The source context, or null if not available.<para>源码上下文，如果不可用则为null。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null.<para><paramref name="message"/>为null。</para></exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> is less than 1 or <paramref name="column"/> is less than 1.<para><paramref name="line"/>小于1或<paramref name="column"/>小于1。</para></exception>
        public void AddError(int line, int column, string message, DtsParseErrorSeverity severity = DtsParseErrorSeverity.Error, string? sourcePath = null, string? context = null)
        {
            _errors.Add(new DtsParseError(line, column, message, severity, sourcePath, context));
        }

        /// <summary>
        /// Adds a warning with the specified details.
        /// <para>添加具有指定详细信息的警告。</para>
        /// </summary>
        /// <param name="line">The line number where the warning occurred (1-based).<para>警告发生的行号（从1开始）。</para></param>
        /// <param name="column">The column number where the warning occurred (1-based).<para>警告发生的列号（从1开始）。</para></param>
        /// <param name="message">The warning message.<para>警告消息。</para></param>
        /// <param name="sourcePath">The source file path, or null if not available.<para>源文件路径，如果不可用则为null。</para></param>
        /// <param name="context">The source context, or null if not available.<para>源码上下文，如果不可用则为null。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null.<para><paramref name="message"/>为null。</para></exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> is less than 1 or <paramref name="column"/> is less than 1.<para><paramref name="line"/>小于1或<paramref name="column"/>小于1。</para></exception>
        public void AddWarning(int line, int column, string message, string? sourcePath = null, string? context = null)
        {
            _errors.Add(new DtsParseError(line, column, message, DtsParseErrorSeverity.Warning, sourcePath, context));
        }

        /// <summary>
        /// Adds an informational message with the specified details.
        /// <para>添加具有指定详细信息的信息性消息。</para>
        /// </summary>
        /// <param name="line">The line number of the info message (1-based).<para>信息消息的行号（从1开始）。</para></param>
        /// <param name="column">The column number of the info message (1-based).<para>信息消息的列号（从1开始）。</para></param>
        /// <param name="message">The info message.<para>信息消息。</para></param>
        /// <param name="sourcePath">The source file path, or null if not available.<para>源文件路径，如果不可用则为null。</para></param>
        /// <param name="context">The source context, or null if not available.<para>源码上下文，如果不可用则为null。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null.<para><paramref name="message"/>为null。</para></exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> is less than 1 or <paramref name="column"/> is less than 1.<para><paramref name="line"/>小于1或<paramref name="column"/>小于1。</para></exception>
        public void AddInfo(int line, int column, string message, string? sourcePath = null, string? context = null)
        {
            _errors.Add(new DtsParseError(line, column, message, DtsParseErrorSeverity.Info, sourcePath, context));
        }

        /// <summary>
        /// Removes all collected errors, warnings, and info messages.
        /// <para>移除所有已收集的错误、警告和信息消息。</para>
        /// </summary>
        public void Clear()
        {
            _errors.Clear();
        }

        /// <summary>
        /// Returns a formatted summary of all collected errors, warnings, and info messages.
        /// <para>返回所有已收集的错误、警告和信息消息的格式化摘要。</para>
        /// </summary>
        /// <returns>A formatted string containing the count of each severity level and the details of each entry.<para>包含每种严重级别计数和每条条目详细信息的格式化字符串。</para></returns>
        public string GetSummary()
        {
            if (_errors.Count == 0)
                return "No errors found.";

            var sb = new StringBuilder();
            var errorCount = ErrorCount;
            var warningCount = WarningCount;
            var infoCount = _errors.Count - errorCount - warningCount;

            sb.Append($"{errorCount} error(s), {warningCount} warning(s), {infoCount} info message(s)");
            sb.AppendLine();
            sb.AppendLine();

            for (int i = 0; i < _errors.Count; i++)
            {
                sb.AppendLine(_errors[i].ToString());
            }

            return sb.ToString();
        }

        /// <summary>
        /// Merges the errors from another collector into this collector.
        /// <para>将另一个收集器的错误合并到此收集器中。</para>
        /// </summary>
        /// <param name="other">The error collector to merge from.<para>要合并的错误收集器。</para></param>
        /// <returns>This collector instance with the merged errors for fluent chaining.<para>合并了错误的此收集器实例，支持链式调用。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="other"/> is null.<para><paramref name="other"/>为null。</para></exception>
        public DtsParseErrorCollector Merge(DtsParseErrorCollector other)
        {
            if (other is null)
                throw new ArgumentNullException(nameof(other));

            _errors.AddRange(other._errors);
            return this;
        }

        /// <summary>
        /// Creates a <see cref="DtsParseErrorCollector"/> from an exception.
        /// The exception is recorded as a single error at line 1, column 1.
        /// <para>从异常创建<see cref="DtsParseErrorCollector"/>。异常被记录为行1、列1处的单个错误。</para>
        /// </summary>
        /// <param name="ex">The exception to convert.<para>要转换的异常。</para></param>
        /// <param name="sourcePath">The source file path, or null if not available.<para>源文件路径，如果不可用则为null。</para></param>
        /// <returns>A new error collector containing the exception as a parse error.<para>包含异常作为解析错误的新错误收集器。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="ex"/> is null.<para><paramref name="ex"/>为null。</para></exception>
        public static DtsParseErrorCollector FromException(Exception ex, string? sourcePath = null)
        {
            if (ex is null)
                throw new ArgumentNullException(nameof(ex));

            var collector = new DtsParseErrorCollector();
            collector.AddError(1, 1, ex.Message, DtsParseErrorSeverity.Error, sourcePath, ex.GetType().Name);
            return collector;
        }
    }
}
