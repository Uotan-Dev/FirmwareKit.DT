namespace FirmwareKit.DT.Models;

/// <summary>
/// Represents errors that occur during Device Tree parsing.
/// <para>表示设备树解析过程中发生的错误。</para>
/// </summary>
public class ParsingException : DeviceTreeException
{
    /// <summary>
    /// Gets the line number where the error occurred.
    /// <para>获取发生错误的行号。</para>
    /// </summary>
    public int Line { get; }

    /// <summary>
    /// Gets the column number where the error occurred.
    /// <para>获取发生错误的列号。</para>
    /// </summary>
    public int Column { get; }

    /// <summary>
    /// Gets the character position where the error occurred.
    /// <para>获取发生错误的字符位置。</para>
    /// </summary>
    public int Position { get; }

    /// <summary>
    /// Gets the source text fragment around the error position.
    /// <para>获取错误位置附近的源文本片段。</para>
    /// </summary>
    public string? SourceFragment { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ParsingException"/> class.
    /// <para>初始化 <see cref="ParsingException"/> 类的新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    /// <param name="line">The line number.<para>行号。</para></param>
    /// <param name="column">The column number.<para>列号。</para></param>
    /// <param name="position">The character position.<para>字符位置。</para></param>
    public ParsingException(string message, int line, int column, int position)
        : base($"{message} (line {line}, column {column})")
    {
        Line = line;
        Column = column;
        Position = position;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ParsingException"/> class with source fragment.
    /// <para>使用源片段初始化 <see cref="ParsingException"/> 类的新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    /// <param name="line">The line number.<para>行号。</para></param>
    /// <param name="column">The column number.<para>列号。</para></param>
    /// <param name="position">The character position.<para>字符位置。</para></param>
    /// <param name="sourceFragment">The source text fragment.<para>源文本片段。</para></param>
    public ParsingException(string message, int line, int column, int position, string sourceFragment)
        : base($"{message} (line {line}, column {column})")
    {
        Line = line;
        Column = column;
        Position = position;
        SourceFragment = sourceFragment;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ParsingException"/> class with an inner exception.
    /// <para>使用内部异常初始化 <see cref="ParsingException"/> 类的新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    /// <param name="line">The line number.<para>行号。</para></param>
    /// <param name="column">The column number.<para>列号。</para></param>
    /// <param name="position">The character position.<para>字符位置。</para></param>
    /// <param name="innerException">The inner exception.<para>内部异常。</para></param>
    public ParsingException(string message, int line, int column, int position, Exception innerException)
        : base($"{message} (line {line}, column {column})", innerException)
    {
        Line = line;
        Column = column;
        Position = position;
    }

    /// <summary>
    /// Gets a detailed error message including source fragment if available.
    /// <para>获取详细的错误消息，包括源片段（如果可用）。</para>
    /// </summary>
    /// <returns>The detailed error message.<para>详细的错误消息。</para></returns>
    public string GetDetailedMessage()
    {
        var msg = $"{Message}";
        if (!string.IsNullOrEmpty(SourceFragment))
        {
            msg += $"\nSource fragment: {SourceFragment}";
        }
        return msg;
    }
}

/// <summary>
/// Represents syntax errors during Device Tree parsing.
/// <para>表示设备树解析过程中的语法错误。</para>
/// </summary>
public class SyntaxException : ParsingException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SyntaxException"/> class.
    /// <para>初始化 <see cref="SyntaxException"/> 类的新实例。</para>
    /// </summary>
    public SyntaxException(string message, int line, int column, int position)
        : base(message, line, column, position) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SyntaxException"/> class with source fragment.
    /// <para>使用源片段初始化 <see cref="SyntaxException"/> 类的新实例。</para>
    /// </summary>
    public SyntaxException(string message, int line, int column, int position, string sourceFragment)
        : base(message, line, column, position, sourceFragment) { }
}

/// <summary>
/// Represents validation errors during Device Tree parsing.
/// <para>表示设备树解析过程中的验证错误。</para>
/// </summary>
public class ValidationException : ParsingException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationException"/> class.
    /// <para>初始化 <see cref="ValidationException"/> 类的新实例。</para>
    /// </summary>
    public ValidationException(string message, int line, int column, int position)
        : base(message, line, column, position) { }
}

/// <summary>
/// Provides helper methods for parser error reporting.
/// <para>提供解析器错误报告的辅助方法。</para>
/// </summary>
public static class ParserErrorHelper
{
    /// <summary>
    /// Gets the line and column number for a given position in the source text.
    /// <para>获取源文本中给定位置的行号和列号。</para>
    /// </summary>
    /// <param name="text">The source text.<para>源文本。</para></param>
    /// <param name="position">The character position.<para>字符位置。</para></param>
    /// <returns>A tuple containing the line and column numbers.<para>包含行号和列号的元组。</para></returns>
    public static (int Line, int Column) GetLineAndColumn(string text, int position)
    {
        if (position < 0 || position >= text.Length)
            return (1, 1);

        int line = 1;
        int column = 1;

        for (int i = 0; i < position; i++)
        {
            if (text[i] == '\n')
            {
                line++;
                column = 1;
            }
            else if (text[i] == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                line++;
                column = 1;
            }
            else
            {
                column++;
            }
        }

        return (line, column);
    }

    /// <summary>
    /// Gets a fragment of source text around the specified position for error context.
    /// <para>获取指定位置周围的源文本片段，用于错误上下文。</para>
    /// </summary>
    /// <param name="text">The source text.<para>源文本。</para></param>
    /// <param name="position">The character position.<para>字符位置。</para></param>
    /// <param name="contextLength">The number of characters of context on each side.<para>每侧上下文字符数。</para></param>
    /// <returns>The source text fragment.<para>源文本片段。</para></returns>
    public static string GetSourceFragment(string text, int position, int contextLength = 30)
    {
        if (position < 0 || position >= text.Length)
            return string.Empty;

        int start = Math.Max(0, position - contextLength);
        int end = Math.Min(text.Length, position + contextLength);

        while (start > 0 && text[start] != '\n' && text[start] != '\r')
            start--;
        if (start > 0)
            start++;

        while (end < text.Length && text[end] != '\n' && text[end] != '\r')
            end++;

        return text.Substring(start, end - start).Replace("\n", " ").Replace("\r", " ");
    }
}
