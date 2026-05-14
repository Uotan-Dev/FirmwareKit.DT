using FirmwareKit.DT.Models;
using FirmwareKit.DTOverlay.Models;
using System.Text;

namespace FirmwareKit.DTOverlay.Operations
{
    /// <summary>
    /// Specifies the strategy for resolving merge conflicts during overlay operations.
    /// <para>指定叠加操作期间解决合并冲突的策略。</para>
    /// </summary>
    public enum MergeStrategy
    {
        /// <summary>
        /// Overwrite existing properties with new values. This is the default behavior.
        /// <para>用新值覆盖现有属性。这是默认行为。</para>
        /// </summary>
        Overwrite,

        /// <summary>
        /// Only add properties that don't exist; never overwrite existing values.
        /// <para>仅添加不存在的属性；永远不覆盖现有值。</para>
        /// </summary>
        PreserveExisting,

        /// <summary>
        /// Merge string list properties by taking the union of both sets; overwrite other property types.
        /// <para>通过取两个集合的并集来合并字符串列表属性；覆盖其他属性类型。</para>
        /// </summary>
        MergeStringLists,

        /// <summary>
        /// Append cell values to existing cell properties; overwrite other property types.
        /// <para>将单元格值追加到现有单元格属性；覆盖其他属性类型。</para>
        /// </summary>
        AppendCells,

        /// <summary>
        /// Throw an exception if a property already exists with a different value.
        /// <para>如果属性已存在且值不同则抛出异常。</para>
        /// </summary>
        FailOnConflict
    }

    /// <summary>
    /// Provides configurable options for node merge operations during overlay application.
    /// <para>提供叠加应用期间节点合并操作的可配置选项。</para>
    /// </summary>
    public sealed class MergeOptions
    {
        /// <summary>
        /// Gets or sets the strategy for handling property conflicts.
        /// <para>获取或设置处理属性冲突的策略。</para>
        /// </summary>
        /// <value>The property merge strategy. Default is <see cref="MergeStrategy.Overwrite"/>.
        /// <para>属性合并策略。默认为<see cref="MergeStrategy.Overwrite"/>。</para></value>
        public MergeStrategy PropertyStrategy { get; set; } = MergeStrategy.Overwrite;

        /// <summary>
        /// Gets or sets the strategy for handling node conflicts.
        /// <para>获取或设置处理节点冲突的策略。</para>
        /// </summary>
        /// <value>The node merge strategy. Default is <see cref="MergeStrategy.Overwrite"/>.
        /// <para>节点合并策略。默认为<see cref="MergeStrategy.Overwrite"/>。</para></value>
        public MergeStrategy NodeStrategy { get; set; } = MergeStrategy.Overwrite;

