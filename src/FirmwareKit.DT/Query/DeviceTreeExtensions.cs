using FirmwareKit.DT.Models;
using FirmwareKit.DT.Validation;
using System.Text.RegularExpressions;

namespace FirmwareKit.DT.Query
{
    /// <summary>
    /// Provides extension methods for device tree nodes and trees.
    /// <para>提供设备树节点和树的扩展方法。</para>
    /// </summary>
    public static class DeviceTreeExtensions
    {
        /// <summary>
        /// Gets all descendant nodes of the specified node.
        /// <para>获取指定节点的所有后代节点。</para>
        /// </summary>
        /// <param name="node">The node to get descendants from.<para>要获取后代的节点。</para></param>
        /// <returns>An enumerable of descendant nodes.<para>后代节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> Descendants(this DeviceTreeNode node)
        {
            foreach (var child in node.Children)
            {
                yield return child;
                foreach (var descendant in child.Descendants())
                {
                    yield return descendant;
                }
            }
        }

        /// <summary>
        /// Gets all ancestor nodes of the specified node.
        /// <para>获取指定节点的所有祖先节点。</para>
        /// </summary>
        /// <param name="node">The node to get ancestors from.<para>要获取祖先的节点。</para></param>
        /// <returns>An enumerable of ancestor nodes.<para>祖先节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> Ancestors(this DeviceTreeNode node)
        {
            var current = node.Parent;
            while (current != null)
            {
                yield return current;
                current = current.Parent;
            }
        }

        /// <summary>
        /// Gets the node itself and all its descendant nodes.
        /// <para>获取节点本身及其所有后代节点。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <returns>An enumerable containing the node and its descendants.<para>包含节点及其后代的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> SelfAndDescendants(this DeviceTreeNode node)
        {
            yield return node;
            foreach (var descendant in node.Descendants())
            {
                yield return descendant;
            }
        }

        /// <summary>
        /// Gets the node itself and all its ancestor nodes.
        /// <para>获取节点本身及其所有祖先节点。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <returns>An enumerable containing the node and its ancestors.<para>包含节点及其祖先的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> SelfAndAncestors(this DeviceTreeNode node)
        {
            yield return node;
            foreach (var ancestor in node.Ancestors())
            {
                yield return ancestor;
            }
        }

        /// <summary>
        /// Gets properties whose names start with the specified prefix.
        /// <para>获取名称以指定前缀开头的属性。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <param name="prefix">The property name prefix.<para>属性名称前缀。</para></param>
        /// <returns>An enumerable of matching properties.<para>匹配属性的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeProperty> PropertiesWithPrefix(this DeviceTreeNode node, string prefix)
        {
            return node.Properties.Where(p => p.Name.StartsWith(prefix));
        }

        /// <summary>
        /// Gets all nodes (including self and descendants) that have a property with the specified name.
        /// <para>获取所有具有指定名称属性的节点（包括自身和后代）。</para>
        /// </summary>
        /// <param name="node">The root node.<para>根节点。</para></param>
        /// <param name="propertyName">The property name.<para>属性名称。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> NodesWithProperty(this DeviceTreeNode node, string propertyName)
        {
            return node.SelfAndDescendants().Where(n => n.Properties.Any(p => p.Name == propertyName));
        }

        /// <summary>
        /// Gets all nodes (including self and descendants) that have a matching compatible value.
        /// <para>获取所有具有匹配compatible值的节点（包括自身和后代）。</para>
        /// </summary>
        /// <param name="node">The root node.<para>根节点。</para></param>
        /// <param name="compatibleValue">The compatible string to match.<para>要匹配的compatible字符串。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> NodesWithCompatible(this DeviceTreeNode node, string compatibleValue)
        {
            return node.SelfAndDescendants().Where(n =>
            {
                var compatible = n.Property("compatible");
                return compatible != null && compatible.AsStringList().Contains(compatibleValue);
            });
        }

        /// <summary>
        /// Gets all nodes (including self and descendants) with the specified phandle value.
        /// <para>获取所有具有指定phandle值的节点（包括自身和后代）。</para>
        /// </summary>
        /// <param name="node">The root node.<para>根节点。</para></param>
        /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> NodesWithPhandle(this DeviceTreeNode node, uint phandle)
        {
            return node.SelfAndDescendants().Where(n => n.Phandle == phandle);
        }

        /// <summary>
        /// Gets memory reservations within the specified address range.
        /// <para>获取指定地址范围内的内存保留。</para>
        /// </summary>
        /// <param name="tree">The device tree.<para>设备树。</para></param>
        /// <param name="start">The start address.<para>起始地址。</para></param>
        /// <param name="end">The end address.<para>结束地址。</para></param>
        /// <returns>An enumerable of matching memory reservations.<para>匹配内存保留的可枚举集合。</para></returns>
        public static IEnumerable<MemoryReservation> ReservationsInRange(this DeviceTree tree, ulong start, ulong end)
        {
            return tree.MemoryReservations.Where(r =>
                r.Address >= start && r.Address + r.Size <= end);
        }

