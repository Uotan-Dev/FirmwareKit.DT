using InvalidFormatException = System.FormatException;

namespace FirmwareKit.DT.Formatting;

/// <summary>
/// Specifies the type of a token produced by the DTS expression tokenizer.
/// <para>指定DTS表达式标记器生成的标记类型。</para>
/// </summary>
internal enum DtsExpressionTokenType
{
    /// <summary>A decimal integer literal.<para>十进制整数字面量。</para></summary>
    Integer,
    /// <summary>A hexadecimal integer literal (0x...).<para>十六进制整数字面量（0x...）。</para></summary>
    HexInteger,
    /// <summary>An octal integer literal (0...).<para>八进制整数字面量（0...）。</para></summary>
    OctalInteger,
    /// <summary>A character literal ('a').<para>字符字面量（'a'）。</para></summary>
    CharacterLiteral,
    /// <summary>An arithmetic or bitwise operator.<para>算术或位运算符。</para></summary>
    Operator,
    /// <summary>A left parenthesis '('.<para>左括号'('。</para></summary>
    LeftParen,
    /// <summary>A right parenthesis ')'.<para>右括号')'。</para></summary>
    RightParen,
    /// <summary>A comma separator.<para>逗号分隔符。</para></summary>
    Comma,
    /// <summary>The end of the input stream.<para>输入流结束标记。</para></summary>
    EndOfInput
}

/// <summary>
/// Represents a token produced by the DTS expression tokenizer, containing its type, original text, and numeric value.
/// <para>表示DTS表达式标记器生成的标记，包含其类型、原始文本和数值。</para>
/// </summary>
internal sealed class DtsExpressionToken
{
    /// <summary>
    /// Gets the type of the token.
    /// <para>获取标记的类型。</para>
    /// </summary>
    public DtsExpressionTokenType Type { get; }

    /// <summary>
    /// Gets the original text of the token as it appeared in the expression.
    /// <para>获取标记在表达式中出现的原始文本。</para>
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets the numeric value of the token for integer and character literal tokens; otherwise, 0.
    /// <para>获取整数和字符字面量标记的数值；其他类型标记为0。</para>
    /// </summary>
    public ulong Value { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="DtsExpressionToken"/> class.
    /// <para>初始化<see cref="DtsExpressionToken"/>类的新实例。</para>
    /// </summary>
    /// <param name="type">The token type.<para>标记类型。</para></param>
    /// <param name="text">The original text of the token.<para>标记的原始文本。</para></param>
    /// <param name="value">The numeric value for integer and character tokens.<para>整数和字符标记的数值。</para></param>
    public DtsExpressionToken(DtsExpressionTokenType type, string text, ulong value = 0)
    {
        Type = type;
        Text = text;
        Value = value;
    }
}

/// <summary>
/// Tokenizes DTS arithmetic expression strings into a sequence of tokens for parsing.
/// <para>将DTS算术表达式字符串标记化为标记序列以供解析。</para>
/// </summary>
internal sealed class DtsExpressionTokenizer
{
    private readonly string _expression;
    private int _pos;

    private DtsExpressionTokenizer(string expression)
    {
        _expression = expression;
        _pos = 0;
    }

    /// <summary>
    /// Tokenizes the specified DTS expression string into a list of tokens.
    /// <para>将指定的DTS表达式字符串标记化为标记列表。</para>
    /// </summary>
    /// <param name="expression">The expression string to tokenize.<para>要标记化的表达式字符串。</para></param>
    /// <returns>A list of tokens representing the expression.<para>表示表达式的标记列表。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="expression"/> is null.<para><paramref name="expression"/>为null。</para></exception>
    /// <exception cref="InvalidFormatException">The expression contains invalid characters or malformed tokens.<para>表达式包含无效字符或格式错误的标记。</para></exception>
    public static List<DtsExpressionToken> Tokenize(string expression)
    {
        if (expression is null)
            throw new ArgumentNullException(nameof(expression));

        var tokenizer = new DtsExpressionTokenizer(expression);
        return tokenizer.TokenizeCore();
    }