        /// <summary>
        /// Gets or sets a value indicating whether labels from both source and target should be preserved.
        /// <para>获取或设置一个值，指示是否保留源和目标双方的标签。</para>
        /// </summary>
        /// <value>true to preserve labels from both sides; otherwise, false. Default is true.
        /// <para>true表示保留双方的标签；否则为false。默认为true。</para></value>
        public bool PreserveLabels { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether comments from both source and target should be preserved.
        /// <para>获取或设置一个值，指示是否保留源和目标双方的注释。</para>
        /// </summary>
        /// <value>true to preserve comments from both sides; otherwise, false. Default is true.
        /// <para>true表示保留双方的注释；否则为false。默认为true。</para></value>
        public bool PreserveComments { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether memory reservations should be merged.
        /// <para>获取或设置一个值，指示是否合并内存保留区域。</para>
        /// </summary>
        /// <value>true to merge memory reservations; otherwise, false. Default is true.
        /// <para>true表示合并内存保留区域；否则为false。默认为true。</para></value>
        public bool MergeMemoryReservations { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether __symbols__ nodes should be merged.
        /// <para>获取或设置一个值，指示是否合并__symbols__节点。</para>
        /// </summary>
        /// <value>true to merge __symbols__ nodes; otherwise, false. Default is true.
        /// <para>true表示合并__symbols__节点；否则为false。默认为true。</para></value>
        public bool MergeSymbols { get; set; } = true;

        /// <summary>
        /// Gets the list of property names that should never be overwritten, regardless of the merge strategy.
        /// <para>获取不应被覆盖的属性名称列表，无论合并策略如何。</para>
        /// </summary>
        /// <value>A list of property names to preserve.
        /// <para>要保留的属性名称列表。</para></value>
        public List<string> PreserveProperties { get; } = new();

        /// <summary>
        /// Gets the list of property names that should be skipped entirely during merge.
        /// <para>获取合并期间应完全跳过的属性名称列表。</para>
        /// </summary>
        /// <value>A list of property names to skip.
        /// <para>要跳过的属性名称列表。</para></value>
        public List<string> SkipProperties { get; } = new();

        /// <summary>
        /// Gets the default merge options with <see cref="MergeStrategy.Overwrite"/> behavior.
        /// <para>获取使用<see cref="MergeStrategy.Overwrite"/>行为的默认合并选项。</para>
        /// </summary>
        /// <value>The default merge options.
        /// <para>默认合并选项。</para></value>
        public static MergeOptions Default { get; } = new MergeOptions();

        /// <summary>
        /// Gets merge options that preserve all existing values, only adding properties that don't exist.
        /// <para>获取保留所有现有值的合并选项，仅添加不存在的属性。</para>
        /// </summary>
        /// <value>Merge options with <see cref="MergeStrategy.PreserveExisting"/> for both properties and nodes.
        /// <para>属性和节点均使用<see cref="MergeStrategy.PreserveExisting"/>的合并选项。</para></value>
        public static MergeOptions PreserveAll { get; } = new MergeOptions
        {
            PropertyStrategy = MergeStrategy.PreserveExisting,
            NodeStrategy = MergeStrategy.PreserveExisting
        };

        /// <summary>
        /// Gets merge options that fail on any conflict, throwing an exception if a property or node already exists.
        /// <para>获取在任何冲突时失败的合并选项，如果属性或节点已存在则抛出异常。</para>
        /// </summary>
        /// <value>Merge options with <see cref="MergeStrategy.FailOnConflict"/> for both properties and nodes.
        /// <para>属性和节点均使用<see cref="MergeStrategy.FailOnConflict"/>的合并选项。</para></value>
        public static MergeOptions Strict { get; } = new MergeOptions
        {
            PropertyStrategy = MergeStrategy.FailOnConflict,
            NodeStrategy = MergeStrategy.FailOnConflict
        };
    }

    /// <summary>
    /// Represents the resolution of a merge conflict that occurred during overlay application.
    /// <para>表示叠加应用期间发生的合并冲突的解决结果。</para>
    /// </summary>
    public sealed class MergeConflictResolution
    {
        /// <summary>
        /// Gets the name of the conflicting property.
        /// <para>获取冲突属性的名称。</para>
        /// </summary>
        /// <value>The property name.
        /// <para>属性名称。</para></value>
        public string PropertyName { get; }

        /// <summary>
        /// Gets the path of the node where the conflict occurred.
        /// <para>获取发生冲突的节点路径。</para>
        /// </summary>
        /// <value>The node path.
        /// <para>节点路径。</para></value>
        public string NodePath { get; }

        /// <summary>
        /// Gets the existing value in the target, or null if the property did not exist.
        /// <para>获取目标中的现有值，如果属性不存在则为null。</para>
        /// </summary>
        /// <value>The existing value bytes.
        /// <para>现有值字节。</para></value>
        public byte[]? ExistingValue { get; }

        /// <summary>
        /// Gets the new value from the overlay source, or null if the property was skipped.
        /// <para>获取来自叠加源的新值，如果属性被跳过则为null。</para>
        /// </summary>
        /// <value>The new value bytes.
        /// <para>新值字节。</para></value>
        public byte[]? NewValue { get; }

        /// <summary>
        /// Gets the merge strategy that was applied to resolve this conflict.
        /// <para>获取用于解决此冲突的合并策略。</para>
        /// </summary>
        /// <value>The applied merge strategy.
        /// <para>应用的合并策略。</para></value>
        public MergeStrategy AppliedStrategy { get; }

        /// <summary>
        /// Gets a value indicating whether the conflict was resolved successfully.
        /// <para>获取一个值，指示冲突是否已成功解决。</para>
        /// </summary>
        /// <value>true if the conflict was resolved; false if it resulted in an exception or was skipped.
        /// <para>如果冲突已解决则为true；如果导致异常或被跳过则为false。</para></value>
        public bool WasResolved { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="MergeConflictResolution"/> class.
        /// <para>初始化<see cref="MergeConflictResolution"/>类的新实例。</para>
        /// </summary>
        /// <param name="propertyName">The conflicting property name.<para>冲突属性名称。</para></param>
        /// <param name="nodePath">The path of the node.<para>节点路径。</para></param>
        /// <param name="existingValue">The existing value, or null.<para>现有值，或null。</para></param>
        /// <param name="newValue">The new value from overlay, or null.<para>来自叠加的新值，或null。</para></param>
        /// <param name="appliedStrategy">The strategy that was applied.<para>应用的策略。</para></param>
        /// <param name="wasResolved">Whether the conflict was resolved.<para>冲突是否已解决。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="propertyName"/> or <paramref name="nodePath"/> is null.
        /// <para><paramref name="propertyName"/>或<paramref name="nodePath"/>为null。</para></exception>
        public MergeConflictResolution(
            string propertyName,
            string nodePath,
            byte[]? existingValue,
            byte[]? newValue,
            MergeStrategy appliedStrategy,
            bool wasResolved)
        {
            PropertyName = propertyName ?? throw new ArgumentNullException(nameof(propertyName));
            NodePath = nodePath ?? throw new ArgumentNullException(nameof(nodePath));
            ExistingValue = existingValue;
            NewValue = newValue;
            AppliedStrategy = appliedStrategy;
            WasResolved = wasResolved;
        }

        /// <summary>
        /// Returns a string representation of the merge conflict resolution.
        /// <para>返回合并冲突解决的字符串表示。</para>
        /// </summary>
        /// <returns>A string describing the resolution.<para>描述解决结果的字符串。</para></returns>
        public override string ToString()
        {
            var status = WasResolved ? "resolved" : "unresolved";
            return $"[{AppliedStrategy}] {NodePath}:{PropertyName} ({status})";
        }
    }

    /// <summary>
    /// Provides configurable merge operations for Device Tree nodes and overlays.
    /// Supports multiple merge strategies for resolving conflicts between source and target nodes.
    /// <para>提供设备树节点和叠加层的可配置合并操作。支持多种合并策略来解决源节点和目标节点之间的冲突。</para>
    /// </summary>
    public static class ConfigurableNodeMerger
    {
        /// <summary>
        /// Merges the source node into the target node using the specified merge options.
        /// <para>使用指定的合并选项将源节点合并到目标节点。</para>
        /// </summary>
        /// <param name="source">The source node to merge from.<para>要合并的源节点。</para></param>
        /// <param name="target">The target node to merge into.<para>要合并到的目标节点。</para></param>
        /// <param name="options">The merge options controlling conflict resolution behavior.<para>控制冲突解决行为的合并选项。</para></param>
        /// <returns>A list of <see cref="MergeConflictResolution"/> entries describing how each conflict was handled.
        /// <para>描述每个冲突处理方式的<see cref="MergeConflictResolution"/>条目列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/>, <paramref name="target"/>, or <paramref name="options"/> is null.
        /// <para><paramref name="source"/>、<paramref name="target"/>或<paramref name="options"/>为null。</para></exception>
        /// <exception cref="OverlayException">A conflict occurs when <see cref="MergeStrategy.FailOnConflict"/> is specified.
        /// <para>当指定<see cref="MergeStrategy.FailOnConflict"/>时发生冲突。</para></exception>
        /// <example>
        /// <code>
        /// var options = new MergeOptions { PropertyStrategy = MergeStrategy.PreserveExisting };
        /// var resolutions = ConfigurableNodeMerger.MergeNodes(sourceNode, targetNode, options);
        /// foreach (var r in resolutions)
        /// {
        ///     Console.WriteLine($"{r.NodePath}:{r.PropertyName} - {r.AppliedStrategy}");
        /// }
        /// </code>
        /// </example>
        public static List<MergeConflictResolution> MergeNodes(
            DeviceTreeNode source,
            DeviceTreeNode target,
            MergeOptions options)
        {
            if (source is null) throw new ArgumentNullException(nameof(source));
            if (target is null) throw new ArgumentNullException(nameof(target));
            if (options is null) throw new ArgumentNullException(nameof(options));

            var resolutions = new List<MergeConflictResolution>();
            MergeNodesInternal(source, target, options, resolutions);
            return resolutions;
        }

        /// <summary>
        /// Applies an overlay to a base Device Tree using the specified merge options.
        /// <para>使用指定的合并选项将叠加层应用到基础设备树。</para>
        /// </summary>
        /// <param name="baseTree">The base Device Tree to modify.<para>要修改的基础设备树。</para></param>
        /// <param name="overlay">The overlay Device Tree to apply.<para>要应用的叠加层设备树。</para></param>
        /// <param name="options">The merge options controlling conflict resolution behavior.<para>控制冲突解决行为的合并选项。</para></param>
        /// <returns>A list of <see cref="MergeConflictResolution"/> entries describing how each conflict was handled.
        /// <para>描述每个冲突处理方式的<see cref="MergeConflictResolution"/>条目列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="baseTree"/>, <paramref name="overlay"/>, or <paramref name="options"/> is null.
        /// <para><paramref name="baseTree"/>、<paramref name="overlay"/>或<paramref name="options"/>为null。</para></exception>
        /// <exception cref="OverlayException">A conflict occurs when <see cref="MergeStrategy.FailOnConflict"/> is specified.
        /// <para>当指定<see cref="MergeStrategy.FailOnConflict"/>时发生冲突。</para></exception>
        /// <example>
        /// <code>
        /// var options = MergeOptions.Strict;
        /// var resolutions = ConfigurableNodeMerger.ApplyOverlay(baseTree, overlayTree, options);
        /// Console.WriteLine($"Conflicts: {resolutions.Count}");
        /// </code>
        /// </example>
        public static List<MergeConflictResolution> ApplyOverlay(
            DeviceTree baseTree,
            DeviceTree overlay,
            MergeOptions options)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));
            if (options is null) throw new ArgumentNullException(nameof(options));

            var resolutions = new List<MergeConflictResolution>();

            if (options.MergeMemoryReservations)
            {
                MergeMemoryReservations(baseTree, overlay);
            }

            foreach (var fragment in overlay.Root.Children.Where(c =>
                c.Name == "fragment" || c.FullName.StartsWith("fragment@") || c.FullName.StartsWith("fragment_")))
            {
                var overlayNode = fragment.FindChild("__overlay__");
                if (overlayNode is null)
                    continue;

                DeviceTreeNode? targetNode = null;

                var targetProp = fragment.Property("target");
                if (targetProp is not null)
                {
                    var targetPhandle = targetProp.AsUInt32();
                    targetNode = baseTree.FindNodeByPhandle(targetPhandle);
                }

                if (targetNode is null)
                {
                    var targetPathProp = fragment.Property("target-path");
                    if (targetPathProp is not null)
                    {
                        var path = targetPathProp.AsString();
                        targetNode = baseTree.FindNode(path);
                    }
                }

                if (targetNode is null)
                    throw new OverlayException($"Cannot resolve target for fragment '{fragment.Name}'");

                MergeNodesInternal(overlayNode, targetNode, options, resolutions);
            }

            var directOverlay = overlay.Root.FindChild("__overlay__");
            if (directOverlay is not null)
            {
                MergeNodesInternal(directOverlay, baseTree.Root, options, resolutions);
            }

            foreach (var child in overlay.Root.Children)
            {
                if (child.Name.StartsWith("fragment@") || child.Name.StartsWith("fragment_") ||
                    child.Name == "fragment" || child.Name == "__overlay__" ||
                    child.Name == "__fixups__" || child.Name == "__local_fixups__" ||
                    child.Name == "__symbols__")
                    continue;

                var existing = baseTree.Root.FindChild(child.Name) ?? baseTree.Root.FindChildByFullName(child.FullName);
                if (existing is not null)
                {
                    MergeNodesInternal(child, existing, options, resolutions);
                }
                else
                {
                    var cloned = CloneNode(child, baseTree.Root);
                    baseTree.Root.AddChild(cloned);
                }
            }

            if (options.MergeSymbols)
            {
                MergeSymbols(baseTree, overlay, options, resolutions);
            }

            return resolutions;
        }

        private static void MergeNodesInternal(
            DeviceTreeNode source,
            DeviceTreeNode target,
            MergeOptions options,
            List<MergeConflictResolution> resolutions)
        {
            if (options.PreserveLabels)
            {
                foreach (var label in source.Labels)
                {
                    if (!target.HasLabel(label))
                        target.AddLabel(label);
                }
            }

            if (options.PreserveComments && source.PrecedingComment != null && target.PrecedingComment == null)
            {
                target.PrecedingComment = source.PrecedingComment;
            }

            foreach (var prop in source.Properties)
            {
                if (options.SkipProperties.Contains(prop.Name))
                    continue;

                var existing = target.Property(prop.Name);

                if (existing is null)
                {
                    target.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
                    resolutions.Add(new MergeConflictResolution(
                        prop.Name,
                        target.Path,
                        null,
                        prop.AsBytes(),
                        options.PropertyStrategy,
                        true));
                    continue;
                }

                if (options.PreserveProperties.Contains(prop.Name))
                {
                    resolutions.Add(new MergeConflictResolution(
                        prop.Name,
                        target.Path,
                        existing.AsBytes(),
                        prop.AsBytes(),
                        options.PropertyStrategy,
                        true));
                    continue;
                }

                if (ValuesEqual(existing.Value, prop.Value))
                {
                    resolutions.Add(new MergeConflictResolution(
                        prop.Name,
                        target.Path,
                        existing.AsBytes(),
                        prop.AsBytes(),
                        options.PropertyStrategy,
                        true));
                    continue;
                }

                var resolution = ResolvePropertyConflict(target, existing, prop, options);
                resolutions.Add(resolution);
            }

            foreach (var sourceChild in source.Children)
            {
                var targetChild = target.FindChildByFullName(sourceChild.FullName) ?? target.FindChild(sourceChild.Name);
                if (targetChild is not null)
                {
                    MergeNodesInternal(sourceChild, targetChild, options, resolutions);
                }
                else
                {
                    switch (options.NodeStrategy)
                    {
                        case MergeStrategy.FailOnConflict:
                            throw new OverlayException(
                                $"Node '{sourceChild.FullName}' already exists at '{target.Path}' and FailOnConflict strategy is specified");

                        case MergeStrategy.PreserveExisting:
                            resolutions.Add(new MergeConflictResolution(
                                sourceChild.FullName,
                                target.Path,
                                null,
                                null,
                                options.NodeStrategy,
                                true));
                            break;

                        default:
                            var cloned = CloneNode(sourceChild, target);
                            target.AddChild(cloned);
                            break;
                    }
                }
            }
        }

        private static MergeConflictResolution ResolvePropertyConflict(
            DeviceTreeNode targetNode,
            DeviceTreeProperty existingProp,
            DeviceTreeProperty newProp,
            MergeOptions options)
        {
            var existingValue = existingProp.AsBytes();
            var newValue = newProp.AsBytes();

            switch (options.PropertyStrategy)
            {
                case MergeStrategy.Overwrite:
                    existingProp.SetValue(newValue);
                    return new MergeConflictResolution(
                        newProp.Name,
                        targetNode.Path,
                        existingValue,
                        newValue,
                        MergeStrategy.Overwrite,
                        true);

                case MergeStrategy.PreserveExisting:
                    return new MergeConflictResolution(
                        newProp.Name,
                        targetNode.Path,
                        existingValue,
                        newValue,
                        MergeStrategy.PreserveExisting,
                        true);

                case MergeStrategy.MergeStringLists:
                    return ResolveStringListMerge(targetNode, existingProp, newProp, existingValue, newValue);

                case MergeStrategy.AppendCells:
                    return ResolveAppendCells(targetNode, existingProp, newProp, existingValue, newValue);

                case MergeStrategy.FailOnConflict:
                    throw new OverlayException(
                        $"Property '{newProp.Name}' at '{targetNode.Path}' already exists with a different value and FailOnConflict strategy is specified");

                default:
                    existingProp.SetValue(newValue);
                    return new MergeConflictResolution(
                        newProp.Name,
                        targetNode.Path,
                        existingValue,
                        newValue,
                        MergeStrategy.Overwrite,
                        true);
            }
        }

        private static MergeConflictResolution ResolveStringListMerge(
            DeviceTreeNode targetNode,
            DeviceTreeProperty existingProp,
            DeviceTreeProperty newProp,
            byte[] existingValue,
            byte[] newValue)
        {
            if (IsStringListProperty(newProp.Name) && IsStringListProperty(existingProp.Name))
            {
                try
                {
                    var existingStrings = existingProp.AsStringList().ToList();
                    var newStrings = newProp.AsStringList().ToList();
                    var merged = existingStrings.Union(newStrings, StringComparer.Ordinal).ToList();

                    var mergedBytes = EncodeStringList(merged);
                    existingProp.SetValue(mergedBytes);

                    return new MergeConflictResolution(
                        newProp.Name,
                        targetNode.Path,
                        existingValue,
                        newValue,
                        MergeStrategy.MergeStringLists,
                        true);
                }
                catch
                {
                    existingProp.SetValue(newValue);
                    return new MergeConflictResolution(
                        newProp.Name,
                        targetNode.Path,
                        existingValue,
                        newValue,
                        MergeStrategy.Overwrite,
                        true);
                }
            }

            existingProp.SetValue(newValue);
            return new MergeConflictResolution(
                newProp.Name,
                targetNode.Path,
                existingValue,
                newValue,
                MergeStrategy.Overwrite,
                true);
        }

        private static MergeConflictResolution ResolveAppendCells(
            DeviceTreeNode targetNode,
            DeviceTreeProperty existingProp,
            DeviceTreeProperty newProp,
            byte[] existingValue,
            byte[] newValue)
        {
            if (IsCellProperty(existingValue) && IsCellProperty(newValue))
            {
                var appended = new byte[existingValue.Length + newValue.Length];
                Array.Copy(existingValue, 0, appended, 0, existingValue.Length);
                Array.Copy(newValue, 0, appended, existingValue.Length, newValue.Length);
                existingProp.SetValue(appended);

                return new MergeConflictResolution(
                    newProp.Name,
                    targetNode.Path,
                    existingValue,
                    newValue,
                    MergeStrategy.AppendCells,
                    true);
            }

            existingProp.SetValue(newValue);
            return new MergeConflictResolution(
                newProp.Name,
                targetNode.Path,
                existingValue,
                newValue,
                MergeStrategy.Overwrite,
                true);
        }

        private static bool IsStringListProperty(string propertyName)
        {
            return propertyName.EndsWith("-names", StringComparison.Ordinal) ||
                   propertyName == "compatible" ||
                   propertyName == "status" ||
                   propertyName == "device_type" ||
                   propertyName == "model";
        }

        private static bool IsCellProperty(byte[] value)
        {
            return value.Length > 0 && value.Length % 4 == 0;
        }

        private static byte[] EncodeStringList(List<string> strings)
        {
            if (strings.Count == 0)
                return Array.Empty<byte>();

            var totalLength = strings.Sum(s => Encoding.UTF8.GetByteCount(s) + 1);
            var result = new byte[totalLength];
            int offset = 0;

            foreach (var s in strings)
            {
                var bytes = Encoding.UTF8.GetBytes(s);
                Array.Copy(bytes, 0, result, offset, bytes.Length);
                offset += bytes.Length;
                result[offset++] = 0;
            }

            return result;
        }

        private static bool ValuesEqual(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
        {
            if (a.Length != b.Length)
                return false;

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                    return false;
            }

            return true;
        }

        private static DeviceTreeNode CloneNode(DeviceTreeNode source, DeviceTreeNode? parent)
        {
            var clone = new DeviceTreeNode(source.Name, source.UnitAddress)
            {
                Parent = parent,
                Phandle = source.Phandle
            };

            foreach (var prop in source.Properties)
                clone.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));

