using FirmwareKit.DT.Models;
using System.Text;

namespace FirmwareKit.DT.Query
{
    /// <summary>
    /// Provides methods for generating Device Tree overlays and diffs from two Device Tree instances.
    /// <para>提供从两个设备树实例生成设备树叠加层和差异的方法。</para>
    /// </summary>
    public static class DeviceTreePatchGenerator
    {
        /// <summary>
        /// Generates a detailed diff between two Device Trees.
        /// <para>生成两个设备树之间的详细差异。</para>
        /// </summary>
        /// <param name="baseTree">The base Device Tree.<para>基础设备树。</para></param>
        /// <param name="modifiedTree">The modified Device Tree.<para>修改后的设备树。</para></param>
        /// <returns>A <see cref="DeviceTreeDiffResult"/> containing all detected differences.<para>包含所有检测到的差异的<see cref="DeviceTreeDiffResult"/>。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="baseTree"/> or <paramref name="modifiedTree"/> is null.<para><paramref name="baseTree"/>或<paramref name="modifiedTree"/>为null。</para></exception>
        public static DeviceTreeDiffResult GenerateDiff(DeviceTree baseTree, DeviceTree modifiedTree)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            if (modifiedTree is null) throw new ArgumentNullException(nameof(modifiedTree));

            var result = new DeviceTreeDiffResult();
            CompareNodes(baseTree.Root, modifiedTree.Root, result);
            return result;
        }

        /// <summary>
        /// Generates a Device Tree overlay that, when applied to the base tree, produces the modified tree.
        /// <para>生成一个设备树叠加层，当应用到基础树时，会产生修改后的树。</para>
        /// </summary>
        /// <param name="baseTree">The base Device Tree.<para>基础设备树。</para></param>
        /// <param name="modifiedTree">The modified Device Tree.<para>修改后的设备树。</para></param>
        /// <returns>A <see cref="DeviceTree"/> representing the overlay.<para>表示叠加层的<see cref="DeviceTree"/>。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="baseTree"/> or <paramref name="modifiedTree"/> is null.<para><paramref name="baseTree"/>或<paramref name="modifiedTree"/>为null。</para></exception>
        public static DeviceTree GenerateOverlay(DeviceTree baseTree, DeviceTree modifiedTree)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            if (modifiedTree is null) throw new ArgumentNullException(nameof(modifiedTree));

            var diff = GenerateDiff(baseTree, modifiedTree);
            var overlay = DeviceTree.Create();
            int fragmentIndex = 0;

            var modifiedPaths = diff.ModifiedProperties
                .Select(p => p.NodePath)
                .Concat(diff.AddedProperties.Select(p => p.NodePath))
                .Concat(diff.RemovedProperties.Select(p => p.NodePath))
                .Distinct()
                .OrderBy(p => p);

            foreach (var nodePath in modifiedPaths)
            {
                var modifiedNode = modifiedTree.FindNode(nodePath);
                if (modifiedNode is null)
                    continue;

                var fragment = new DeviceTreeNode($"fragment@{fragmentIndex}");
                fragment.AddProperty(new DeviceTreeProperty("target-path", Encoding.UTF8.GetBytes(nodePath + "\0")));

                var overlayContent = new DeviceTreeNode("__overlay__");
                var propsForNode = diff.ModifiedProperties.Where(p => p.NodePath == nodePath)
                    .Concat(diff.AddedProperties.Where(p => p.NodePath == nodePath))
                    .ToList();

                foreach (var propDiff in propsForNode)
                {
                    if (propDiff.NewProperty != null)
                        overlayContent.AddProperty(new DeviceTreeProperty(propDiff.PropertyName, propDiff.NewProperty.AsBytes()));
                }

                var removedPropsForNode = diff.RemovedProperties.Where(p => p.NodePath == nodePath).ToList();
                if (removedPropsForNode.Count > 0)
                {
                    var deleteNames = removedPropsForNode.Select(p => p.PropertyName).Where(n => n != null).ToList();
                    if (deleteNames.Count > 0)
                    {
                        var sb = new StringBuilder();
                        foreach (var name in deleteNames)
                            sb.Append(name).Append('\0');
                        overlayContent.AddProperty(new DeviceTreeProperty("__delete_properties__", Encoding.UTF8.GetBytes(sb.ToString())));
                    }
                }

                if (overlayContent.Properties.Count > 0 || overlayContent.Children.Count > 0)
                {
                    fragment.AddChild(overlayContent);
                    overlay.Root.AddChild(fragment);
                    fragmentIndex++;
                }
            }

