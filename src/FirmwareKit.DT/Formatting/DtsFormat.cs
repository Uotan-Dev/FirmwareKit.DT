using FirmwareKit.DT.Models;
using System.Buffers;
using System.Text;

namespace FirmwareKit.DT.Formatting
{
    /// <summary>
    /// Represents a parse error encountered during DTS parsing with position information.
    /// <para>表示DTS解析过程中遇到的解析错误，包含位置信息。</para>
    /// </summary>
    public class DtsParseError
    {
        /// <summary>
        /// Gets the error message.
        /// <para>获取错误消息。</para>
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Gets the line number where the error occurred.
        /// <para>获取错误发生的行号。</para>
        /// </summary>
        public int Line { get; }

        /// <summary>
        /// Gets the column number where the error occurred.
        /// <para>获取错误发生的列号。</para>
        /// </summary>
        public int Column { get; }

        /// <summary>
        /// Gets the severity of the parse error.
        /// <para>获取解析错误的严重性。</para>
        /// </summary>
        public DtsParseErrorSeverity Severity { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DtsParseError"/> class.
        /// <para>初始化<see cref="DtsParseError"/>类的新实例。</para>
        /// </summary>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="line">The line number.<para>行号。</para></param>
        /// <param name="column">The column number.<para>列号。</para></param>
        /// <param name="severity">The error severity.<para>错误严重性。</para></param>
        public DtsParseError(string message, int line, int column, DtsParseErrorSeverity severity = DtsParseErrorSeverity.Error)
        {
            Message = message ?? throw new ArgumentNullException(nameof(message));
            Line = line;
            Column = column;
            Severity = severity;
        }

        /// <summary>
        /// Returns a string representation of the parse error.
        /// <para>返回解析错误的字符串表示形式。</para>
        /// </summary>
        /// <returns>A string describing the parse error.</returns>
        public override string ToString()
        {
            return $"[{Severity}] Line {Line}, Col {Column}: {Message}";
        }
    }

    /// <summary>
    /// Specifies the severity of a DTS parse error.
    /// <para>指定DTS解析错误的严重性。</para>
    /// </summary>
    public enum DtsParseErrorSeverity
    {
        /// <summary>A warning that does not prevent parsing from continuing.<para>不妨碍解析继续的警告。</para></summary>
        Warning,
        /// <summary>An error that may affect the parsed result.<para>可能影响解析结果的错误。</para></summary>
        Error,
        /// <summary>A fatal error that prevents further parsing.<para>阻止进一步解析的致命错误。</para></summary>
        Fatal
    }

    /// <summary>
    /// Represents the result of parsing DTS source text, including any parse errors encountered.
    /// <para>表示解析DTS源文本的结果，包括遇到的任何解析错误。</para>
    /// </summary>
    public class DtsParseResult
    {
        /// <summary>
        /// Gets the parsed Device Tree, or null if parsing failed completely.
        /// <para>获取解析后的设备树，如果解析完全失败则为null。</para>
        /// </summary>
        public DeviceTree? Tree { get; }

        /// <summary>
        /// Gets the list of parse errors encountered during parsing.
        /// <para>获取解析过程中遇到的解析错误列表。</para>
        /// </summary>
        public List<DtsParseError> Errors { get; }

        /// <summary>
        /// Gets a value indicating whether parsing was successful (no errors).
        /// <para>获取一个值，指示解析是否成功（无错误）。</para>
        /// </summary>
        public bool IsSuccess => Errors.Count == 0;

        /// <summary>
        /// Gets a value indicating whether a partial tree was recovered despite errors.
        /// <para>获取一个值，指示尽管有错误但仍恢复了部分树。</para>
        /// </summary>
        public bool HasPartialTree => Tree != null && Errors.Count > 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="DtsParseResult"/> class.
        /// <para>初始化<see cref="DtsParseResult"/>类的新实例。</para>
        /// </summary>
        /// <param name="tree">The parsed Device Tree.<para>解析后的设备树。</para></param>
        /// <param name="errors">The list of parse errors.<para>解析错误列表。</para></param>
        public DtsParseResult(DeviceTree? tree, List<DtsParseError> errors)
        {
            Tree = tree;
            Errors = errors ?? new List<DtsParseError>();
        }
    }

    /// <summary>
    /// Provides methods for parsing and writing Device Tree Source (DTS) text format.
    /// <para>提供解析和写入设备树源（DTS）文本格式的方法。</para>
    /// </summary>
    public static class DtsFormat
    {
        /// <summary>
        /// Parses a Device Tree from DTS source text.
        /// <para>从DTS源文本解析设备树。</para>
        /// </summary>
        /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
        /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.<para><paramref name="text"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The text is not valid DTS.<para>文本不是有效的DTS。</para></exception>
        public static DeviceTree Parse(string text)
        {
            if (text is null)
                throw new ArgumentNullException(nameof(text));

            var parser = new DtsParser(text);
            return parser.Parse();
        }

        /// <summary>
        /// Parses a Device Tree from DTS source text with preprocessor and include path support.
        /// <para>使用预处理器和包含路径支持从DTS源文本解析设备树。</para>
        /// </summary>
        /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
        /// <param name="includePaths">Search paths for /include/ directives.<para>/include/指令的搜索路径。</para></param>
        /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        /// <exception cref="InvalidFormatException">The text is not valid DTS.</exception>
        public static DeviceTree Parse(string text, IEnumerable<string>? includePaths)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            var preprocessor = new DtsPreprocessor(includePaths);
            var processed = preprocessor.Process(text);
            var parser = new DtsParser(processed);
            parser.SetIncludePaths(includePaths);
            return parser.Parse();
        }

        /// <summary>
        /// Expands /include/ directives in DTS source text by replacing them with the contents of the included files.
        /// <para>通过将/include/指令替换为包含文件的内容来展开DTS源文本中的/include/指令。</para>
        /// </summary>
        /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
        /// <param name="includePaths">Search paths for /include/ directives.<para>/include/指令的搜索路径。</para></param>
        /// <param name="processedFiles">Set of already processed files to prevent circular includes.<para>已处理文件集合，防止循环包含。</para></param>
        /// <returns>The DTS text with /include/ directives expanded.<para>展开/include/指令后的DTS文本。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public static string ExpandDtsIncludes(string text, IEnumerable<string>? includePaths, HashSet<string>? processedFiles = null)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));

            processedFiles ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new System.Text.StringBuilder(text.Length);
            var includeDirs = includePaths?.ToList() ?? new List<string>();
            int i = 0;

