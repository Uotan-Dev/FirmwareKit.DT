using InvalidFormatException = System.FormatException;

namespace FirmwareKit.DT.Formatting
{
    /// <summary>
    /// Provides C-style preprocessing for Device Tree Source (DTS) files,
    /// supporting #include, #define, #ifdef, #ifndef, #else, and #endif directives.
    /// <para>为设备树源文件（DTS）提供C风格的预处理，支持#include、#define、#ifdef、#ifndef、#else和#endif指令。</para>
    /// </summary>
    public sealed class DtsPreprocessor
    {
        private readonly List<string> _includePaths;
        private readonly Dictionary<string, string> _defines;
        private readonly HashSet<string> _definedSymbols;
        private readonly HashSet<string> _processedIncludes;
        private readonly bool _keepComments;

        /// <summary>
        /// Initializes a new instance of the <see cref="DtsPreprocessor"/> class.
        /// <para>初始化<see cref="DtsPreprocessor"/>类的新实例。</para>
        /// </summary>
        /// <param name="includePaths">
        /// Search paths for #include directives. If null or empty, only the current directory is used.
        /// <para>#include指令的搜索路径。如果为null或空，则仅使用当前目录。</para>
        /// </param>
        /// <param name="defines">
        /// Predefined macro definitions (name to value mapping). If null, no predefined macros.
        /// <para>预定义的宏定义（名称到值的映射）。如果为null，则没有预定义宏。</para>
        /// </param>
        /// <param name="keepComments">
        /// Whether to preserve comments in the output. Default is true.
        /// <para>是否在输出中保留注释。默认为true。</para>
        /// </param>
        public DtsPreprocessor(IEnumerable<string>? includePaths = null, Dictionary<string, string>? defines = null, bool keepComments = true)
        {
            _includePaths = includePaths?.ToList() ?? new List<string>();
            _defines = defines != null ? new Dictionary<string, string>(defines, StringComparer.Ordinal) : new Dictionary<string, string>(StringComparer.Ordinal);
            _definedSymbols = new HashSet<string>(_defines.Keys, StringComparer.Ordinal);
            _processedIncludes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _keepComments = keepComments;
        }

        /// <summary>
        /// Preprocesses the given DTS source text, expanding all preprocessor directives.
        /// <para>预处理给定的DTS源文本，展开所有预处理指令。</para>
        /// </summary>
        /// <param name="source">The DTS source text to preprocess.<para>要预处理的DTS源文本。</para></param>
        /// <param name="currentFile">
        /// The file path of the source (used for resolving relative #include paths).
        /// <para>源文件的文件路径（用于解析相对#include路径）。</para>
        /// </param>
        /// <returns>The preprocessed DTS source text.<para>预处理后的DTS源文本。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        /// <exception cref="InvalidFormatException">A preprocessor directive is malformed or an included file cannot be found.</exception>
        public string Process(string source, string? currentFile = null)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var lines = source.Split('\n');
            var output = new System.Text.StringBuilder(source.Length);
            var conditionalStack = new Stack<ConditionalState>();
            var currentState = ConditionalState.Active;

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var trimmed = line.TrimStart();

