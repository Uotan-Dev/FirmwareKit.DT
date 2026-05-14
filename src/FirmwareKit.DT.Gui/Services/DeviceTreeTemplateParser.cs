using System;
using System.Text.RegularExpressions;
namespace FirmwareKit.DT.Gui.Services;

public static class DeviceTreeTemplateParser
{
    private static readonly Regex NodeNameRegex = new(
        @"^\s*(?:([a-zA-Z_][a-zA-Z0-9_]*)\s*:\s*)?([a-zA-Z_][a-zA-Z0-9_,.\-+@]*)\s*\{",
        RegexOptions.Compiled);

    private static readonly Regex PropertyRegex = new(
        @"([a-zA-Z_][a-zA-Z0-9_,.\-+#]*)\s*=\s*(.+?)\s*;",
        RegexOptions.Compiled);

    private static readonly Regex BoolPropertyRegex = new(
        @"^\s*([a-zA-Z_][a-zA-Z0-9_,.\-+#]*)\s*;\s*$",
        RegexOptions.Compiled | RegexOptions.Multiline);

    public static DeviceTreeNode? ParseTemplateSnippet(string snippet, DeviceTree existingTree)
    {
        if (string.IsNullOrWhiteSpace(snippet)) return null;

        try
        {
            var nameMatch = NodeNameRegex.Match(snippet);
            if (!nameMatch.Success)
            {
                System.Diagnostics.Debug.WriteLine($"[TemplateParser] Could not extract node name from: {snippet}");
                return null;
            }

            var nodeName = nameMatch.Groups[2].Value.Trim();
            if (string.IsNullOrEmpty(nodeName)) return null;

            var newNode = new DeviceTreeNode(nodeName);

            var propsMatch = Regex.Match(snippet, @"\{([^}]*)\}");
            if (propsMatch.Success)
            {
                var content = propsMatch.Groups[1].Value;

                var propMatches = PropertyRegex.Matches(content);
                foreach (Match pm in propMatches)
                {
                    var propName = pm.Groups[1].Value.Trim();
                    var propValue = pm.Groups[2].Value.Trim();

                    if (TryParseTypedValue(propValue, out var parsedValue))
                    {
                        if (parsedValue is string strVal)
                        {
                            newNode.SetPropertyString(propName, strVal);
                        }
                        else if (parsedValue is uint[] cells)
                        {
                            newNode.SetPropertyCells(propName, cells);
                        }
                        else if (parsedValue is uint uintVal)
                        {
                            newNode.SetPropertyCells(propName, uintVal);
                        }
                        else
                        {
                            newNode.SetPropertyString(propName, propValue);
                        }
                    }
                    else
                    {
                        newNode.SetPropertyString(propName, propValue);
                    }
                }

                var boolMatches = BoolPropertyRegex.Matches(content);
                foreach (Match bm in boolMatches)
                {
                    var propName = bm.Groups[1].Value.Trim();
                    if (!newNode.HasProperty(propName))
                    {
                        newNode.AddProperty(DeviceTreeProperty.CreateEmpty(propName));
                    }
                }
            }

            return newNode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TemplateParser] Error parsing snippet: {ex}");

            var nameMatch = NodeNameRegex.Match(snippet);
            if (nameMatch.Success)
            {
                var nodeName = nameMatch.Groups[2].Value.Trim();
                if (!string.IsNullOrEmpty(nodeName))
                    return new DeviceTreeNode(nodeName);
            }

            return null;
        }
    }

    private static bool TryParseTypedValue(string value, out object result)
    {
        result = value;

        value = value.Trim();

        if (value.StartsWith("\"") && value.EndsWith("\""))
        {
            result = value.Trim('"');
            return true;
        }

        if (value.StartsWith("&"))
        {
            result = value;
            return true;
        }

        if (value.StartsWith("<") && value.EndsWith(">"))
        {
            var inner = value.Substring(1, value.Length - 2).Trim();
            if (string.IsNullOrWhiteSpace(inner))
            {
                result = Array.Empty<uint>();
                return true;
            }

            var parts = inner.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var cells = new uint[parts.Length];
            var allParsed = true;

            for (var i = 0; i < parts.Length; i++)
            {
                if (uint.TryParse(parts[i],
                        System.Globalization.NumberStyles.HexNumber,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out var val))
                {
                    cells[i] = val;
                }
                else
                {
                    allParsed = false;
                    break;
                }
            }

            if (allParsed)
            {
                result = cells;
                return true;
            }
        }

        if (uint.TryParse(value,
                System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture,
                out var num))
        {
            result = num;
            return true;
        }

        return false;
    }
}