    private List<DtsExpressionToken> TokenizeCore()
    {
        var tokens = new List<DtsExpressionToken>();

        while (_pos < _expression.Length)
        {
            SkipWhitespace();

            if (_pos >= _expression.Length)
                break;

            char ch = _expression[_pos];

            if (ch == '(')
            {
                tokens.Add(new DtsExpressionToken(DtsExpressionTokenType.LeftParen, "(", 0));
                _pos++;
            }
            else if (ch == ')')
            {
                tokens.Add(new DtsExpressionToken(DtsExpressionTokenType.RightParen, ")", 0));
                _pos++;
            }
            else if (ch == ',')
            {
                tokens.Add(new DtsExpressionToken(DtsExpressionTokenType.Comma, ",", 0));
                _pos++;
            }
            else if (ch == '\'')
            {
                tokens.Add(TokenizeCharacterLiteral());
            }
            else if (ch == '0' && _pos + 1 < _expression.Length
                     && (_expression[_pos + 1] == 'x' || _expression[_pos + 1] == 'X'))
            {
                tokens.Add(TokenizeHexInteger());
            }
            else if (ch == '0' && _pos + 1 < _expression.Length && IsOctalDigit(_expression[_pos + 1]))
            {
                tokens.Add(TokenizeOctalInteger());
            }
            else if (char.IsDigit(ch))
            {
                tokens.Add(TokenizeDecimalInteger());
            }
            else if (IsOperatorStart(ch))
            {
                tokens.Add(TokenizeOperator());
            }
            else
            {
                throw new InvalidFormatException($"Unexpected character '{ch}' at position {_pos} in expression");
            }
        }

        tokens.Add(new DtsExpressionToken(DtsExpressionTokenType.EndOfInput, string.Empty, 0));
        return tokens;
    }

    private void SkipWhitespace()
    {
        while (_pos < _expression.Length && char.IsWhiteSpace(_expression[_pos]))
            _pos++;
    }

    private DtsExpressionToken TokenizeCharacterLiteral()
    {
        int start = _pos;
        _pos++;

        if (_pos >= _expression.Length)
            throw new InvalidFormatException($"Unterminated character literal starting at position {start}");

        ulong value;

        if (_expression[_pos] == '\\')
        {
            _pos++;
            if (_pos >= _expression.Length)
                throw new InvalidFormatException($"Unterminated escape sequence in character literal at position {start}");

            char escapeChar = _expression[_pos];
            value = escapeChar switch
            {
                'n' => '\n',
                't' => '\t',
                'r' => '\r',
                '\\' => '\\',
                '\'' => '\'',
                '0' => '\0',
                'a' => '\a',
                'b' => '\b',
                'f' => '\f',
                'v' => '\v',
                _ => throw new InvalidFormatException($"Unknown escape sequence '\\{escapeChar}' in character literal at position {start}")
            };
            _pos++;
        }
        else
        {
            value = _expression[_pos];
            _pos++;
        }

        if (_pos >= _expression.Length || _expression[_pos] != '\'')
            throw new InvalidFormatException($"Unterminated character literal starting at position {start}");

        _pos++;
        string text = _expression.Substring(start, _pos - start);
        return new DtsExpressionToken(DtsExpressionTokenType.CharacterLiteral, text, value);
    }

    private DtsExpressionToken TokenizeHexInteger()
    {
        int start = _pos;
        _pos += 2;

        if (_pos >= _expression.Length || !IsHexDigit(_expression[_pos]))
            throw new InvalidFormatException($"Invalid hexadecimal integer at position {start}");

        ulong value = 0;
        while (_pos < _expression.Length && IsHexDigit(_expression[_pos]))
        {
            value = value * 16 + HexDigitValue(_expression[_pos]);
            _pos++;
        }

        string text = _expression.Substring(start, _pos - start);
        return new DtsExpressionToken(DtsExpressionTokenType.HexInteger, text, value);
    }

    private DtsExpressionToken TokenizeOctalInteger()
    {
        int start = _pos;
        _pos++;

        ulong value = 0;
        while (_pos < _expression.Length && IsOctalDigit(_expression[_pos]))
        {
            value = value * 8 + (ulong)(_expression[_pos] - '0');
            _pos++;
        }

        string text = _expression.Substring(start, _pos - start);
        return new DtsExpressionToken(DtsExpressionTokenType.OctalInteger, text, value);
    }

    private DtsExpressionToken TokenizeDecimalInteger()
    {
        int start = _pos;
        ulong value = 0;

        while (_pos < _expression.Length && char.IsDigit(_expression[_pos]))
        {
            value = value * 10 + (ulong)(_expression[_pos] - '0');
            _pos++;
        }

        string text = _expression.Substring(start, _pos - start);
        return new DtsExpressionToken(DtsExpressionTokenType.Integer, text, value);
    }

