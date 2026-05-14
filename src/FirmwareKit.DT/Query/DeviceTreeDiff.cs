using FirmwareKit.DT.Models;
using System.Text;

namespace FirmwareKit.DT.Query
{
    /// <summary>
    /// Provides methods for comparing Device Trees and generating diffs.
    /// <para>提供比较设备树和生成差异的方法。</para>
    /// </summary>
    public static class DeviceTreeDiff
    {
        /// <summary>
        /// Compares two Device Trees and returns a list of differences.
        /// <para>比较两个设备树并返回差异列表。</para>
        /// </summary>
        /// <param name="original">The original Device Tree.<para>原始设备树。</para></param>
        /// <param name="modified">The modified Device Tree.<para>修改后的设备树。</para></param>
        /// <returns>A list of differences between the two trees.<para>两个设备树之间的差异列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="original"/> or <paramref name="modified"/> is null.<para><paramref name="original"/>或<paramref name="modified"/>为null。</para></exception>
        public static List<DeviceTreeDifference> Compare(DeviceTree original, DeviceTree modified)
        {
            if (original is null) throw new ArgumentNullException(nameof(original));
            if (modified is null) throw new ArgumentNullException(nameof(modified));

            var differences = new List<DeviceTreeDifference>();

            CompareNodes(original.Root, modified.Root, "/", differences);

            return differences;
        }

        /// <summary>
        /// Generates a human-readable diff report between two Device Trees.
        /// <para>生成两个设备树之间的人类可读差异报告。</para>
        /// </summary>
        /// <param name="original">The original Device Tree.<para>原始设备树。</para></param>
        /// <param name="modified">The modified Device Tree.<para>修改后的设备树。</para></param>
        /// <returns>A formatted diff report string.<para>格式化的差异报告字符串。</para></returns>
        public static string GenerateDiffReport(DeviceTree original, DeviceTree modified)
        {
            var differences = Compare(original, modified);
            return FormatDifferences(differences);
        }

        /// <summary>
        /// Generates a DTS-style diff patch between two Device Trees.
        /// <para>生成两个设备树之间的DTS风格差异补丁。</para>
        /// </summary>
        /// <param name="original">The original Device Tree.<para>原始设备树。</para></param>
        /// <param name="modified">The modified Device Tree.<para>修改后的设备树。</para></param>
        /// <returns>A DTS-style diff patch string.<para>DTS风格的差异补丁字符串。</para></returns>
        public static string GenerateDtsPatch(DeviceTree original, DeviceTree modified)
        {
            var differences = Compare(original, modified);
            return FormatAsDtsPatch(differences);
        }

        private static void CompareNodes(DeviceTreeNode originalNode, DeviceTreeNode modifiedNode, string path, List<DeviceTreeDifference> differences)
        {
            var originalProps = originalNode.Properties.ToDictionary(p => p.Name, p => p);
            var modifiedProps = modifiedNode.Properties.ToDictionary(p => p.Name, p => p);

            foreach (var kvp in originalProps)
            {
                if (!modifiedProps.TryGetValue(kvp.Key, out var modifiedProp))
                {
                    differences.Add(new DeviceTreeDifference
                    {
                        Type = DifferenceType.PropertyRemoved,
                        Path = path,
                        PropertyName = kvp.Key,
                        OldValue = kvp.Value.AsBytes()
                    });
                }
                else if (!ByteArrayEquals(kvp.Value.AsBytes(), modifiedProp.AsBytes()))
                {
                    differences.Add(new DeviceTreeDifference
                    {
                        Type = DifferenceType.PropertyModified,
                        Path = path,
                        PropertyName = kvp.Key,
                        OldValue = kvp.Value.AsBytes(),
                        NewValue = modifiedProp.AsBytes()
                    });
                }
            }

            foreach (var kvp in modifiedProps)
            {
                if (!originalProps.ContainsKey(kvp.Key))
                {
                    differences.Add(new DeviceTreeDifference
                    {
                        Type = DifferenceType.PropertyAdded,
                        Path = path,
                        PropertyName = kvp.Key,
                        NewValue = kvp.Value.AsBytes()
                    });
                }
            }

            var originalChildren = originalNode.Children.ToDictionary(c => c.FullName, c => c);
            var modifiedChildren = modifiedNode.Children.ToDictionary(c => c.FullName, c => c);

            foreach (var kvp in originalChildren)
            {
                var childPath = path == "/" ? $"/{kvp.Key}" : $"{path}/{kvp.Key}";
                if (!modifiedChildren.TryGetValue(kvp.Key, out var modifiedChild))
                {
                    differences.Add(new DeviceTreeDifference
                    {
                        Type = DifferenceType.NodeRemoved,
                        Path = childPath
                    });
                }
                else
                {
                    CompareNodes(kvp.Value, modifiedChild, childPath, differences);
                }
            }

            foreach (var kvp in modifiedChildren)
            {
                if (!originalChildren.ContainsKey(kvp.Key))
                {
                    var childPath = path == "/" ? $"/{kvp.Key}" : $"{path}/{kvp.Key}";
                    differences.Add(new DeviceTreeDifference
                    {
                        Type = DifferenceType.NodeAdded,
                        Path = childPath
                    });
                }
            }
        }

