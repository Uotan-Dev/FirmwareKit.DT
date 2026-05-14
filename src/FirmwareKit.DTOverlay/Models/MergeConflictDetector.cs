using FirmwareKit.DT.Models;

namespace FirmwareKit.DTOverlay.Models
{
    /// <summary>
    /// Specifies the type of merge conflict between Device Trees.
    /// <para>指定设备树之间的合并冲突类型。</para>
    /// </summary>
    public enum MergeConflictType
    {
        /// <summary>A property would be overwritten.<para>属性将被覆盖。</para></summary>
        PropertyOverwrite,
        /// <summary>A node would be overwritten.<para>节点将被覆盖。</para></summary>
        NodeOverwrite,
        /// <summary>A phandle collision was detected.<para>检测到phandle冲突。</para></summary>
        PhandleCollision,
        /// <summary>A label collision was detected.<para>检测到标签冲突。</para></summary>
        LabelCollision,
        /// <summary>Memory reservation ranges overlap.<para>内存保留区域重叠。</para></summary>
        MemoryReservationOverlap,
        /// <summary>Incompatible property values detected.<para>检测到不兼容的属性值。</para></summary>
        IncompatiblePropertyValue
    }

    /// <summary>
    /// Represents a conflict detected during Device Tree merge operations.
    /// <para>表示设备树合并操作期间检测到的冲突。</para>
    /// </summary>
    public class MergeConflict
    {
        /// <summary>
        /// Gets the type of conflict.
        /// <para>获取冲突类型。</para>
        /// </summary>
        public MergeConflictType Type { get; }

        /// <summary>
        /// Gets the path where the conflict occurred.
        /// <para>获取发生冲突的路径。</para>
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Gets the name of the property involved in the conflict.
        /// <para>获取冲突中涉及的属性名称。</para>
        /// </summary>
        public string? PropertyName { get; }

        /// <summary>
        /// Gets the description of the source side of the conflict.
        /// <para>获取冲突源端的描述。</para>
        /// </summary>
        public string? SourceDescription { get; }

        /// <summary>
        /// Gets the description of the target side of the conflict.
        /// <para>获取冲突目标端的描述。</para>
        /// </summary>
        public string? TargetDescription { get; }

        /// <summary>
        /// Gets the value from the source side.
        /// <para>获取源端的值。</para>
        /// </summary>
        public object? SourceValue { get; }

        /// <summary>
        /// Gets the value from the target side.
        /// <para>获取目标端的值。</para>
        /// </summary>
        public object? TargetValue { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="MergeConflict"/> class.
        /// <para>初始化 <see cref="MergeConflict"/> 类的新实例。</para>
        /// </summary>
        public MergeConflict(
            MergeConflictType type,
            string path,
            string? propertyName = null,
            string? sourceDescription = null,
            string? targetDescription = null,
            object? sourceValue = null,
            object? targetValue = null)
        {
            Type = type;
            Path = path;
            PropertyName = propertyName;
            SourceDescription = sourceDescription;
            TargetDescription = targetDescription;
            SourceValue = sourceValue;
            TargetValue = targetValue;
        }

        /// <summary>
        /// Returns a string representation of the conflict.
        /// <para>返回冲突的字符串表示。</para>
        /// </summary>
        public override string ToString()
        {
            return Type switch
            {
                MergeConflictType.PropertyOverwrite =>
                    $"Property overwrite at '{Path}': trying to set '{PropertyName}' which already exists",
                MergeConflictType.NodeOverwrite =>
                    $"Node overwrite at '{Path}': target node already exists",
                MergeConflictType.PhandleCollision =>
                    $"Phandle collision at '{Path}': {SourceDescription} has same phandle as {TargetDescription}",
                MergeConflictType.LabelCollision =>
                    $"Label collision at '{Path}': label '{SourceValue}' already defined",
                MergeConflictType.MemoryReservationOverlap =>
                    $"Memory reservation overlap at 0x{SourceValue:X}: overlaps with existing reservation at '{Path}'",
                MergeConflictType.IncompatiblePropertyValue =>
                    $"Incompatible property value at '{Path}/{PropertyName}': '{SourceValue}' vs '{TargetValue}'",
                _ => $"Unknown conflict at '{Path}'"
            };
        }
    }