    private DtsExpressionToken TokenizeOperator()
    {
        char ch = _expression[_pos];

        if ((ch == '<' || ch == '>') && _pos + 1 < _expression.Length && _expression[_pos + 1] == ch)
        {
            string text = _expression.Substring(_pos, 2);
            _pos += 2;
            return new DtsExpressionToken(DtsExpressionTokenType.Operator, text, 0);
        }

        string singleText = ch.ToString();
        _pos++;
        return new DtsExpressionToken(DtsExpressionTokenType.Operator, singleText, 0);
    }

    private static bool IsOperatorStart(char ch)
    {
        return ch == '+' || ch == '-' || ch == '*' || ch == '/' || ch == '%'
            || ch == '&' || ch == '|' || ch == '^' || ch == '~'
            || ch == '<' || ch == '>';
    }

    private static bool IsHexDigit(char ch)
    {
        return char.IsDigit(ch) || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
    }

    private static bool IsOctalDigit(char ch)
    {
        return ch >= '0' && ch <= '7';
    }

    private static ulong HexDigitValue(char ch)
    {
        if (char.IsDigit(ch)) return (ulong)(ch - '0');
        if (ch >= 'a' && ch <= 'f') return (ulong)(ch - 'a' + 10);
        if (ch >= 'A' && ch <= 'F') return (ulong)(ch - 'A' + 10);
        return 0;
    }
}

/// <summary>
/// Evaluates DTS arithmetic expressions and cell lists, supporting integer literals in decimal, hexadecimal,
/// and octal formats, character literals, arithmetic operators, bitwise operators, and parenthesized grouping.
/// <para>计算DTS算术表达式和单元格列表，支持十进制、十六进制和八进制格式的整数字面量、字符字面量、
/// 算术运算符、位运算符和括号分组。</para>
/// </summary>
/// <remarks>
/// Operator precedence from highest to lowest:
/// <list type="bullet">
/// <item>Unary: <c>-</c> (negation), <c>~</c> (bitwise NOT)</item>
/// <item>Multiplicative: <c>*</c>, <c>/</c>, <c>%</c></item>
/// <item>Additive: <c>+</c>, <c>-</c></item>
/// <item>Shift: <c>&lt;&lt;</c>, <c>&gt;&gt;</c></item>
/// <item>Bitwise AND: <c>&amp;</c></item>
/// <item>Bitwise XOR: <c>^</c></item>
/// <item>Bitwise OR: <c>|</c></item>
/// </list>
/// <para>运算符优先级从高到低：
/// <list type="bullet">
/// <item>一元运算符：<c>-</c>（取负）、<c>~</c>（按位取反）</item>
/// <item>乘法运算符：<c>*</c>、<c>/</c>、<c>%</c></item>
/// <item>加法运算符：<c>+</c>、<c>-</c></item>
/// <item>移位运算符：<c>&lt;&lt;</c>、<c>&gt;&gt;</c></item>
/// <item>按位与：<c>&amp;</c></item>
/// <item>按位异或：<c>^</c></item>
/// <item>按位或：<c>|</c></item>
/// </list></para>
/// </remarks>
public sealed class DtsExpressionEvaluator
{
    private DtsExpressionEvaluator() { }

    /// <summary>
    /// Evaluates a DTS arithmetic expression and returns the result as a <see cref="ulong"/>.
    /// <para>计算DTS算术表达式并返回<see cref="ulong"/>类型的结果。</para>
    /// </summary>
    /// <param name="expression">The DTS arithmetic expression to evaluate.<para>要计算的DTS算术表达式。</para></param>
    /// <returns>The result of the expression evaluation as a 64-bit unsigned integer.<para>表达式计算的结果，为64位无符号整数。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="expression"/> is null.<para><paramref name="expression"/>为null。</para></exception>
    /// <exception cref="InvalidFormatException">The expression is invalid, empty, or contains unsupported syntax.<para>表达式无效、为空或包含不支持的语法。</para></exception>
    /// <example>
    /// <code>
    /// ulong size = DtsExpressionEvaluator.Evaluate("1024 * 1024");
    /// ulong hex = DtsExpressionEvaluator.Evaluate("0x1000 + 0x100");
    /// ulong octal = DtsExpressionEvaluator.Evaluate("010");
    /// ulong ch = DtsExpressionEvaluator.Evaluate("'A'");
    /// ulong bitwise = DtsExpressionEvaluator.Evaluate("(0xFF &amp; 0x0F) | 0x10");
    /// </code>
    /// </example>
    public static ulong Evaluate(string expression)
    {
        if (expression is null)
            throw new ArgumentNullException(nameof(expression));

        if (string.IsNullOrWhiteSpace(expression))
            throw new InvalidFormatException("Expression cannot be empty or whitespace-only");

        var tokens = DtsExpressionTokenizer.Tokenize(expression);
        var parser = new ExpressionParser(tokens);
        return parser.ParseExpression();
    }

