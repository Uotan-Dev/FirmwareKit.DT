using FirmwareKit.DT.Models;
using System.Text;

namespace FirmwareKit.DT.Parsing
{
    /// <summary>
    /// Exception thrown when one or more errors are encountered during DTS source parsing.
    /// Carries all collected parse errors for comprehensive error reporting.
    /// <para>在DTS源码解析期间遇到一个或多个错误时抛出的异常。携带所有已收集的解析错误，用于全面的错误报告。</para>
    /// </summary>
    /// <example>
    /// <code>
    /// try
    /// {
    ///     var tree = DtsParser.Parse(source);
    /// }
    /// catch (DtsParseException ex)
    /// {
    ///     foreach (var error in ex.ParseErrors)
    ///         Console.WriteLine(error);
    /// }
    /// </code>
    /// </example>
    public class DtsParseException : DeviceTreeException
    {
        private readonly string _message;

        /// <summary>
        /// Gets the read-only list of parse errors associated with this exception.
        /// <para>获取与此异常关联的解析错误的只读列表。</para>
        /// </summary>
        public IReadOnlyList<DtsParseError> ParseErrors { get; }

        /// <summary>
        /// Gets the error message including details of all parse errors.
        /// <para>获取包含所有解析错误详细信息的错误消息。</para>
        /// </summary>
        public override string Message => _message;

        /// <summary>
        /// Initializes a new instance of the <see cref="DtsParseException"/> class with a collection of parse errors.
        /// <para>使用解析错误集合初始化<see cref="DtsParseException"/>类的新实例。</para>
        /// </summary>
        /// <param name="errors">The collection of parse errors.<para>解析错误集合。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="errors"/> is null.<para><paramref name="errors"/>为null。</para></exception>
        /// <exception cref="ArgumentException"><paramref name="errors"/> contains no elements.<para><paramref name="errors"/>不包含任何元素。</para></exception>
        public DtsParseException(IEnumerable<DtsParseError> errors)
            : this("DTS parse errors occurred", errors)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DtsParseException"/> class with a message and a collection of parse errors.
        /// <para>使用消息和解析错误集合初始化<see cref="DtsParseException"/>类的新实例。</para>
        /// </summary>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="errors">The collection of parse errors.<para>解析错误集合。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null or <paramref name="errors"/> is null.<para><paramref name="message"/>为null或<paramref name="errors"/>为null。</para></exception>
        /// <exception cref="ArgumentException"><paramref name="errors"/> contains no elements.<para><paramref name="errors"/>不包含任何元素。</para></exception>
        public DtsParseException(string message, IEnumerable<DtsParseError> errors)
            : base(message, FdtErrorCode.BadStructure)
        {
            if (message is null)
                throw new ArgumentNullException(nameof(message));
            if (errors is null)
                throw new ArgumentNullException(nameof(errors));

            var errorList = new List<DtsParseError>(errors);

            if (errorList.Count == 0)
                throw new ArgumentException("Errors collection must contain at least one error", nameof(errors));

            ParseErrors = errorList.AsReadOnly();
            _message = BuildMessage(message, errorList);
        }

        /// <summary>
        /// Builds the combined error message from the base message and all parse errors.
        /// <para>从基本消息和所有解析错误构建组合的错误消息。</para>
        /// </summary>
        /// <param name="baseMessage">The base error message.<para>基本错误消息。</para></param>
        /// <param name="errors">The list of parse errors.<para>解析错误列表。</para></param>
        /// <returns>The formatted combined message.<para>格式化的组合消息。</para></returns>
        private static string BuildMessage(string baseMessage, List<DtsParseError> errors)
        {
            var sb = new StringBuilder();
            sb.Append(baseMessage);
            sb.Append($" ({errors.Count} error(s))");
            sb.AppendLine();

            for (int i = 0; i < errors.Count; i++)
            {
                sb.Append("  ").AppendLine(errors[i].ToString());
            }

            return sb.ToString();
        }
    }
}