        /// <summary>
        /// Finds the common ancestor of two nodes.
        /// <para>查找两个节点的共同祖先。</para>
        /// </summary>
        /// <param name="node1">The first node.<para>第一个节点。</para></param>
        /// <param name="node2">The second node.<para>第二个节点。</para></param>
        /// <returns>The common ancestor, or null if none exists.<para>共同祖先，如果不存在则为null。</para></returns>
        public static DeviceTreeNode? FindCommonAncestor(this DeviceTreeNode node1, DeviceTreeNode node2)
        {
            var ancestors1 = new HashSet<DeviceTreeNode>(node1.SelfAndAncestors());
            foreach (var ancestor in node2.SelfAndAncestors())
            {
                if (ancestors1.Contains(ancestor))
                    return ancestor;
            }
            return null;
        }

        /// <summary>
        /// Gets the depth of the node in the tree (distance from root).
        /// <para>获取节点在树中的深度（距根的距离）。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <returns>The depth of the node.<para>节点的深度。</para></returns>
        public static int GetDepth(this DeviceTreeNode node)
        {
            int depth = 0;
            var current = node.Parent;
            while (current != null)
            {
                depth++;
                current = current.Parent;
            }
            return depth;
        }

        /// <summary>
        /// Gets the sibling nodes of the specified node.
        /// <para>获取指定节点的兄弟节点。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <returns>An enumerable of sibling nodes.<para>兄弟节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> GetSiblings(this DeviceTreeNode node)
        {
            if (node.Parent == null)
                return Enumerable.Empty<DeviceTreeNode>();

            return node.Parent.Children.Where(c => c != node);
        }

        /// <summary>
        /// Determines whether this node is an ancestor of the specified descendant.
        /// <para>确定此节点是否为指定后代的祖先。</para>
        /// </summary>
        /// <param name="ancestor">The potential ancestor node.<para>潜在的祖先节点。</para></param>
        /// <param name="descendant">The potential descendant node.<para>潜在的后代节点。</para></param>
        /// <returns>true if this node is an ancestor; otherwise, false.<para>如果此节点是祖先则返回true；否则返回false。</para></returns>
        public static bool IsAncestorOf(this DeviceTreeNode ancestor, DeviceTreeNode descendant)
        {
            var current = descendant.Parent;
            while (current != null)
            {
                if (current == ancestor)
                    return true;
                current = current.Parent;
            }
            return false;
        }

        /// <summary>
        /// Determines whether this node is a descendant of the specified ancestor.
        /// <para>确定此节点是否为指定祖先的后代。</para>
        /// </summary>
        /// <param name="descendant">The potential descendant node.<para>潜在的后代节点。</para></param>
        /// <param name="ancestor">The potential ancestor node.<para>潜在的祖先节点。</para></param>
        /// <returns>true if this node is a descendant; otherwise, false.<para>如果此节点是后代则返回true；否则返回false。</para></returns>
        public static bool IsDescendantOf(this DeviceTreeNode descendant, DeviceTreeNode ancestor)
        {
            return ancestor.IsAncestorOf(descendant);
        }

        /// <summary>
        /// Extracts a subtree starting at the specified path.
        /// <para>提取从指定路径开始的子树。</para>
        /// </summary>
        /// <param name="tree">The device tree.<para>设备树。</para></param>
        /// <param name="path">The path to the root of the subtree.<para>子树根的路径。</para></param>
        /// <returns>A new DeviceTree rooted at the specified path.<para>以指定路径为根的新设备树。</para></returns>
        /// <exception cref="NodeNotFoundException">Thrown when the node at the specified path is not found.<para>当指定路径的节点未找到时抛出。</para></exception>
        public static DeviceTree ExtractSubtree(this DeviceTree tree, string path)
        {
            var node = tree.FindNode(path);
            if (node == null)
                throw new NodeNotFoundException(path);

            var clonedNode = CloneNodeWithChildren(node);
            clonedNode.Parent = null;

            var subtree = new DeviceTree(clonedNode);
            subtree.BootCpuId = tree.BootCpuId;
            subtree.Version = tree.Version;

            return subtree;
        }

        private static DeviceTreeNode CloneNodeWithChildren(DeviceTreeNode source)
        {
            var cloned = new DeviceTreeNode(source.Name, source.UnitAddress)
            {
                Phandle = source.Phandle
            };

            foreach (var prop in source.Properties)
            {
                cloned.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
            }

            foreach (var child in source.Children)
            {
                cloned.AddChild(CloneNodeWithChildren(child));
            }

            return cloned;
        }