    /// <summary>
    /// Attempts to evaluate a DTS arithmetic expression without throwing exceptions.
    /// <para>尝试计算DTS算术表达式而不抛出异常。</para>
    /// </summary>
    /// <param name="expression">The DTS arithmetic expression to evaluate.<para>要计算的DTS算术表达式。</para></param>
    /// <param name="result">
    /// When this method returns, contains the result of the evaluation if successful; otherwise, 0.
    /// <para>当此方法返回时，如果成功则包含计算结果；否则为0。</para>
    /// </param>
    /// <returns>
    /// <c>true</c> if the expression was evaluated successfully; otherwise, <c>false</c>.
    /// <para>如果表达式计算成功则为<c>true</c>；否则为<c>false</c>。</para>
    /// </returns>
    public static bool TryEvaluate(string expression, out ulong result)
    {
        try
        {
            result = Evaluate(expression);
            return true;
        }
        catch (InvalidFormatException)
        {
            result = 0;
            return false;
        }
    }

    /// <summary>
    /// Evaluates a comma-separated list of DTS expressions, each producing a 32-bit cell value.
    /// <para>计算以逗号分隔的DTS表达式列表，每个表达式产生一个32位单元格值。</para>
    /// </summary>
    /// <param name="cellListExpression">
    /// The comma-separated list of DTS expressions. Each sub-expression is evaluated independently
    /// and truncated to 32 bits.
    /// <para>以逗号分隔的DTS表达式列表。每个子表达式独立计算并截断为32位。</para>
    /// </param>
    /// <returns>An array of 32-bit cell values, one per sub-expression.<para>32位单元格值的数组，每个子表达式一个。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="cellListExpression"/> is null.<para><paramref name="cellListExpression"/>为null。</para></exception>
    /// <exception cref="InvalidFormatException">The cell list expression is invalid or empty.<para>单元格列表表达式无效或为空。</para></exception>
    /// <example>
    /// <code>
    /// uint[] cells = DtsExpressionEvaluator.EvaluateCellList("0x1000, 0x100, 0x1");
    /// uint[] sized = DtsExpressionEvaluator.EvaluateCellList("(1024 * 1024), 0x100");
    /// </code>
    /// </example>
    public static uint[] EvaluateCellList(string cellListExpression)
    {
        if (cellListExpression is null)
            throw new ArgumentNullException(nameof(cellListExpression));

        if (string.IsNullOrWhiteSpace(cellListExpression))
            throw new InvalidFormatException("Cell list expression cannot be empty or whitespace-only");

        var tokens = DtsExpressionTokenizer.Tokenize(cellListExpression);
        var parser = new ExpressionParser(tokens);
        return parser.ParseCellList();
    }

    /// <summary>
    /// Attempts to evaluate a comma-separated list of DTS expressions without throwing exceptions.
    /// <para>尝试计算以逗号分隔的DTS表达式列表而不抛出异常。</para>
    /// </summary>
    /// <param name="cellListExpression">
    /// The comma-separated list of DTS expressions.
    /// <para>以逗号分隔的DTS表达式列表。</para>
    /// </param>
    /// <param name="cells">
    /// When this method returns, contains the array of 32-bit cell values if successful; otherwise, an empty array.
    /// <para>当此方法返回时，如果成功则包含32位单元格值数组；否则为空数组。</para>
    /// </param>
    /// <returns>
    /// <c>true</c> if the cell list was evaluated successfully; otherwise, <c>false</c>.
    /// <para>如果单元格列表计算成功则为<c>true</c>；否则为<c>false</c>。</para>
    /// </returns>
    public static bool TryEvaluateCellList(string cellListExpression, out uint[] cells)
    {
        try
        {
            cells = EvaluateCellList(cellListExpression);
            return true;
        }
        catch (InvalidFormatException)
        {
            cells = Array.Empty<uint>();
            return false;
        }
    }

    private sealed class ExpressionParser
    {
        private readonly List<DtsExpressionToken> _tokens;
        private int _pos;

        public ExpressionParser(List<DtsExpressionToken> tokens)
        {
            _tokens = tokens;
            _pos = 0;
        }

        public ulong ParseExpression()
        {
            ulong result = ParseBitwiseOr();
            ExpectEndOfInput();
            return result;
        }

