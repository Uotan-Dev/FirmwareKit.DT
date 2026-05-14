using FirmwareKit.DT.Models;
using System.Text;

namespace FirmwareKit.DTOverlay.Formatting
{
    /// <summary>
    /// Provides methods for parsing and writing Device Tree Source Overlay (DTSO) format.
    /// <para>提供解析和写入设备树源叠加层（DTSO）格式的方法。</para>
    /// </summary>
    public static class DtsoFormat
    {
        /// <summary>
        /// Parses a DTSO text string into a <see cref="DeviceTree"/>.
        /// <para>将 DTSO 文本字符串解析为 <see cref="DeviceTree"/>。</para>
        /// </summary>
        /// <param name="text">The DTSO source text.<para>DTSO 源文本。</para></param>
        /// <returns>A <see cref="DeviceTree"/> representing the parsed overlay.<para>表示解析后的叠加层的<see cref="DeviceTree"/>。</para></returns>
        public static DeviceTree Parse(string text)
        {
            var parser = new DtsoParser(text);
            return parser.Parse();
        }

        /// <summary>
        /// Writes a <see cref="DeviceTree"/> as a DTSO text string.
        /// <para>将 <see cref="DeviceTree"/> 写入为 DTSO 文本字符串。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to write.<para>要写入的设备树。</para></param>
        /// <returns>The DTSO text representation.<para>DTSO 文本表示。</para></returns>
        public static string Write(DeviceTree tree)
        {
            var writer = new DtsoWriter();
            return writer.Write(tree);
        }

        private sealed class DtsoParser
        {
            private readonly string _text;
            private int _pos;
            private readonly List<MemoryReservation> _memReserves = new();
            private bool _isPlugin;
            private readonly Dictionary<string, string> _labels = new();
            private readonly List<(string path, string property, List<int> offsets, uint targetPhandle)> _fixups = new();
            private readonly List<(string path, string property, int offset)> _localFixups = new();
            private readonly List<(string propertyName, string labelName)> _unresolvedPhandles = new();
            private int _phandleIndex = 0;
            private int _fragmentIndex = 0;
            private DeviceTree? _currentTree;

            private (int Line, int Column) GetCurrentPosition()
            {
                return ParserErrorHelper.GetLineAndColumn(_text, _pos);
            }

            private string GetSourceContext(int contextLength = 20)
            {
                return ParserErrorHelper.GetSourceFragment(_text, _pos, contextLength);
            }

            public DtsoParser(string text)
            {
                _text = text ?? throw new ArgumentNullException(nameof(text));
            }

            public DeviceTree Parse()
            {
                _currentTree = new DeviceTree();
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
                    else if (CurrentChar() == '/')
                    {
                        if (Peek(1) == '*' || Peek(1) == '!')
                        {
                            SkipWhitespaceAndComments();
                            continue;
                        }
                        ParseRootNode();
                        _currentTree.Version = FdtConstants.FdtVersion;

                        foreach (var mr in _memReserves)
                            _currentTree.MemoryReservations.Add(mr);

                        ValidateDtsoStructure(_currentTree);
                        return _currentTree;
                    }
                    else if (CurrentChar() == '&')
                    {
                        ParseFragmentOrReference();
                        SkipWhitespaceAndComments();
                    }
                    else
                    {
                        break;
                    }
                }

                ValidateDtsoStructure(_currentTree);
                return _currentTree;
            }

            private void ValidateDtsoStructure(DeviceTree tree)
            {
                bool hasAnyChildren = tree.Root.Children.Count > 0;

                bool HasOverlayContentRecursive(DeviceTreeNode node)
                {
                    foreach (var child in node.Children)
                    {
                        if (child.FullName == "__overlay__" ||
                            child.FullName.StartsWith("fragment@") ||
                            child.FullName == "fragment" ||
                            child.FullName.StartsWith("fragment_"))
                            return true;
                        if (HasOverlayContentRecursive(child))
                            return true;
                    }
                    return false;
                }

                bool hasOverlayContent = HasOverlayContentRecursive(tree.Root);

                if (!hasOverlayContent && _isPlugin)
                {
                    if (!hasAnyChildren)
                    {
                        throw new InvalidFormatException($"Plugin overlay validation failed: no children found in tree (root has {tree.Root.Children.Count} children)");
                    }
                    throw new InvalidFormatException("Plugin overlay has no overlay content (no __overlay__ or fragment nodes)");
                }
            }

            private void ParseDeleteNode()
            {
                SkipWhitespaceAndComments();
                var path = ParseNodePath();
                SkipWhitespaceAndComments();
                Expect(";");
            }

            private void ParseDeleteProperty()
            {
                SkipWhitespaceAndComments();
                var propName = ParseIdentifier();
                SkipWhitespaceAndComments();
                Expect(";");
            }