            foreach (var addedNode in diff.AddedNodes)
            {
                var modifiedNode = modifiedTree.FindNode(addedNode.Path);
                if (modifiedNode is null)
                    continue;

                var parentPath = GetParentPath(addedNode.Path);
                var fragment = new DeviceTreeNode($"fragment@{fragmentIndex}");
                fragment.AddProperty(new DeviceTreeProperty("target-path", Encoding.UTF8.GetBytes(parentPath + "\0")));

                var overlayContent = new DeviceTreeNode("__overlay__");
                var clonedNode = CloneNodeForOverlay(modifiedNode);
                overlayContent.AddChild(clonedNode);

                fragment.AddChild(overlayContent);
                overlay.Root.AddChild(fragment);
                fragmentIndex++;
            }

            foreach (var removedNode in diff.RemovedNodes)
            {
                var parentPath = GetParentPath(removedNode.Path);
                var parentNode = baseTree.FindNode(parentPath);
                if (parentNode is null)
                    continue;

                var fragment = new DeviceTreeNode($"fragment@{fragmentIndex}");
                fragment.AddProperty(new DeviceTreeProperty("target-path", Encoding.UTF8.GetBytes(parentPath + "\0")));

                var overlayContent = new DeviceTreeNode("__overlay__");
                var nodeName = GetNodeNameFromPath(removedNode.Path);
                var sb = new StringBuilder();
                sb.Append(nodeName).Append('\0');
                overlayContent.AddProperty(new DeviceTreeProperty("__delete_children__", Encoding.UTF8.GetBytes(sb.ToString())));

                fragment.AddChild(overlayContent);
                overlay.Root.AddChild(fragment);
                fragmentIndex++;
            }