        public uint[] ParseCellList()
        {
            var cells = new List<uint>();

            if (CurrentType() == DtsExpressionTokenType.EndOfInput)
                throw new InvalidFormatException("Cell list expression cannot be empty");

            cells.Add((uint)ParseBitwiseOr());

            while (CurrentType() == DtsExpressionTokenType.Comma)
            {
                Advance();
                cells.Add((uint)ParseBitwiseOr());
            }

            ExpectEndOfInput();
            return cells.ToArray();
        }

        private ulong ParseBitwiseOr()
        {
            ulong left = ParseBitwiseXor();

            while (IsOperator("|"))
            {
                Advance();
                ulong right = ParseBitwiseXor();
                left = left | right;
            }

            return left;
        }

        private ulong ParseBitwiseXor()
        {
            ulong left = ParseBitwiseAnd();

            while (IsOperator("^"))
            {
                Advance();
                ulong right = ParseBitwiseAnd();
                left = left ^ right;
            }

            return left;
        }

        private ulong ParseBitwiseAnd()
        {
            ulong left = ParseShift();

            while (IsOperator("&"))
            {
                Advance();
                ulong right = ParseShift();
                left = left & right;
            }

            return left;
        }

        private ulong ParseShift()
        {
            ulong left = ParseAdditive();

            while (IsOperator("<<") || IsOperator(">>"))
            {
                string op = CurrentText();
                Advance();
                ulong right = ParseAdditive();

                if (op == "<<")
                    left = left << (int)right;
                else
                    left = left >> (int)right;
            }

            return left;
        }

        private ulong ParseAdditive()
        {
            ulong left = ParseMultiplicative();

            while (IsOperator("+") || IsOperator("-"))
            {
                string op = CurrentText();
                Advance();
                ulong right = ParseMultiplicative();

                if (op == "+")
                    left = unchecked(left + right);
                else
                    left = unchecked(left - right);
            }

            return left;
        }

        private ulong ParseMultiplicative()
        {
            ulong left = ParseUnary();

            while (IsOperator("*") || IsOperator("/") || IsOperator("%"))
            {
                string op = CurrentText();
                Advance();
                ulong right = ParseUnary();

                if (op == "*")
                {
                    left = unchecked(left * right);
                }
                else if (op == "/")
                {
                    if (right == 0)
                        throw new InvalidFormatException("Division by zero in expression");
                    left = left / right;
                }
                else
                {
                    if (right == 0)
                        throw new InvalidFormatException("Modulo by zero in expression");
                    left = left % right;
                }
            }

            return left;
        }

        private ulong ParseUnary()
        {
            if (IsOperator("-"))
            {
                Advance();
                ulong operand = ParseUnary();
                return unchecked(~operand + 1);
            }

            if (IsOperator("~"))
            {
                Advance();
                ulong operand = ParseUnary();
                return ~operand;
            }

            return ParsePrimary();
        }

        private ulong ParsePrimary()
        {
            var token = CurrentToken();

            if (token.Type == DtsExpressionTokenType.Integer
                || token.Type == DtsExpressionTokenType.HexInteger
                || token.Type == DtsExpressionTokenType.OctalInteger
                || token.Type == DtsExpressionTokenType.CharacterLiteral)
            {
                Advance();
                return token.Value;
            }

            if (token.Type == DtsExpressionTokenType.LeftParen)
            {
                Advance();
                ulong result = ParseBitwiseOr();

                if (CurrentType() != DtsExpressionTokenType.RightParen)
                    throw new InvalidFormatException($"Expected ')' but got '{CurrentText()}' in expression");

                Advance();
                return result;
            }

            throw new InvalidFormatException($"Unexpected token '{token.Text}' in expression");
        }

        private void ExpectEndOfInput()
        {
            if (CurrentType() != DtsExpressionTokenType.EndOfInput)
                throw new InvalidFormatException($"Unexpected token '{CurrentText()}' at end of expression");
        }

        private DtsExpressionToken CurrentToken()
        {
            return _pos < _tokens.Count ? _tokens[_pos] : _tokens[_tokens.Count - 1];
        }

        private DtsExpressionTokenType CurrentType()
        {
            return CurrentToken().Type;
        }

        private string CurrentText()
        {
            return CurrentToken().Text;
        }

        private bool IsOperator(string op)
        {
            return CurrentType() == DtsExpressionTokenType.Operator && CurrentText() == op;
        }

        private void Advance()
        {
            if (_pos < _tokens.Count)
                _pos++;
        }
    }
}
