using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Validation
{
    /// <summary>
    /// Provides phandle reference resolution capabilities for Device Trees.
    /// Resolves phandle-based references (e.g., interrupt-parent, clocks, dmas) to their target nodes,
    /// and supports parsing phandle-with-args patterns as defined in the Device Tree Specification.
    /// <para>提供设备树的phandle引用解析功能。将基于phandle的引用（如interrupt-parent、clocks、dmas）解析为目标节点，
    /// 并支持解析设备树规范中定义的phandle-with-args模式。</para>
    /// </summary>
    public static class PhandleReferenceResolver
    {
        private static readonly HashSet<string> PhandleReferenceProperties = new(StringComparer.OrdinalIgnoreCase)
            {
                "interrupt-parent",
                "clocks",
                "resets",
                "dmas",
                "phys",
                "power-domains",
                "iommu",
                "mboxes",
                "msi-parent",
                "#msi-cells",
                "interconnects",
                "thermal-sensors",
            };

        private static readonly HashSet<string> PhandleProperties = new(StringComparer.OrdinalIgnoreCase)
            {
                "phandle",
                "linux,phandle",
            };

        /// <summary>
        /// Resolves all phandle references in the device tree and returns a mapping of
        /// source properties to their target nodes.
        /// <para>解析设备树中所有phandle引用，并返回源属性到目标节点的映射。</para>
        /// </summary>
        /// <param name="tree">The device tree to resolve references in.<para>要解析引用的设备树。</para></param>
        /// <returns>A list of resolved phandle references.<para>已解析的phandle引用列表。</para></returns>
        public static List<PhandleReference> ResolveAllReferences(DeviceTree tree)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            var references = new List<PhandleReference>();
            var phandleMap = BuildPhandleMap(tree);

            foreach (var node in tree.AllNodes)
            {
                foreach (var prop in node.Properties)
                {
                    if (PhandleProperties.Contains(prop.Name))
                        continue;

                    ResolvePropertyReferences(node, prop, phandleMap, references);
                }
            }

            return references;
        }

        /// <summary>
        /// Resolves a single phandle value to its target node.
        /// <para>将单个phandle值解析为其目标节点。</para>
        /// </summary>
        /// <param name="tree">The device tree containing the phandle mapping.<para>包含phandle映射的设备树。</para></param>
        /// <param name="phandle">The phandle value to resolve.<para>要解析的phandle值。</para></param>
        /// <returns>The target node, or null if the phandle is not found.<para>目标节点，如果未找到phandle则返回null。</para></returns>
        public static DeviceTreeNode? ResolvePhandle(DeviceTree tree, uint phandle)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            return tree.FindNodeByPhandle(phandle);
        }

        /// <summary>
        /// Parses a phandle-with-args property value, as defined by the Device Tree Specification.
        /// A phandle-with-args consists of a phandle value followed by zero or more argument cells.
        /// The number of argument cells is determined by the #provider-cells property on the target node.
        /// <para>解析phandle-with-args属性值，如设备树规范所定义。phandle-with-args由一个phandle值后跟零个或多个参数单元格组成。
        /// 参数单元格的数量由目标节点上的#provider-cells属性确定。</para>
        /// </summary>
        /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
        /// <param name="propertyName">The property name containing the phandle-with-args.<para>包含phandle-with-args的属性名称。</para></param>
        /// <param name="tree">The device tree for phandle resolution.<para>用于phandle解析的设备树。</para></param>
        /// <param name="cellsPropertyName">The name of the #cells property on the target node (e.g., "#clock-cells", "#reset-cells").<para>目标节点上#cells属性的名称（例如"#clock-cells"、"#reset-cells"）。</para></param>
        /// <returns>A list of parsed phandle-with-args entries.<para>解析后的phandle-with-args条目列表。</para></returns>
        /// <exception cref="ArgumentNullException">Any argument is null.<para>任何参数为null。</para></exception>
        /// <exception cref="PropertyNotFoundException">The specified property does not exist on the node.<para>节点上不存在指定的属性。</para></exception>
        /// <exception cref="PhandleException">A phandle value cannot be resolved.<para>无法解析phandle值。</para></exception>
        public static List<PhandleWithArgs> ParsePhandleWithArgs(
            DeviceTreeNode node,
            string propertyName,
            DeviceTree tree,
            string cellsPropertyName)
        {
            if (node is null) throw new ArgumentNullException(nameof(node));
            if (propertyName is null) throw new ArgumentNullException(nameof(propertyName));
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            if (cellsPropertyName is null) throw new ArgumentNullException(nameof(cellsPropertyName));

            var prop = node.Property(propertyName);
            if (prop is null)
                throw new PropertyNotFoundException(node.Path, propertyName);

            var data = prop.AsBytes();
            if (data.Length < 4 || data.Length % 4 != 0)
                throw new PropertyValueException(
                    $"Property '{propertyName}' has invalid length ({data.Length} bytes) for phandle-with-args");

            var entries = new List<PhandleWithArgs>();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    break;

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                if (phandle == 0)
                    continue;

                var targetNode = tree.FindNodeByPhandle(phandle);
                if (targetNode is null)
                    throw new PhandleException(
                        $"Cannot resolve phandle 0x{phandle:X} referenced in property '{propertyName}' of node '{node.Path}'");

                var cellsCount = GetCellsCount(targetNode, cellsPropertyName);
                var args = new uint[cellsCount];

                if (offset + cellsCount * 4 > data.Length)
                    throw new PropertyValueException(
                        $"Insufficient data in property '{propertyName}' for {cellsCount} args after phandle 0x{phandle:X}");

                for (int i = 0; i < cellsCount; i++)
                {
                    args[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                entries.Add(new PhandleWithArgs(phandle, targetNode, args));
            }

            return entries;
        }

        /// <summary>
        /// Parses the "clocks" property using phandle-with-args pattern.
        /// Uses #clock-cells from the provider node to determine argument count.
        /// <para>使用phandle-with-args模式解析"clocks"属性。使用提供者节点的#clock-cells确定参数数量。</para>
        /// </summary>
        /// <param name="node">The node whose "clocks" property to parse.<para>要解析"clocks"属性的节点。</para></param>
        /// <param name="tree">The device tree for phandle resolution.<para>用于phandle解析的设备树。</para></param>
        /// <returns>A list of clock references with their arguments.<para>带有参数的时钟引用列表。</para></returns>
        public static List<PhandleWithArgs> ParseClocks(this DeviceTreeNode node, DeviceTree tree)
        {
            return ParsePhandleWithArgs(node, "clocks", tree, "#clock-cells");
        }

        /// <summary>
        /// Parses the "resets" property using phandle-with-args pattern.
        /// Uses #reset-cells from the provider node to determine argument count.
        /// <para>使用phandle-with-args模式解析"resets"属性。使用提供者节点的#reset-cells确定参数数量。</para>
        /// </summary>
        /// <param name="node">The node whose "resets" property to parse.<para>要解析"resets"属性的节点。</para></param>
        /// <param name="tree">The device tree for phandle resolution.<para>用于phandle解析的设备树。</para></param>
        /// <returns>A list of reset references with their arguments.<para>带有参数的重置引用列表。</para></returns>
        public static List<PhandleWithArgs> ParseResets(this DeviceTreeNode node, DeviceTree tree)
        {
            return ParsePhandleWithArgs(node, "resets", tree, "#reset-cells");
        }

        /// <summary>
        /// Parses the "dmas" property using phandle-with-args pattern.
        /// Uses #dma-cells from the provider node to determine argument count.
        /// <para>使用phandle-with-args模式解析"dmas"属性。使用提供者节点的#dma-cells确定参数数量。</para>
        /// </summary>
        /// <param name="node">The node whose "dmas" property to parse.<para>要解析"dmas"属性的节点。</para></param>
        /// <param name="tree">The device tree for phandle resolution.<para>用于phandle解析的设备树。</para></param>
        /// <returns>A list of DMA references with their arguments.<para>带有参数的DMA引用列表。</para></returns>
        public static List<PhandleWithArgs> ParseDmas(this DeviceTreeNode node, DeviceTree tree)
        {
            return ParsePhandleWithArgs(node, "dmas", tree, "#dma-cells");
        }

        /// <summary>
        /// Resolves the interrupt parent chain for a node, following interrupt-parent references
        /// until an interrupt controller is found.
        /// <para>解析节点的中断父级链，沿着interrupt-parent引用直到找到中断控制器。</para>
        /// </summary>
        /// <param name="node">The node to resolve the interrupt parent for.<para>要解析中断父级的节点。</para></param>
        /// <param name="tree">The device tree for phandle resolution.<para>用于phandle解析的设备树。</para></param>
        /// <returns>The interrupt controller node, or null if not found.<para>中断控制器节点，如果未找到则返回null。</para></returns>
        public static DeviceTreeNode? ResolveInterruptParent(this DeviceTreeNode node, DeviceTree tree)
        {
            if (node is null) throw new ArgumentNullException(nameof(node));
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            var visited = new HashSet<DeviceTreeNode>();
            var current = node;

            while (current != null)
            {
                if (!visited.Add(current))
                    return null;

                var intParentProp = current.Property("interrupt-parent");
                if (intParentProp != null && intParentProp.Value.Length == 4)
                {
                    var phandle = BinaryPrimitives.ReadUInt32BigEndian(intParentProp.Value);
                    var intParent = tree.FindNodeByPhandle(phandle);
                    if (intParent != null)
                        return intParent;

                    return null;
                }

                current = current.Parent;
            }

            return null;
        }

        /// <summary>
        /// Validates all phandle references in the tree and returns detailed information about
        /// any dangling references (references that point to non-existent phandles).
        /// <para>验证树中所有phandle引用，并返回关于任何悬空引用（指向不存在phandle的引用）的详细信息。</para>
        /// </summary>
        /// <param name="tree">The device tree to validate.<para>要验证的设备树。</para></param>
        /// <returns>A list of validation issues found.<para>发现的验证问题列表。</para></returns>
        public static List<PhandleValidationIssue> ValidatePhandleReferences(DeviceTree tree)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            var issues = new List<PhandleValidationIssue>();
            var validPhandles = new HashSet<uint>();

            foreach (var node in tree.AllNodes)
            {
                if (node.Phandle.HasValue && node.Phandle.Value > 0)
                    validPhandles.Add(node.Phandle.Value);
            }

            foreach (var node in tree.AllNodes)
            {
                foreach (var prop in node.Properties)
                {
                    if (PhandleProperties.Contains(prop.Name))
                        continue;

                    ValidatePropertyPhandleReferences(node, prop, validPhandles, issues);
                }
            }

            return issues;
        }

        /// <summary>
        /// Generates the __symbols__ node for the device tree, which maps all labels to their
        /// node paths. This is required for overlay resolution.
        /// <para>为设备树生成__symbols__节点，该节点将所有标签映射到其节点路径。这是叠加层解析所必需的。</para>
        /// </summary>
        /// <param name="tree">The device tree to generate symbols for.<para>要生成符号的设备树。</para></param>
        /// <returns>The generated __symbols__ node, or null if there are no labels.<para>生成的__symbols__节点，如果没有标签则返回null。</para></returns>
        public static DeviceTreeNode? GenerateSymbolsNode(DeviceTree tree)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            var symbols = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var node in tree.AllNodes)
            {
                foreach (var label in node.Labels)
                {
                    if (!symbols.ContainsKey(label))
                        symbols[label] = node.Path;
                }
            }

            if (symbols.Count == 0)
                return null;

            var symbolsNode = new DeviceTreeNode("__symbols__");
            foreach (var kvp in symbols.OrderBy(s => s.Key, StringComparer.OrdinalIgnoreCase))
            {
                symbolsNode.AddProperty(DeviceTreeProperty.CreateString(kvp.Key, kvp.Value));
            }

            return symbolsNode;
        }

        private static Dictionary<uint, DeviceTreeNode> BuildPhandleMap(DeviceTree tree)
        {
            var map = new Dictionary<uint, DeviceTreeNode>();
            foreach (var node in tree.AllNodes)
            {
                if (node.Phandle.HasValue && node.Phandle.Value > 0)
                    map[node.Phandle.Value] = node;
            }
            return map;
        }

        private static void ResolvePropertyReferences(
            DeviceTreeNode node,
            DeviceTreeProperty prop,
            Dictionary<uint, DeviceTreeNode> phandleMap,
            List<PhandleReference> references)
        {
            var data = prop.AsBytes();
            if (data.Length < 4 || data.Length % 4 != 0)
                return;

            if (IsSinglePhandleReference(prop.Name))
            {
                if (data.Length == 4)
                {
                    var phandle = BinaryPrimitives.ReadUInt32BigEndian(data);
                    if (phandle > 0 && phandleMap.TryGetValue(phandle, out var target))
                    {
                        references.Add(new PhandleReference(node, prop, phandle, target));
                    }
                }
                return;
            }

            if (IsPhandleWithArgsProperty(prop.Name))
            {
                int offset = 0;
                while (offset + 4 <= data.Length)
                {
                    var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;

                    if (phandle > 0 && phandleMap.TryGetValue(phandle, out var target))
                    {
                        var cellsProp = GetCellsPropertyName(prop.Name);
                        var argCount = cellsProp != null ? GetCellsCount(target, cellsProp) : 0;
                        var args = new uint[argCount];

                        for (int i = 0; i < argCount && offset + 4 <= data.Length; i++)
                        {
                            args[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                            offset += 4;
                        }

                        references.Add(new PhandleReference(node, prop, phandle, target, args));
                    }
                    else
                    {
                        break;
                    }
                }
                return;
            }

            for (int i = 0; i + 4 <= data.Length; i += 4)
            {
                var cellValue = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                if (cellValue > 0 && cellValue < FdtConstants.MaxPhandle && phandleMap.TryGetValue(cellValue, out var target))
                {
                    references.Add(new PhandleReference(node, prop, cellValue, target));
                }
            }
        }

        private static bool IsSinglePhandleReference(string propertyName)
        {
            return propertyName.Equals("interrupt-parent", StringComparison.OrdinalIgnoreCase) ||
                   propertyName.Equals("msi-parent", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPhandleWithArgsProperty(string propertyName)
        {
            return PhandleReferenceProperties.Contains(propertyName);
        }

        private static string? GetCellsPropertyName(string referencePropertyName)
        {
            return referencePropertyName.ToLowerInvariant() switch
            {
                "clocks" => "#clock-cells",
                "resets" => "#reset-cells",
                "dmas" => "#dma-cells",
                "phys" => "#phy-cells",
                "power-domains" => "#power-domain-cells",
                "iommu" => "#iommu-cells",
                "mboxes" => "#mbox-cells",
                "interconnects" => "#interconnect-cells",
                "thermal-sensors" => "#thermal-sensor-cells",
                _ => null
            };
        }

        private static int GetCellsCount(DeviceTreeNode node, string cellsPropertyName)
        {
            var cellsProp = node.Property(cellsPropertyName);
            if (cellsProp != null && cellsProp.Value.Length == 4)
                return (int)BinaryPrimitives.ReadUInt32BigEndian(cellsProp.Value);

            if (cellsPropertyName.Equals("#interrupt-cells", StringComparison.OrdinalIgnoreCase))
                return 1;

            return 0;
        }

        private static void ValidatePropertyPhandleReferences(
            DeviceTreeNode node,
            DeviceTreeProperty prop,
            HashSet<uint> validPhandles,
            List<PhandleValidationIssue> issues)
        {
            var data = prop.AsBytes();
            if (data.Length < 4 || data.Length % 4 != 0)
                return;

            if (PhandleProperties.Contains(prop.Name))
                return;

            if (IsSinglePhandleReference(prop.Name))
            {
                if (data.Length == 4)
                {
                    var phandle = BinaryPrimitives.ReadUInt32BigEndian(data);
                    if (phandle > 0 && !validPhandles.Contains(phandle))
                    {
                        issues.Add(new PhandleValidationIssue(
                            PhandleValidationIssueType.DanglingReference,
                            node.Path,
                            prop.Name,
                            phandle,
                            $"Property '{prop.Name}' references non-existent phandle 0x{phandle:X}"));
                    }
                }
                return;
            }

            if (IsPhandleWithArgsProperty(prop.Name))
            {
                int offset = 0;
                while (offset + 4 <= data.Length)
                {
                    var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;

                    if (phandle > 0 && !validPhandles.Contains(phandle))
                    {
                        issues.Add(new PhandleValidationIssue(
                            PhandleValidationIssueType.DanglingReference,
                            node.Path,
                            prop.Name,
                            phandle,
                            $"Property '{prop.Name}' references non-existent phandle 0x{phandle:X}"));
                    }

                    var cellsProp = GetCellsPropertyName(prop.Name);
                    if (cellsProp != null && validPhandles.Contains(phandle))
                    {
                    }
                }
                return;
            }

            for (int i = 0; i + 4 <= data.Length; i += 4)
            {
                var cellValue = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                if (cellValue > 0 && cellValue < FdtConstants.MaxPhandle && !validPhandles.Contains(cellValue))
                {
                    issues.Add(new PhandleValidationIssue(
                        PhandleValidationIssueType.PossibleDanglingReference,
                        node.Path,
                        prop.Name,
                        cellValue,
                        $"Property '{prop.Name}' may reference non-existent phandle 0x{cellValue:X}"));
                }
            }
        }
    }

    /// <summary>
    /// Represents a resolved phandle reference from a source property to a target node.
    /// <para>表示从源属性到目标节点的已解析phandle引用。</para>
    /// </summary>
    public sealed class PhandleReference
    {
        /// <summary>
        /// Gets the node that contains the phandle reference.
        /// <para>获取包含phandle引用的节点。</para>
        /// </summary>
        public DeviceTreeNode SourceNode { get; }

        /// <summary>
        /// Gets the property that contains the phandle reference.
        /// <para>获取包含phandle引用的属性。</para>
        /// </summary>
        public DeviceTreeProperty SourceProperty { get; }

        /// <summary>
        /// Gets the phandle value referenced.
        /// <para>获取引用的phandle值。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the target node that the phandle resolves to.
        /// <para>获取phandle解析到的目标节点。</para>
        /// </summary>
        public DeviceTreeNode TargetNode { get; }

        /// <summary>
        /// Gets the argument cells following the phandle in the property value.
        /// <para>获取属性值中phandle之后的参数单元格。</para>
        /// </summary>
        public uint[] Args { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="PhandleReference"/> class.
        /// <para>初始化<see cref="PhandleReference"/>类的新实例。</para>
        /// </summary>
        /// <param name="sourceNode">The source node.<para>源节点。</para></param>
        /// <param name="sourceProperty">The source property.<para>源属性。</para></param>
        /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
        /// <param name="targetNode">The target node.<para>目标节点。</para></param>
        /// <param name="args">The argument cells.<para>参数单元格。</para></param>
        public PhandleReference(DeviceTreeNode sourceNode, DeviceTreeProperty sourceProperty,
            uint phandle, DeviceTreeNode targetNode, uint[]? args = null)
        {
            SourceNode = sourceNode ?? throw new ArgumentNullException(nameof(sourceNode));
            SourceProperty = sourceProperty ?? throw new ArgumentNullException(nameof(sourceProperty));
            Phandle = phandle;
            TargetNode = targetNode ?? throw new ArgumentNullException(nameof(targetNode));
            Args = args ?? Array.Empty<uint>();
        }

        /// <summary>
        /// Returns a string representation of the phandle reference.
        /// <para>返回phandle引用的字符串表示。</para>
        /// </summary>
        public override string ToString()
        {
            var argsStr = Args.Length > 0 ? $" args=[{string.Join(", ", Args.Select(a => $"0x{a:X}"))}]" : "";
            return $"{SourceNode.Path}:{SourceProperty.Name} -> {TargetNode.Path} (phandle=0x{Phandle:X}){argsStr}";
        }
    }

    /// <summary>
    /// Represents a parsed phandle-with-args entry from a property value.
    /// <para>表示从属性值中解析的phandle-with-args条目。</para>
    /// </summary>
    public sealed class PhandleWithArgs
    {
        /// <summary>
        /// Gets the phandle value.
        /// <para>获取phandle值。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the target node that the phandle resolves to.
        /// <para>获取phandle解析到的目标节点。</para>
        /// </summary>
        public DeviceTreeNode TargetNode { get; }

        /// <summary>
        /// Gets the argument cells following the phandle.
        /// <para>获取phandle之后的参数单元格。</para>
        /// </summary>
        public uint[] Args { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="PhandleWithArgs"/> class.
        /// <para>初始化<see cref="PhandleWithArgs"/>类的新实例。</para>
        /// </summary>
        /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
        /// <param name="targetNode">The target node.<para>目标节点。</para></param>
        /// <param name="args">The argument cells.<para>参数单元格。</para></param>
        public PhandleWithArgs(uint phandle, DeviceTreeNode targetNode, uint[] args)
        {
            Phandle = phandle;
            TargetNode = targetNode ?? throw new ArgumentNullException(nameof(targetNode));
            Args = args ?? Array.Empty<uint>();
        }

        /// <summary>
        /// Returns a string representation of the phandle-with-args entry.
        /// <para>返回phandle-with-args条目的字符串表示。</para>
        /// </summary>
        public override string ToString()
        {
            var argsStr = Args.Length > 0 ? $" args=[{string.Join(", ", Args.Select(a => $"0x{a:X}"))}]" : "";
            return $"phandle=0x{Phandle:X} -> {TargetNode.Path}{argsStr}";
        }
    }

    /// <summary>
    /// Represents a validation issue found during phandle reference validation.
    /// <para>表示在phandle引用验证期间发现的验证问题。</para>
    /// </summary>
    public sealed class PhandleValidationIssue
    {
        /// <summary>
        /// Gets the type of validation issue.
        /// <para>获取验证问题的类型。</para>
        /// </summary>
        public PhandleValidationIssueType IssueType { get; }

        /// <summary>
        /// Gets the path of the node containing the issue.
        /// <para>获取包含问题的节点路径。</para>
        /// </summary>
        public string NodePath { get; }

        /// <summary>
        /// Gets the name of the property containing the issue.
        /// <para>获取包含问题的属性名称。</para>
        /// </summary>
        public string PropertyName { get; }

        /// <summary>
        /// Gets the invalid phandle value.
        /// <para>获取无效的phandle值。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the description of the validation issue.
        /// <para>获取验证问题的描述。</para>
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="PhandleValidationIssue"/> class.
        /// <para>初始化<see cref="PhandleValidationIssue"/>类的新实例。</para>
        /// </summary>
        /// <param name="issueType">The issue type.<para>问题类型。</para></param>
        /// <param name="nodePath">The node path.<para>节点路径。</para></param>
        /// <param name="propertyName">The property name.<para>属性名称。</para></param>
        /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
        /// <param name="description">The description.<para>描述。</para></param>
        public PhandleValidationIssue(PhandleValidationIssueType issueType, string nodePath,
            string propertyName, uint phandle, string description)
        {
            IssueType = issueType;
            NodePath = nodePath;
            PropertyName = propertyName;
            Phandle = phandle;
            Description = description ?? throw new ArgumentNullException(nameof(description));
        }

        /// <summary>
        /// Returns a string representation of the validation issue.
        /// <para>返回验证问题的字符串表示。</para>
        /// </summary>
        public override string ToString() => $"[{IssueType}] {NodePath}:{PropertyName} - {Description}";
    }

    /// <summary>
    /// Specifies the type of phandle validation issue.
    /// <para>指定phandle验证问题的类型。</para>
    /// </summary>
    public enum PhandleValidationIssueType
    {
        /// <summary>
        /// A phandle reference points to a non-existent node.
        /// <para>phandle引用指向不存在的节点。</para>
        /// </summary>
        DanglingReference,

        /// <summary>
        /// A cell value appears to be a phandle reference but points to a non-existent node.
        /// <para>单元格值似乎是phandle引用但指向不存在的节点。</para>
        /// </summary>
        PossibleDanglingReference,

        /// <summary>
        /// A phandle value is duplicated across multiple nodes.
        /// <para>phandle值在多个节点间重复。</para>
        /// </summary>
        DuplicatePhandle,

        /// <summary>
        /// A phandle value is invalid (0 or 0xFFFFFFFF).
        /// <para>phandle值无效（0或0xFFFFFFFF）。</para>
        /// </summary>
        InvalidPhandleValue,
    }

}