            return overlay;
        }

        private static void CompareNodes(DeviceTreeNode baseNode, DeviceTreeNode modNode, DeviceTreeDiffResult result)
        {
            var baseProps = baseNode.Properties.ToDictionary(p => p.Name, p => p);
            var modProps = modNode.Properties.ToDictionary(p => p.Name, p => p);

            foreach (var kvp in baseProps)
            {
                if (!modProps.TryGetValue(kvp.Key, out var modProp))
                {
                    result.RemovedProperties.Add(new PropertyDiff(baseNode.Path, kvp.Key, kvp.Value, null));
                }
                else if (!ByteArrayEquals(kvp.Value.AsBytes(), modProp.AsBytes()))
                {
                    result.ModifiedProperties.Add(new PropertyDiff(baseNode.Path, kvp.Key, kvp.Value, modProp));
                }
            }

            foreach (var kvp in modProps)
            {
                if (!baseProps.ContainsKey(kvp.Key))
                {
                    result.AddedProperties.Add(new PropertyDiff(baseNode.Path, kvp.Key, null, kvp.Value));
                }
            }

            var baseChildren = baseNode.Children.ToDictionary(c => c.FullName, c => c);
            var modChildren = modNode.Children.ToDictionary(c => c.FullName, c => c);

            foreach (var kvp in baseChildren)
            {
                if (!modChildren.TryGetValue(kvp.Key, out var modChild))
                {
                    CollectRemovedNodes(kvp.Value, result);
                }
                else
                {
                    CompareNodes(kvp.Value, modChild, result);
                }
            }

            foreach (var kvp in modChildren)
            {
                if (!baseChildren.ContainsKey(kvp.Key))
                {
                    CollectAddedNodes(kvp.Value, result);
                }
            }
        }

        private static void CollectRemovedNodes(DeviceTreeNode node, DeviceTreeDiffResult result)
        {
            result.RemovedNodes.Add(new NodeDiff(node.Path, node));
            foreach (var child in node.Children)
                CollectRemovedNodes(child, result);
        }

        private static void CollectAddedNodes(DeviceTreeNode node, DeviceTreeDiffResult result)
        {
            result.AddedNodes.Add(new NodeDiff(node.Path, node));
            foreach (var child in node.Children)
                CollectAddedNodes(child, result);
        }

        private static DeviceTreeNode CloneNodeForOverlay(DeviceTreeNode source)
        {
            var clone = new DeviceTreeNode(source.Name, source.UnitAddress);
            foreach (var prop in source.Properties)
                clone.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
            foreach (var child in source.Children)
                clone.AddChild(CloneNodeForOverlay(child));
            return clone;
        }

        private static string GetParentPath(string path)
        {
            if (string.IsNullOrEmpty(path) || path == "/")
                return "/";

            var lastSlash = path.LastIndexOf('/');
            if (lastSlash <= 0)
                return "/";

            return path.Substring(0, lastSlash);
        }

        private static string GetNodeNameFromPath(string path)
        {
            if (string.IsNullOrEmpty(path) || path == "/")
                return string.Empty;

            var lastSlash = path.LastIndexOf('/');
            if (lastSlash < 0)
                return path;

            return path.Substring(lastSlash + 1);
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
    /// Represents the result of comparing two Device Trees, containing all detected differences.
    /// <para>表示比较两个设备树的结果，包含所有检测到的差异。</para>
    /// </summary>
    public class DeviceTreeDiffResult
    {
        /// <summary>
        /// Gets the list of nodes that were added.
        /// <para>获取被添加的节点列表。</para>
        /// </summary>
        public List<NodeDiff> AddedNodes { get; } = new List<NodeDiff>();
        /// <summary>
        /// Gets the list of nodes that were removed.
        /// <para>获取被移除的节点列表。</para>
        /// </summary>
        public List<NodeDiff> RemovedNodes { get; } = new List<NodeDiff>();
        /// <summary>
        /// Gets the list of properties that were added.
        /// <para>获取被添加的属性列表。</para>
        /// </summary>
        public List<PropertyDiff> AddedProperties { get; } = new List<PropertyDiff>();
        /// <summary>
        /// Gets the list of properties that were removed.
        /// <para>获取被移除的属性列表。</para>
        /// </summary>
        public List<PropertyDiff> RemovedProperties { get; } = new List<PropertyDiff>();
        /// <summary>
        /// Gets the list of properties that were modified.
        /// <para>获取被修改的属性列表。</para>
        /// </summary>
        public List<PropertyDiff> ModifiedProperties { get; } = new List<PropertyDiff>();

        /// <summary>
        /// Gets a value indicating whether any differences were found.
        /// <para>获取一个值，指示是否发现了差异。</para>
        /// </summary>
        public bool HasDifferences => AddedNodes.Count > 0 || RemovedNodes.Count > 0 ||
            AddedProperties.Count > 0 || RemovedProperties.Count > 0 || ModifiedProperties.Count > 0;

        /// <summary>
        /// Returns a string representation of the diff result.
        /// <para>返回差异结果的字符串表示。</para>
        /// </summary>
        public override string ToString()
        {
            return $"Added: {AddedNodes.Count} nodes, {AddedProperties.Count} props; " +
                   $"Removed: {RemovedNodes.Count} nodes, {RemovedProperties.Count} props; " +
                   $"Modified: {ModifiedProperties.Count} props";
        }
    }

    /// <summary>
    /// Represents a node-level difference between two Device Trees.
    /// <para>表示两个设备树之间的节点级差异。</para>
    /// </summary>
    public class NodeDiff
    {
        /// <summary>
        /// Gets the path of the node.
        /// <para>获取节点的路径。</para>
        /// </summary>
        public string Path { get; }
        /// <summary>
        /// Gets the node instance.
        /// <para>获取节点实例。</para>
        /// </summary>
        public DeviceTreeNode Node { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="NodeDiff"/> class.
        /// <para>初始化<see cref="NodeDiff"/>类的新实例。</para>
        /// </summary>
        /// <param name="path">The node path.<para>节点路径。</para></param>
        /// <param name="node">The node instance.<para>节点实例。</para></param>
        public NodeDiff(string path, DeviceTreeNode node)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Node = node ?? throw new ArgumentNullException(nameof(node));
        }
    }

    /// <summary>
    /// Represents a property-level difference between two Device Trees.
    /// <para>表示两个设备树之间的属性级差异。</para>
    /// </summary>
    public class PropertyDiff
    {
        /// <summary>
        /// Gets the path of the node containing the property.
        /// <para>获取包含该属性的节点路径。</para>
        /// </summary>
        public string NodePath { get; }
        /// <summary>
        /// Gets the name of the property.
        /// <para>获取属性的名称。</para>
        /// </summary>
        public string PropertyName { get; }
        /// <summary>
        /// Gets the old property value, or null if the property was added.
        /// <para>获取旧的属性值，如果属性是新增的则为null。</para>
        /// </summary>
        public DeviceTreeProperty? OldProperty { get; }
        /// <summary>
        /// Gets the new property value, or null if the property was removed.
        /// <para>获取新的属性值，如果属性被移除则为null。</para>
        /// </summary>
        public DeviceTreeProperty? NewProperty { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyDiff"/> class.
        /// <para>初始化<see cref="PropertyDiff"/>类的新实例。</para>
        /// </summary>
        /// <param name="nodePath">The node path.<para>节点路径。</para></param>
        /// <param name="propertyName">The property name.<para>属性名称。</para></param>
        /// <param name="oldProperty">The old property value.<para>旧的属性值。</para></param>
        /// <param name="newProperty">The new property value.<para>新的属性值。</para></param>
        public PropertyDiff(string nodePath, string propertyName, DeviceTreeProperty? oldProperty, DeviceTreeProperty? newProperty)
        {
            NodePath = nodePath ?? throw new ArgumentNullException(nameof(nodePath));
            PropertyName = propertyName ?? throw new ArgumentNullException(nameof(propertyName));
            OldProperty = oldProperty;
            NewProperty = newProperty;
        }
    }
}