            private void ParseFragmentOrReference()
            {
                Expect("&");
                SkipWhitespaceAndComments();

                var labelOrName = ParseIdentifierOrString();
                SkipWhitespaceAndComments();

                if (CurrentChar() == '{')
                {
                    var fragmentNode = new DeviceTreeNode($"fragment@{_fragmentIndex++}");
                    var overlayNode = new DeviceTreeNode("__overlay__");

                    var targetPath = _labels.TryGetValue(labelOrName, out var path) ? path : null;

                    if (targetPath != null)
                    {
                        var targetPhandle = GenerateFixupEntry(targetPath);
                        fragmentNode.AddProperty(DeviceTreeProperty.CreateCells("target", targetPhandle));
                    }
                    else
                    {
                        fragmentNode.AddProperty(DeviceTreeProperty.CreateString("target-path", labelOrName));
                    }

                    Advance();
                    SkipWhitespaceAndComments();

                    ParseOverlayContent(overlayNode);
                    SkipWhitespaceAndComments();
                    Expect("}");

                    fragmentNode.AddChild(overlayNode);

                    var root = GetOrCreateRootNode();
                    root.AddChild(fragmentNode);
                }
            }

            private uint GenerateFixupEntry(string targetPath)
            {
                var fixupLabel = $"fixup_{_fixups.Count}";
                var targetPhandle = (uint)(0x80000000 | _fixups.Count);

                var symbolNode = GetOrCreateSymbolsNode();
                symbolNode.AddProperty(DeviceTreeProperty.CreateString(fixupLabel, targetPath));

                var fixupsNode = GetOrCreateFixupsNode();
                fixupsNode.AddProperty(DeviceTreeProperty.CreateString(fixupLabel, $"{targetPath}:phandle:0"));

                _fixups.Add((targetPath, "phandle", new List<int> { 0 }, targetPhandle));

                return targetPhandle;
            }

            private DeviceTreeNode GetOrCreateRootNode()
            {
                if (_currentTree == null)
                    throw new InvalidOperationException("DeviceTree not initialized");
                return _currentTree.Root;
            }

            private DeviceTreeNode GetOrCreateSymbolsNode()
            {
                if (_currentTree == null)
                    throw new InvalidOperationException("DeviceTree not initialized");

                var root = _currentTree.Root;
                var symbols = root.FindChild("__symbols__");
                if (symbols == null)
                {
                    symbols = new DeviceTreeNode("__symbols__");
                    root.AddChild(symbols);
                }
                return symbols;
            }

            private DeviceTreeNode GetOrCreateFixupsNode()
            {
                if (_currentTree == null)
                    throw new InvalidOperationException("DeviceTree not initialized");

                var root = _currentTree.Root;
                var fixups = root.FindChild("__fixups__");
                if (fixups == null)
                {
                    fixups = new DeviceTreeNode("__fixups__");
                    root.AddChild(fixups);
                }
                return fixups;
            }

            private void ParseRootNode()
            {
                Expect("/");
                SkipWhitespaceAndComments();
                Expect("{");

                if (_currentTree == null)
                    throw new InvalidOperationException("DeviceTree not initialized");

                ParseNodeBody(_currentTree.Root);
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
                        return;
                    }

                    if (ch == '/')
                    {
                        if (Peek(1) == '*')
                        {
                            SkipComment();
                            continue;
                        }

                        if (Match("/delete-property/"))
                        {
                            SkipWhitespaceAndComments();
                            var deletedPropName = ParseIdentifier();
                            SkipWhitespaceAndComments();
                            Expect(";");
                            continue;
                        }

                        if (Match("/delete-node/"))
                        {
                            SkipWhitespaceAndComments();
                            var nodeName = ParseNodeName();
                            SkipWhitespaceAndComments();
                            Expect(";");
                            continue;
                        }

                        if (Match("/bits/"))
                        {
                            SkipWhitespaceAndComments();
                            ParseInteger();
                            SkipWhitespaceAndComments();
                            continue;
                        }

                        var savedPos = _pos;
                        var labelOrName = ParseIdentifier();
                        SkipWhitespaceAndComments();

                        if (CurrentChar() == ':')
                        {
                            Advance();
                            SkipWhitespaceAndComments();
                            var actualName = ParseIdentifier();
                            SkipWhitespaceAndComments();
                            _labels[labelOrName] = actualName;

                            if (CurrentChar() == '=' || CurrentChar() == ';')
                            {
                                if (CurrentChar() == ';')
                                {
                                    Expect(";");
                                }
                                continue;
                            }
                        }
                        else
                        {
                            _pos = savedPos;
                        }
                    }