                if (trimmed.StartsWith("#"))
                {
                    var directive = ParseDirective(trimmed);

                    switch (directive.Type)
                    {
                        case DirectiveType.Include:
                            if (currentState == ConditionalState.Active)
                            {
                                var includedContent = ProcessInclude(directive.Argument!, currentFile);
                                output.Append(includedContent);
                                output.Append('\n');
                            }
                            break;

                        case DirectiveType.Define:
                            if (currentState == ConditionalState.Active)
                            {
                                ProcessDefine(directive.Name!, directive.Argument);
                            }
                            break;

                        case DirectiveType.Undef:
                            if (currentState == ConditionalState.Active)
                            {
                                _defines.Remove(directive.Name!);
                                _definedSymbols.Remove(directive.Name!);
                            }
                            break;

                        case DirectiveType.Ifdef:
                            conditionalStack.Push(currentState);
                            if (currentState == ConditionalState.Active)
                            {
                                currentState = _definedSymbols.Contains(directive.Name!)
                                    ? ConditionalState.Active
                                    : ConditionalState.Inactive;
                            }
                            else
                            {
                                currentState = ConditionalState.Inactive;
                            }
                            break;

                        case DirectiveType.Ifndef:
                            conditionalStack.Push(currentState);
                            if (currentState == ConditionalState.Active)
                            {
                                currentState = !_definedSymbols.Contains(directive.Name!)
                                    ? ConditionalState.Active
                                    : ConditionalState.Inactive;
                            }
                            else
                            {
                                currentState = ConditionalState.Inactive;
                            }
                            break;

                        case DirectiveType.If:
                            conditionalStack.Push(currentState);
                            if (currentState == ConditionalState.Active)
                            {
                                currentState = EvaluateExpression(directive.Argument ?? "0")
                                    ? ConditionalState.Active
                                    : ConditionalState.Inactive;
                            }
                            else
                            {
                                currentState = ConditionalState.Inactive;
                            }
                            break;

                        case DirectiveType.Elif:
                            if (conditionalStack.Count == 0)
                                throw new InvalidFormatException($"#elif without matching #if/#ifdef/#ifndef at line {i + 1}");

                            if (conditionalStack.Peek() == ConditionalState.Active)
                            {
                                currentState = currentState == ConditionalState.Active
                                    ? ConditionalState.Inactive
                                    : (EvaluateExpression(directive.Argument ?? "0")
                                        ? ConditionalState.Active
                                        : ConditionalState.Inactive);
                            }
                            break;

                        case DirectiveType.Else:
                            if (conditionalStack.Count == 0)
                                throw new InvalidFormatException($"#else without matching #ifdef/#ifndef at line {i + 1}");

                            if (conditionalStack.Peek() == ConditionalState.Active)
                            {
                                currentState = currentState == ConditionalState.Active
                                    ? ConditionalState.Inactive
                                    : ConditionalState.Active;
                            }
                            break;

                        case DirectiveType.Endif:
                            if (conditionalStack.Count == 0)
                                throw new InvalidFormatException($"#endif without matching #ifdef/#ifndef at line {i + 1}");

                            currentState = conditionalStack.Pop();
                            break;

                        case DirectiveType.Line:
                            break;
                    }
                }
                else
                {
                    if (currentState == ConditionalState.Active)
                    {
                        var processedLine = ExpandMacros(line);
                        output.Append(processedLine);
                        output.Append('\n');
                    }
                }
            }

            if (conditionalStack.Count > 0)
                throw new InvalidFormatException("Unclosed #ifdef/#ifndef directive(s)");