    /// <summary>
    /// Detects conflicts when merging Device Trees or applying overlays.
    /// <para>检测合并设备树或应用叠加层时的冲突。</para>
    /// </summary>
    public class MergeConflictDetector
    {
        /// <summary>
        /// Detects conflicts between two Device Trees.
        /// <para>检测两个设备树之间的冲突。</para>
        /// </summary>
        /// <param name="source">The source Device Tree.<para>源设备树。</para></param>
        /// <param name="target">The target Device Tree.<para>目标设备树。</para></param>
        /// <returns>A list of detected conflicts.<para>检测到的冲突列表。</para></returns>
        public List<MergeConflict> DetectConflicts(DeviceTree source, DeviceTree target)
        {
            var conflicts = new List<MergeConflict>();

            DetectPhandleCollisions(source, target, conflicts);
            DetectLabelCollisions(source, target, conflicts);
            DetectMemoryReservationOverlaps(source, target, conflicts);
            DetectPropertyConflicts(source, target, conflicts);

            return conflicts;
        }

        /// <summary>
        /// Detects conflicts when applying an overlay to a base Device Tree.
        /// <para>检测将叠加层应用到基础设备树时的冲突。</para>
        /// </summary>
        /// <param name="overlay">The overlay Device Tree.<para>叠加层设备树。</para></param>
        /// <param name="baseTree">The base Device Tree.<para>基础设备树。</para></param>
        /// <returns>A list of detected conflicts.<para>检测到的冲突列表。</para></returns>
        public List<MergeConflict> DetectOverlayConflicts(DeviceTree overlay, DeviceTree baseTree)
        {
            var conflicts = new List<MergeConflict>();

            DetectOverlayPhandleCollisions(overlay, baseTree, conflicts);
            DetectOverlayLabelCollisions(overlay, baseTree, conflicts);
            DetectTargetNodeConflicts(overlay, baseTree, conflicts);

            return conflicts;
        }

        private void DetectOverlayPhandleCollisions(DeviceTree overlay, DeviceTree baseTree, List<MergeConflict> conflicts)
        {
            var basePhandles = baseTree.PhandleToNode;

            foreach (var node in overlay.AllNodes)
            {
                if (node.Phandle.HasValue && basePhandles.ContainsKey(node.Phandle.Value))
                {
                    var baseNode = basePhandles[node.Phandle.Value];
                    conflicts.Add(new MergeConflict(
                        MergeConflictType.PhandleCollision,
                        node.Path,
                        sourceDescription: $"overlay node '{node.FullName}' (phandle 0x{node.Phandle.Value:X})",
                        targetDescription: $"base node '{baseNode.FullName}'",
                        sourceValue: node.Phandle.Value,
                        targetValue: node.Phandle.Value));
                }
            }
        }

        private void DetectOverlayLabelCollisions(DeviceTree overlay, DeviceTree baseTree, List<MergeConflict> conflicts)
        {
            var baseLabels = baseTree.LabelToNode;
            var baseSymbolsNode = baseTree.Root.FindChild("__symbols__");
            var overlaySymbolsNode = overlay.Root.FindChild("__symbols__");

            if (overlaySymbolsNode == null) return;

            foreach (var prop in overlaySymbolsNode.Properties)
            {
                bool collision = baseLabels.ContainsKey(prop.Name);

                if (!collision && baseSymbolsNode != null)
                {
                    collision = baseSymbolsNode.HasProperty(prop.Name);
                }

                if (collision)
                {
                    var overlayTarget = prop.AsString();
                    string basePath = baseLabels.ContainsKey(prop.Name)
                        ? baseLabels[prop.Name].Path
                        : baseSymbolsNode?.Property(prop.Name)?.AsString() ?? "unknown";
                    conflicts.Add(new MergeConflict(
                        MergeConflictType.LabelCollision,
                        $"/__symbols__:{prop.Name}",
                        sourceDescription: "overlay",
                        targetDescription: $"base tree (points to {basePath})",
                        sourceValue: prop.Name));
                }
            }
        }

        private void DetectTargetNodeConflicts(DeviceTree overlay, DeviceTree baseTree, List<MergeConflict> conflicts)
        {
            foreach (var child in overlay.Root.Children)
            {
                var overlayNode = child.FindChild("__overlay__");
                if (overlayNode == null) continue;

                string? targetPath = GetTargetPathFromFragment(child);
                if (targetPath == null) continue;

                var targetNode = baseTree.FindNode(targetPath);
                if (targetNode != null)
                {
                    foreach (var prop in overlayNode.Properties)
                    {
                        if (targetNode.HasProperty(prop.Name))
                        {
                            var existingValue = targetNode.Property(prop.Name)?.AsString() ?? "<binary>";
                            var newValue = prop.AsString() ?? "<binary>";
                            if (existingValue != newValue)
                            {
                                conflicts.Add(new MergeConflict(
                                    MergeConflictType.PropertyOverwrite,
                                    targetPath,
                                    prop.Name,
                                    sourceDescription: "overlay",
                                    targetDescription: "base tree",
                                    sourceValue: newValue,
                                    targetValue: existingValue));
                            }
                        }
                    }
                }
            }
        }