        /// <summary>
        /// Performs a topological sort of nodes starting from the root.
        /// <para>从根节点开始对节点执行拓扑排序。</para>
        /// </summary>
        /// <param name="root">The root node.<para>根节点。</para></param>
        /// <returns>An enumerable of nodes in topological order.<para>按拓扑顺序排列的节点可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> TopologicalSort(this DeviceTreeNode root)
        {
            var result = new List<DeviceTreeNode>();
            var visited = new HashSet<DeviceTreeNode>();

            void Visit(DeviceTreeNode node)
            {
                if (!visited.Add(node))
                    return;

                foreach (var child in node.Children)
                {
                    Visit(child);
                }

                result.Add(node);
            }

            Visit(root);
            result.Reverse();
            return result;
        }

        /// <summary>
        /// Gets all nodes with their full paths.
        /// <para>获取所有节点及其完整路径。</para>
        /// </summary>
        /// <param name="root">The root node.<para>根节点。</para></param>
        /// <returns>An enumerable of node and path tuples.<para>节点和路径元组的可枚举集合。</para></returns>
        public static IEnumerable<(DeviceTreeNode Node, string Path)> NodesWithPaths(this DeviceTreeNode root)
        {
            return root.SelfAndDescendants().Select(n => (n, n.FullName));
        }

        #region Streaming Query Extensions

        /// <summary>
        /// Filters nodes that have a property with the specified name.
        /// <para>过滤具有指定名称属性的节点。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="propertyName">The property name to check.<para>要检查的属性名称。</para></param>
        /// <returns>An enumerable of nodes that have the specified property.<para>具有指定属性的节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> WherePropertyExists(this IEnumerable<DeviceTreeNode> nodes, string propertyName)
        {
            return nodes.Where(n => n.Properties.Any(p => p.Name == propertyName));
        }

        /// <summary>
        /// Filters nodes where a property has the specified string value.
        /// <para>过滤属性具有指定字符串值的节点。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="propertyName">The property name.<para>属性名称。</para></param>
        /// <param name="expectedValue">The expected string value.<para>预期的字符串值。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> WherePropertyValue(this IEnumerable<DeviceTreeNode> nodes, string propertyName, string expectedValue)
        {
            return nodes.Where(n =>
            {
                var prop = n.Property(propertyName);
                return prop != null && prop.AsString() == expectedValue;
            });
        }

        /// <summary>
        /// Filters nodes where a property value contains the specified substring.
        /// <para>过滤属性值包含指定子字符串的节点。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="propertyName">The property name.<para>属性名称。</para></param>
        /// <param name="substring">The substring to search for.<para>要搜索的子字符串。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> WherePropertyContains(this IEnumerable<DeviceTreeNode> nodes, string propertyName, string substring)
        {
            return nodes.Where(n =>
            {
                var prop = n.Property(propertyName);
                return prop != null && prop.AsString()?.Contains(substring) == true;
            });
        }

        /// <summary>
        /// Filters nodes by compatible string value.
        /// <para>按compatible字符串值过滤节点。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="compatibleValue">The compatible string to match.<para>要匹配的compatible字符串。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> WhereCompatible(this IEnumerable<DeviceTreeNode> nodes, string compatibleValue)
        {
            return nodes.Where(n =>
            {
                var compatible = n.Property("compatible");
                return compatible != null && compatible.AsStringList().Contains(compatibleValue);
            });
        }

        /// <summary>
        /// Filters nodes by phandle value.
        /// <para>按phandle值过滤节点。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="phandle">The phandle value to match.<para>要匹配的phandle值。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> WherePhandle(this IEnumerable<DeviceTreeNode> nodes, uint phandle)
        {
            return nodes.Where(n => n.Phandle == phandle);
        }

        /// <summary>
        /// Filters nodes by depth range.
        /// <para>按深度范围过滤节点。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="minDepth">The minimum depth (inclusive).<para>最小深度（包含）。</para></param>
        /// <param name="maxDepth">The maximum depth (inclusive).<para>最大深度（包含）。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> WhereDepth(this IEnumerable<DeviceTreeNode> nodes, int minDepth, int maxDepth = int.MaxValue)
        {
            return nodes.Where(n =>
            {
                var depth = n.GetDepth();
                return depth >= minDepth && depth <= maxDepth;
            });
        }

        /// <summary>
        /// Filters nodes that have at least one child.
        /// <para>过滤至少有一个子节点的节点。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>An enumerable of nodes with children.<para>有子节点的节点可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> WhereHasChildren(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Where(n => n.Children.Any());
        }

