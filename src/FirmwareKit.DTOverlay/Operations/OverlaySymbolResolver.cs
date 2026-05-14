using FirmwareKit.DT.Models;

namespace FirmwareKit.DTOverlay.Operations
{
    using BinaryPrimitives = System.Buffers.Binary.BinaryPrimitives;
    /// <summary>
    /// Provides overlay symbol resolution capabilities for Device Trees.
    /// Handles __symbols__, __fixups__, and __local_fixups__ nodes as defined
    /// in the Device Tree Specification for overlay application.
    /// <para>提供设备树的叠加层符号解析功能。处理设备树规范中定义的__symbols__、__fixups__和__local_fixups__节点，
    /// 用于叠加层应用。</para>
    /// </summary>
    public static class OverlaySymbolResolver
    {
        /// <summary>
        /// Generates the __symbols__ node for a base Device Tree.
        /// The __symbols__ node maps all labeled nodes to their paths,
        /// enabling overlay resolution by label reference.
        /// <para>为基础设备树生成__symbols__节点。__symbols__节点将所有带标签的节点映射到其路径，
        /// 启用通过标签引用的叠加层解析。</para>
        /// </summary>
        /// <param name="tree">The base device tree.<para>基础设备树。</para></param>
        /// <returns>A new __symbols__ node, or null if no labels exist.<para>新的__symbols__节点，如果不存在标签则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.<para><paramref name="tree"/>为null。</para></exception>
        public static DeviceTreeNode? GenerateSymbols(DeviceTree tree)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            var labels = CollectLabels(tree);
            if (labels.Count == 0)
                return null;

            var symbolsNode = new DeviceTreeNode("__symbols__");
            foreach (var kvp in labels.OrderBy(s => s.Key, StringComparer.OrdinalIgnoreCase))
            {
                symbolsNode.AddProperty(DeviceTreeProperty.CreateString(kvp.Key, kvp.Value));
            }

            return symbolsNode;
        }

        /// <summary>
        /// Updates or creates the __symbols__ node on the base tree.
        /// <para>更新或创建基础树上的__symbols__节点。</para>
        /// </summary>
        /// <param name="tree">The base device tree.<para>基础设备树。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.<para><paramref name="tree"/>为null。</para></exception>
        public static void EnsureSymbolsNode(DeviceTree tree)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            var existing = tree.Root.FindChild("__symbols__");
            if (existing != null)
            {
                tree.Root.RemoveChild(existing);
            }