        private string? GetTargetPathFromFragment(DeviceTreeNode fragment)
        {
            var targetPathProp = fragment.Property("target-path");
            if (targetPathProp != null)
                return targetPathProp.AsString();

            var targetProp = fragment.Property("target");
            if (targetProp != null)
            {
                var phandleValue = targetProp.AsUInt32();
                var targetNode = fragment.Root?.FindNodeByPhandle(phandleValue);
                return targetNode?.Path;
            }

            return null;
        }

        private void DetectPhandleCollisions(DeviceTree source, DeviceTree target, List<MergeConflict> conflicts)
        {
            foreach (var kvp in source.PhandleToNode)
            {
                var phandle = kvp.Key;
                var sourceNode = kvp.Value;
                if (target.PhandleToNode.TryGetValue(phandle, out var targetNode))
                {
                    conflicts.Add(new MergeConflict(
                        MergeConflictType.PhandleCollision,
                        sourceNode.Path,
                        sourceDescription: $"source tree node '{sourceNode.FullName}'",
                        targetDescription: $"target node '{targetNode.FullName}'",
                        sourceValue: phandle,
                        targetValue: phandle));
                }
            }
        }

        private void DetectLabelCollisions(DeviceTree source, DeviceTree target, List<MergeConflict> conflicts)
        {
            foreach (var label in source.LabelToNode.Keys)
            {
                if (target.LabelToNode.ContainsKey(label))
                {
                    conflicts.Add(new MergeConflict(
                        MergeConflictType.LabelCollision,
                        $"/__symbols__:{label}",
                        sourceDescription: "source tree",
                        targetDescription: "target tree",
                        sourceValue: label));
                }
            }
        }

        private void DetectMemoryReservationOverlaps(DeviceTree source, DeviceTree target, List<MergeConflict> conflicts)
        {
            foreach (var sourceRes in source.MemoryReservations)
            {
                foreach (var targetRes in target.MemoryReservations)
                {
                    if (RangesOverlap(sourceRes.Address, sourceRes.Size, targetRes.Address, targetRes.Size))
                    {
                        conflicts.Add(new MergeConflict(
                            MergeConflictType.MemoryReservationOverlap,
                            "/",
                            sourceDescription: "source",
                            targetDescription: "target",
                            sourceValue: sourceRes.Address,
                            targetValue: targetRes.Address));
                    }
                }
            }
        }

        private bool RangesOverlap(ulong start1, ulong size1, ulong start2, ulong size2)
        {
            var end1 = start1 + size1;
            var end2 = start2 + size2;
            return start1 < end2 && start2 < end1;
        }

        private void DetectPropertyConflicts(DeviceTree source, DeviceTree target, List<MergeConflict> conflicts)
        {
            DetectPropertyConflictsRecursive(source.Root, target, "", conflicts);
        }

        private void DetectPropertyConflictsRecursive(DeviceTreeNode sourceNode, DeviceTree target, string path, List<MergeConflict> conflicts)
        {
            var currentPath = string.IsNullOrEmpty(path) ? $"/{sourceNode.FullName}" : $"{path}/{sourceNode.FullName}";

            var targetNode = target.FindNode(currentPath);
            if (targetNode != null)
            {
                foreach (var prop in sourceNode.Properties)
                {
                    if (targetNode.HasProperty(prop.Name))
                    {
                        var targetProp = targetNode.Property(prop.Name);
                        if (targetProp != null && !PropsEqual(prop, targetProp))
                        {
                            conflicts.Add(new MergeConflict(
                                MergeConflictType.IncompatiblePropertyValue,
                                currentPath,
                                prop.Name,
                                sourceDescription: "source",
                                targetDescription: "target",
                                sourceValue: prop.AsString() ?? BytesToHexString(prop.Value),
                                targetValue: targetProp.AsString() ?? BytesToHexString(targetProp.Value)));
                        }
                    }
                }
            }

            foreach (var child in sourceNode.Children)
            {
                DetectPropertyConflictsRecursive(child, target, currentPath, conflicts);
            }
        }

        private bool PropsEqual(DeviceTreeProperty p1, DeviceTreeProperty p2)
        {
            if (p1.Length != p2.Length) return false;
            for (int i = 0; i < p1.Length; i++)
            {
                if (p1.Value[i] != p2.Value[i]) return false;
            }
            return true;
        }

        private static string BytesToHexString(ReadOnlySpan<byte> data)
        {
            var hex = new char[data.Length * 2];
            for (int i = 0; i < data.Length; i++)
            {
                var b = data[i];
                hex[i * 2] = GetHexChar(b >> 4);
                hex[i * 2 + 1] = GetHexChar(b & 0xF);
            }
            return new string(hex);
        }

        private static char GetHexChar(int value)
        {
            return value < 10 ? (char)('0' + value) : (char)('A' + value - 10);
        }
    }
}
