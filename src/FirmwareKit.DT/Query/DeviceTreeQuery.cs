using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Query
{
    /// <summary>
    /// Provides advanced query capabilities for Device Trees, supporting XPath-like path expressions
    /// and predicate-based filtering.
    /// <para>提供设备树的高级查询功能，支持类XPath路径表达式和基于谓词的过滤。</para>
    /// </summary>
    public sealed class DeviceTreeQuery
    {
        private readonly DeviceTree _tree;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeviceTreeQuery"/> class.
        /// <para>初始化<see cref="DeviceTreeQuery"/>类的新实例。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to query.<para>要查询的设备树。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.</exception>
        public DeviceTreeQuery(DeviceTree tree)
        {
            _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        }

        /// <summary>
        /// Finds nodes matching the specified path expression.
        /// Supports absolute paths (/soc@0/serial@10000), wildcards (//serial), and predicates.
        /// <para>查找与指定路径表达式匹配的节点。支持绝对路径、通配符和谓词。</para>
        /// </summary>
        /// <param name="pathExpression">The path expression to search for.<para>要搜索的路径表达式。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="pathExpression"/> is null.</exception>
        /// <exception cref="InvalidPathException">The path expression is invalid.<para>路径表达式无效。</para></exception>
        /// <example>
        /// <code>
        /// var query = new DeviceTreeQuery(tree);
        /// var nodes = query.SelectNodes("//serial");
        /// var specificNode = query.SelectNodes("/soc@0/serial@10000");
        /// var compatibleNodes = query.SelectNodes("//*[compatible='vendor,uart']");
        /// </code>
        /// </example>
        public IEnumerable<DeviceTreeNode> SelectNodes(string pathExpression)
        {
            if (pathExpression is null)
                throw new ArgumentNullException(nameof(pathExpression));

            if (string.IsNullOrWhiteSpace(pathExpression))
                throw new InvalidPathException("Path expression cannot be empty");

            if (pathExpression.StartsWith("//"))
            {
                var name = pathExpression.Substring(2);
                return FindNodesByNameRecursive(_tree.Root, name);
            }

            if (pathExpression.StartsWith("/"))
            {
                return ResolveAbsolutePath(pathExpression);
            }

            return FindNodesByNameRecursive(_tree.Root, pathExpression);
        }

        /// <summary>
        /// Finds the first node matching the specified path expression.
        /// <para>查找与指定路径表达式匹配的第一个节点。</para>
        /// </summary>
        /// <param name="pathExpression">The path expression to search for.<para>要搜索的路径表达式。</para></param>
        /// <returns>The first matching node, or null if not found.<para>第一个匹配的节点，如果未找到则返回null。</para></returns>
        public DeviceTreeNode? SelectSingleNode(string pathExpression)
        {
            return SelectNodes(pathExpression).FirstOrDefault();
        }

        /// <summary>
        /// Finds all nodes that have a property matching the specified name and optional value.
        /// <para>查找所有具有与指定名称和可选值匹配的属性的节点。</para>
        /// </summary>
        /// <param name="propertyName">The property name to search for.<para>要搜索的属性名称。</para></param>
        /// <param name="expectedValue">Optional expected string value of the property.<para>属性的可选预期字符串值。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public IEnumerable<DeviceTreeNode> SelectNodesByProperty(string propertyName, string? expectedValue = null)
        {
            if (propertyName is null)
                throw new ArgumentNullException(nameof(propertyName));

            return FindNodesByPropertyRecursive(_tree.Root, propertyName, expectedValue);
        }

        /// <summary>
        /// Finds all nodes that have a compatible property matching the specified value.
        /// <para>查找所有具有与指定值匹配的compatible属性的节点。</para>
        /// </summary>
        /// <param name="compatible">The compatible string to search for.<para>要搜索的兼容字符串。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public IEnumerable<DeviceTreeNode> SelectNodesByCompatible(string compatible)
        {
            if (compatible is null)
                throw new ArgumentNullException(nameof(compatible));

            return FindNodesByCompatibleRecursive(_tree.Root, compatible);
        }

        /// <summary>
        /// Finds all nodes that have a status property with the specified value.
        /// <para>查找所有具有指定值的status属性的节点。</para>
        /// </summary>
        /// <param name="status">The status value to search for (e.g., "okay", "disabled").<para>要搜索的状态值（例如："okay"、"disabled"）。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        public IEnumerable<DeviceTreeNode> SelectNodesByStatus(string status)
        {
            if (status is null)
                throw new ArgumentNullException(nameof(status));

            return FindNodesByStatusRecursive(_tree.Root, status);
        }

        /// <summary>
        /// Finds all nodes that match the specified predicate.
        /// <para>查找与指定谓词匹配的所有节点。</para>
        /// </summary>
        /// <param name="predicate">The predicate to match against nodes.<para>与节点匹配的谓词。</para></param>
        /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is null.</exception>
        public IEnumerable<DeviceTreeNode> Where(Func<DeviceTreeNode, bool> predicate)
        {
            if (predicate is null)
                throw new ArgumentNullException(nameof(predicate));

            return WhereRecursive(_tree.Root, predicate);
        }

        /// <summary>
        /// Counts the number of nodes matching the specified path expression.
        /// <para>计算与指定路径表达式匹配的节点数量。</para>
        /// </summary>
        /// <param name="pathExpression">The path expression to search for.<para>要搜索的路径表达式。</para></param>
        /// <returns>The count of matching nodes.<para>匹配节点的数量。</para></returns>
        public int Count(string pathExpression)
        {
            return SelectNodes(pathExpression).Count();
        }

        /// <summary>
        /// Determines whether any nodes match the specified path expression.
        /// <para>确定是否有任何节点与指定路径表达式匹配。</para>
        /// </summary>
        /// <param name="pathExpression">The path expression to search for.<para>要搜索的路径表达式。</para></param>
        /// <returns>true if at least one node matches; otherwise, false.<para>如果至少有一个节点匹配则返回true，否则返回false。</para></returns>
        public bool Any(string pathExpression)
        {
            return SelectNodes(pathExpression).Any();
        }

        private IEnumerable<DeviceTreeNode> ResolveAbsolutePath(string pathExpression)
        {
            var segments = pathExpression.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length == 0)
            {
                yield return _tree.Root;
                yield break;
            }

            var currentNodes = new List<DeviceTreeNode> { _tree.Root };

            foreach (var segment in segments)
            {
                var nextNodes = new List<DeviceTreeNode>();

                if (segment == "*")
                {
                    foreach (var node in currentNodes)
                    {
                        nextNodes.AddRange(node.Children);
                    }
                }
                else if (segment == "**")
                {
                    foreach (var node in currentNodes)
                    {
                        nextNodes.AddRange(node.AllNodes().Skip(1));
                    }
                }
                else if (segment.StartsWith("[") && segment.EndsWith("]"))
                {
                    var predicate = segment.Substring(1, segment.Length - 2);
                    foreach (var node in currentNodes)
                    {
                        nextNodes.AddRange(ApplyPredicate(node.Children, predicate));
                    }
                }
                else
                {
                    foreach (var node in currentNodes)
                    {
                        var child = node.FindChild(segment) ?? node.FindChildByFullName(segment);
                        if (child is not null)
                            nextNodes.Add(child);
                    }
                }

                currentNodes = nextNodes;

                if (currentNodes.Count == 0)
                    yield break;
            }

            foreach (var node in currentNodes)
                yield return node;
        }

        private IEnumerable<DeviceTreeNode> ApplyPredicate(
            IEnumerable<DeviceTreeNode> nodes, string predicate)
        {
            if (predicate.Contains('='))
            {
                var parts = predicate.Split(new[] { '=' }, 2);
                var propName = parts[0].Trim();
                var propValue = parts[1].Trim().Trim('\'', '"');

                foreach (var node in nodes)
                {
                    var prop = node.Property(propName);
                    if (prop is not null)
                    {
                        var value = prop.AsString();
                        if (value == propValue || prop.AsStringList().Contains(propValue))
                            yield return node;
                    }
                }
            }
            else
            {
                var propName = predicate.Trim();
                foreach (var node in nodes)
                {
                    if (node.HasProperty(propName))
                        yield return node;
                }
            }
        }

        private static IEnumerable<DeviceTreeNode> FindNodesByNameRecursive(
            DeviceTreeNode node, string name)
        {
            if (node.Name == name || node.FullName == name)
                yield return node;

            foreach (var child in node.Children)
            {
                foreach (var found in FindNodesByNameRecursive(child, name))
                    yield return found;
            }
        }

        private static IEnumerable<DeviceTreeNode> FindNodesByPropertyRecursive(
            DeviceTreeNode node, string propertyName, string? expectedValue)
        {
            var prop = node.Property(propertyName);
            if (prop is not null)
            {
                if (expectedValue is null)
                {
                    yield return node;
                }
                else
                {
                    var strValue = prop.AsString();
                    if (strValue == expectedValue || prop.AsStringList().Contains(expectedValue))
                        yield return node;
                }
            }

            foreach (var child in node.Children)
            {
                foreach (var found in FindNodesByPropertyRecursive(child, propertyName, expectedValue))
                    yield return found;
            }
        }

        private static IEnumerable<DeviceTreeNode> FindNodesByCompatibleRecursive(
            DeviceTreeNode node, string compatible)
        {
            var prop = node.Property("compatible");
            if (prop is not null && prop.AsStringList().Contains(compatible))
                yield return node;

            foreach (var child in node.Children)
            {
                foreach (var found in FindNodesByCompatibleRecursive(child, compatible))
                    yield return found;
            }
        }

        private static IEnumerable<DeviceTreeNode> FindNodesByStatusRecursive(
            DeviceTreeNode node, string status)
        {
            var prop = node.Property("status");
            if (prop is not null && prop.AsString() == status)
                yield return node;

            foreach (var child in node.Children)
            {
                foreach (var found in FindNodesByStatusRecursive(child, status))
                    yield return found;
            }
        }

        private static IEnumerable<DeviceTreeNode> WhereRecursive(
            DeviceTreeNode node, Func<DeviceTreeNode, bool> predicate)
        {
            if (predicate(node))
                yield return node;

            foreach (var child in node.Children)
            {
                foreach (var found in WhereRecursive(child, predicate))
                    yield return found;
            }
        }
    }

    /// <summary>
    /// Provides extension methods for creating DeviceTreeQuery instances.
    /// <para>提供用于创建DeviceTreeQuery实例的扩展方法。</para>
    /// </summary>
    public static class DeviceTreeQueryExtensions
    {
        /// <summary>
        /// Creates a query object for this Device Tree.
        /// <para>为此设备树创建查询对象。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to query.<para>要查询的设备树。</para></param>
        /// <returns>A new <see cref="DeviceTreeQuery"/> instance.<para>新的<see cref="DeviceTreeQuery"/>实例。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.</exception>
        public static DeviceTreeQuery Query(this DeviceTree tree)
        {
            return new DeviceTreeQuery(tree);
        }
    }

}