            var symbols = GenerateSymbols(tree);
            if (symbols != null)
            {
                tree.Root.AddChild(symbols);
            }
        }

        /// <summary>
        /// Generates the __fixups__ node for an overlay Device Tree.
        /// The __fixups__ node maps label references in the overlay to their
        /// property locations, enabling the base tree to resolve them during overlay application.
        /// <para>为叠加层设备树生成__fixups__节点。__fixups__节点将叠加层中的标签引用映射到其属性位置，
        /// 使基础树在叠加层应用期间能够解析它们。</para>
        /// </summary>
        /// <param name="overlay">The overlay device tree.<para>叠加层设备树。</para></param>
        /// <returns>A new __fixups__ node, or null if no external references exist.<para>新的__fixups__节点，如果不存在外部引用则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.<para><paramref name="overlay"/>为null。</para></exception>
        public static DeviceTreeNode? GenerateFixups(DeviceTree overlay)
        {
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));

            var localPhandles = CollectLocalPhandles(overlay);
            var fixups = new Dictionary<string, List<(string Path, string Property, int Offset)>>(StringComparer.OrdinalIgnoreCase);

            CollectExternalPhandleReferences(overlay.Root, localPhandles, fixups, "");

            if (fixups.Count == 0)
                return null;

            var fixupsNode = new DeviceTreeNode("__fixups__");
            foreach (var kvp in fixups)
            {
                var entries = kvp.Value
                    .Select(v => $"{v.Path}:{v.Property}:{v.Offset}")
                    .ToArray();
                var value = string.Join(" ", entries);
                fixupsNode.AddProperty(DeviceTreeProperty.CreateString(kvp.Key, value));
            }

            return fixupsNode;
        }

        /// <summary>
        /// Generates the __local_fixups__ node for an overlay Device Tree.
        /// The __local_fixups__ node describes locations within the overlay that
        /// reference phandles defined within the same overlay.
        /// <para>为叠加层设备树生成__local_fixups__节点。__local_fixups__节点描述叠加层内引用同一叠加层中定义的phandle的位置。</para>
        /// </summary>
        /// <param name="overlay">The overlay device tree.<para>叠加层设备树。</para></param>
        /// <returns>A new __local_fixups__ node, or null if no local references exist.<para>新的__local_fixups__节点，如果不存在本地引用则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.<para><paramref name="overlay"/>为null。</para></exception>
        public static DeviceTreeNode? GenerateLocalFixups(DeviceTree overlay)
        {
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));

            var localPhandles = CollectLocalPhandles(overlay);
            if (localPhandles.Count == 0)
                return null;

            var localFixups = new DeviceTreeNode("__local_fixups__");
            bool hasEntries = false;

            CollectLocalPhandleReferences(overlay.Root, localPhandles, localFixups, overlay.Root, ref hasEntries);

            return hasEntries ? localFixups : null;
        }

        /// <summary>
        /// Resolves an overlay's __fixups__ against a base tree's __symbols__.
        /// Returns a mapping of fixup labels to their resolved phandle values.
        /// <para>根据基础树的__symbols__解析叠加层的__fixups__。返回修复标签到其解析的phandle值的映射。</para>
        /// </summary>
        /// <param name="baseTree">The base device tree containing __symbols__.<para>包含__symbols__的基础设备树。</para></param>
        /// <param name="overlay">The overlay device tree containing __fixups__.<para>包含__fixups__的叠加层设备树。</para></param>
        /// <returns>A dictionary mapping fixup labels to resolved phandle values.<para>将修复标签映射到解析的phandle值的字典。</para></returns>
        /// <exception cref="ArgumentNullException">Any argument is null.<para>任何参数为null。</para></exception>
        /// <exception cref="DeviceTreeException">A fixup label cannot be resolved in the base tree.<para>修复标签无法在基础树中解析。</para></exception>
        public static Dictionary<string, uint> ResolveFixups(DeviceTree baseTree, DeviceTree overlay)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));

            var result = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);

            var fixups = overlay.Root.FindChild("__fixups__");
            if (fixups is null)
                return result;

            var symbols = baseTree.Root.FindChild("__symbols__");
            if (symbols is null)
                throw new DeviceTreeException("Base tree does not contain __symbols__ node; cannot resolve overlay fixups");

            foreach (var fixupProp in fixups.Properties)
            {
                var label = fixupProp.Name;
                var symbolProp = symbols.Property(label);
                if (symbolProp is null)
                    throw new DeviceTreeException($"Cannot resolve fixup label '{label}': not found in base tree __symbols__");

                var targetPath = symbolProp.AsString();
                var targetNode = baseTree.FindNode(targetPath);
                if (targetNode is null)
                    throw new DeviceTreeException($"Cannot resolve fixup label '{label}': node at path '{targetPath}' not found");

                var phandle = targetNode.Phandle ?? 0;
                if (phandle == 0)
                {
                    phandle = baseTree.AllocatePhandle();
                    targetNode.Phandle = phandle;
                    targetNode.SetPropertyCells("phandle", phandle);
                }

                result[label] = phandle;
            }

            return result;
        }

        /// <summary>
        /// Applies resolved fixup values to the overlay's phandle references.
        /// <para>将解析的修复值应用到叠加层的phandle引用。</para>
        /// </summary>
        /// <param name="overlay">The overlay device tree.<para>叠加层设备树。</para></param>
        /// <param name="resolvedFixups">The resolved fixup mapping from <see cref="ResolveFixups"/>.<para>来自<see cref="ResolveFixups"/>的解析修复映射。</para></param>
        /// <exception cref="ArgumentNullException">Any argument is null.<para>任何参数为null。</para></exception>
        public static void ApplyResolvedFixups(DeviceTree overlay, Dictionary<string, uint> resolvedFixups)
        {
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));
            if (resolvedFixups is null) throw new ArgumentNullException(nameof(resolvedFixups));

            var fixups = overlay.Root.FindChild("__fixups__");
            if (fixups is null)
                return;

            foreach (var fixupProp in fixups.Properties)
            {
                var label = fixupProp.Name;
                if (!resolvedFixups.TryGetValue(label, out var phandle))
                    continue;

                var fixupValue = fixupProp.AsString();
                if (string.IsNullOrEmpty(fixupValue))
                    continue;

                var entries = fixupValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var entry in entries)
                {
                    ApplySingleFixupEntry(overlay, entry, phandle);
                }
            }
        }

        /// <summary>
        /// Validates that an overlay can be applied to a base tree by checking
        /// that all fixup labels can be resolved from the base tree's symbols.
        /// <para>通过检查所有修复标签是否可以从基础树的符号中解析，验证叠加层是否可以应用到基础树。</para>
        /// </summary>
        /// <param name="baseTree">The base device tree.<para>基础设备树。</para></param>
        /// <param name="overlay">The overlay device tree.<para>叠加层设备树。</para></param>
        /// <returns>A list of validation issues; empty if the overlay is valid.<para>验证问题列表；如果叠加层有效则为空。</para></returns>
        /// <exception cref="ArgumentNullException">Any argument is null.<para>任何参数为null。</para></exception>
        public static List<OverlayValidationIssue> ValidateOverlay(DeviceTree baseTree, DeviceTree overlay)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));

            var issues = new List<OverlayValidationIssue>();

            var fixups = overlay.Root.FindChild("__fixups__");
            if (fixups is not null)
            {
                var symbols = baseTree.Root.FindChild("__symbols__");
                if (symbols is null)
                {
                    issues.Add(new OverlayValidationIssue(
                        OverlayValidationIssueType.MissingSymbols,
                        "/",
                        "Base tree does not contain __symbols__ node; overlay fixups cannot be resolved"));
                }
                else
                {
                    foreach (var fixupProp in fixups.Properties)
                    {
                        var label = fixupProp.Name;
                        var symbolProp = symbols.Property(label);
                        if (symbolProp is null)
                        {
                            issues.Add(new OverlayValidationIssue(
                                OverlayValidationIssueType.UnresolvedFixup,
                                fixupProp.Name,
                                $"Fixup label '{label}' not found in base tree __symbols__"));
                            continue;
                        }

                        var targetPath = symbolProp.AsString();
                        var targetNode = baseTree.FindNode(targetPath);
                        if (targetNode is null)
                        {
                            issues.Add(new OverlayValidationIssue(
                                OverlayValidationIssueType.InvalidSymbolPath,
                                targetPath,
                                $"Symbol '{label}' references non-existent path '{targetPath}'"));
                        }
                    }
                }
            }

            foreach (var child in overlay.Root.Children)
            {
                if (!child.Name.StartsWith("fragment@") && !child.Name.StartsWith("fragment_") &&
                    child.Name != "fragment")
                    continue;

                var targetProp = child.Property("target");
                if (targetProp is not null)
                {
                    var phandle = targetProp.AsUInt32();
                    var targetNode = baseTree.FindNodeByPhandle(phandle);
                    if (targetNode is null)
                    {
                        issues.Add(new OverlayValidationIssue(
                            OverlayValidationIssueType.UnresolvedTarget,
                            child.Path,
                            $"Fragment target phandle 0x{phandle:X} not found in base tree"));
                    }
                }

                var targetPathProp = child.Property("target-path");
                if (targetPathProp is not null)
                {
                    var path = targetPathProp.AsString();
                    var targetNode = baseTree.FindNode(path);
                    if (targetNode is null)
                    {
                        issues.Add(new OverlayValidationIssue(
                            OverlayValidationIssueType.UnresolvedTargetPath,
                            path,
                            $"Fragment target-path '{path}' not found in base tree"));
                    }
                }
            }

            return issues;
        }

        /// <summary>
        /// Merges overlay symbols into the base tree's __symbols__ node.
        /// <para>将叠加层符号合并到基础树的__symbols__节点。</para>
        /// </summary>
        /// <param name="baseTree">The base device tree.<para>基础设备树。</para></param>
        /// <param name="overlay">The overlay device tree.<para>叠加层设备树。</para></param>
        /// <exception cref="ArgumentNullException">Any argument is null.<para>任何参数为null。</para></exception>
        public static void MergeOverlaySymbols(DeviceTree baseTree, DeviceTree overlay)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));

            var overlaySymbols = overlay.Root.FindChild("__symbols__");
            if (overlaySymbols is null)
                return;

            var baseSymbols = baseTree.Root.FindChild("__symbols__");
            if (baseSymbols is null)
            {
                baseSymbols = new DeviceTreeNode("__symbols__");
                baseTree.Root.AddChild(baseSymbols);
            }

            foreach (var prop in overlaySymbols.Properties)
            {
                var existing = baseSymbols.Property(prop.Name);
                if (existing != null)
                    baseSymbols.RemoveProperty(prop.Name);

                baseSymbols.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
            }
        }

        private static Dictionary<string, string> CollectLabels(DeviceTree tree)
        {
            var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var node in tree.AllNodes)
            {
                foreach (var label in node.Labels)
                {
                    if (!labels.ContainsKey(label))
                        labels[label] = node.Path;
                }
            }

            return labels;
        }

        private static HashSet<uint> CollectLocalPhandles(DeviceTree overlay)
        {
            var phandles = new HashSet<uint>();
            foreach (var node in overlay.AllNodes)
            {
                if (node.Phandle.HasValue && node.Phandle.Value > 0)
                    phandles.Add(node.Phandle.Value);
            }
            return phandles;
        }

        private static void CollectExternalPhandleReferences(
            DeviceTreeNode node,
            HashSet<uint> localPhandles,
            Dictionary<string, List<(string Path, string Property, int Offset)>> fixups,
            string relativePath)
        {
            var currentPath = string.IsNullOrEmpty(relativePath) ? $"/{node.FullName}" : $"{relativePath}/{node.FullName}";
            if (node.Parent is null)
                currentPath = "";

            foreach (var prop in node.Properties)
            {
                if (prop.Name.Equals("phandle", StringComparison.OrdinalIgnoreCase) ||
                    prop.Name.Equals("linux,phandle", StringComparison.OrdinalIgnoreCase))
                    continue;

                var data = prop.AsBytes();
                if (data.Length < 4 || data.Length % 4 != 0)
                    continue;

                for (int i = 0; i + 4 <= data.Length; i += 4)
                {
                    var cellValue = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                    if (cellValue > 0 && !localPhandles.Contains(cellValue) && cellValue < FdtConstants.MaxPhandle)
                    {
                        var label = FindLabelForPhandle(node.Tree, cellValue);
                        if (label != null)
                        {
                            if (!fixups.TryGetValue(label, out var entries))
                            {
                                entries = new List<(string, string, int)>();
                                fixups[label] = entries;
                            }
                            entries.Add((currentPath, prop.Name, i));
                        }
                    }
                }
            }

            foreach (var child in node.Children.ToList())
            {
                var childPath = string.IsNullOrEmpty(currentPath) ? $"/{child.FullName}" : $"{currentPath}/{child.FullName}";
                CollectExternalPhandleReferences(child, localPhandles, fixups, childPath);
            }
        }

        private static void CollectLocalPhandleReferences(
            DeviceTreeNode node,
            HashSet<uint> localPhandles,
            DeviceTreeNode fixupsRoot,
            DeviceTreeNode currentFixupNode,
            ref bool hasEntries)
        {
            foreach (var prop in node.Properties)
            {
                if (prop.Name.Equals("phandle", StringComparison.OrdinalIgnoreCase) ||
                    prop.Name.Equals("linux,phandle", StringComparison.OrdinalIgnoreCase))
                    continue;

                var data = prop.AsBytes();
                if (data.Length < 4 || data.Length % 4 != 0)
                    continue;

                var offsets = new List<int>();
                for (int i = 0; i + 4 <= data.Length; i += 4)
                {
                    var cellValue = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                    if (cellValue > 0 && localPhandles.Contains(cellValue))
                    {
                        offsets.Add(i);
                    }
                }

                if (offsets.Count > 0)
                {
                    var offsetData = new byte[offsets.Count * 4];
                    for (int i = 0; i < offsets.Count; i++)
                    {
                        BinaryPrimitives.WriteUInt32BigEndian(offsetData.AsSpan(i * 4), (uint)offsets[i]);
                    }
                    currentFixupNode.AddProperty(new DeviceTreeProperty(prop.Name, offsetData));
                    hasEntries = true;
                }
            }

            foreach (var child in node.Children.ToList())
            {
                var fixupChild = new DeviceTreeNode(child.FullName);
                currentFixupNode.AddChild(fixupChild);
                CollectLocalPhandleReferences(child, localPhandles, fixupsRoot, fixupChild, ref hasEntries);

                if (fixupChild.Properties.Count == 0 && fixupChild.Children.Count == 0)
                {
                    currentFixupNode.RemoveChild(fixupChild);
                }
            }
        }

        private static string? FindLabelForPhandle(DeviceTree? tree, uint phandle)
        {
            if (tree is null) return null;

            var symbolsNode = tree.Root.FindChild("__symbols__");
            if (symbolsNode is null) return null;

            foreach (var prop in symbolsNode.Properties)
            {
                var path = prop.AsString();
                var node = tree.FindNode(path);
                if (node != null && node.Phandle == phandle)
                    return prop.Name;
            }

            return null;
        }

        private static void ApplySingleFixupEntry(DeviceTree overlay, string entry, uint phandle)
        {
            var parts = entry.Split(':');
            if (parts.Length < 3) return;

            var path = parts[0];
            var propName = parts[1];
            var offsetStr = parts[2];

            var node = overlay.FindNode(path);
            if (node is null) return;

            var prop = node.Property(propName);
            if (prop is null) return;

            var data = prop.AsBytes();

            if (int.TryParse(offsetStr, out var offset) && offset >= 0 && offset + 4 <= data.Length)
            {
                BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(offset), phandle);
                prop.SetValue(data);
            }
        }
    }

    /// <summary>
    /// Represents a validation issue found during overlay validation.
    /// <para>表示在叠加层验证期间发现的验证问题。</para>
    /// </summary>
    public sealed class OverlayValidationIssue
    {
        /// <summary>
        /// Gets the type of validation issue.
        /// <para>获取验证问题的类型。</para>
        /// </summary>
        public OverlayValidationIssueType IssueType { get; }

        /// <summary>
        /// Gets the path or identifier related to the issue.
        /// <para>获取与问题相关的路径或标识符。</para>
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Gets the description of the validation issue.
        /// <para>获取验证问题的描述。</para>
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="OverlayValidationIssue"/> class.
        /// <para>初始化<see cref="OverlayValidationIssue"/>类的新实例。</para>
        /// </summary>
        /// <param name="issueType">The issue type.<para>问题类型。</para></param>
        /// <param name="path">The related path.<para>相关路径。</para></param>
        /// <param name="description">The description.<para>描述。</para></param>
        public OverlayValidationIssue(OverlayValidationIssueType issueType, string path, string description)
        {
            IssueType = issueType;
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Description = description ?? throw new ArgumentNullException(nameof(description));
        }

        /// <summary>
        /// Returns a string representation of the validation issue.
        /// <para>返回验证问题的字符串表示。</para>
        /// </summary>
        public override string ToString() => $"[{IssueType}] {Path}: {Description}";
    }

    /// <summary>
    /// Specifies the type of overlay validation issue.
    /// <para>指定叠加层验证问题的类型。</para>
    /// </summary>
    public enum OverlayValidationIssueType
    {
        /// <summary>
        /// The base tree is missing the __symbols__ node.
        /// <para>基础树缺少__symbols__节点。</para>
        /// </summary>
        MissingSymbols,

        /// <summary>
        /// A fixup label cannot be resolved in the base tree's symbols.
        /// <para>修复标签无法在基础树的符号中解析。</para>
        /// </summary>
        UnresolvedFixup,

        /// <summary>
        /// A symbol references a non-existent path.
        /// <para>符号引用了不存在的路径。</para>
        /// </summary>
        InvalidSymbolPath,

        /// <summary>
        /// A fragment target phandle cannot be resolved.
        /// <para>片段目标phandle无法解析。</para>
        /// </summary>
        UnresolvedTarget,

        /// <summary>
        /// A fragment target-path does not exist in the base tree.
        /// <para>片段target-path在基础树中不存在。</para>
        /// </summary>
        UnresolvedTargetPath,

        /// <summary>
        /// A conflict was detected between overlay and base tree.
        /// <para>检测到叠加层与基础树之间的冲突。</para>
        /// </summary>
        Conflict,
    }

}
