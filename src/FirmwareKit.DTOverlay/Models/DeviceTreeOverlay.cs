using FirmwareKit.DT.Models;

namespace FirmwareKit.DTOverlay.Models
{
    /// <summary>
    /// Provides methods for applying Device Tree Overlays (DTBO) to base Device Trees.
    /// <para>提供将设备树叠加层（DTBO）应用到基础设备树的方法。</para>
    /// </summary>
    public static class DeviceTreeOverlay
    {
        /// <summary>
        /// Applies a Device Tree Overlay to a base Device Tree.
        /// <para>将设备树叠加层应用到基础设备树。</para>
        /// </summary>
        /// <param name="baseTree">The base Device Tree to modify.<para>要修改的基础设备树。</para></param>
        /// <param name="overlay">The overlay Device Tree to apply.<para>要应用的叠加层设备树。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="baseTree"/> or <paramref name="overlay"/> is null.</exception>
        /// <exception cref="DeviceTreeException">The overlay cannot be applied (e.g., unresolved target).</exception>
        public static void Apply(DeviceTree baseTree, DeviceTree overlay)
        {
            Apply(baseTree, overlay, null);
        }

        /// <summary>
        /// Applies a Device Tree Overlay to a base Device Tree, tracking modifications for potential rollback.
        /// <para>将设备树叠加层应用到基础设备树，跟踪修改以便可能的回滚。</para>
        /// </summary>
        /// <param name="baseTree">The base Device Tree to modify.</param>
        /// <param name="overlay">The overlay Device Tree to apply.</param>
        /// <param name="modifications">
        /// Optional list to receive modification records for revert support.
        /// <para>可选列表，用于接收修改记录以支持回滚。</para>
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="baseTree"/> or <paramref name="overlay"/> is null.</exception>
        /// <exception cref="DeviceTreeException">The overlay cannot be applied (e.g., unresolved target).</exception>
        public static void Apply(DeviceTree baseTree, DeviceTree overlay, List<OverlayModification>? modifications)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));

            var maxPhandle = FindMaxPhandle(baseTree);
            var phandleMap = new Dictionary<uint, uint>();

            var basePhandles = CollectPhandles(baseTree);

            RelocateLocalPhandles(overlay.Root, maxPhandle, phandleMap);

            DetectPhandleCollisions(basePhandles, phandleMap);

            ApplyLocalFixups(overlay, phandleMap);

            ApplyExternalFixups(baseTree, overlay, phandleMap);

            foreach (var fragment in overlay.Root.Children.Where(c => c.Name == "fragment" || c.FullName.StartsWith("fragment@") || c.FullName.StartsWith("fragment_")))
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
                    throw new DeviceTreeException($"Cannot resolve target for fragment '{fragment.Name}'");

                MergeNode(targetNode, overlayNode, modifications);
            }

            var directOverlay = overlay.Root.FindChild("__overlay__");
            if (directOverlay is not null)
            {
                MergeNode(baseTree.Root, directOverlay, modifications);
            }

            foreach (var child in overlay.Root.Children)
            {
                if (child.Name.StartsWith("fragment@") || child.Name.StartsWith("fragment_") ||
                    child.Name == "__overlay__" || child.Name == "__fixups__" ||
                    child.Name == "__local_fixups__" || child.Name == "__symbols__")
                    continue;

                var existing = baseTree.Root.FindChild(child.Name) ?? baseTree.Root.FindChildByFullName(child.FullName);
                if (existing is not null)
                {
                    MergeNode(existing, child, modifications);
                }
                else
                {
                    var cloned = CloneNode(child, baseTree.Root);
                    baseTree.Root.AddChild(cloned);
                    modifications?.Add(new OverlayModification
                    {
                        Type = OverlayModificationType.NodeAdded,
                        NodePath = cloned.Path,
                        ParentPath = baseTree.Root.Path
                    });
                }
            }

            MergeSymbols(baseTree, overlay);

            baseTree.InvalidateCaches();
        }

        private static uint FindMaxPhandle(DeviceTree tree)
        {
            uint max = 0;
            foreach (var node in tree.AllNodes)
            {
                if (node.Phandle.HasValue && node.Phandle.Value > max)
                    max = node.Phandle.Value;
            }
            return max;
        }

        private static HashSet<uint> CollectPhandles(DeviceTree tree)
        {
            var phandles = new HashSet<uint>();
            foreach (var node in tree.AllNodes)
            {
                if (node.Phandle.HasValue && node.Phandle.Value > 0)
                    phandles.Add(node.Phandle.Value);
            }
            return phandles;
        }

        private static void DetectPhandleCollisions(HashSet<uint> basePhandles, Dictionary<uint, uint> phandleMap)
        {
            var collisions = new List<string>();

            foreach (var kvp in phandleMap)
            {
                if (basePhandles.Contains(kvp.Value))
                {
                    collisions.Add($"overlay phandle 0x{kvp.Key:X8} would be relocated to 0x{kvp.Value:X8}, which already exists in the base tree");
                }
            }

            if (collisions.Count > 0)
            {
                throw new OverlayException($"Phandle collision detected after relocation: {string.Join("; ", collisions)}");
            }
        }

        private static void RelocateLocalPhandles(DeviceTreeNode node, uint basePhandle, Dictionary<uint, uint> phandleMap)
        {
            var phandleProp = node.Property("phandle") ?? node.Property("linux,phandle");
            if (phandleProp is not null)
            {
                var oldPhandle = phandleProp.AsUInt32();
                if (oldPhandle > 0)
                {
                    var newPhandle = basePhandle + oldPhandle;
                    phandleMap[oldPhandle] = newPhandle;

                    phandleProp.SetCells(newPhandle);
                    node.Phandle = newPhandle;
                }
            }

            foreach (var child in node.Children.ToList())
                RelocateLocalPhandles(child, basePhandle, phandleMap);
        }

        private static void ApplyLocalFixups(DeviceTree overlay, Dictionary<uint, uint> phandleMap)
        {
            var localFixups = overlay.Root.FindChild("__local_fixups__");
            if (localFixups is null)
                return;

            ApplyLocalFixupsRecursive(overlay.Root, localFixups, phandleMap);
        }

        private static void ApplyLocalFixupsRecursive(DeviceTreeNode overlayRoot, DeviceTreeNode fixupNode, Dictionary<uint, uint> phandleMap)
        {
            var localFixupsPath = overlayRoot.FindChild("__local_fixups__")?.Path ?? "/__local_fixups__";

            foreach (var prop in fixupNode.Properties)
            {
                var targetPath = fixupNode.Path;
                if (targetPath.StartsWith(localFixupsPath))
                    targetPath = targetPath.Substring(localFixupsPath.Length);
                if (string.IsNullOrEmpty(targetPath))
                    targetPath = "/";
                if (!targetPath.StartsWith("/"))
                    targetPath = "/" + targetPath;

                var targetNode = targetPath == "/" ? overlayRoot : overlayRoot.FindNode(targetPath);
                if (targetNode is null) continue;

                var targetProp = targetNode.Property(prop.Name);
                if (targetProp is null) continue;

                var data = targetProp.AsBytes();
                foreach (var offset in GetOffsetsFromProperty(prop))
                {
                    if (offset >= 0 && offset + 4 <= data.Length)
                    {
                        var oldPhandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                        if (phandleMap.TryGetValue(oldPhandle, out var newPhandle))
                        {
                            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(offset), newPhandle);
                        }
                    }
                }

                targetProp.SetValue(data);
            }

            foreach (var child in fixupNode.Children)
            {
                ApplyLocalFixupsRecursive(overlayRoot, child, phandleMap);
            }
        }

        private static IEnumerable<int> GetOffsetsFromProperty(DeviceTreeProperty prop)
        {
            var data = prop.AsBytes();
            for (int i = 0; i < data.Length; i += 4)
            {
                if (i + 4 <= data.Length)
                {
                    var offset = (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                    yield return offset;
                }
            }
        }

        private static void ApplyExternalFixups(DeviceTree baseTree, DeviceTree overlay, Dictionary<uint, uint> phandleMap)
        {
            var fixups = overlay.Root.FindChild("__fixups__");
            if (fixups is null)
                return;

            var symbols = baseTree.Root.FindChild("__symbols__");
            if (symbols is null)
                return;

            foreach (var fixupProp in fixups.Properties)
            {
                var label = fixupProp.Name;
                var symbolProp = symbols.Property(label);
                if (symbolProp is null)
                    throw new DeviceTreeException($"Cannot resolve label '{label}' in base tree __symbols__");

                var targetPath = symbolProp.AsString();
                var targetNode = baseTree.FindNode(targetPath);
                if (targetNode is null)
                    throw new DeviceTreeException($"Cannot find node at path '{targetPath}' for label '{label}'");

                var targetPhandle = targetNode.Phandle ?? 0;
                if (targetPhandle == 0)
                {
                    targetPhandle = FindMaxPhandle(baseTree) + 1;
                    targetNode.Phandle = targetPhandle;
                    targetNode.SetPropertyCells("phandle", targetPhandle);
                }

                var fixupValue = fixupProp.AsString();
                ApplyFixupEntries(overlay, fixupValue, targetPhandle);
            }
        }

        private static void ApplyFixupEntries(DeviceTree overlay, string fixupValue, uint phandle)
        {
            var fixupEntries = fixupValue.Split('|');

            foreach (var entry in fixupEntries)
            {
                var parts = entry.Split(':');
                if (parts.Length < 3) continue;

                var path = parts[0].Trim();
                var propName = parts[1].Trim();

                for (int i = 2; i < parts.Length; i++)
                {
                    var offsets = parts[i].Split(',');
                    var node = overlay.FindNode(path);
                    if (node is null) continue;

                    var prop = node.Property(propName);
                    if (prop is null) continue;

                    var data = prop.AsBytes();
                    foreach (var offsetStr in offsets)
                    {
                        if (int.TryParse(offsetStr.Trim(), out var offset) && offset >= 0 && offset + 4 <= data.Length)
                        {
                            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(offset), phandle);
                        }
                    }

                    prop.SetValue(data);
                }
            }
        }

        private static void MergeNode(DeviceTreeNode target, DeviceTreeNode source, List<OverlayModification>? modifications)
        {
            foreach (var prop in source.Properties)
            {
                var existing = target.Property(prop.Name);
                if (existing is not null)
                {
                    var originalValue = existing.AsBytes();
                    existing.SetValue(prop.AsBytes());
                    modifications?.Add(new OverlayModification
                    {
                        Type = OverlayModificationType.PropertyModified,
                        NodePath = target.Path,
                        PropertyName = prop.Name,
                        OriginalValue = originalValue,
                        NewValue = prop.AsBytes()
                    });
                }
                else
                {
                    target.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
                    modifications?.Add(new OverlayModification
                    {
                        Type = OverlayModificationType.PropertyAdded,
                        NodePath = target.Path,
                        PropertyName = prop.Name,
                        NewValue = prop.AsBytes()
                    });
                }
            }

            foreach (var sourceChild in source.Children)
            {
                var targetChild = target.FindChildByFullName(sourceChild.FullName) ?? target.FindChild(sourceChild.Name);
                if (targetChild is not null)
                {
                    MergeNode(targetChild, sourceChild, modifications);
                }
                else
                {
                    var cloned = CloneNode(sourceChild, target);
                    target.AddChild(cloned);
                    modifications?.Add(new OverlayModification
                    {
                        Type = OverlayModificationType.NodeAdded,
                        NodePath = cloned.Path,
                        ParentPath = target.Path
                    });
                }
            }

            ApplyDeleteDirectives(target, source, modifications);
        }

        /// <summary>
        /// Processes delete directive properties from the overlay source node and applies them to the target node.
        /// <para>处理来自叠加层源节点的删除指令属性，并将其应用到目标节点。</para>
        /// </summary>
        /// <param name="target">The target node in the base tree to apply deletions on.<para>基础树中要应用删除操作的目标节点。</para></param>
        /// <param name="source">The overlay source node containing delete directives.<para>包含删除指令的叠加层源节点。</para></param>
        /// <param name="modifications">Optional list to receive modification records for revert support.<para>可选列表，用于接收修改记录以支持回滚。</para></param>
        /// <remarks>
        /// This method recognizes two special directive properties:
        /// <list type="bullet">
        /// <item><c>__delete_properties__</c> — A string list property specifying property names to delete from the target node.</item>
        /// <item><c>__delete_children__</c> — A string list property specifying child node names to delete from the target node.</item>
        /// </list>
        /// <para>此方法识别两个特殊指令属性：</para>
        /// <para><c>__delete_properties__</c> — 一个字符串列表属性，指定要从目标节点中删除的属性名称。</para>
        /// <para><c>__delete_children__</c> — 一个字符串列表属性，指定要从目标节点中删除的子节点名称。</para>
        /// </remarks>
        private static void ApplyDeleteDirectives(DeviceTreeNode target, DeviceTreeNode source, List<OverlayModification>? modifications)
        {
            var deletePropsDirective = source.Property("__delete_properties__");
            if (deletePropsDirective is not null)
            {
                foreach (var propName in deletePropsDirective.AsStringList())
                {
                    if (string.IsNullOrEmpty(propName))
                        continue;

                    var existingProp = target.Property(propName);
                    if (existingProp is not null)
                    {
                        var originalValue = existingProp.AsBytes();
                        target.RemoveProperty(propName);
                        modifications?.Add(new OverlayModification
                        {
                            Type = OverlayModificationType.PropertyRemoved,
                            NodePath = target.Path,
                            PropertyName = propName,
                            OriginalValue = originalValue
                        });
                    }
                }
            }

            var deleteChildrenDirective = source.Property("__delete_children__");
            if (deleteChildrenDirective is not null)
            {
                foreach (var childName in deleteChildrenDirective.AsStringList())
                {
                    if (string.IsNullOrEmpty(childName))
                        continue;

                    var childToRemove = target.FindChildByFullName(childName) ?? target.FindChild(childName);
                    if (childToRemove is not null)
                    {
                        var removedSnapshot = CloneNode(childToRemove, null);
                        target.RemoveChild(childToRemove);
                        modifications?.Add(new OverlayModification
                        {
                            Type = OverlayModificationType.NodeRemoved,
                            NodePath = childToRemove.Path,
                            ParentPath = target.Path,
                            RemovedNode = removedSnapshot
                        });
                    }
                }
            }
        }

        internal static DeviceTreeNode CloneNode(DeviceTreeNode source, DeviceTreeNode? parent)
        {
            var clone = new DeviceTreeNode(source.Name, source.UnitAddress)
            {
                Parent = parent,
                Phandle = source.Phandle
            };

            foreach (var prop in source.Properties)
                clone.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));

            foreach (var child in source.Children)
                clone.AddChild(CloneNode(child, clone));

            return clone;
        }

        private static void MergeSymbols(DeviceTree baseTree, DeviceTree overlay)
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
                    existing.SetValue(prop.AsBytes());
                }
                else
                {
                    baseSymbols.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
                }
            }
        }
    }

    /// <summary>
    /// Represents the type of modification made during overlay application.
    /// <para>表示叠加层应用期间所做修改的类型。</para>
    /// </summary>
    public enum OverlayModificationType
    {
        /// <summary>A property was added to a node.<para>向节点添加了属性。</para></summary>
        PropertyAdded,
        /// <summary>An existing property was modified.<para>修改了现有属性。</para></summary>
        PropertyModified,
        /// <summary>A new node was added.<para>添加了新节点。</para></summary>
        NodeAdded,
        /// <summary>An existing property was removed from a node.<para>从节点中移除了现有属性。</para></summary>
        PropertyRemoved,
        /// <summary>An existing child node was removed from its parent.<para>从父节点中移除了现有子节点。</para></summary>
        NodeRemoved
    }

    /// <summary>
    /// Records a modification made to a Device Tree during overlay application for potential rollback.
    /// <para>记录叠加层应用期间对设备树所做的修改，以便可能的回滚。</para>
    /// </summary>
    public class OverlayModification
    {
        /// <summary>
        /// Gets or sets the type of modification.
        /// <para>获取或设置修改类型。</para>
        /// </summary>
        public OverlayModificationType Type { get; set; }

        /// <summary>
        /// Gets or sets the path of the affected node.
        /// <para>获取或设置受影响节点的路径。</para>
        /// </summary>
        public string NodePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the affected property (for property modifications).
        /// <para>获取或设置受影响属性的名称（用于属性修改）。</para>
        /// </summary>
        public string? PropertyName { get; set; }

        /// <summary>
        /// Gets or sets the original value before modification.
        /// <para>获取或设置修改前的原始值。</para>
        /// </summary>
        public byte[]? OriginalValue { get; set; }

        /// <summary>
        /// Gets or sets the new value after modification.
        /// <para>获取或设置修改后的新值。</para>
        /// </summary>
        public byte[]? NewValue { get; set; }

        /// <summary>
        /// Gets or sets the parent path (for node additions and removals).
        /// <para>获取或设置父节点路径（用于节点添加和移除）。</para>
        /// </summary>
        public string? ParentPath { get; set; }

        /// <summary>
        /// Gets or sets the removed node snapshot (for node removal rollback).
        /// <para>获取或设置被移除节点的快照（用于节点移除回滚）。</para>
        /// </summary>
        public DeviceTreeNode? RemovedNode { get; set; }
    }

    /// <summary>
    /// Provides rollback functionality for overlay modifications.
    /// <para>提供叠加层修改的回滚功能。</para>
    /// </summary>
    public static class OverlayRollback
    {
        /// <summary>
        /// Rolls back a list of overlay modifications in reverse order, restoring the Device Tree to its previous state.
        /// <para>按逆序回滚叠加层修改列表，将设备树恢复到先前状态。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to roll back.<para>要回滚的设备树。</para></param>
        /// <param name="modifications">The modification records to reverse.<para>要反转的修改记录。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> or <paramref name="modifications"/> is null.</exception>
        /// <exception cref="DeviceTreeException">A node or property required for rollback cannot be found.</exception>
        public static void Rollback(DeviceTree tree, List<OverlayModification> modifications)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            if (modifications is null) throw new ArgumentNullException(nameof(modifications));

            for (int i = modifications.Count - 1; i >= 0; i--)
            {
                var mod = modifications[i];

                switch (mod.Type)
                {
                    case OverlayModificationType.PropertyAdded:
                        {
                            var node = tree.FindNode(mod.NodePath);
                            if (node is not null && mod.PropertyName is not null)
                                node.RemoveProperty(mod.PropertyName);
                            break;
                        }

                    case OverlayModificationType.PropertyModified:
                        {
                            var node = tree.FindNode(mod.NodePath);
                            if (node is not null && mod.PropertyName is not null && mod.OriginalValue is not null)
                            {
                                var prop = node.Property(mod.PropertyName);
                                if (prop is not null)
                                    prop.SetValue(mod.OriginalValue);
                            }
                            break;
                        }

                    case OverlayModificationType.NodeAdded:
                        {
                            var parentPath = mod.ParentPath ?? "/";
                            var parent = tree.FindNode(parentPath) ?? tree.Root;
                            var node = tree.FindNode(mod.NodePath);
                            if (node is not null)
                                parent.RemoveChild(node);
                            break;
                        }

                    case OverlayModificationType.PropertyRemoved:
                        {
                            var node = tree.FindNode(mod.NodePath);
                            if (node is not null && mod.PropertyName is not null && mod.OriginalValue is not null)
                            {
                                node.AddProperty(new DeviceTreeProperty(mod.PropertyName, mod.OriginalValue));
                            }
                            break;
                        }

                    case OverlayModificationType.NodeRemoved:
                        {
                            var parentPath = mod.ParentPath ?? "/";
                            var parent = tree.FindNode(parentPath) ?? tree.Root;
                            if (mod.RemovedNode is not null)
                            {
                                var restored = DeviceTreeOverlay.CloneNode(mod.RemovedNode, parent);
                                parent.AddChild(restored);
                            }
                            break;
                        }
                }
            }

            tree.InvalidateCaches();
        }
    }

}