            while (i < text.Length)
            {
                if (i + 9 <= text.Length && text.Substring(i, 9) == "/include/")
                {
                    i += 9;

                    while (i < text.Length && char.IsWhiteSpace(text[i]))
                        i++;

                    string filePath;
                    if (i < text.Length && text[i] == '"')
                    {
                        i++;
                        var start = i;
                        while (i < text.Length && text[i] != '"')
                            i++;
                        filePath = text.Substring(start, i - start);
                        if (i < text.Length) i++;
                    }
                    else
                    {
                        var start = i;
                        while (i < text.Length && text[i] != ';')
                            i++;
                        filePath = text.Substring(start, i - start).Trim();
                    }

                    while (i < text.Length && text[i] != ';')
                        i++;
                    if (i < text.Length) i++;

                    var resolvedPath = ResolveIncludeFilePath(filePath, includeDirs);
                    if (resolvedPath != null && File.Exists(resolvedPath) && !processedFiles.Contains(resolvedPath))
                    {
                        processedFiles.Add(resolvedPath);
                        var includedContent = File.ReadAllText(resolvedPath);
                        var expanded = ExpandDtsIncludes(includedContent, includeDirs, processedFiles);
                        result.Append(expanded);
                        result.Append('\n');
                    }
                }
                else
                {
                    result.Append(text[i]);
                    i++;
                }
            }

            return result.ToString();
        }

        private static string? ResolveIncludeFilePath(string filePath, List<string> includeDirs)
        {
            if (File.Exists(filePath))
                return Path.GetFullPath(filePath);

            foreach (var dir in includeDirs)
            {
                var fullPath = Path.Combine(dir, filePath);
                if (File.Exists(fullPath))
                    return Path.GetFullPath(fullPath);
            }

            return null;
        }