            foreach (var label in source.Labels)
                clone.AddLabel(label);

            if (source.PrecedingComment != null)
                clone.PrecedingComment = source.PrecedingComment;

            foreach (var child in source.Children)
                clone.AddChild(CloneNode(child, clone));

            return clone;
        }

        private static void MergeMemoryReservations(
            DeviceTree baseTree,
            DeviceTree overlay)
        {
            foreach (var reservation in overlay.MemoryReservations)
            {
                bool overlaps = baseTree.MemoryReservations.Any(r =>
                    RangesOverlap(r.Address, r.Size, reservation.Address, reservation.Size));

                if (!overlaps)
                    baseTree.MemoryReservations.Add(reservation);
            }
        }

        private static bool RangesOverlap(ulong start1, ulong size1, ulong start2, ulong size2)
        {
            var end1 = start1 + size1;
            var end2 = start2 + size2;
            return start1 < end2 && start2 < end1;
        }

        private static void MergeSymbols(
            DeviceTree baseTree,
            DeviceTree overlay,
            MergeOptions options,
            List<MergeConflictResolution> resolutions)
        {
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
                if (existing is not null)
                {
                    var resolution = ResolvePropertyConflict(baseSymbols, existing, prop, options);
                    resolutions.Add(resolution);
                }
                else
                {
                    baseSymbols.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
                }
            }
        }
    }
}
