namespace FirmwareKit.DT.Parsing
{
    /// <summary>
    /// Specifies options for controlling DTS (Device Tree Source) parsing behavior,
    /// including error recovery, error collection, and validation settings.
    /// <para>指定用于控制DTS（设备树源码）解析行为的选项，包括错误恢复、错误收集和验证设置。</para>
    /// </summary>
    /// <example>
    /// <code>
    /// var options = new DtsParseOptions
    /// {
    ///     ContinueOnError = true,
    ///     MaxErrorCount = 50,
    ///     RecoverFromErrors = true,
    ///     CollectAllErrors = true,
    ///     IncludeSourceContext = true,
    ///     ValidateDuringParse = false
    /// };
    /// </code>
    /// </example>
    public sealed class DtsParseOptions
    {
        /// <summary>
        /// Gets or sets a value indicating whether the parser should continue parsing after encountering errors.
        /// When set to false, the parser will stop at the first error.
        /// <para>获取或设置一个值，指示解析器在遇到错误后是否应继续解析。设置为false时，解析器将在第一个错误处停止。</para>
        /// </summary>
        /// <value>The default value is <c>true</c>.<para>默认值为<c>true</c>。</para></value>
        public bool ContinueOnError { get; set; } = true;

        /// <summary>
        /// Gets or sets the maximum number of errors to collect before stopping the parser.
        /// This limit only applies when <see cref="ContinueOnError"/> is <c>true</c>.
        /// <para>获取或设置解析器停止前要收集的最大错误数。此限制仅在<see cref="ContinueOnError"/>为<c>true</c>时适用。</para>
        /// </summary>
        /// <value>The default value is 100.<para>默认值为100。</para></value>
        /// <exception cref="ArgumentOutOfRangeException">Value is set to less than 1.<para>值设置为小于1。</para></exception>
        public int MaxErrorCount
        {
            get => _maxErrorCount;
            set
            {
                if (value < 1)
                    throw new ArgumentOutOfRangeException(nameof(value), "MaxErrorCount must be at least 1");
                _maxErrorCount = value;
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether the parser should attempt to recover from parse errors
        /// and continue processing the remaining input.
        /// <para>获取或设置一个值，指示解析器是否应尝试从解析错误中恢复并继续处理剩余输入。</para>
        /// </summary>
        /// <value>The default value is <c>true</c>.<para>默认值为<c>true</c>。</para></value>
        public bool RecoverFromErrors { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the parser should collect all errors instead of
        /// throwing an exception on the first error encountered.
        /// <para>获取或设置一个值，指示解析器是否应收集所有错误，而不是在遇到第一个错误时抛出异常。</para>
        /// </summary>
        /// <value>The default value is <c>true</c>.<para>默认值为<c>true</c>。</para></value>
        public bool CollectAllErrors { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether source context should be included in error messages.
        /// When enabled, the surrounding source lines will be captured in the <see cref="DtsParseError.Context"/> property.
        /// <para>获取或设置一个值，指示错误消息中是否应包含源码上下文。启用时，周围的源代码行将被捕获到<see cref="DtsParseError.Context"/>属性中。</para>
        /// </summary>
        /// <value>The default value is <c>false</c>.<para>默认值为<c>false</c>。</para></value>
        public bool IncludeSourceContext { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether semantic validation rules should be checked during parsing.
        /// When disabled, only syntactic validation is performed during parsing.
        /// <para>获取或设置一个值，指示解析期间是否应检查语义验证规则。禁用时，解析期间仅执行语法验证。</para>
        /// </summary>
        /// <value>The default value is <c>false</c>.<para>默认值为<c>false</c>。</para></value>
        public bool ValidateDuringParse { get; set; } = false;

        private int _maxErrorCount = 100;
    }
}