                    if (ch == '&')
                    {
                        Advance();
                        SkipWhitespaceAndComments();
                        var refName = ParseIdentifierOrString();
                        SkipWhitespaceAndComments();

                        if (CurrentChar() == '{')
                        {
                            Advance();
                            SkipWhitespaceAndComments();

                            var fragmentNode = new DeviceTreeNode($"fragment@{_fragmentIndex++}");
                            var overlayNode = new DeviceTreeNode("__overlay__");

                            if (_labels.TryGetValue(refName, out var targetPath))
                            {
                                var targetPhandle = GenerateFixupEntryForFragment(targetPath);
                                fragmentNode.AddProperty(DeviceTreeProperty.CreateCells("target", targetPhandle));
                            }
                            else
                            {
                                fragmentNode.AddProperty(DeviceTreeProperty.CreateString("target-path", refName));
                            }

                            ParseOverlayContent(overlayNode);
                            SkipWhitespaceAndComments();
                            Expect("}");

                            fragmentNode.AddChild(overlayNode);
                            node.AddChild(fragmentNode);
                            continue;
                        }
                        else if (CurrentChar() == ';')
                        {
                            Expect(";");
                            continue;
                        }
                        else
                        {
                            throw new InvalidFormatException($"Unexpected character after '&': {CurrentChar()}");
                        }
                    }

                    var identifier = PeekIdentifier();
                    if (identifier is null)
                        break;

                    var propName = ParseIdentifier();
                    SkipWhitespaceAndComments();

                    if (CurrentChar() == '=')
                    {
                        Advance();
                        SkipWhitespaceAndComments();
                        var value = ParsePropertyValue(propName);
                        SkipWhitespaceAndComments();
                        Expect(";");

                        node.AddProperty(value);
                    }
                    else if (CurrentChar() == ';')
                    {
                        Advance();
                    }
                    else if (CurrentChar() == '{')
                    {
                        var child = ParseChildNode(node, propName);
                        node.AddChild(child);
                    }
                    else
                    {
                        throw new InvalidFormatException($"Unexpected character in node body: {CurrentChar()}");
                    }