            return output.ToString();
        }

        /// <summary>
        /// Preprocesses a DTS file, reading it from disk and resolving #include directives.
        /// <para>预处理DTS文件，从磁盘读取并解析#include指令。</para>
        /// </summary>
        /// <param name="filePath">The path to the DTS file.<para>DTS文件的路径。</para></param>
        /// <returns>The preprocessed DTS source text.<para>预处理后的DTS源文本。</para></returns>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        /// <exception cref="InvalidFormatException">A preprocessor directive is malformed.</exception>
        public string ProcessFile(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"DTS file not found: {filePath}", filePath);

            var source = File.ReadAllText(filePath);
            return Process(source, filePath);
        }

        private string ProcessInclude(string includePath, string? currentFile)
        {
            var resolvedPath = ResolveIncludePath(includePath, currentFile);

            if (_processedIncludes.Contains(resolvedPath))
                return string.Empty;

            _processedIncludes.Add(resolvedPath);

            if (!File.Exists(resolvedPath))
                throw new InvalidFormatException($"Cannot find included file: {includePath} (searched: {resolvedPath})");

            var content = File.ReadAllText(resolvedPath);

            var nestedPreprocessor = new DtsPreprocessor(_includePaths, _defines, _keepComments);
            foreach (var processed in _processedIncludes)
                nestedPreprocessor._processedIncludes.Add(processed);

            return nestedPreprocessor.Process(content, resolvedPath);
        }

        private string ResolveIncludePath(string includePath, string? currentFile)
        {
            if (includePath.StartsWith("<") && includePath.EndsWith(">"))
            {
                var path = includePath.Substring(1, includePath.Length - 2);

                foreach (var includeDir in _includePaths)
                {
                    var fullPath = Path.Combine(includeDir, path);
                    if (File.Exists(fullPath))
                        return Path.GetFullPath(fullPath);
                }

                if (currentFile != null)
                {
                    var dir = Path.GetDirectoryName(currentFile);
                    if (dir != null)
                    {
                        var fullPath = Path.Combine(dir, path);
                        if (File.Exists(fullPath))
                            return Path.GetFullPath(fullPath);
                    }
                }

                return Path.GetFullPath(path);
            }

            if (includePath.StartsWith("\"") && includePath.EndsWith("\""))
            {
                var path = includePath.Substring(1, includePath.Length - 2);

                if (currentFile != null)
                {
                    var dir = Path.GetDirectoryName(currentFile);
                    if (dir != null)
                    {
                        var fullPath = Path.Combine(dir, path);
                        if (File.Exists(fullPath))
                            return Path.GetFullPath(fullPath);
                    }
                }

                foreach (var includeDir in _includePaths)
                {
                    var fullPath = Path.Combine(includeDir, path);
                    if (File.Exists(fullPath))
                        return Path.GetFullPath(fullPath);
                }

                return Path.GetFullPath(path);
            }

            return Path.GetFullPath(includePath);
        }

        private void ProcessDefine(string name, string? value)
        {
            _defines[name] = value ?? "1";
            _definedSymbols.Add(name);
        }

        private string ExpandMacros(string line)
        {
            if (_defines.Count == 0)
                return line;

            var result = new System.Text.StringBuilder(line.Length);
            bool inString = false;
            char stringChar = '"';
            int i = 0;

            while (i < line.Length)
            {
                if (!inString && line[i] == '"')
                {
                    inString = true;
                    stringChar = '"';
                    result.Append(line[i]);
                    i++;
                    continue;
                }

                if (inString)
                {
                    if (line[i] == '\\' && i + 1 < line.Length)
                    {
                        result.Append(line[i]);
                        result.Append(line[i + 1]);
                        i += 2;
                        continue;
                    }

                    if (line[i] == stringChar)
                    {
                        inString = false;
                    }

                    result.Append(line[i]);
                    i++;
                    continue;
                }

                bool matched = false;
                foreach (var kvp in _defines.OrderByDescending(d => d.Key.Length))
                {
                    if (i + kvp.Key.Length <= line.Length &&
                        line.Substring(i, kvp.Key.Length) == kvp.Key)
                    {
                        bool validBefore = i == 0 || !IsIdentifierChar(line[i - 1]);
                        bool validAfter = i + kvp.Key.Length >= line.Length || !IsIdentifierChar(line[i + kvp.Key.Length]);

                        if (validBefore && validAfter)
                        {
                            result.Append(kvp.Value);
                            i += kvp.Key.Length;
                            matched = true;
                            break;
                        }
                    }
                }

                if (!matched)
                {
                    result.Append(line[i]);
                    i++;
                }
            }

            return result.ToString();
        }

        private static bool IsIdentifierChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_';
        }

        private static PreprocessorDirective ParseDirective(string line)
        {
            var trimmed = line.TrimStart();
            if (!trimmed.StartsWith("#"))
                return new PreprocessorDirective(DirectiveType.Unknown, null, null);

            var parts = trimmed.Substring(1).TrimStart();

            if (parts.StartsWith("include"))
            {
                var arg = parts.Substring("include".Length).Trim();
                return new PreprocessorDirective(DirectiveType.Include, null, arg);
            }

            if (parts.StartsWith("define"))
            {
                var rest = parts.Substring("define".Length).Trim();
                var spaceIndex = FindFirstWhitespace(rest);
                if (spaceIndex < 0)
                    return new PreprocessorDirective(DirectiveType.Define, rest, "1");

                var name = rest.Substring(0, spaceIndex);
                var value = rest.Substring(spaceIndex).Trim();
                return new PreprocessorDirective(DirectiveType.Define, name, value);
            }

            if (parts.StartsWith("undef"))
            {
                var name = parts.Substring("undef".Length).Trim();
                return new PreprocessorDirective(DirectiveType.Undef, name, null);
            }

            if (parts.StartsWith("ifdef"))
            {
                var name = parts.Substring("ifdef".Length).Trim();
                return new PreprocessorDirective(DirectiveType.Ifdef, name, null);
            }

            if (parts.StartsWith("ifndef"))
            {
                var name = parts.Substring("ifndef".Length).Trim();
                return new PreprocessorDirective(DirectiveType.Ifndef, name, null);
            }

            if (parts.StartsWith("elif"))
            {
                var expr = parts.Substring("elif".Length).Trim();
                return new PreprocessorDirective(DirectiveType.Elif, null, expr);
            }

            if (parts.StartsWith("if") && (parts.Length == 2 || !char.IsLetterOrDigit(parts[2])))
            {
                var expr = parts.Substring(2).Trim();
                return new PreprocessorDirective(DirectiveType.If, null, expr);
            }

            if (parts.Trim() == "else")
            {
                return new PreprocessorDirective(DirectiveType.Else, null, null);
            }

            if (parts.StartsWith("endif"))
            {
                return new PreprocessorDirective(DirectiveType.Endif, null, null);
            }

            if (parts.StartsWith("line"))
            {
                return new PreprocessorDirective(DirectiveType.Line, null, null);
            }

            return new PreprocessorDirective(DirectiveType.Unknown, null, null);
        }

        private static int FindFirstWhitespace(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsWhiteSpace(s[i]))
                    return i;
            }
            return -1;
        }

        private enum ConditionalState
        {
            Active,
            Inactive
        }

        private enum DirectiveType
        {
            Unknown,
            Include,
            Define,
            Undef,
            Ifdef,
            Ifndef,
            If,
            Elif,
            Else,
            Endif,
            Line
        }

        private readonly struct PreprocessorDirective
        {
            public DirectiveType Type { get; }
            public string? Name { get; }
            public string? Argument { get; }
            public string? Value { get; }

            public PreprocessorDirective(DirectiveType type, string? name, string? argument)
            {
                Type = type;
                Name = name;
                Argument = argument;
                Value = null;
            }
        }

        /// <summary>
        /// Evaluates a preprocessor expression for #if and #elif directives.
        /// Supports: defined(SYMBOL), defined SYMBOL, integer comparisons, logical operators.
        /// <para>为#if和#elif指令评估预处理器表达式。支持：defined(SYMBOL)、defined SYMBOL、整数比较、逻辑运算符。</para>
        /// </summary>
        /// <param name="expression">The expression to evaluate.<para>要评估的表达式。</para></param>
        /// <returns>true if the expression evaluates to non-zero; false otherwise.<para>如果表达式求值为非零则返回true，否则返回false。</para></returns>
        public bool EvaluateExpression(string expression)
        {
            if (expression == null)
                throw new ArgumentNullException(nameof(expression));

            var expr = expression.Trim();
            if (expr.Length == 0)
                return false;

            expr = ProcessDefinedExpressions(expr);
            expr = ExpandMacros(expr);

            return EvaluateSimpleExpression(expr);
        }

        /// <summary>
        /// Gets all currently defined macro names.
        /// <para>获取所有当前已定义的宏名称。</para>
        /// </summary>
        public IReadOnlyCollection<string> DefinedMacros => _definedSymbols;

        /// <summary>
        /// Determines whether the specified macro is defined.
        /// <para>确定指定的宏是否已定义。</para>
        /// </summary>
        /// <param name="name">The macro name.<para>宏名称。</para></param>
        /// <returns>true if the macro is defined; otherwise, false.<para>如果宏已定义则返回true，否则返回false。</para></returns>
        public bool IsDefined(string name)
        {
            return _definedSymbols.Contains(name);
        }

        /// <summary>
        /// Gets the value of the specified macro, or null if not defined.
        /// <para>获取指定宏的值，如果未定义则返回null。</para>
        /// </summary>
        /// <param name="name">The macro name.<para>宏名称。</para></param>
        /// <returns>The macro value, or null if not defined.<para>宏值，如果未定义则返回null。</para></returns>
        public string? GetMacroValue(string name)
        {
            return _defines.TryGetValue(name, out var value) ? value : null;
        }

        /// <summary>
        /// Defines a macro programmatically.
        /// <para>以编程方式定义宏。</para>
        /// </summary>
        /// <param name="name">The macro name.<para>宏名称。</para></param>
        /// <param name="value">The macro value, or null for a flag macro (value "1").<para>宏值，对于标志宏传入null（值为"1"）。</para></param>
        public void Define(string name, string? value = null)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            _defines[name] = value ?? "1";
            _definedSymbols.Add(name);
        }

        /// <summary>
        /// Undefines a macro programmatically.
        /// <para>以编程方式取消定义宏。</para>
        /// </summary>
        /// <param name="name">The macro name.<para>宏名称。</para></param>
        /// <returns>true if the macro was defined and removed; false otherwise.<para>如果宏已定义并被移除则返回true，否则返回false。</para></returns>
        public bool Undefine(string name)
        {
            _defines.Remove(name);
            return _definedSymbols.Remove(name);
        }

        private string ProcessDefinedExpressions(string expr)
        {
            var result = new System.Text.StringBuilder(expr.Length);
            int i = 0;

            while (i < expr.Length)
            {
                if (i + 7 <= expr.Length && expr.Substring(i, 7) == "defined")
                {
                    i += 7;
                    while (i < expr.Length && char.IsWhiteSpace(expr[i]))
                        i++;

                    bool hasParen = false;
                    if (i < expr.Length && expr[i] == '(')
                    {
                        hasParen = true;
                        i++;
                        while (i < expr.Length && char.IsWhiteSpace(expr[i]))
                            i++;
                    }

                    int nameStart = i;
                    while (i < expr.Length && (char.IsLetterOrDigit(expr[i]) || expr[i] == '_'))
                        i++;
                    var symbolName = expr.Substring(nameStart, i - nameStart);

                    if (hasParen)
                    {
                        while (i < expr.Length && char.IsWhiteSpace(expr[i]))
                            i++;
                        if (i < expr.Length && expr[i] == ')')
                            i++;
                    }

                    result.Append(_definedSymbols.Contains(symbolName) ? "1" : "0");
                }
                else
                {
                    result.Append(expr[i]);
                    i++;
                }
            }

            return result.ToString();
        }

        private bool EvaluateSimpleExpression(string expr)
        {
            expr = expr.Trim();

            if (expr.Length == 0)
                return false;

            if (expr == "0")
                return false;

            if (long.TryParse(expr, out var intVal))
                return intVal != 0;

            if (TryEvaluateComparison(expr, out var compResult))
                return compResult;

            if (TryEvaluateLogical(expr, out var logResult))
                return logResult;

            if (expr == "1")
                return true;

            return false;
        }

        private bool TryEvaluateComparison(string expr, out bool result)
        {
            result = false;

            string[] ops = { "==", "!=", ">=", "<=", ">", "<" };
            foreach (var op in ops)
            {
                var idx = expr.IndexOf(op, StringComparison.Ordinal);
                if (idx < 0) continue;

                var leftStr = expr.Substring(0, idx).Trim();
                var rightStr = expr.Substring(idx + op.Length).Trim();

                if (!long.TryParse(leftStr, out var left) || !long.TryParse(rightStr, out var right))
                    continue;

                switch (op)
                {
                    case "==": result = left == right; return true;
                    case "!=": result = left != right; return true;
                    case ">=": result = left >= right; return true;
                    case "<=": result = left <= right; return true;
                    case ">": result = left > right; return true;
                    case "<": result = left < right; return true;
                }
            }

            return false;
        }

        private bool TryEvaluateLogical(string expr, out bool result)
        {
            result = false;

            var orIdx = expr.IndexOf("||", StringComparison.Ordinal);
            if (orIdx >= 0)
            {
                var left = expr.Substring(0, orIdx).Trim();
                var right = expr.Substring(orIdx + 2).Trim();
                result = EvaluateSimpleExpression(left) || EvaluateSimpleExpression(right);
                return true;
            }

            var andIdx = expr.IndexOf("&&", StringComparison.Ordinal);
            if (andIdx >= 0)
            {
                var left = expr.Substring(0, andIdx).Trim();
                var right = expr.Substring(andIdx + 2).Trim();
                result = EvaluateSimpleExpression(left) && EvaluateSimpleExpression(right);
                return true;
            }

            if (expr.StartsWith("!"))
            {
                var inner = expr.Substring(1).Trim();
                result = !EvaluateSimpleExpression(inner);
                return true;
            }

            return false;
        }
    }

}