        /// <summary>
        /// Filters nodes that have no children (leaf nodes).
        /// <para>过滤没有子节点的节点（叶节点）。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>An enumerable of leaf nodes.<para>叶节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> WhereLeaf(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Where(n => !n.Children.Any());
        }

        #endregion

        #region Projection Extensions

        /// <summary>
        /// Projects the names of the nodes.
        /// <para>投影节点的名称。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>An enumerable of node names.<para>节点名称的可枚举集合。</para></returns>
        public static IEnumerable<string> SelectNames(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Select(n => n.Name);
        }

        /// <summary>
        /// Projects the paths of the nodes.
        /// <para>投影节点的路径。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>An enumerable of node paths.<para>节点路径的可枚举集合。</para></returns>
        public static IEnumerable<string> SelectPaths(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Select(n => n.Path);
        }

        /// <summary>
        /// Projects the phandle values of the nodes.
        /// <para>投影节点的phandle值。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>An enumerable of phandle values.<para>phandle值的可枚举集合。</para></returns>
        public static IEnumerable<uint?> SelectPhandles(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Select(n => n.Phandle);
        }

        /// <summary>
        /// Projects the properties of each node.
        /// <para>投影每个节点的属性。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>An enumerable of property collections.<para>属性集合的可枚举集合。</para></returns>
        public static IEnumerable<IEnumerable<DeviceTreeProperty>> SelectProperties(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Select(n => n.Properties);
        }

        /// <summary>
        /// Projects the properties of each node as a dictionary.
        /// <para>将每个节点的属性投影为字典。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>An enumerable of property dictionaries.<para>属性字典的可枚举集合。</para></returns>
        public static IEnumerable<Dictionary<string, string>> SelectPropertyDictionary(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Select(n =>
                n.Properties.ToDictionary(p => p.Name, p => p.AsString() ?? string.Empty)
            );
        }

        #endregion

        #region Aggregation Extensions

        /// <summary>
        /// Counts the total number of properties across all nodes.
        /// <para>计算所有节点的属性总数。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>The total property count.<para>属性总数。</para></returns>
        public static int CountProperties(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Sum(n => n.Properties.Count);
        }

        /// <summary>
        /// Counts the total number of children across all nodes.
        /// <para>计算所有节点的子节点总数。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>The total child count.<para>子节点总数。</para></returns>
        public static int CountChildren(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Sum(n => n.Children.Count);
        }

        /// <summary>
        /// Gets the maximum phandle value from a collection of nodes.
        /// <para>从节点集合中获取最大phandle值。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>The maximum phandle value, or null if no nodes have phandles.<para>最大phandle值，如果没有节点有phandle则为null。</para></returns>
        public static uint? MaxPhandle(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Select(n => n.Phandle).Where(p => p.HasValue).Max();
        }

        /// <summary>
        /// Gets the minimum phandle value from a collection of nodes.
        /// <para>从节点集合中获取最小phandle值。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>The minimum phandle value, or null if no nodes have phandles.<para>最小phandle值，如果没有节点有phandle则为null。</para></returns>
        public static uint? MinPhandle(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Select(n => n.Phandle).Where(p => p.HasValue).Min();
        }

        /// <summary>
        /// Gets the maximum depth from a collection of nodes.
        /// <para>从节点集合中获取最大深度。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>The maximum depth value.<para>最大深度值。</para></returns>
        public static int MaxDepth(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Max(n => n.GetDepth());
        }

        /// <summary>
        /// Determines whether all nodes in the collection have the specified property.
        /// <para>确定集合中的所有节点是否都具有指定属性。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="propertyName">The property name to check.<para>要检查的属性名称。</para></param>
        /// <returns>true if all nodes have the property; otherwise, false.<para>如果所有节点都有该属性则返回true；否则返回false。</para></returns>
        public static bool AllHaveProperty(this IEnumerable<DeviceTreeNode> nodes, string propertyName)
        {
            return nodes.All(n => n.Property(propertyName) != null);
        }

        /// <summary>
        /// Determines whether any node in the collection has the specified property.
        /// <para>确定集合中是否有任何节点具有指定属性。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="propertyName">The property name to check.<para>要检查的属性名称。</para></param>
        /// <returns>true if any node has the property; otherwise, false.<para>如果有任何节点有该属性则返回true；否则返回false。</para></returns>
        public static bool AnyHasProperty(this IEnumerable<DeviceTreeNode> nodes, string propertyName)
        {
            return nodes.Any(n => n.Property(propertyName) != null);
        }

        #endregion

        #region Batch Extensions

        /// <summary>
        /// Performs the specified action on each element of the collection.
        /// <para>对集合中的每个元素执行指定操作。</para>
        /// </summary>
        /// <typeparam name="T">The type of elements in the collection.<para>集合中元素的类型。</para></typeparam>
        /// <param name="source">The source collection.<para>源集合。</para></param>
        /// <param name="action">The action to perform on each element.<para>对每个元素执行的操作。</para></param>
        public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
        {
            foreach (var item in source)
            {
                action(item);
            }
        }

        /// <summary>
        /// Performs the specified action on each node in the collection.
        /// <para>对集合中的每个节点执行指定操作。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="action">The action to perform on each node.<para>对每个节点执行的操作。</para></param>
        public static void ForEachNode(this IEnumerable<DeviceTreeNode> nodes, Action<DeviceTreeNode> action)
        {
            foreach (var node in nodes)
            {
                action(node);
            }
        }

        /// <summary>
        /// Performs the specified action on each property of each node in the collection.
        /// <para>对集合中每个节点的每个属性执行指定操作。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <param name="action">The action to perform on each property.<para>对每个属性执行的操作。</para></param>
        public static void ForEachProperty(this IEnumerable<DeviceTreeNode> nodes, Action<DeviceTreeProperty> action)
        {
            foreach (var node in nodes)
            {
                foreach (var prop in node.Properties)
                {
                    action(prop);
                }
            }
        }

        #endregion

        #region Validation Extensions

        /// <summary>
        /// Determines whether the device tree is valid.
        /// <para>确定设备树是否有效。</para>
        /// </summary>
        /// <param name="tree">The device tree to validate.<para>要验证的设备树。</para></param>
        /// <returns>true if the tree is valid; otherwise, false.<para>如果树有效则返回true；否则返回false。</para></returns>
        public static bool IsValidTree(this DeviceTree tree)
        {
            try
            {
                var result = DeviceTreeValidator.Validate(tree);
                return result.IsValid;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Determines whether the device tree has duplicate phandle values.
        /// <para>确定设备树是否具有重复的phandle值。</para>
        /// </summary>
        /// <param name="tree">The device tree to check.<para>要检查的设备树。</para></param>
        /// <returns>true if duplicate phandles exist; otherwise, false.<para>如果存在重复phandle则返回true；否则返回false。</para></returns>
        public static bool HasDuplicatePhandles(this DeviceTree tree)
        {
            var phandles = new HashSet<uint>();
            foreach (var node in tree.AllNodes)
            {
                if (node.Phandle.HasValue)
                {
                    if (!phandles.Add(node.Phandle.Value))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Determines whether the device tree has orphan phandle references.
        /// <para>确定设备树是否具有孤立的phandle引用。</para>
        /// </summary>
        /// <param name="tree">The device tree to check.<para>要检查的设备树。</para></param>
        /// <returns>true if orphan references exist; otherwise, false.<para>如果存在孤立引用则返回true；否则返回false。</para></returns>
        public static bool HasOrphanReferences(this DeviceTree tree)
        {
            foreach (var node in tree.AllNodes)
            {
                foreach (var prop in node.Properties)
                {
                    if (prop.Name == "phandle" || prop.Name == "linux,phandle")
                        continue;

                    var data = prop.AsBytes();
                    for (int i = 0; i + 4 <= data.Length; i += 4)
                    {
                        var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                        if (phandle > 0 && tree.FindNodeByPhandle(phandle) == null)
                            return true;
                    }
                }
            }
            return false;
        }

        #endregion

        #region Search Extensions

        /// <summary>
        /// Searches for nodes by name pattern.
        /// <para>按名称模式搜索节点。</para>
        /// </summary>
        /// <param name="root">The root node to search from.<para>要搜索的根节点。</para></param>
        /// <param name="pattern">The name pattern to search for.<para>要搜索的名称模式。</para></param>
        /// <param name="caseSensitive">Whether the search is case-sensitive.<para>搜索是否区分大小写。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> SearchByName(this DeviceTreeNode root, string pattern, bool caseSensitive = false)
        {
            var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            return root.SelfAndDescendants().Where(n => n.Name.IndexOf(pattern, comparison) >= 0);
        }

        /// <summary>
        /// Searches for nodes by name using a regular expression pattern.
        /// <para>使用正则表达式模式按名称搜索节点。</para>
        /// </summary>
        /// <param name="root">The root node to search from.<para>要搜索的根节点。</para></param>
        /// <param name="regexPattern">The regular expression pattern.<para>正则表达式模式。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> SearchByNameRegex(this DeviceTreeNode root, string regexPattern)
        {
            var regex = new Regex(regexPattern);
            return root.SelfAndDescendants().Where(n => regex.IsMatch(n.Name));
        }

        /// <summary>
        /// Searches for nodes by property value pattern.
        /// <para>按属性值模式搜索节点。</para>
        /// </summary>
        /// <param name="root">The root node to search from.<para>要搜索的根节点。</para></param>
        /// <param name="propertyName">The property name to search.<para>要搜索的属性名称。</para></param>
        /// <param name="pattern">The value pattern to search for.<para>要搜索的值模式。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public static IEnumerable<DeviceTreeNode> SearchByPropertyValue(this DeviceTreeNode root, string propertyName, string pattern)
        {
            return root.SelfAndDescendants().Where(n =>
            {
                var prop = n.Property(propertyName);
                return prop != null && prop.AsString()?.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0;
            });
        }

        #endregion

        #region Conversion Extensions

        /// <summary>
        /// Converts a collection of nodes to independent subtrees.
        /// <para>将节点集合转换为独立的子树。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>An enumerable of DeviceTree instances, one per node.<para>DeviceTree实例的可枚举集合，每个节点一个。</para></returns>
        public static IEnumerable<DeviceTree> ToSubtrees(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Select(n =>
            {
                var cloned = CloneNodeWithChildren(n);
                cloned.Parent = null;
                return new DeviceTree(cloned);
            });
        }

        /// <summary>
        /// Creates a dictionary mapping node paths to nodes.
        /// <para>创建将节点路径映射到节点的字典。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>A dictionary of path to node mappings.<para>路径到节点映射的字典。</para></returns>
        public static Dictionary<string, DeviceTreeNode> ToPathDictionary(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.ToDictionary(n => n.Path);
        }

        /// <summary>
        /// Creates a dictionary mapping phandle values to nodes.
        /// <para>创建将phandle值映射到节点的字典。</para>
        /// </summary>
        /// <param name="nodes">The collection of nodes.<para>节点集合。</para></param>
        /// <returns>A dictionary of phandle to node mappings.<para>phandle到节点映射的字典。</para></returns>
        public static Dictionary<uint, DeviceTreeNode> ToPhandleDictionary(this IEnumerable<DeviceTreeNode> nodes)
        {
            return nodes.Where(n => n.Phandle.HasValue)
                       .ToDictionary(n => n.Phandle!.Value);
        }

        #endregion

        #region libfdt-compatible Iteration APIs

        /// <summary>
        /// Returns the first child node of the specified node, or null if the node has no children.
        /// Equivalent to libfdt's fdt_first_subnode() function.
        /// <para>返回指定节点的第一个子节点，如果节点没有子节点则返回null。等效于libfdt的fdt_first_subnode()函数。</para>
        /// </summary>
        /// <param name="node">The parent node.<para>父节点。</para></param>
        /// <returns>The first child node, or null if none.<para>第一个子节点，如果没有则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static DeviceTreeNode? FirstSubnode(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            return node.Children.Count > 0 ? node.Children[0] : null;
        }

        /// <summary>
        /// Returns the next sibling node after the specified node, or null if there are no more siblings.
        /// Equivalent to libfdt's fdt_next_subnode() function.
        /// <para>返回指定节点之后的下一个兄弟节点，如果没有更多兄弟节点则返回null。等效于libfdt的fdt_next_subnode()函数。</para>
        /// </summary>
        /// <param name="node">The current node.<para>当前节点。</para></param>
        /// <returns>The next sibling node, or null if none.<para>下一个兄弟节点，如果没有则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static DeviceTreeNode? NextSubnode(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (node.Parent == null) return null;

            var siblings = node.Parent.Children;
            for (int i = 0; i < siblings.Count - 1; i++)
            {
                if (ReferenceEquals(siblings[i], node))
                    return siblings[i + 1];
            }

            return null;
        }

        /// <summary>
        /// Returns the depth of the node in the tree, where the root node has depth 0.
        /// Equivalent to libfdt's fdt_node_depth() function.
        /// <para>返回节点在树中的深度，根节点深度为0。等效于libfdt的fdt_node_depth()函数。</para>
        /// </summary>
        /// <param name="node">The node to get the depth of.<para>要获取深度的节点。</para></param>
        /// <returns>The depth of the node (root = 0).<para>节点的深度（根节点 = 0）。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static int NodeDepth(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            int depth = 0;
            var current = node.Parent;
            while (current != null)
            {
                depth++;
                current = current.Parent;
            }
            return depth;
        }

        /// <summary>
        /// Returns the parent node of the specified node.
        /// Equivalent to libfdt's fdt_parent_offset() function.
        /// <para>返回指定节点的父节点。等效于libfdt的fdt_parent_offset()函数。</para>
        /// </summary>
        /// <param name="node">The node to get the parent of.<para>要获取父节点的节点。</para></param>
        /// <returns>The parent node, or null if the node is the root.<para>父节点，如果节点是根节点则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static DeviceTreeNode? ParentOffset(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            return node.Parent;
        }

        /// <summary>
        /// Returns the first property of the specified node, or null if the node has no properties.
        /// Equivalent to libfdt's fdt_first_property_offset() function.
        /// <para>返回指定节点的第一个属性，如果节点没有属性则返回null。等效于libfdt的fdt_first_property_offset()函数。</para>
        /// </summary>
        /// <param name="node">The node to get the first property from.<para>要获取第一个属性的节点。</para></param>
        /// <returns>The first property, or null if none.<para>第一个属性，如果没有则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static DeviceTreeProperty? FirstProperty(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            return node.Properties.Count > 0 ? node.Properties[0] : null;
        }

        /// <summary>
        /// Returns the property after the specified current property in the node's property list,
        /// or null if the current property is the last one.
        /// Equivalent to libfdt's fdt_next_property_offset() function.
        /// <para>返回节点属性列表中指定当前属性之后的属性，如果当前属性是最后一个则返回null。
        /// 等效于libfdt的fdt_next_property_offset()函数。</para>
        /// </summary>
        /// <param name="node">The node containing the properties.<para>包含属性的节点。</para></param>
        /// <param name="current">The current property.<para>当前属性。</para></param>
        /// <returns>The next property after current, or null if current is the last property.<para>当前属性之后的下一个属性，如果当前属性是最后一个则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        /// <exception cref="ArgumentNullException"><paramref name="current"/> is null.<para><paramref name="current"/>为null。</para></exception>
        public static DeviceTreeProperty? NextProperty(this DeviceTreeNode node, DeviceTreeProperty current)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (current == null) throw new ArgumentNullException(nameof(current));

            var properties = node.Properties;
            for (int i = 0; i < properties.Count - 1; i++)
            {
                if (ReferenceEquals(properties[i], current))
                    return properties[i + 1];
            }

            return null;
        }

        /// <summary>
        /// Finds a subnode by name within the specified node's children.
        /// Equivalent to libfdt's fdt_subnode_offset() function.
        /// <para>在指定节点的子节点中按名称查找子节点。等效于libfdt的fdt_subnode_offset()函数。</para>
        /// </summary>
        /// <param name="node">The parent node to search within.<para>要搜索的父节点。</para></param>
        /// <param name="name">The subnode name to find.<para>要查找的子节点名称。</para></param>
        /// <returns>The found subnode, or null if not found.<para>找到的子节点，如果未找到则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para><paramref name="name"/>为null。</para></exception>
        public static DeviceTreeNode? SubnodeOffset(this DeviceTreeNode node, string name)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (name == null) throw new ArgumentNullException(nameof(name));
            return node.FindChild(name);
        }

        /// <summary>
        /// Iterates over all child nodes of the specified node.
        /// Equivalent to iterating with fdt_first_subnode()/fdt_next_subnode() in libfdt.
        /// <para>迭代指定节点的所有子节点。等效于在libfdt中使用fdt_first_subnode()/fdt_next_subnode()进行迭代。</para>
        /// </summary>
        /// <param name="node">The parent node.<para>父节点。</para></param>
        /// <returns>An enumerable of child nodes.<para>子节点的可枚举集合。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static IEnumerable<DeviceTreeNode> IterateSubnodes(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            return node.Children;
        }

        /// <summary>
        /// Iterates over all properties of the specified node.
        /// Equivalent to iterating with fdt_first_property_offset()/fdt_next_property_offset() in libfdt.
        /// <para>迭代指定节点的所有属性。等效于在libfdt中使用fdt_first_property_offset()/fdt_next_property_offset()进行迭代。</para>
        /// </summary>
        /// <param name="node">The node whose properties to iterate.<para>要迭代属性的节点。</para></param>
        /// <returns>An enumerable of properties.<para>属性的可枚举集合。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static IEnumerable<DeviceTreeProperty> IterateProperties(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            return node.Properties;
        }

        #endregion

        #region Cross-Tree Operations

        /// <summary>
        /// Copies a subtree from a source node to a target parent node in the same or different tree.
        /// The copied node is a deep clone of the source, including all properties and children.
        /// <para>将子树从源节点复制到同一或不同树中的目标父节点。复制的节点是源的深克隆，包括所有属性和子节点。</para>
        /// </summary>
        /// <param name="sourceNode">The source node to copy.<para>要复制的源节点。</para></param>
        /// <param name="targetParent">The target parent node to copy into.<para>要复制到的目标父节点。</para></param>
        /// <param name="rebasePhandles">If true, rebase phandle values to avoid conflicts in the target tree.<para>如果为true，则重定位phandle值以避免目标树中的冲突。</para></param>
        /// <returns>The newly created copy of the node.<para>新创建的节点副本。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="sourceNode"/> or <paramref name="targetParent"/> is null.<para><paramref name="sourceNode"/>或<paramref name="targetParent"/>为null。</para></exception>
        public static DeviceTreeNode CopySubtreeTo(this DeviceTreeNode sourceNode, DeviceTreeNode targetParent, bool rebasePhandles = false)
        {
            if (sourceNode == null) throw new ArgumentNullException(nameof(sourceNode));
            if (targetParent == null) throw new ArgumentNullException(nameof(targetParent));

            var cloned = sourceNode.DeepClone();
            targetParent.AddChild(cloned);

            if (rebasePhandles)
            {
                var root = targetParent;
                while (root.Parent != null)
                    root = root.Parent;

                uint maxPhandle = 0;
                foreach (var n in root.AllNodes())
                {
                    if (n.Phandle.HasValue && n.Phandle.Value > maxPhandle)
                        maxPhandle = n.Phandle.Value;
                }

                if (maxPhandle > 0)
                {
                    RebasePhandles(cloned, maxPhandle);
                }
            }

            var tree = FindTree(targetParent);
            if (tree != null)
                tree.InvalidateCaches();

            return cloned;
        }

        /// <summary>
        /// Moves a node from its current parent to a new parent in the same or different tree.
        /// <para>将节点从当前父节点移动到同一或不同树中的新父节点。</para>
        /// </summary>
        /// <param name="node">The node to move.<para>要移动的节点。</para></param>
        /// <param name="newParent">The new parent node.<para>新的父节点。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="newParent"/> is null.<para><paramref name="node"/>或<paramref name="newParent"/>为null。</para></exception>
        /// <exception cref="InvalidOperationException">The node is the root node, or the new parent is a descendant of the node.<para>节点是根节点，或新父节点是节点的后代。</para></exception>
        public static void MoveTo(this DeviceTreeNode node, DeviceTreeNode newParent)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (newParent == null) throw new ArgumentNullException(nameof(newParent));
            if (node.Parent == null) throw new InvalidOperationException("Cannot move the root node.");
            if (node.IsAncestorOf(newParent)) throw new InvalidOperationException("Cannot move a node to one of its descendants.");

            var oldParent = node.Parent;
            var oldTree = FindTree(oldParent);
            var newTree = FindTree(newParent);

            oldParent.RemoveChild(node);
            newParent.AddChild(node);

            oldTree?.InvalidateCaches();
            newTree?.InvalidateCaches();
        }

        /// <summary>
        /// Imports all properties from a source node to a target node, overwriting existing properties with the same name.
        /// <para>将源节点的所有属性导入到目标节点，覆盖同名现有属性。</para>
        /// </summary>
        /// <param name="target">The target node to import properties into.<para>要导入属性的目标节点。</para></param>
        /// <param name="source">The source node to import properties from.<para>要导入属性的源节点。</para></param>
        /// <param name="overwrite">If true, overwrite existing properties; otherwise, skip them.<para>如果为true，则覆盖现有属性；否则跳过。</para></param>
        /// <returns>The number of properties imported.<para>导入的属性数量。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="source"/> is null.<para><paramref name="target"/>或<paramref name="source"/>为null。</para></exception>
        public static int ImportPropertiesFrom(this DeviceTreeNode target, DeviceTreeNode source, bool overwrite = true)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (source == null) throw new ArgumentNullException(nameof(source));

            int count = 0;
            foreach (var prop in source.Properties)
            {
                var existing = target.Property(prop.Name);
                if (existing != null)
                {
                    if (overwrite)
                    {
                        existing.SetValue(prop.AsBytes());
                        count++;
                    }
                }
                else
                {
                    target.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Merges a source node into a target node, adding missing properties and recursively merging children.
        /// <para>将源节点合并到目标节点，添加缺失的属性并递归合并子节点。</para>
        /// </summary>
        /// <param name="target">The target node to merge into.<para>要合并到的目标节点。</para></param>
        /// <param name="source">The source node to merge from.<para>要合并的源节点。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="source"/> is null.<para><paramref name="target"/>或<paramref name="source"/>为null。</para></exception>
        public static void MergeFrom(this DeviceTreeNode target, DeviceTreeNode source)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (source == null) throw new ArgumentNullException(nameof(source));

            foreach (var prop in source.Properties)
            {
                var existing = target.Property(prop.Name);
                if (existing != null)
                    existing.SetValue(prop.AsBytes());
                else
                    target.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
            }

            foreach (var sourceChild in source.Children)
            {
                var targetChild = target.FindChildByFullName(sourceChild.FullName) ?? target.FindChild(sourceChild.Name);
                if (targetChild != null)
                    targetChild.MergeFrom(sourceChild);
                else
                    target.AddChild(sourceChild.DeepClone());
            }
        }

        private static void RebasePhandles(DeviceTreeNode node, uint offset)
        {
            var phandleProp = node.Property("phandle") ?? node.Property("linux,phandle");
            if (phandleProp != null && phandleProp.Value.Length == 4)
            {
                var currentPhandle = BinaryPrimitives.ReadUInt32BigEndian(phandleProp.Value);
                if (currentPhandle > 0)
                {
                    var newPhandle = currentPhandle + offset;
                    var newData = new byte[4];
                    BinaryPrimitives.WriteUInt32BigEndian(newData, newPhandle);
                    phandleProp.SetValue(newData);
                    node.Phandle = newPhandle;
                }
            }

            foreach (var child in node.Children)
                RebasePhandles(child, offset);
        }

        private static DeviceTree? FindTree(DeviceTreeNode node)
        {
            var root = node;
            while (root.Parent != null)
                root = root.Parent;
            return root.Tree;
        }

        #endregion
    }
}