                    SkipWhitespaceAndComments();
                }
            }

            private uint GenerateFixupEntryForFragment(string targetPath)
            {
                var fixupLabel = $"fixup_{_fixups.Count}";
                var targetPhandle = (uint)(0x80000000 | _fixups.Count);

                var symbolsNode = GetOrCreateSymbolsNodeInTree();
                if (symbolsNode != null)
                {
                    symbolsNode.AddProperty(DeviceTreeProperty.CreateString(fixupLabel, targetPath));
                }

                var fixupsNode = GetOrCreateFixupsNodeInTree();
                if (fixupsNode != null)
                {
                    fixupsNode.AddProperty(DeviceTreeProperty.CreateString(fixupLabel, $"{targetPath}:phandle:0"));
                }

                _fixups.Add((targetPath, "phandle", new List<int> { 0 }, targetPhandle));

                return targetPhandle;
            }

            private DeviceTreeNode? GetOrCreateSymbolsNodeInTree()
            {
                return GetOrCreateSymbolsNode();
            }

            private DeviceTreeNode? GetOrCreateFixupsNodeInTree()
            {
                return GetOrCreateFixupsNode();
            }

            private DeviceTreeNode ParseChildNode(DeviceTreeNode parent, string nodeName)
            {
                var (parsedNodeName, unitAddress) = SplitNodeName(nodeName);

                var node = new DeviceTreeNode(parsedNodeName, unitAddress) { Parent = parent };
                SkipWhitespaceAndComments();
                Expect("{");
                ParseNodeBody(node);

                return node;
            }

            private void ParseOverlayContent(DeviceTreeNode overlayNode)
            {
                SkipWhitespaceAndComments();

                while (_pos < _text.Length && CurrentChar() != '}')
                {
                    SkipWhitespaceAndComments();
                    if (_pos >= _text.Length || CurrentChar() == '}')
                        break;

                    if (CurrentChar() == '/')
                    {
                        if (Match("/delete-property/"))
                        {
                            SkipWhitespaceAndComments();
                            var deletedPropName = ParseIdentifier();
                            SkipWhitespaceAndComments();
                            Expect(";");
                            continue;
                        }

                        if (Match("/delete-node/"))
                        {
                            SkipWhitespaceAndComments();
                            var nodeName = ParseNodeName();
                            SkipWhitespaceAndComments();
                            Expect(";");
                            continue;
                        }

                        if (Match("/bits/"))
                        {
                            SkipWhitespaceAndComments();
                            ParseInteger();
                            SkipWhitespaceAndComments();
                            continue;
                        }
                    }

                    var identifier = PeekIdentifier();
                    if (identifier is null)
                        break;

                    var propName = ParseIdentifier();
                    SkipWhitespaceAndComments();

                    if (CurrentChar() == '=')
                    {
                        Advance();
                        SkipWhitespaceAndComments();
                        var value = ParsePropertyValue(propName);
                        SkipWhitespaceAndComments();
                        Expect(";");

                        overlayNode.AddProperty(value);
                    }
                    else if (CurrentChar() == '{')
                    {
                        var child = ParseChildNode(overlayNode, propName);
                        overlayNode.AddChild(child);
                    }
                    else if (CurrentChar() == ';')
                    {
                        Advance();
                    }
                    else
                    {
                        throw new InvalidFormatException($"Unexpected character in overlay content: {CurrentChar()}");
                    }

                    SkipWhitespaceAndComments();
                }
            }

            private DeviceTreeProperty ParsePropertyValue(string propName)
            {
                var type = PeekType();
                return type switch
                {
                    "string" => ParseStringProperty(propName),
                    "stringlist" => ParseStringListProperty(propName),
                    "cells" => ParseCellsProperty(propName),
                    "u64" => ParseU64Property(propName),
                    "prop-encoded-array" => ParsePropEncodedArray(propName),
                    _ => ParseCellsProperty(propName)
                };
            }

            private string PeekType()
            {
                var savedPos = _pos;
                SkipWhitespace();

                if (CurrentChar() == '<')
                {
                    _pos = savedPos;
                    return "cells";
                }
                else if (CurrentChar() == '"')
                {
                    _pos = savedPos;
                    return "string";
                }
                else if (MatchWord("true") || MatchWord("false"))
                {
                    _pos = savedPos;
                    return "string";
                }

                _pos = savedPos;
                return "cells";
            }

            private DeviceTreeProperty ParseStringProperty(string propName)
            {
                Expect("\"");
                var start = _pos;
                while (_pos < _text.Length && CurrentChar() != '"')
                {
                    if (CurrentChar() == '\\' && _pos + 1 < _text.Length)
                        Advance();
                    Advance();
                }
                var value = _text.Substring(start, _pos - start);
                Expect("\"");
                return DeviceTreeProperty.CreateString(propName, value);
            }

            private DeviceTreeProperty ParseStringListProperty(string propName)
            {
                var values = new List<string>();
                while (true)
                {
                    SkipWhitespaceAndComments();
                    if (CurrentChar() == '"')
                    {
                        Expect("\"");
                        var start = _pos;
                        while (_pos < _text.Length && CurrentChar() != '"')
                        {
                            if (CurrentChar() == '\\' && _pos + 1 < _text.Length)
                                Advance();
                            Advance();
                        }
                        values.Add(_text.Substring(start, _pos - start));
                        Expect("\"");

                        SkipWhitespaceAndComments();
                        if (CurrentChar() != ',')
                            break;
                        Advance();
                    }
                    else
                    {
                        break;
                    }
                }
                return DeviceTreeProperty.CreateStringList(propName, values.ToArray());
            }

            private DeviceTreeProperty ParseCellsProperty(string propName)
            {
                Expect("<");
                var cells = new List<uint>();

                while (true)
                {
                    SkipWhitespaceAndComments();
                    if (CurrentChar() == '>')
                    {
                        Advance();
                        break;
                    }

                    cells.Add(ParseCellValue(propName));

                    SkipWhitespaceAndComments();
                    if (CurrentChar() == '>')
                    {
                        Advance();
                        break;
                    }
                }

                return DeviceTreeProperty.CreateCells(propName, cells.ToArray());
            }

            private DeviceTreeProperty ParseU64Property(string propName)
            {
                Expect("<");
                var high = ParseCellValue(propName);
                Expect(",");
                var low = ParseCellValue(propName);
                Expect(">");
                return DeviceTreeProperty.CreateCells(propName, high, low);
            }

            private DeviceTreeProperty ParsePropEncodedArray(string propName)
            {
                return ParseCellsProperty(propName);
            }

            private uint ParseCellValue(string propertyName)
            {
                SkipWhitespaceAndComments();

                if (CurrentChar() == '<')
                    return ParseCellValue(propertyName);

                if (CurrentChar() == '"')
                    return (uint)ParseStringValue().Length;

                if (MatchWord("void"))
                    return 0;

                if (CurrentChar() == '&')
                {
                    Advance();
                    var labelName = ParseIdentifier();
                    SkipWhitespaceAndComments();

                    _unresolvedPhandles.Add((propertyName, labelName));
                    var phandleValue = (uint)(0x80000000 | _phandleIndex);
                    _phandleIndex++;
                    return phandleValue;
                }

                return ParseIntegerOrHex();
            }

            private string ParseStringValue()
            {
                Expect("\"");
                var start = _pos;
                while (_pos < _text.Length && CurrentChar() != '"')
                {
                    if (CurrentChar() == '\\' && _pos + 1 < _text.Length)
                        Advance();
                    Advance();
                }
                var value = _text.Substring(start, _pos - start);
                Expect("\"");
                return value;
            }

            private uint ParseIntegerOrHex()
            {
                var start = _pos;
                while (_pos < _text.Length && (char.IsDigit(CurrentChar()) || CurrentChar() == 'x' ||
                     (CurrentChar() >= 'a' && CurrentChar() <= 'f') || (CurrentChar() >= 'A' && CurrentChar() <= 'F')))
                {
                    Advance();
                }
                var numStr = _text.Substring(start, _pos - start);
                if (numStr.StartsWith("0x") || numStr.StartsWith("0X"))
                    return ParseHex(numStr.Substring(2));
                return uint.Parse(numStr);
            }

            private uint ParseInteger()
            {
                SkipWhitespaceAndComments();
                var start = _pos;
                while (_pos < _text.Length && (char.IsDigit(CurrentChar()) ||
                     (CurrentChar() >= 'a' && CurrentChar() <= 'f') || (CurrentChar() >= 'A' && CurrentChar() <= 'F')))
                {
                    Advance();
                }
                var numStr = _text.Substring(start, _pos - start);
                if (string.IsNullOrEmpty(numStr))
                {
                    var (line, col) = ParserErrorHelper.GetLineAndColumn(_text, start);
                    var context = ParserErrorHelper.GetSourceFragment(_text, start);
                    throw new SyntaxException("Expected integer value", line, col, start, context);
                }
                if (numStr.StartsWith("0x") || numStr.StartsWith("0X"))
                    return ParseHex(numStr.Substring(2));
                return uint.Parse(numStr);
            }

            private uint ParseHex(string hex)
            {
                if (string.IsNullOrEmpty(hex))
                    return 0;
                return Convert.ToUInt32(hex, 16);
            }

            private string ParseNodePath()
            {
                var start = _pos;
                while (_pos < _text.Length && CurrentChar() != ';' && CurrentChar() != ' ' && CurrentChar() != '\t' && CurrentChar() != '\n' && CurrentChar() != '\r')
                {
                    Advance();
                }
                return _text.Substring(start, _pos - start).Trim();
            }

            private string ParseIdentifier()
            {
                SkipWhitespaceAndComments();
                var start = _pos;

                if (!char.IsLetter(CurrentChar()) && CurrentChar() != '_')
                {
                    var (line, col) = ParserErrorHelper.GetLineAndColumn(_text, _pos);
                    var context = ParserErrorHelper.GetSourceFragment(_text, _pos);
                    throw new SyntaxException($"Expected identifier, found '{CurrentChar()}'", line, col, _pos, context);
                }

                Advance();
                while (_pos < _text.Length && (char.IsLetterOrDigit(CurrentChar()) || CurrentChar() == '_' || CurrentChar() == '-' || CurrentChar() == '@'))
                {
                    Advance();
                }

                return _text.Substring(start, _pos - start);
            }

            private string ParseIdentifierOrString()
            {
                SkipWhitespaceAndComments();

                if (CurrentChar() == '"')
                {
                    Expect("\"");
                    var start = _pos;
                    while (_pos < _text.Length && CurrentChar() != '"')
                    {
                        Advance();
                    }
                    var value = _text.Substring(start, _pos - start);
                    Expect("\"");
                    return value;
                }

                return ParseIdentifier();
            }

            private string ParseNodeName()
            {
                var start = _pos;

                while (_pos < _text.Length && CurrentChar() != '=' && CurrentChar() != ';' &&
                       CurrentChar() != '{' && CurrentChar() != '}' && CurrentChar() != ':' &&
                       CurrentChar() != '[' && CurrentChar() != ']' && CurrentChar() != '/' &&
                       !char.IsWhiteSpace(CurrentChar()))
                {
                    Advance();
                }

                return _text.Substring(start, _pos - start);
            }

            private (string name, string? unitAddress) SplitNodeName(string fullName)
            {
                var atIndex = fullName.IndexOf('@');
                if (atIndex < 0)
                    return (fullName, null);

                return (fullName.Substring(0, atIndex), fullName.Substring(atIndex + 1));
            }

            private string? PeekIdentifier()
            {
                var savedPos = _pos;
                SkipWhitespaceAndComments();

                if (_pos >= _text.Length || (!char.IsLetter(CurrentChar()) && CurrentChar() != '_'))
                {
                    _pos = savedPos;
                    return null;
                }

                var identifier = ParseIdentifier();
                _pos = savedPos;
                return identifier;
            }

            private bool MatchWord(string word)
            {
                var savedPos = _pos;
                SkipWhitespaceAndComments();

                var match = true;
                for (int i = 0; i < word.Length && _pos + i < _text.Length; i++)
                {
                    if (_text[_pos + i] != word[i])
                    {
                        match = false;
                        break;
                    }
                }

                if (!match)
                {
                    _pos = savedPos;
                    return false;
                }

                var afterPos = _pos + word.Length;
                if (afterPos < _text.Length)
                {
                    var ch = _text[afterPos];
                    if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-')
                    {
                        _pos = savedPos;
                        return false;
                    }
                }

                _pos = savedPos;
                return true;
            }

            private bool Match(string pattern)
            {
                SkipWhitespaceAndComments();

                for (int i = 0; i < pattern.Length && _pos + i < _text.Length; i++)
                {
                    if (_text[_pos + i] != pattern[i])
                        return false;
                }

                var afterPos = _pos + pattern.Length;
                if (afterPos < _text.Length)
                {
                    var ch = _text[afterPos];
                    if (char.IsLetterOrDigit(ch) || ch == '_')
                        return false;
                }

                _pos += pattern.Length;
                return true;
            }

            private void Expect(string expected)
            {
                SkipWhitespaceAndComments();
                var pos = _pos;

                for (int i = 0; i < expected.Length && _pos < _text.Length; i++)
                {
                    if (_text[_pos] != expected[i])
                    {
                        var (line, col) = ParserErrorHelper.GetLineAndColumn(_text, pos);
                        var context = ParserErrorHelper.GetSourceFragment(_text, pos);
                        throw new SyntaxException($"Expected '{expected}', found '{_text[_pos]}'", line, col, pos, context);
                    }
                    Advance();
                }

                if (_pos < expected.Length)
                {
                    var (line, col) = ParserErrorHelper.GetLineAndColumn(_text, pos);
                    throw new SyntaxException($"Unexpected end of input when expecting '{expected}'", line, col, pos);
                }
            }

            private char CurrentChar()
            {
                return _pos < _text.Length ? _text[_pos] : '\0';
            }

            private char Peek(int offset)
            {
                return _pos + offset < _text.Length ? _text[_pos + offset] : '\0';
            }

            private void Advance()
            {
                if (_pos < _text.Length)
                    _pos++;
            }

            private void SkipWhitespaceAndComments()
            {
                while (_pos < _text.Length)
                {
                    var ch = _text[_pos];
                    if (char.IsWhiteSpace(ch))
                    {
                        Advance();
                    }
                    else if (ch == '/')
                    {
                        if (Peek(1) == '*')
                        {
                            Advance();
                            Advance();
                            while (_pos + 1 < _text.Length && !(CurrentChar() == '*' && Peek(1) == '/'))
                                Advance();
                            if (_pos + 1 < _text.Length)
                            {
                                Advance();
                                Advance();
                            }
                        }
                        else if (Peek(1) == '/')
                        {
                            while (_pos < _text.Length && CurrentChar() != '\n')
                                Advance();
                        }
                        else
                        {
                            break;
                        }
                    }
                    else if (ch == ';')
                    {
                        break;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            private void SkipWhitespace()
            {
                while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos]))
                    Advance();
            }

            private void SkipComment()
            {
                if (CurrentChar() == '/' && Peek(1) == '*')
                {
                    Advance();
                    Advance();
                    while (_pos + 1 < _text.Length && !(CurrentChar() == '*' && Peek(1) == '/'))
                        Advance();
                    if (_pos + 1 < _text.Length)
                    {
                        Advance();
                        Advance();
                    }
                }
                else if (CurrentChar() == '/' && Peek(1) == '/')
                {
                    while (_pos < _text.Length && CurrentChar() != '\n')
                        Advance();
                }
            }

            private void ParseMemReserve()
            {
                SkipWhitespaceAndComments();
                var address = ParseMemReserveAddress();
                SkipWhitespaceAndComments();
                var size = ParseMemReserveAddress();
                SkipWhitespaceAndComments();
                Expect(";");
                _memReserves.Add(new MemoryReservation(address, size));
            }

            private ulong ParseMemReserveAddress()
            {
                SkipWhitespaceAndComments();
                var start = _pos;

                if (CurrentChar() == '0' && (Peek(1) == 'x' || Peek(1) == 'X'))
                {
                    Advance();
                    Advance();
                    while (_pos < _text.Length && (char.IsDigit(CurrentChar()) ||
                         (CurrentChar() >= 'a' && CurrentChar() <= 'f') || (CurrentChar() >= 'A' && CurrentChar() <= 'F')))
                    {
                        Advance();
                    }
                    var hex = _text.Substring(start + 2, _pos - start - 2);
                    return Convert.ToUInt64(hex, 16);
                }

                while (_pos < _text.Length && char.IsDigit(CurrentChar()))
                    Advance();

                var numStr = _text.Substring(start, _pos - start);
                return ulong.Parse(numStr);
            }
        }

        private sealed class DtsoWriter
        {
            private readonly StringBuilder _sb = new();
            private int _indent = 0;

            public string Write(DeviceTree tree)
            {
                bool isOverlay = IsOverlayTree(tree);

                _sb.Append("/dts-v1/;\n");

                if (isOverlay)
                    _sb.Append("/plugin/;\n");

                if (tree.MemoryReservations.Count > 0)
                {
                    foreach (var mr in tree.MemoryReservations)
                    {
                        _sb.Append($"/memreserve/ 0x{mr.Address:X16} 0x{mr.Size:X16};\n");
                    }
                }

                _sb.Append("/ {\n");
                _indent++;

                foreach (var prop in tree.Root.Properties)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append(prop.Name);
                    _sb.Append(" = ");
                    _sb.Append(FormatPropertyValue(prop));
                    _sb.Append(";\n");
                }

                foreach (var child in tree.Root.Children)
                {
                    if (child.Name == "__overlay__")
                    {
                        WriteOverlayContent(child);
                    }
                    else if (child.Name == "__fixups__")
                    {
                        WriteFixupsNode(child);
                    }
                    else if (child.Name == "__local_fixups__")
                    {
                        WriteLocalFixupsNode(child);
                    }
                    else if (child.Name == "__symbols__")
                    {
                        WriteSymbolsNode(child);
                    }
                    else if (child.Name.StartsWith("fragment@") || child.Name == "fragment")
                    {
                        WriteFragment(child);
                    }
                    else
                    {
                        WriteNode(child, isOverlay);
                    }
                }

                _indent--;
                _sb.Append("};\n");

                return _sb.ToString();
            }

            private static bool IsOverlayTree(DeviceTree tree)
            {
                foreach (var child in tree.Root.Children)
                {
                    if (child.Name.StartsWith("fragment") || child.Name == "__fixups__" ||
                        child.Name == "__local_fixups__" || child.Name == "__symbols__")
                        return true;

                    foreach (var grandchild in child.Children)
                    {
                        if (grandchild.Name == "__overlay__")
                            return true;
                    }
                }
                return false;
            }

            private void WriteNode(DeviceTreeNode node, bool isOverlay)
            {
                if (node.Parent != null)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append(node.FullName);
                    _sb.Append(" {");

                    if (node.Properties.Count == 0 && node.Children.Count == 0)
                    {
                        _sb.Append(" };\n");
                        return;
                    }

                    _sb.Append('\n');
                    _indent++;
                }

                foreach (var prop in node.Properties)
                {
                    if (prop.Name == "__overlay__" || prop.Name == "__fixups__" ||
                        prop.Name == "__local_fixups__" || prop.Name == "__symbols__")
                        continue;

                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append(prop.Name);
                    _sb.Append(" = ");
                    _sb.Append(FormatPropertyValue(prop));
                    _sb.Append(";\n");
                }

                foreach (var child in node.Children)
                {
                    if (child.Name == "__overlay__")
                    {
                        WriteOverlayContent(child);
                    }
                    else if (child.Name == "__fixups__")
                    {
                        WriteFixupsNode(child);
                    }
                    else if (child.Name == "__local_fixups__")
                    {
                        WriteLocalFixupsNode(child);
                    }
                    else if (child.Name == "__symbols__")
                    {
                        WriteSymbolsNode(child);
                    }
                    else if (child.Name.StartsWith("fragment@") || child.Name == "fragment")
                    {
                        WriteFragment(child);
                    }
                    else
                    {
                        WriteNode(child, isOverlay);
                    }
                }

                if (node.Parent != null)
                {
                    _indent--;
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append("};\n");
                }
            }

            private void WriteOverlayContent(DeviceTreeNode overlayNode)
            {
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("__overlay__ {\n");
                _indent++;

                foreach (var prop in overlayNode.Properties)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append(prop.Name);
                    _sb.Append(" = ");
                    _sb.Append(FormatPropertyValue(prop));
                    _sb.Append(";\n");
                }

                foreach (var child in overlayNode.Children)
                {
                    WriteNode(child, true);
                }

                _indent--;
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("};\n");
            }

            private void WriteFragment(DeviceTreeNode fragmentNode)
            {
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append(fragmentNode.FullName);
                _sb.Append(" {\n");
                _indent++;

                var targetProp = fragmentNode.Property("target");
                var targetPathProp = fragmentNode.Property("target-path");

                if (targetProp != null)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append("target = ");
                    _sb.Append(FormatPropertyValue(targetProp));
                    _sb.Append(";\n");
                }
                else if (targetPathProp != null)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append("target-path = ");
                    _sb.Append(FormatPropertyValue(targetPathProp));
                    _sb.Append(";\n");
                }

                var overlayNode = fragmentNode.FindChild("__overlay__");
                if (overlayNode != null)
                {
                    WriteOverlayContent(overlayNode);
                }

                _indent--;
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("};\n");
            }

            private void WriteFixupsNode(DeviceTreeNode fixupsNode)
            {
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("__fixups__ {\n");
                _indent++;

                foreach (var prop in fixupsNode.Properties)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append(prop.Name);
                    _sb.Append(" = ");
                    _sb.Append(FormatPropertyValue(prop));
                    _sb.Append(";\n");
                }

                _indent--;
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("};\n");
            }

            private void WriteLocalFixupsNode(DeviceTreeNode localFixupsNode)
            {
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("__local_fixups__ {\n");
                _indent++;

                foreach (var child in localFixupsNode.Children)
                {
                    WriteLocalFixupsTree(child);
                }

                foreach (var prop in localFixupsNode.Properties)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append(prop.Name);
                    _sb.Append(" = ");
                    _sb.Append(FormatPropertyValue(prop));
                    _sb.Append(";\n");
                }

                _indent--;
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("};\n");
            }

            private void WriteLocalFixupsTree(DeviceTreeNode node)
            {
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append(node.FullName);
                _sb.Append(" {\n");
                _indent++;

                foreach (var prop in node.Properties)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append(prop.Name);
                    _sb.Append(" = ");
                    _sb.Append(FormatPropertyValue(prop));
                    _sb.Append(";\n");
                }

                foreach (var child in node.Children)
                {
                    WriteLocalFixupsTree(child);
                }

                _indent--;
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("};\n");
            }

            private void WriteSymbolsNode(DeviceTreeNode symbolsNode)
            {
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("__symbols__ {\n");
                _indent++;

                foreach (var prop in symbolsNode.Properties)
                {
                    _sb.Append(new string(' ', _indent * 4));
                    _sb.Append(prop.Name);
                    _sb.Append(" = ");
                    _sb.Append(FormatPropertyValue(prop));
                    _sb.Append(";\n");
                }

                _indent--;
                _sb.Append(new string(' ', _indent * 4));
                _sb.Append("};\n");
            }

            private string FormatPropertyValue(DeviceTreeProperty prop)
            {
                var data = prop.AsBytes();

                if (data.Length == 0)
                    return "[]";

                if (TryFormatAsString(prop, data, out var strResult))
                    return strResult;

                if (data.Length % 4 == 0)
                {
                    var cells = new List<string>();
                    for (int i = 0; i < data.Length; i += 4)
                    {
                        var value = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                        cells.Add($"0x{value:x}");
                    }
                    return $"<{string.Join(" ", cells)}>";
                }

                return $"[{BitConverter.ToString(data).Replace("-", " ")}]";
            }

            private static bool TryFormatAsString(DeviceTreeProperty prop, byte[] data, out string result)
            {
                result = "";

                if (data.Length == 0 || data[data.Length - 1] != 0)
                    return false;

                var knownStringProps = new HashSet<string>
                {
                    "compatible", "model", "status", "device_type", "enable-method",
                    "target-path", "label", "bootargs", "stdout-path", "stdin-path"
                };

                if (knownStringProps.Contains(prop.Name) || prop.Name.EndsWith("-names"))
                {
                    var strings = new List<string>();
                    int start = 0;
                    for (int i = 0; i < data.Length; i++)
                    {
                        if (data[i] == 0)
                        {
                            var str = Encoding.UTF8.GetString(data, start, i - start);
                            strings.Add($"\"{EscapeDtsoString(str)}\"");
                            start = i + 1;
                        }
                    }

                    result = string.Join(", ", strings);
                    return true;
                }

                if (IsLikelyStringData(data))
                {
                    var strings = new List<string>();
                    int start = 0;
                    for (int i = 0; i < data.Length; i++)
                    {
                        if (data[i] == 0)
                        {
                            var str = Encoding.UTF8.GetString(data, start, i - start);
                            strings.Add($"\"{EscapeDtsoString(str)}\"");
                            start = i + 1;
                        }
                    }

                    result = string.Join(", ", strings);
                    return true;
                }

                return false;
            }

            private static bool IsLikelyStringData(byte[] data)
            {
                if (data.Length < 2 || data[data.Length - 1] != 0)
                    return false;

                int printableCount = 0;
                int nullCount = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    byte b = data[i];
                    if (b == 0)
                    {
                        nullCount++;
                        if (nullCount > data.Length / 2)
                            return false;
                    }
                    else if (b >= 0x20 && b <= 0x7E)
                    {
                        printableCount++;
                    }
                    else
                    {
                        return false;
                    }
                }

                return printableCount > data.Length / 2;
            }

            private static string EscapeDtsoString(string s)
            {
                return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\t", "\\t");
            }
        }
    }
}