        /// <summary>
        /// Parses a Device Tree from DTS source text with preprocessor support.
        /// <para>使用预处理器支持从DTS源文本解析设备树。</para>
        /// </summary>
        /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
        /// <param name="includePaths">
        /// Search paths for #include directives.
        /// <para>#include指令的搜索路径。</para>
        /// </param>
        /// <param name="defines">
        /// Predefined macro definitions.
        /// <para>预定义的宏定义。</para>
        /// </param>
        /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        /// <exception cref="InvalidFormatException">The text is not valid DTS or preprocessing fails.</exception>
        public static DeviceTree Parse(string text, IEnumerable<string>? includePaths, Dictionary<string, string>? defines = null)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            var preprocessor = new DtsPreprocessor(includePaths, defines);
            var processed = preprocessor.Process(text);
            return Parse(processed);
        }

        /// <summary>
        /// Parses a Device Tree from a DTS file with preprocessor support.
        /// <para>使用预处理器支持从DTS文件解析设备树。</para>
        /// </summary>
        /// <param name="filePath">The path to the DTS file.<para>DTS文件的路径。</para></param>
        /// <param name="includePaths">
        /// Additional search paths for #include directives.
        /// <para>#include指令的额外搜索路径。</para>
        /// </param>
        /// <param name="defines">
        /// Predefined macro definitions.
        /// <para>预定义的宏定义。</para>
        /// </param>
        /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        /// <exception cref="InvalidFormatException">The file is not valid DTS or preprocessing fails.</exception>
        public static DeviceTree ParseFile(string filePath, IEnumerable<string>? includePaths = null, Dictionary<string, string>? defines = null)
        {
            if (filePath == null)
                throw new ArgumentNullException(nameof(filePath));

            var preprocessor = new DtsPreprocessor(includePaths, defines);
            var processed = preprocessor.ProcessFile(filePath);
            return Parse(processed);
        }

        /// <summary>
        /// Serializes a Device Tree to DTS source text.
        /// <para>将设备树序列化为DTS源文本。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to serialize.<para>要序列化的设备树。</para></param>
        /// <returns>The DTS source text.<para>DTS源文本。</para></returns>
        public static string Write(DeviceTree tree)
        {
            if (tree is null)
                throw new ArgumentNullException(nameof(tree));

            var writer = new DtsWriter(DtsWriteOptions.Default);
            return writer.Write(tree);
        }

        /// <summary>
        /// Serializes a Device Tree to DTS source text with the specified formatting options.
        /// <para>使用指定的格式选项将设备树序列化为DTS源文本。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to serialize.<para>要序列化的设备树。</para></param>
        /// <param name="options">The formatting options.<para>格式选项。</para></param>
        /// <returns>The DTS source text.<para>DTS源文本。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> or <paramref name="options"/> is null.<para><paramref name="tree"/>或<paramref name="options"/>为null。</para></exception>
        public static string Write(DeviceTree tree, DtsWriteOptions options)
        {
            if (tree is null)
                throw new ArgumentNullException(nameof(tree));
            if (options is null)
                throw new ArgumentNullException(nameof(options));

            var writer = new DtsWriter(options);
            return writer.Write(tree);
        }

        /// <summary>
        /// Parses a Device Tree from DTS source text with error recovery.
        /// <para>使用错误恢复从DTS源文本解析设备树。</para>
        /// </summary>
        /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
        /// <returns>A <see cref="DtsParseResult"/> containing the parsed tree and any errors.<para>包含解析树和任何错误的<see cref="DtsParseResult"/>。</para></returns>
        public static DtsParseResult ParseWithRecovery(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            var parser = new DtsParser(text);
            return parser.ParseWithRecovery();
        }

        private sealed class DtsParser
        {
            private readonly string _text;
            private int _pos;
            private readonly List<MemoryReservation> _memReserves = new();
#pragma warning disable CS0414
            private bool _isPlugin;
#pragma warning restore CS0414
            private IEnumerable<string>? _includePaths;

            private readonly Dictionary<string, string> _symbolReferences = new();

            private readonly Dictionary<string, DeviceTreeNode> _labelToNode = new(StringComparer.Ordinal);
            private readonly Dictionary<string, (DeviceTreeNode Node, DeviceTreeProperty Property)> _labelToProperty = new(StringComparer.Ordinal);

            private readonly List<(DeviceTreeNode Node, string PropertyName, int Offset, string Label)> _pendingReferences = new();

            private readonly List<(string TargetPath, bool IsNode, string? PropertyName)> _deleteOperations = new();

            private readonly List<(DeviceTreeNode ParentNode, string ChildName, bool IsNode)> _inNodeDeleteOperations = new();

            private readonly List<(DeviceTreeNode Node, string? PropertyName, string Label)> _pendingLabelValueReferences = new();

            private int _line = 1;
            private int _column = 1;

            private DeviceTreeNode? _currentNode;
            private string? _currentPropertyName;

            private readonly List<DtsParseError> _parseErrors = new();
            private bool _errorRecovery;
            private string? _pendingComment;

            public DtsParser(string text)
            {
                _text = text ?? throw new ArgumentNullException(nameof(text));
            }

            public void SetIncludePaths(IEnumerable<string>? includePaths)
            {
                _includePaths = includePaths;
            }

            private string GetPositionInfo() => $"line {_line}, column {_column}";

            private void ThrowParseError(string message)
            {
                if (_errorRecovery)
                {
                    _parseErrors.Add(new DtsParseError(message, _line, _column, DtsParseErrorSeverity.Error));
                    throw new DtsRecoveryException(message);
                }
                throw new InvalidFormatException($"{message} at {GetPositionInfo()}");
            }

            private void AddParseWarning(string message)
            {
                _parseErrors.Add(new DtsParseError(message, _line, _column, DtsParseErrorSeverity.Warning));
            }

            public DtsParseResult ParseWithRecovery()
            {
                _errorRecovery = true;
                _parseErrors.Clear();

                DeviceTree? tree = null;

                try
                {
                    tree = Parse();
                }
                catch (DtsRecoveryException)
                {
                }
                catch (InvalidFormatException ex)
                {
                    _parseErrors.Add(new DtsParseError(ex.Message, _line, _column, DtsParseErrorSeverity.Fatal));
                }

                return new DtsParseResult(tree, new List<DtsParseError>(_parseErrors));
            }

            private bool TryRecoverToNextStatement()
            {
                int depth = 0;
                while (_pos < _text.Length)
                {
                    char ch = _text[_pos];
                    if (ch == '{') depth++;
                    else if (ch == '}')
                    {
                        if (depth == 0)
                        {
                            Advance();
                            return true;
                        }
                        depth--;
                    }
                    else if (ch == ';' && depth == 0)
                    {
                        Advance();
                        return true;
                    }
                    Advance();
                }
                return false;
            }

            private bool TryRecoverToNextNodeOrProperty()
            {
                while (_pos < _text.Length)
                {
                    SkipWhitespaceAndComments();
                    if (_pos >= _text.Length)
                        return false;

                    char ch = CurrentChar();
                    if (ch == '}' || ch == ';')
                        return true;

                    if (IsIdentifierStart(ch) || ch == '/' || ch == '&')
                        return true;

                    Advance();
                }
                return false;
            }

            private sealed class DtsRecoveryException : Exception
            {
                public DtsRecoveryException(string message) : base(message) { }
            }

            public DeviceTree Parse()
            {
                SkipWhitespaceAndComments();

                while (_pos < _text.Length)
                {
                    SkipWhitespaceAndComments();

                    if (_pos >= _text.Length)
                        break;

                    if (Match("/dts-v1/"))
                    {
                        Expect(";");
                        SkipWhitespaceAndComments();
                    }
                    else if (Match("/plugin/"))
                    {
                        _isPlugin = true;
                        Expect(";");
                        SkipWhitespaceAndComments();
                    }
                    else if (Match("/memreserve/"))
                    {
                        ParseMemReserve();
                        SkipWhitespaceAndComments();
                    }
                    else if (Match("/delete-node/"))
                    {
                        ParseDeleteNode();
                        SkipWhitespaceAndComments();
                    }
                    else if (Match("/delete-property/"))
                    {
                        ParseDeleteProperty();
                        SkipWhitespaceAndComments();
                    }
                    else if (Match("/include/"))
                    {
                        ParseDtsInclude();
                        SkipWhitespaceAndComments();
                    }
                    else if (CurrentChar() == '/')
                    {
                        var tree = ParseRootNode();
                        tree.Version = FdtConstants.FdtVersion;

                        foreach (var mr in _memReserves)
                            tree.MemoryReservations.Add(mr);

                        foreach (var kvp in _labelToNode)
                        {
                            if (!tree._labelToNodeFromParser.ContainsKey(kvp.Key))
                                tree._labelToNodeFromParser[kvp.Key] = kvp.Value;
                        }

                        foreach (var kvp in _labelToProperty)
                        {
                            if (!tree._labelToPropertyFromParser.ContainsKey(kvp.Key))
                                tree._labelToPropertyFromParser[kvp.Key] = kvp.Value;
                        }

                        while (_pos < _text.Length)
                        {
                            SkipWhitespaceAndComments();
                            if (_pos >= _text.Length)
                                break;

                            if (Match("/delete-node/"))
                            {
                                ParseDeleteNode();
                            }
                            else if (Match("/delete-property/"))
                            {
                                ParseDeleteProperty();
                            }
                            else
                            {
                                break;
                            }
                        }

                        ResolveSymbolReferences(tree);

                        ApplyDeleteOperations(tree);

                        return tree;
                    }
                    else if (CurrentChar() == '&')
                    {

                        ParseNodeReferenceOperation();
                        SkipWhitespaceAndComments();
                    }
                    else
                    {

                        var label = PeekIdentifier();
                        if (label != null)
                        {
                            SkipWhitespaceAndComments();
                            if (CurrentChar() == ':')
                            {
                                Advance();
                                SkipWhitespaceAndComments();

                                continue;
                            }
                        }
                        break;
                    }
                }

                ThrowParseError("No root node found in DTS source");
                return null!;
            }

            private void ParseDtsInclude()
            {
                SkipWhitespaceAndComments();

                string filePath;
                if (CurrentChar() == '"')
                {
                    filePath = ParseStringContent();
                }
                else
                {
                    var start = _pos;
                    while (_pos < _text.Length && _text[_pos] != ';')
                        _pos++;
                    filePath = _text.Substring(start, _pos - start).Trim();
                }

                Expect(";");

                AddParseWarning($"/include/ directive for '{filePath}' should be resolved by preprocessing before parsing");
            }

            private string? ResolveDtsIncludePath(string filePath)
            {
                if (File.Exists(filePath))
                    return Path.GetFullPath(filePath);

                if (_includePaths != null)
                {
                    foreach (var dir in _includePaths)
                    {
                        var fullPath = Path.Combine(dir, filePath);
                        if (File.Exists(fullPath))
                            return Path.GetFullPath(fullPath);
                    }
                }

                return null;
            }

            private void ParseDeleteNode()
            {
                SkipWhitespaceAndComments();
                if (CurrentChar() == '&')
                {
                    Advance();
                    var refLabel = ParseIdentifier();
                    Expect(";");
                    _deleteOperations.Add(("&" + refLabel, true, null));
                }
                else
                {
                    var targetPath = ParsePath();
                    Expect(";");
                    _deleteOperations.Add((targetPath, true, null));
                }
            }

            private void ParseDeleteProperty()
            {
                SkipWhitespaceAndComments();
                if (CurrentChar() == '&')
                {
                    Advance();
                    var refLabel = ParseIdentifier();
                    SkipWhitespaceAndComments();
                    var propName = ParseIdentifier();
                    Expect(";");
                    _deleteOperations.Add(("&" + refLabel, false, propName));
                }
                else
                {
                    var targetPath = ParsePath();
                    SkipWhitespaceAndComments();
                    var propName = ParseIdentifier();
                    Expect(";");
                    _deleteOperations.Add((targetPath, false, propName));
                }
            }

            private string ParsePath()
            {
                var start = _pos;
                while (_pos < _text.Length && _text[_pos] != ';' && _text[_pos] != ' ' && _text[_pos] != '\t')
                    _pos++;
                return _text.Substring(start, _pos - start);
            }

            private void ParseNodeReferenceOperation()
            {
                Advance();
                var refName = ParseIdentifier();
                SkipWhitespaceAndComments();
                Expect("{");

                _symbolReferences.TryGetValue(refName, out var targetPath);
                if (targetPath == null)
                {

                    throw new InvalidFormatException($"Cannot resolve symbol reference '&{refName}' at {GetPositionInfo()}");
                }

                int depth = 1;
                while (_pos < _text.Length && depth > 0)
                {
                    if (_text[_pos] == '{') depth++;
                    else if (_text[_pos] == '}') depth--;
                    Advance();
                }
            }

            private void ResolveSymbolReferences(DeviceTree tree)
            {
                var symbolsLookup = BuildSymbolsLookup(tree);

                foreach (var (node, propertyName, offset, label) in _pendingReferences)
                {
                    DeviceTreeNode? targetNode = null;

                    if (_labelToNode.TryGetValue(label, out var labelNode))
                    {
                        targetNode = labelNode;
                    }
                    else if (_symbolReferences.TryGetValue(label, out var targetPath))
                    {
                        targetNode = tree.FindNode(targetPath);
                    }
                    else if (symbolsLookup.TryGetValue(label, out var symbolsPath))
                    {
                        targetNode = tree.FindNode(symbolsPath);
                    }

                    if (targetNode != null)
                    {
                        if (!targetNode.Phandle.HasValue)
                        {
                            var maxPhandle = FindMaxPhandleInTree(tree);
                            targetNode.Phandle = maxPhandle + 1;
                            targetNode.SetPropertyCells("phandle", maxPhandle + 1);
                        }

                        var prop = node.Property(propertyName);
                        if (prop != null)
                        {
                            var data = prop.AsBytes();
                            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(offset), targetNode.Phandle.Value);
                            prop.SetValue(data);
                        }
                    }
                    else
                    {
                        throw new InvalidFormatException($"Cannot resolve symbol '&{label}' to node at {GetPositionInfo()}");
                    }
                }

                foreach (var (node, propertyName, label) in _pendingLabelValueReferences)
                {
                    DeviceTreeNode? targetNode = null;

                    if (_labelToNode.TryGetValue(label, out var labelNode))
                    {
                        targetNode = labelNode;
                    }
                    else if (_symbolReferences.TryGetValue(label, out var targetPath))
                    {
                        targetNode = tree.FindNode(targetPath);
                    }
                    else if (symbolsLookup.TryGetValue(label, out var symbolsPath))
                    {
                        targetNode = tree.FindNode(symbolsPath);
                    }

                    if (targetNode != null)
                    {
                        if (propertyName != null)
                        {
                            var prop = node.Property(propertyName);
                            if (prop != null)
                            {
                                var pathString = targetNode.Path + '\0';
                                var pathBytes = Encoding.UTF8.GetBytes(pathString);
                                prop.SetValue(pathBytes);
                            }
                        }
                    }
                }
            }

            private static Dictionary<string, string> BuildSymbolsLookup(DeviceTree tree)
            {
                var lookup = new Dictionary<string, string>(StringComparer.Ordinal);
                var symbolsNode = tree.Root.FindChild("__symbols__");
                if (symbolsNode != null)
                {
                    foreach (var prop in symbolsNode.Properties)
                    {
                        var pathBytes = prop.AsBytes();
                        if (pathBytes.Length > 0 && pathBytes[pathBytes.Length - 1] == 0)
                        {
                            var path = Encoding.UTF8.GetString(pathBytes, 0, pathBytes.Length - 1);
                            lookup[prop.Name] = path;
                        }
                    }
                }
                return lookup;
            }

            private static uint FindMaxPhandleInTree(DeviceTree tree)
            {
                uint max = 0;
                foreach (var node in tree.AllNodes)
                {
                    if (node.Phandle.HasValue && node.Phandle.Value > max)
                        max = node.Phandle.Value;
                }
                return max;
            }

            private void ApplyDeleteOperations(DeviceTree tree)
            {
                foreach (var (targetPath, isNode, propertyName) in _deleteOperations)
                {
                    if (targetPath.StartsWith("&"))
                    {
                        var label = targetPath.Substring(1);
                        DeviceTreeNode? targetNode = null;

                        if (_labelToNode.TryGetValue(label, out var labelNode))
                        {
                            targetNode = labelNode;
                        }
                        else if (_symbolReferences.TryGetValue(label, out var symbolPath))
                        {
                            targetNode = tree.FindNode(symbolPath);
                        }
                        else
                        {
                            targetNode = tree.FindNodeByLabel(label);
                        }

                        if (targetNode != null)
                        {
                            if (isNode)
                            {
                                if (targetNode.Parent != null)
                                    targetNode.Parent.RemoveChild(targetNode);
                            }
                            else if (propertyName != null)
                            {
                                targetNode.RemoveProperty(propertyName);
                            }
                        }
                        continue;
                    }

                    if (isNode)
                    {
                        var parts = targetPath.Split('/').Where(p => !string.IsNullOrEmpty(p)).ToList();
                        if (parts.Count == 0)
                            continue;

                        DeviceTreeNode? parent = tree.Root;
                        DeviceTreeNode? target = null;

                        for (int i = 0; i < parts.Count; i++)
                        {
                            target = parent?.FindChild(parts[i]) ?? parent?.FindChildByFullName(parts[i]);
                            if (target == null)
                                break;
                            if (i < parts.Count - 1)
                                parent = target;
                        }

                        if (target != null && parent != null)
                        {
                            parent.RemoveChild(target);
                        }
                    }
                    else if (propertyName != null)
                    {
                        var colonIndex = targetPath.LastIndexOf(':');
                        DeviceTreeNode? targetNode;
                        if (colonIndex > 0)
                        {
                            var nodePath = targetPath.Substring(0, colonIndex);
                            targetNode = tree.FindNode(nodePath);
                        }
                        else
                        {
                            targetNode = tree.FindNode(targetPath);
                        }

                        targetNode?.RemoveProperty(propertyName);
                    }
                }
            }

            private void ParseMemReserve()
            {
                SkipWhitespaceAndComments();
                var address = ParseHexOrDecimal64();
                SkipWhitespaceAndComments();
                var size = ParseHexOrDecimal64();
                SkipWhitespaceAndComments();
                Expect(";");
                _memReserves.Add(new MemoryReservation(address, size));
            }

            private DeviceTree ParseRootNode()
            {
                Expect("/");
                SkipWhitespaceAndComments();
                Expect("{");

                var tree = new DeviceTree();
                ParseNodeBody(tree.Root);

                return tree;
            }

            private DeviceTreeNode ParseNode(DeviceTreeNode parent)
            {
                var name = ParseNodeName();
                var (nodeName, unitAddress) = SplitNodeName(name);

                var node = new DeviceTreeNode(nodeName, unitAddress) { Parent = parent };
                SkipWhitespaceAndComments();
                Expect("{");
                ParseNodeBody(node);

                return node;
            }

            private void ParseNodeBody(DeviceTreeNode node)
            {
                var previousNode = _currentNode;
                _currentNode = node;

                SkipWhitespaceAndComments();

                while (_pos < _text.Length)
                {
                    SkipWhitespaceAndComments();

                    if (_pos >= _text.Length)
                        break;

                    var ch = CurrentChar();

                    if (ch == '}')
                    {
                        Advance();
                        SkipWhitespaceAndComments();
                        if (_pos < _text.Length && CurrentChar() == ';')
                            Advance();
                        _currentNode = previousNode;
                        return;
                    }

                    if (ch == '/' && Peek(1) == '*')
                    {
                        SkipComment();
                        continue;
                    }

                    if (Match("/delete-property/"))
                    {
                        SkipWhitespaceAndComments();
                        var propName = ParseIdentifier();
                        SkipWhitespaceAndComments();
                        Expect(";");
                        node.RemoveProperty(propName);
                        continue;
                    }

                    if (Match("/delete-node/"))
                    {
                        SkipWhitespaceAndComments();
                        var childName = ParseNodeName();
                        SkipWhitespaceAndComments();
                        Expect(";");
                        node.RemoveChild(childName);
                        continue;
                    }

                    if (Match("/bits/"))
                    {
                        SkipWhitespaceAndComments();
                        ParseInteger();
                        SkipWhitespaceAndComments();
                        continue;
                    }

                    var identifier = PeekIdentifier();
                    if (identifier is null)
                        break;

                    var savedPos = _pos;
                    var labels = new List<string>();
                    var labelOrName = ParseIdentifier();
                    SkipWhitespaceAndComments();

                    while (CurrentChar() == ':')
                    {
                        labels.Add(labelOrName);
                        Advance();
                        SkipWhitespaceAndComments();
                        labelOrName = ParseIdentifier();
                        SkipWhitespaceAndComments();
                    }

                    if (labels.Count > 0)
                    {
                        if (CurrentChar() == '{')
                        {
                            try
                            {
                                var (nodeName, unitAddress) = SplitNodeName(labelOrName);
                                var child = new DeviceTreeNode(nodeName, unitAddress) { Parent = node };
                                foreach (var lbl in labels)
                                {
                                    child.AddLabel(lbl);
                                    _labelToNode[lbl] = child;
                                }
                                if (_pendingComment != null)
                                {
                                    child.PrecedingComment = _pendingComment;
                                    _pendingComment = null;
                                }
                                Advance();
                                ParseNodeBody(child);
                                node.AddChild(child);
                            }
                            catch (DtsRecoveryException)
                            {
                                _pendingComment = null;
                                TryRecoverToNextStatement();
                            }
                        }
                        else
                        {
                            try
                            {
                                _pos = savedPos;
                                foreach (var lbl in labels)
                                {
                                    _pos += lbl.Length;
                                    SkipWhitespaceAndComments();
                                    Advance();
                                    SkipWhitespaceAndComments();
                                }
                                var property = ParseProperty();
                                foreach (var lbl in labels)
                                {
                                    property.AddLabel(lbl);
                                    _labelToProperty[lbl] = (node, property);
                                }
                                if (_pendingComment != null)
                                {
                                    property.PrecedingComment = _pendingComment;
                                    _pendingComment = null;
                                }
                                node.AddProperty(property);
                                SkipWhitespaceAndComments();
                                Expect(";");
                            }
                            catch (DtsRecoveryException)
                            {
                                _pendingComment = null;
                                TryRecoverToNextStatement();
                            }
                        }

                        continue;
                    }

                    if (CurrentChar() == '{')
                    {
                        try
                        {
                            var (nodeName, unitAddress) = SplitNodeName(labelOrName);
                            var child = new DeviceTreeNode(nodeName, unitAddress) { Parent = node };
                            if (_pendingComment != null)
                            {
                                child.PrecedingComment = _pendingComment;
                                _pendingComment = null;
                            }
                            Advance();
                            ParseNodeBody(child);
                            node.AddChild(child);
                        }
                        catch (DtsRecoveryException)
                        {
                            _pendingComment = null;
                            TryRecoverToNextStatement();
                        }
                    }
                    else
                    {
                        try
                        {
                            _pos = savedPos;
                            var property = ParseProperty();
                            if (_pendingComment != null)
                            {
                                property.PrecedingComment = _pendingComment;
                                _pendingComment = null;
                            }
                            node.AddProperty(property);
                            SkipWhitespaceAndComments();
                            Expect(";");
                        }
                        catch (DtsRecoveryException)
                        {
                            _pendingComment = null;
                            TryRecoverToNextStatement();
                        }
                    }
                }
            }

            private DeviceTreeNode ParseNodeInto(DeviceTreeNode parent)
            {
                var name = ParseNodeName();
                var (nodeName, unitAddress) = SplitNodeName(name);

                var node = new DeviceTreeNode(nodeName, unitAddress) { Parent = parent };
                SkipWhitespaceAndComments();
                Expect("{");
                ParseNodeBody(node);

                return node;
            }

            private DeviceTreeProperty ParseProperty()
            {
                var name = ParseIdentifier();
                _currentPropertyName = name;

                SkipWhitespaceAndComments();

                if (CurrentChar() == ';')
                {
                    _currentPropertyName = null;
                    return DeviceTreeProperty.CreateEmpty(name);
                }

                Expect("=");
                SkipWhitespaceAndComments();

                var value = ParsePropertyValue();
                _currentPropertyName = null;
                return new DeviceTreeProperty(name, value);
            }

            private byte[] ParsePropertyValue()
            {
                var parts = new List<byte[]>();

                while (true)
                {
                    SkipWhitespaceAndComments();
                    var ch = CurrentChar();

                    if (ch == '<')
                    {
                        parts.Add(ParseCellList());
                    }
                    else if (ch == '"')
                    {
                        parts.Add(ParseStringLiteral());
                    }
                    else if (ch == '[')
                    {
                        parts.Add(ParseByteString());
                    }
                    else if (ch == '&')
                    {
                        Advance();
                        var refLabel = ParseIdentifier();
                        _pendingLabelValueReferences.Add((_currentNode!, _currentPropertyName!, refLabel));
                        parts.Add(Array.Empty<byte>());
                    }
                    else if (Match("/incbin/"))
                    {
                        parts.Add(ParseIncBin());
                    }
                    else if (Match("/bits/"))
                    {
                        SkipWhitespaceAndComments();
                        var bitWidth = ParseInteger();
                        SkipWhitespaceAndComments();
                        Expect("<");
                        parts.Add(ParseBitsValue((int)bitWidth));
                    }
                    else
                    {
                        break;
                    }

                    SkipWhitespaceAndComments();
                    if (CurrentChar() != ',')
                        break;
                    Advance();
                }

                var totalLength = parts.Sum(p => p.Length);
                var result = new byte[totalLength];
                var offset = 0;
                foreach (var part in parts)
                {
                    Array.Copy(part, 0, result, offset, part.Length);
                    offset += part.Length;
                }

                return result;
            }

            private byte[] ParseCellList()
            {
                Expect("<");
                var cells = new List<byte>();
                var currentOffset = 0;

                while (true)
                {
                    SkipWhitespaceAndComments();
                    if (CurrentChar() == '>')
                        break;

                    if (CurrentChar() == '&')
                    {
                        Advance();
                        var refName = ParseIdentifier();

                        _pendingReferences.Add((_currentNode!, _currentPropertyName!, currentOffset, refName));

                        var cellBytes = BitConverter.GetBytes((uint)0);
                        if (!BitConverter.IsLittleEndian)
                            Array.Reverse(cellBytes);
                        cells.AddRange(cellBytes);
                        currentOffset += 4;
                        continue;
                    }

                    var value = ParseHexOrDecimal32();
                    var bytes = new byte[4];
                    BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
                    cells.AddRange(bytes);
                    currentOffset += 4;
                }

                Expect(">");
                return cells.ToArray();
            }

            private byte[] ParseStringLiteral()
            {
                Expect("\"");
                var sb = new StringBuilder();
                var escaped = false;

                while (_pos < _text.Length)
                {
                    var ch = CurrentChar();
                    if (escaped)
                    {
                        switch (ch)
                        {
                            case 'n': sb.Append('\n'); break;
                            case 't': sb.Append('\t'); break;
                            case 'r': sb.Append('\r'); break;
                            case '\\': sb.Append('\\'); break;
                            case '"': sb.Append('"'); break;
                            case '0': sb.Append('\0'); break;
                            case 'x':
                                Advance();
                                var hex = ParseHexByte();
                                sb.Append((char)hex);
                                break;
                            default: sb.Append(ch); break;
                        }
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == '"')
                    {
                        Advance();
                        break;
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                    Advance();
                }

                var strBytes = Encoding.UTF8.GetBytes(sb.ToString());
                var result = new byte[strBytes.Length + 1];
                Array.Copy(strBytes, result, strBytes.Length);
                return result;
            }

            private byte[] ParseByteString()
            {
                Expect("[");
                var bytes = new List<byte>();

                while (true)
                {
                    SkipWhitespaceAndComments();
                    if (CurrentChar() == ']')
                        break;

                    bytes.Add(ParseHexByte());
                }

                Expect("]");
                return bytes.ToArray();
            }

            private byte[] ParseIncBin()
            {
                Expect("(");
                SkipWhitespaceAndComments();
                var filePath = ParseStringContent();
                SkipWhitespaceAndComments();

                long offset = 0;
                long size = -1;

                if (CurrentChar() == ',')
                {
                    Advance();
                    SkipWhitespaceAndComments();
                    offset = (long)ParseHexOrDecimal64();
                    SkipWhitespaceAndComments();
                }

                if (CurrentChar() == ',')
                {
                    Advance();
                    SkipWhitespaceAndComments();
                    size = (long)ParseHexOrDecimal64();
                    SkipWhitespaceAndComments();
                }

                Expect(")");

                try
                {
                    var fileData = File.ReadAllBytes(filePath);
                    if (offset > 0)
                        fileData = fileData.Skip((int)offset).ToArray();
                    if (size >= 0)
                        fileData = fileData.Take((int)size).ToArray();
                    return fileData;
                }
                catch (Exception ex)
                {
                    throw new DeviceTreeException($"Failed to include binary file '{filePath}': {ex.Message}", ex);
                }
            }

            private byte[] ParseBitsValue(int bitWidth)
            {
                var values = new List<byte>();

                while (true)
                {
                    SkipWhitespaceAndComments();
                    if (CurrentChar() == '>')
                        break;

                    var val = ParseHexOrDecimal64();

                    switch (bitWidth)
                    {
                        case 8:
                            values.Add((byte)val);
                            break;
                        case 16:
                            values.Add((byte)(val >> 8));
                            values.Add((byte)val);
                            break;
                        case 32:
                            var bytes32 = new byte[4];
                            BinaryPrimitives.WriteUInt32BigEndian(bytes32, (uint)val);
                            values.AddRange(bytes32);
                            break;
                        case 64:
                            var bytes64 = new byte[8];
                            BinaryPrimitives.WriteUInt64BigEndian(bytes64, val);
                            values.AddRange(bytes64);
                            break;
                        default:
                            throw new InvalidFormatException($"Unsupported bit width: {bitWidth}");
                    }
                }

                Expect(">");
                return values.ToArray();
            }

            private string ParseStringContent()
            {
                Expect("\"");
                var sb = new StringBuilder();

                while (_pos < _text.Length && CurrentChar() != '"')
                {
                    if (CurrentChar() == '\\' && _pos + 1 < _text.Length)
                    {
                        Advance();
                        sb.Append(CurrentChar());
                    }
                    else
                    {
                        sb.Append(CurrentChar());
                    }
                    Advance();
                }

                Expect("\"");
                return sb.ToString();
            }

            private string ParseNodeName()
            {
                var start = _pos;
                while (_pos < _text.Length)
                {
                    var ch = _text[_pos];
                    if (ch == '{' || ch == ' ' || ch == '\t' || ch == '\n' || ch == '\r' || ch == '/' || ch == ';')
                        break;
                    _pos++;
                }
                return _text.Substring(start, _pos - start);
            }

            private string ParseIdentifier()
            {
                var start = _pos;
                while (_pos < _text.Length && IsIdentifierChar(_text[_pos]))
                    _pos++;

                if (_pos == start)
                    throw new InvalidFormatException($"Expected identifier at position {_pos}");

                return _text.Substring(start, _pos - start);
            }

            private string? PeekIdentifier()
            {
                var savedPos = _pos;
                if (_pos >= _text.Length || !IsIdentifierStart(_text[_pos]))
                    return null;

                while (_pos < _text.Length && IsIdentifierChar(_text[_pos]))
                    _pos++;

                var result = _text.Substring(savedPos, _pos - savedPos);
                _pos = savedPos;
                return result;
            }

            private uint ParseHexOrDecimal32()
            {
                return (uint)ParseHexOrDecimal64();
            }

            private ulong ParseHexOrDecimal64()
            {
                SkipWhitespaceAndComments();
                var negative = false;
                if (CurrentChar() == '-')
                {
                    negative = true;
                    Advance();
                }

                if (CurrentChar() == '0' && _pos + 1 < _text.Length && (_text[_pos + 1] == 'x' || _text[_pos + 1] == 'X'))
                {
                    _pos += 2;
                    return ParseHex64(negative);
                }

                return ParseDecimal64(negative);
            }

            private ulong ParseHex64(bool negative)
            {
                ulong value = 0;
                while (_pos < _text.Length && IsHexDigit(_text[_pos]))
                {
                    value = value * 16 + (ulong)HexValue(_text[_pos]);
                    _pos++;
                }

                return negative ? (ulong)(-(long)value) : value;
            }

            private ulong ParseDecimal64(bool negative)
            {
                ulong value = 0;
                while (_pos < _text.Length && char.IsDigit(_text[_pos]))
                {
                    value = value * 10 + (ulong)(_text[_pos] - '0');
                    _pos++;
                }

                return negative ? (ulong)(-(long)value) : value;
            }

            private long ParseInteger()
            {
                SkipWhitespaceAndComments();
                var negative = false;
                if (CurrentChar() == '-')
                {
                    negative = true;
                    Advance();
                }

                if (CurrentChar() == '0' && _pos + 1 < _text.Length && (_text[_pos + 1] == 'x' || _text[_pos + 1] == 'X'))
                {
                    _pos += 2;
                    ulong value = 0;
                    while (_pos < _text.Length && IsHexDigit(_text[_pos]))
                    {
                        value = value * 16 + (ulong)HexValue(_text[_pos]);
                        _pos++;
                    }
                    return negative ? -(long)value : (long)value;
                }

                long decValue = 0;
                while (_pos < _text.Length && char.IsDigit(_text[_pos]))
                {
                    decValue = decValue * 10 + (_text[_pos] - '0');
                    _pos++;
                }

                return negative ? -decValue : decValue;
            }

            private byte ParseHexByte()
            {
                byte value = 0;
                int digits = 0;
                while (_pos < _text.Length && IsHexDigit(_text[_pos]) && digits < 2)
                {
                    value = (byte)(value * 16 + HexValue(_text[_pos]));
                    _pos++;
                    digits++;
                }

                if (digits == 0)
                    throw new InvalidFormatException($"Expected hex digit at position {_pos}");

                return value;
            }

            private void SkipWhitespaceAndComments()
            {
                while (_pos < _text.Length)
                {
                    var ch = _text[_pos];
                    if (char.IsWhiteSpace(ch))
                    {
                        _pos++;
                    }
                    else if (ch == '/' && _pos + 1 < _text.Length && _text[_pos + 1] == '/')
                    {
                        _pos += 2;
                        var commentStart = _pos;
                        while (_pos < _text.Length && _text[_pos] != '\n')
                            _pos++;
                        var comment = _text.Substring(commentStart, _pos - commentStart).Trim();
                        if (_pendingComment == null)
                            _pendingComment = comment;
                        else
                            _pendingComment += "\n" + comment;
                    }
                    else if (ch == '/' && _pos + 1 < _text.Length && _text[_pos + 1] == '*')
                    {
                        var commentStart = _pos;
                        SkipComment();
                        var comment = _text.Substring(commentStart + 2, _pos - commentStart - 4).Trim();
                        if (_pendingComment == null)
                            _pendingComment = comment;
                        else
                            _pendingComment += "\n" + comment;
                    }
                    else if (ch == '#' && _pos + 1 < _text.Length && char.IsWhiteSpace(_text[_pos + 1]))
                    {
                        while (_pos < _text.Length && _text[_pos] != '\n')
                            _pos++;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            private void SkipComment()
            {
                _pos += 2;
                while (_pos + 1 < _text.Length)
                {
                    if (_text[_pos] == '*' && _text[_pos + 1] == '/')
                    {
                        _pos += 2;
                        return;
                    }
                    _pos++;
                }
                _pos = _text.Length;
            }

            private void SkipUntilSemicolon()
            {
                int depth = 0;
                while (_pos < _text.Length)
                {
                    if (_text[_pos] == '{') depth++;
                    else if (_text[_pos] == '}') depth--;
                    else if (_text[_pos] == ';' && depth == 0) { _pos++; return; }
                    _pos++;
                }
            }

            private bool Match(string s)
            {
                if (_pos + s.Length > _text.Length)
                    return false;

                for (int i = 0; i < s.Length; i++)
                {
                    if (_text[_pos + i] != s[i])
                        return false;
                }

                _pos += s.Length;
                return true;
            }

            private void Expect(string s)
            {
                SkipWhitespaceAndComments();
                if (!Match(s))
                    throw new InvalidFormatException($"Expected '{s}' at position {_pos}, got '{(_pos < _text.Length ? _text[_pos].ToString() : "EOF")}'");
            }

            private char CurrentChar() => _pos < _text.Length ? _text[_pos] : '\0';

            private char Peek(int offset) => _pos + offset < _text.Length ? _text[_pos + offset] : '\0';

            private void Advance()
            {
                if (_pos < _text.Length && _text[_pos] == '\n')
                {
                    _line++;
                    _column = 1;
                }
                else
                {
                    _column++;
                }
                _pos++;
            }

            private static (string name, string? unitAddress) SplitNodeName(string fullName)
            {
                var atIndex = fullName.IndexOf('@');
                if (atIndex < 0)
                    return (fullName, null);
                return (fullName.Substring(0, atIndex), fullName.Substring(atIndex + 1));
            }

            private static bool IsIdentifierChar(char ch) =>
                char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' || ch == '.' || ch == '+' || ch == '#' || ch == ',' || ch == '@';

            private static bool IsIdentifierStart(char ch) =>
                char.IsLetter(ch) || ch == '_' || ch == '#';

            private static bool IsHexDigit(char ch) =>
                char.IsDigit(ch) || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');

            private static int HexValue(char ch)
            {
                if (char.IsDigit(ch)) return ch - '0';
                if (ch >= 'a' && ch <= 'f') return ch - 'a' + 10;
                if (ch >= 'A' && ch <= 'F') return ch - 'A' + 10;
                return 0;
            }
        }

        private sealed class DtsWriter
        {
            private readonly StringBuilder _sb = new();
            private int _indent;
            private readonly DtsWriteOptions _options;
            private Dictionary<uint, string>? _phandleToLabel;

            public DtsWriter(DtsWriteOptions? options = null)
            {
                _options = options ?? new DtsWriteOptions();
            }

            public string Write(DeviceTree tree)
            {
                _sb.Clear();
                _indent = 0;

                if (_options.UsePhandleReferences)
                {
                    BuildPhandleToLabelMapping(tree);
                }

                _sb.AppendLine("/dts-v1/;");

                foreach (var mr in tree.MemoryReservations)
                {
                    _sb.AppendLine($"/memreserve/ 0x{mr.Address:X} 0x{mr.Size:X};");
                }

                _sb.AppendLine();

                WriteNode(tree.Root);

                return _sb.ToString();
            }

            private void BuildPhandleToLabelMapping(DeviceTree tree)
            {
                _phandleToLabel = new Dictionary<uint, string>();

                foreach (var node in tree.AllNodes)
                {
                    if (node.Phandle.HasValue)
                    {
                        foreach (var label in node.Labels)
                        {
                            _phandleToLabel[node.Phandle.Value] = label;
                            break;
                        }
                    }
                }

                var symbolsNode = tree.SymbolsNode;
                if (symbolsNode != null)
                {
                    foreach (var prop in symbolsNode.Properties)
                    {
                        var pathBytes = prop.AsBytes();
                        if (pathBytes.Length > 0 && pathBytes[pathBytes.Length - 1] == 0)
                        {
                            var path = Encoding.UTF8.GetString(pathBytes, 0, pathBytes.Length - 1);
                            var targetNode = tree.FindNode(path);
                            if (targetNode != null && targetNode.Phandle.HasValue && !_phandleToLabel.ContainsKey(targetNode.Phandle.Value))
                            {
                                _phandleToLabel[targetNode.Phandle.Value] = prop.Name;
                            }
                        }
                    }
                }
            }

            private void WriteNode(DeviceTreeNode node)
            {
                if (_options.IncludeComments && node.PrecedingComment != null)
                {
                    WriteIndent();
                    foreach (var line in node.PrecedingComment.Split('\n'))
                    {
                        _sb.Append("// ");
                        _sb.AppendLine(line.Trim());
                    }
                }

                foreach (var label in node.Labels)
                {
                    WriteIndent();
                    _sb.Append(label);
                    _sb.AppendLine(":");
                }

                WriteIndent();

                if (node.Parent is null)
                    _sb.Append("/");
                else
                    _sb.Append(EscapeNodeName(node));

                _sb.AppendLine(" {");
                _indent++;

                var properties = _options.SortProperties
                    ? node.Properties.OrderBy(p => p.Name).ToList()
                    : (IList<DeviceTreeProperty>)node.Properties;

                foreach (var prop in properties)
                {
                    WriteProperty(prop);
                }

                if (node.Properties.Count > 0 && node.Children.Count > 0)
                    _sb.AppendLine();
                else if (node.Children.Count > 0)
                    _sb.AppendLine();

                for (int i = 0; i < node.Children.Count; i++)
                {
                    if (i > 0)
                        _sb.AppendLine();
                    WriteNode(node.Children[i]);
                }

                _indent--;
                WriteIndent();
                _sb.AppendLine("};");
            }

            private void WriteProperty(DeviceTreeProperty property)
            {
                if (_options.IncludeComments && property.PrecedingComment != null)
                {
                    foreach (var line in property.PrecedingComment.Split('\n'))
                    {
                        WriteIndent();
                        _sb.Append("// ");
                        _sb.AppendLine(line.Trim());
                    }
                }

                foreach (var label in property.Labels)
                {
                    WriteIndent();
                    _sb.Append(label);
                    _sb.AppendLine(":");
                }

                WriteIndent();
                _sb.Append(property.Name);

                if (property.Length == 0)
                {
                    _sb.AppendLine(";");
                    return;
                }

                _sb.Append(" = ");
                WritePropertyValue(property);
                _sb.AppendLine(";");
            }

            private void WritePropertyValue(DeviceTreeProperty property)
            {
                var value = property.AsBytes();

                if (IsStringProperty(property) && TryWriteAsString(value))
                    return;

                // TODO: For "reg" properties, format as grouped <address size> pairs
                // based on parent node's #address-cells and #size-cells values.
                // This would improve readability of reg properties significantly.

                if (value.Length % 4 == 0 && value.Length > 0)
                {
                    WriteAsCells(value);
                    return;
                }

                WriteAsByteString(value);
            }

            private bool TryWriteAsString(byte[] value)
            {
                if (value.Length == 0 || value[value.Length - 1] != 0)
                    return false;

                if (value.Length == 1)
                {
                    _sb.Append("\"\"");
                    return true;
                }

                var strings = new List<string>();
                int start = 0;
                for (int i = 0; i < value.Length; i++)
                {
                    if (value[i] == 0)
                    {
                        if (i > start)
                        {
                            var str = Encoding.UTF8.GetString(value, start, i - start);
                            if (!IsPrintable(str))
                                return false;
                            strings.Add(str);
                        }
                        else
                        {
                            strings.Add(string.Empty);
                        }
                        start = i + 1;
                    }
                }

                _sb.Append(string.Join(", ", strings.Select(s => $"\"{EscapeString(s)}\"")));
                return true;
            }

            private void WriteAsCells(byte[] value)
            {
                _sb.Append("<");
                var cells = new List<string>();
                for (int i = 0; i < value.Length; i += 4)
                {
                    var cellValue = BinaryPrimitives.ReadUInt32BigEndian(value.AsSpan(i));
                    if (_options.UsePhandleReferences && _phandleToLabel != null && _phandleToLabel.TryGetValue(cellValue, out var label))
                    {
                        cells.Add("&" + label);
                    }
                    else if (_options.UseHexForCells)
                    {
                        cells.Add(FormatHexValue(cellValue));
                    }
                    else
                    {
                        cells.Add(cellValue.ToString());
                    }
                }
                _sb.Append(string.Join(" ", cells));
                _sb.Append(">");
            }

            private static string FormatHexValue(uint value)
            {
                if (value == 0)
                    return "0x00";

                var hexStr = value.ToString("x");
                if (hexStr.Length == 1)
                    return $"0x0{hexStr}";

                return $"0x{hexStr}";
            }

            private void WriteAsByteString(byte[] value)
            {
                _sb.Append("[");
                _sb.Append(string.Join(" ", value.Select(b => $"{b:X2}")));
                _sb.Append("]");
            }

            private void WriteIndent()
            {
                if (_options.IndentSize == 0)
                {
                    _sb.Append(new string('\t', _indent));
                }
                else
                {
                    _sb.Append(new string(' ', _indent * _options.IndentSize));
                }
            }

            private static bool IsStringProperty(DeviceTreeProperty property)
            {
                var value = property.Value;
                if (value.Length == 0)
                    return false;
                var name = property.Name;

                if (name == "clock-frequency")
                    return false;

                if (name.EndsWith("-names"))
                    return true;

                if (IsLikelyStringValue(value))
                    return true;

                return name is "compatible" or "model" or "status" or "device_type" or "label"
                    or "clock-names" or "pinctrl-names" or "reg-names" or "phy-mode"
                    or "stdout-path" or "stdin-path" or "bootargs" or "clock-output-names"
                    or "interrupt-names" or "gpio-names" or "reset-names" or "power-domain-names"
                    or "dma-names" or "mbox-names" or "assigned-clock-names"
                    or "thermal-sensor-names" or "sound-dai-names" or "io-channel-names"
                    or "pwm-names" or "connector-names" or "phy-names" or "nvmem-cell-names"
                    or "pattern" or "function" or "function-enumerator";
            }

            private static bool IsLikelyStringValue(ReadOnlySpan<byte> value)
            {
                if (value.Length < 2)
                    return false;
                if (value[value.Length - 1] != 0)
                    return false;
                int nullCount = 0;
                int printableCount = 0;
                for (int i = 0; i < value.Length; i++)
                {
                    byte b = value[i];
                    if (b == 0)
                    {
                        nullCount++;
                        if (nullCount > value.Length / 2)
                            return false;
                    }
                    else if (b >= 0x20 && b <= 0x7E)
                    {
                        printableCount++;
                    }
                    else if (b == '\t' || b == '\n')
                    {
                        printableCount++;
                    }
                    else
                    {
                        return false;
                    }
                }
                return printableCount > value.Length / 2;
            }

            private static bool IsPrintable(string s)
            {
                return s.All(ch => ch >= 0x20 && ch <= 0x7E);
            }

            private static string EscapeString(string s)
            {
                return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\t", "\\t");
            }

            private static string EscapeNodeName(DeviceTreeNode node)
            {
                return node.FullName;
            }
        }
    }

}