        private static string FormatDifferences(List<DeviceTreeDifference> differences)
        {
            if (differences.Count == 0)
                return "No differences found.";

            var sb = new StringBuilder();
            sb.AppendLine($"Found {differences.Count} difference(s):");
            sb.AppendLine(new string('-', 60));

            foreach (var diff in differences)
            {
                sb.AppendLine(diff.ToString());
            }

            return sb.ToString();
        }

        private static string FormatAsDtsPatch(List<DeviceTreeDifference> differences)
        {
            if (differences.Count == 0)
                return string.Empty;

            var sb = new StringBuilder();

            var groupedByPath = differences.GroupBy(d => d.Path).OrderBy(g => g.Key);

            foreach (var group in groupedByPath)
            {
                var nodeDiffs = group.ToList();
                var nodeRemoved = nodeDiffs.Any(d => d.Type == DifferenceType.NodeRemoved);
                var nodeAdded = nodeDiffs.Any(d => d.Type == DifferenceType.NodeAdded);

                if (nodeRemoved)
                {
                    sb.AppendLine($"--- {group.Key}");
                    sb.AppendLine("/* Node removed */");
                    sb.AppendLine();
                    continue;
                }

                if (nodeAdded)
                {
                    sb.AppendLine($"+++ {group.Key}");
                    sb.AppendLine("/* Node added */");
                    sb.AppendLine();
                    continue;
                }

                sb.AppendLine($"@@ {group.Key} @@");

                foreach (var diff in nodeDiffs.OrderBy(d => d.PropertyName))
                {
                    switch (diff.Type)
                    {
                        case DifferenceType.PropertyAdded:
                            sb.AppendLine($"+ {diff.PropertyName} = {FormatValue(diff.NewValue)}");
                            break;
                        case DifferenceType.PropertyRemoved:
                            sb.AppendLine($"- {diff.PropertyName} = {FormatValue(diff.OldValue)}");
                            break;
                        case DifferenceType.PropertyModified:
                            sb.AppendLine($"- {diff.PropertyName} = {FormatValue(diff.OldValue)}");
                            sb.AppendLine($"+ {diff.PropertyName} = {FormatValue(diff.NewValue)}");
                            break;
                    }
                }

                sb.AppendLine();
            }

            return sb.ToString();
        }

        private static string FormatValue(byte[]? value)
        {
            if (value == null || value.Length == 0)
                return "\"\"";

            if (value.Length % 4 == 0 && value.Length > 0)
            {
                var cells = new List<string>();
                for (int i = 0; i < value.Length; i += 4)
                {
                    var cellValue = BinaryPrimitives.ReadUInt32BigEndian(value.AsSpan(i));
                    cells.Add($"0x{cellValue:X}");
                }
                return $"<{string.Join(" ", cells)}>";
            }

            return $"[{string.Join(" ", value.Select(b => $"{b:X2}"))}]";
        }

        private static bool ByteArrayEquals(byte[]? a, byte[]? b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            if (a.Length != b.Length) return false;

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Represents the type of difference between two Device Trees.
    /// <para>表示两个设备树之间的差异类型。</para>
    /// </summary>
    public enum DifferenceType
    {
        /// <summary>A property was added.<para>属性被添加。</para></summary>
        PropertyAdded,
        /// <summary>A property was removed.<para>属性被移除。</para></summary>
        PropertyRemoved,
        /// <summary>A property was modified.<para>属性被修改。</para></summary>
        PropertyModified,
        /// <summary>A node was added.<para>节点被添加。</para></summary>
        NodeAdded,
        /// <summary>A node was removed.<para>节点被移除。</para></summary>
        NodeRemoved
    }

    /// <summary>
    /// Represents a single difference between two Device Trees.
    /// <para>表示两个设备树之间的单个差异。</para>
    /// </summary>
    public class DeviceTreeDifference
    {
        /// <summary>
        /// Gets or sets the type of difference.
        /// <para>获取或设置差异类型。</para>
        /// </summary>
        public DifferenceType Type { get; set; }

        /// <summary>
        /// Gets or sets the path of the affected node.
        /// <para>获取或设置受影响节点的路径。</para>
        /// </summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the affected property.
        /// <para>获取或设置受影响属性的名称。</para>
        /// </summary>
        public string? PropertyName { get; set; }

        /// <summary>
        /// Gets or sets the old value (before change).
        /// <para>获取或设置旧值（更改前）。</para>
        /// </summary>
        public byte[]? OldValue { get; set; }

        /// <summary>
        /// Gets or sets the new value (after change).
        /// <para>获取或设置新值（更改后）。</para>
        /// </summary>
        public byte[]? NewValue { get; set; }

        /// <summary>
        /// Returns a string representation of the difference.
        /// <para>返回差异的字符串表示。</para>
        /// </summary>
        public override string ToString()
        {
            return Type switch
            {
                DifferenceType.PropertyAdded => $"[ADDED]   {Path}:{PropertyName}",
                DifferenceType.PropertyRemoved => $"[REMOVED] {Path}:{PropertyName}",
                DifferenceType.PropertyModified => $"[MODIFIED] {Path}:{PropertyName}",
                DifferenceType.NodeAdded => $"[ADDED]   {Path} (node)",
                DifferenceType.NodeRemoved => $"[REMOVED] {Path} (node)",
                _ => $"[UNKNOWN] {Path}"
            };
        }
    }

}
