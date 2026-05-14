using FirmwareKit.DT.Formatting;
using FirmwareKit.DT.Validation;

namespace FirmwareKit.DT.Models;

/// <summary>
/// Represents a complete Device Tree, providing parsing, serialization, and navigation capabilities.
/// <para>表示完整的设备树，提供解析、序列化和导航功能。</para>
/// </summary>
public sealed class DeviceTree : IDeviceTreeOperations, IEquatable<DeviceTree>
{
    private Dictionary<string, DeviceTreeNode>? _labelToNode;
    private Dictionary<uint, DeviceTreeNode>? _phandleToNode;
    private Dictionary<string, List<DeviceTreeNode>>? _compatibleToNodes;
    internal readonly Dictionary<string, DeviceTreeNode> _labelToNodeFromParser = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, (DeviceTreeNode Node, DeviceTreeProperty Property)> _labelToPropertyFromParser = new(StringComparer.Ordinal);
    private bool _labelCacheBuilt;
    private bool _phandleCacheBuilt;
    private bool _compatibleCacheBuilt;
    private readonly object _labelLock = new();
    private readonly object _phandleLock = new();
    private readonly object _compatibleLock = new();
    private List<DeviceTreeNode>? _allNodesCache;
    private int _nodeStructureVersion;
    private int _batchUpdateDepth;

    /// <summary>
    /// Starts a batch update operation. During batch updates, cache invalidation is deferred
    /// to improve performance when making multiple modifications.
    /// <para>开始批量更新操作。在批量更新期间，缓存失效被延迟以提高多次修改时的性能。</para>
    /// </summary>
    public void BeginBatchUpdate()
    {
        _batchUpdateDepth++;
    }

    /// <summary>
    /// Ends a batch update operation and triggers cache invalidation if needed.
    /// <para>结束批量更新操作，并在需要时触发缓存失效。</para>
    /// </summary>
    public void EndBatchUpdate()
    {
        if (_batchUpdateDepth > 0)
        {
            _batchUpdateDepth--;
            if (_batchUpdateDepth == 0)
            {
                Root.SetOwner(this);
                InvalidateCaches();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether a batch update is currently in progress.
    /// <para>获取一个值，指示是否正在进行批量更新。</para>
    /// </summary>
    internal bool IsBatchUpdating => _batchUpdateDepth > 0;

    /// <summary>
    /// Gets the root node of the Device Tree.
    /// <para>获取设备树的根节点。</para>
    /// </summary>
    public DeviceTreeNode Root { get; }

    /// <summary>
    /// Gets the list of memory reservation entries.
    /// <para>获取内存保留条目列表。</para>
    /// </summary>
    public List<MemoryReservation> MemoryReservations { get; } = new();

    /// <summary>
    /// Gets or sets the physical CPU ID of the boot CPU.
    /// <para>获取或设置启动CPU的物理CPU ID。</para>
    /// </summary>
    public uint BootCpuId { get; set; }

    /// <summary>
    /// Gets or sets the FDT format version.
    /// <para>获取或设置FDT格式版本。</para>
    /// </summary>
    public uint Version { get; set; } = FdtConstants.FdtVersion;

    /// <summary>
    /// Initializes a new empty Device Tree with a default root node.
    /// <para>使用默认根节点初始化新的空设备树。</para>
    /// </summary>
    public DeviceTree()
    {
        Root = new DeviceTreeNode { Name = string.Empty, Parent = null };

    }

    /// <summary>
    /// Creates a new DeviceTree with a root node.
    /// <para>创建带有根节点的新设备树。</para>
    /// </summary>
    /// <returns>A new DeviceTree instance.<para>新的设备树实例。</para></returns>
    public static DeviceTree Create()
    {
        return new DeviceTree();
    }

    /// <summary>
    /// Creates a simple DeviceTree with basic structure for testing.
    /// <para>创建具有基本结构的简单设备树，用于测试。</para>
    /// </summary>
    /// <returns>A new DeviceTree instance with basic structure.<para>具有基本结构的新设备树实例。</para></returns>
    public static DeviceTree CreateSimple()
    {
        var tree = new DeviceTree();

        tree.Root.SetProperty("compatible", System.Text.Encoding.UTF8.GetBytes("simple-bus"));
        tree.Root.SetProperty("#address-cells", new byte[] { 0x00, 0x00, 0x00, 0x02 });
        tree.Root.SetProperty("#size-cells", new byte[] { 0x00, 0x00, 0x00, 0x02 });

        return tree;
    }

    /// <summary>
    /// Initializes a new Device Tree with the specified root node.
    /// <para>使用指定的根节点初始化新的设备树。</para>
    /// </summary>
    /// <param name="root">The root node.<para>根节点。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="root"/> is null.</exception>
    public DeviceTree(DeviceTreeNode root)
    {
        Root = root ?? throw new ArgumentNullException(nameof(root));
        Root.Parent = null;

    }

    /// <summary>
    /// Gets a mapping of labels to nodes. Labels are defined in __symbols__ node.
    /// The mapping is built on first access and cached.
    /// <para>获取标签到节点的映射。标签在__symbols__节点中定义。映射在首次访问时构建并缓存。</para>
    /// </summary>
    public IReadOnlyDictionary<string, DeviceTreeNode> LabelToNode
    {
        get
        {
            if (_labelCacheBuilt) return _labelToNode!;
            lock (_labelLock)
            {
                if (_labelCacheBuilt) return _labelToNode!;
                BuildLabelCache();
                _labelCacheBuilt = true;
                return _labelToNode!;
            }
        }
    }

    /// <summary>
    /// Gets a mapping of phandles to nodes. This includes both 'phandle' and 'linux,phandle' properties.
    /// The mapping is built on first access and cached.
    /// <para>获取phandle到节点的映射。这包括'phandle'和'linux,phandle'属性。映射在首次访问时构建并缓存。</para>
    /// </summary>
    public IReadOnlyDictionary<uint, DeviceTreeNode> PhandleToNode
    {
        get
        {
            if (_phandleCacheBuilt) return _phandleToNode!;
            lock (_phandleLock)
            {
                if (_phandleCacheBuilt) return _phandleToNode!;
                BuildPhandleCache();
                _phandleCacheBuilt = true;
                return _phandleToNode!;
            }
        }
    }

    private void BuildLabelCache()
    {
        _labelToNode = new Dictionary<string, DeviceTreeNode>(StringComparer.OrdinalIgnoreCase);

        foreach (var kvp in _labelToNodeFromParser)
        {
            _labelToNode[kvp.Key] = kvp.Value;
        }

        var symbolsNode = Root.FindChild("__symbols__");
        if (symbolsNode != null)
        {
            foreach (var prop in symbolsNode.Properties)
            {
                var path = prop.AsString();
                if (!string.IsNullOrEmpty(path))
                {
                    var targetNode = FindNode(path);
                    if (targetNode != null)
                    {
                        _labelToNode[prop.Name] = targetNode;
                    }
                }
            }
        }

        foreach (var node in AllNodes)
        {
            foreach (var label in node.Labels)
            {
                if (!_labelToNode.ContainsKey(label))
                    _labelToNode[label] = node;
            }
        }
    }

    private void BuildPhandleCache()
    {
        _phandleToNode = new Dictionary<uint, DeviceTreeNode>();
        foreach (var node in AllNodes)
        {
            if (node.Phandle.HasValue)
            {
                _phandleToNode[node.Phandle.Value] = node;
            }

            var phandleProp = node.Property("phandle");
            if (phandleProp != null && phandleProp.Value.Length == 4)
            {
                var phandle = BinaryPrimitives.ReadUInt32BigEndian(phandleProp.Value);
                if (!_phandleToNode.ContainsKey(phandle))
                    _phandleToNode[phandle] = node;
            }

            var linuxPhandleProp = node.Property("linux,phandle");
            if (linuxPhandleProp != null && linuxPhandleProp.Value.Length == 4)
            {
                var phandle = BinaryPrimitives.ReadUInt32BigEndian(linuxPhandleProp.Value);
                if (!_phandleToNode.ContainsKey(phandle))
                    _phandleToNode[phandle] = node;
            }
        }
    }

    private void BuildCompatibleCache()
    {
        _compatibleToNodes = new Dictionary<string, List<DeviceTreeNode>>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in AllNodes)
        {
            var compatibleProp = node.Property("compatible");
            if (compatibleProp != null)
            {
                foreach (var compatible in compatibleProp.AsStringList())
                {
                    if (!_compatibleToNodes.TryGetValue(compatible, out var nodes))
                    {
                        nodes = new List<DeviceTreeNode>();
                        _compatibleToNodes[compatible] = nodes;
                    }
                    nodes.Add(node);
                }
            }
        }
    }

    /// <summary>
    /// Gets a mapping of compatible strings to nodes.
    /// The mapping is built on first access and cached.
    /// <para>获取兼容字符串到节点的映射。映射在首次访问时构建并缓存。</para>
    /// </summary>
    public IReadOnlyDictionary<string, List<DeviceTreeNode>> CompatibleToNodes
    {
        get
        {
            if (_compatibleCacheBuilt) return _compatibleToNodes!;
            lock (_compatibleLock)
            {
                if (_compatibleCacheBuilt) return _compatibleToNodes!;
                BuildCompatibleCache();
                _compatibleCacheBuilt = true;
                return _compatibleToNodes!;
            }
        }
    }

    /// <summary>
    /// Finds a node by label from the __symbols__ node.
    /// <para>从__symbols__节点按标签查找节点。</para>
    /// </summary>
    /// <param name="label">The label name.<para>标签名称。</para></param>
    /// <returns>The node with the specified label, or null if not found.<para>具有指定标签的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindNodeByLabel(string label)
    {
        return LabelToNode.TryGetValue(label, out var node) ? node : null;
    }

    /// <summary>
    /// Gets a mapping of labels to properties.
    /// Labels can be attached to properties in DTS with the syntax "label: property = value;".
    /// <para>获取标签到属性的映射。标签可以在DTS中使用"label: property = value;"语法附加到属性。</para>
    /// </summary>
    public IReadOnlyDictionary<string, (DeviceTreeNode Node, DeviceTreeProperty Property)> LabelToProperty => _labelToPropertyFromParser;

    /// <summary>
    /// Finds a property by its label.
    /// <para>按标签查找属性。</para>
    /// </summary>
    /// <param name="label">The label name.<para>标签名称。</para></param>
    /// <returns>The property and its parent node, or null if not found.<para>属性及其父节点，如果未找到则返回null。</para></returns>
    public (DeviceTreeNode Node, DeviceTreeProperty Property)? FindPropertyByLabel(string label)
    {
        if (_labelToPropertyFromParser.TryGetValue(label, out var entry))
            return entry;
        return null;
    }

    /// <summary>
    /// Finds a node by phandle value using cached lookup.
    /// <para>使用缓存查找按phandle值查找节点。</para>
    /// </summary>
    /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
    /// <returns>The node with the specified phandle, or null if not found.<para>具有指定phandle的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindNodeByPhandleFast(uint phandle)
    {
        return PhandleToNode.TryGetValue(phandle, out var node) ? node : null;
    }

    /// <summary>
    /// Invalidates the cached lookup tables. Call this after modifying the tree structure.
    /// <para>使缓存的查找表失效。在修改树结构后调用此方法。</para>
    /// </summary>
    public void InvalidateCaches()
    {
        lock (_labelLock)
        {
            _labelCacheBuilt = false;
            _labelToNode = null;
        }
        lock (_phandleLock)
        {
            _phandleCacheBuilt = false;
            _phandleToNode = null;
        }
        lock (_compatibleLock)
        {
            _compatibleCacheBuilt = false;
            _compatibleToNodes = null;
        }
        InvalidateAllNodesCache();
    }

    /// <summary>
    /// Finds a node by path.
    /// <para>按路径查找节点。</para>
    /// </summary>
    /// <param name="path">The node path (e.g., "/soc@0/serial@10000").<para>节点路径（例如："/soc@0/serial@10000"）。</para></param>
    /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindNode(string path)
    {
        if (string.IsNullOrEmpty(path) || path == "/")
            return Root;

        return Root.FindNode(path);
    }

    /// <summary>
    /// Finds a required node by path, throwing if not found.
    /// <para>按路径查找必需的节点，如果未找到则抛出异常。</para>
    /// </summary>
    /// <param name="path">The node path.<para>节点路径。</para></param>
    /// <returns>The found node.<para>找到的节点。</para></returns>
    /// <exception cref="NodeNotFoundException">The node is not found.</exception>
    public DeviceTreeNode RequiredNode(string path)
    {
        return FindNode(path) ?? throw new NodeNotFoundException(path);
    }

    /// <summary>
    /// Finds all descendant nodes matching the specified name.
    /// <para>查找与指定名称匹配的所有后代节点。</para>
    /// </summary>
    /// <param name="name">The node name to search for.<para>要搜索的节点名称。</para></param>
    /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
    public IEnumerable<DeviceTreeNode> FindAllNodes(string name)
    {
        return Root.FindAllNodes(name);
    }

    /// <summary>
    /// Finds a node by its phandle value.
    /// Uses the cached phandle lookup table for O(1) performance.
    /// <para>按其phandle值查找节点。使用缓存的phandle查找表实现O(1)性能。</para>
    /// </summary>
    /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
    /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindNodeByPhandle(uint phandle)
    {
        return PhandleToNode.TryGetValue(phandle, out var node) ? node : null;
    }

    /// <summary>
    /// Finds a node by its alias defined in the /aliases node.
    /// <para>按在/aliases节点中定义的别名查找节点。</para>
    /// </summary>
    /// <param name="alias">The alias of the node to find.<para>要查找的节点别名。</para></param>
    /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则为null。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="alias"/> is null.<para><paramref name="alias"/>为null。</para></exception>
    public DeviceTreeNode? FindNodeByAlias(string alias)
    {
        if (alias == null) throw new ArgumentNullException(nameof(alias));

        var aliasesNode = FindNode("/aliases");
        if (aliasesNode == null)
            return null;

        var aliasProp = aliasesNode.Property(alias);
        if (aliasProp == null)
            return null;

        var targetPath = aliasProp.AsString();
        if (string.IsNullOrEmpty(targetPath))
            return null;

        return FindNode(targetPath);
    }

    /// <summary>
    /// Gets a property value from a node.
    /// <para>从节点获取属性值。</para>
    /// </summary>
    /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
    /// <param name="propertyName">The name of the property.<para>属性名称。</para></param>
    /// <returns>The property, or null if not found.<para>属性，如果未找到则为null。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public DeviceTreeProperty? GetProperty(DeviceTreeNode node, string propertyName)
    {
        if (node == null) throw new ArgumentNullException(nameof(node));
        return node.Property(propertyName);
    }

    /// <summary>
    /// Sets a property value on a node, creating the property if it doesn't exist.
    /// <para>设置节点的属性值，如果属性不存在则创建。</para>
    /// </summary>
    /// <param name="node">The node to set the property on.<para>要设置属性的节点。</para></param>
    /// <param name="propertyName">The name of the property.<para>属性名称。</para></param>
    /// <param name="value">The value to set.<para>要设置的值。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public void SetProperty(DeviceTreeNode node, string propertyName, byte[] value)
    {
        if (node == null) throw new ArgumentNullException(nameof(node));
        if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));
        if (value == null) throw new ArgumentNullException(nameof(value));

        var existing = node.Property(propertyName);
        if (existing != null)
        {
            existing.SetValue(value);
        }
        else
        {
            node.AddProperty(new DeviceTreeProperty(propertyName, value));
        }
    }

    /// <summary>
    /// Removes a property from a node.
    /// <para>从节点移除属性。</para>
    /// </summary>
    /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
    /// <param name="propertyName">The name of the property to remove.<para>要移除的属性名称。</para></param>
    /// <returns>True if the property was removed, false if it didn't exist.<para>如果属性被移除则为true，如果不存在则为false。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public bool RemoveProperty(DeviceTreeNode node, string propertyName)
    {
        if (node == null) throw new ArgumentNullException(nameof(node));
        return node.RemoveProperty(propertyName);
    }

    /// <summary>
    /// Adds a new child node to a parent node.
    /// <para>向父节点添加新的子节点。</para>
    /// </summary>
    /// <param name="parent">The parent node.<para>父节点。</para></param>
    /// <param name="name">The name of the new node.<para>新节点的名称。</para></param>
    /// <returns>The newly created node.<para>新创建的节点。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="parent"/> is null.<para><paramref name="parent"/>为null。</para></exception>
    public DeviceTreeNode AddNode(DeviceTreeNode parent, string name)
    {
        if (parent == null) throw new ArgumentNullException(nameof(parent));
        if (name == null) throw new ArgumentNullException(nameof(name));

        var node = new DeviceTreeNode(name);
        parent.AddChild(node);
        return node;
    }

    /// <summary>
    /// Removes a node from the device tree.
    /// <para>从设备树中移除节点。</para>
    /// </summary>
    /// <param name="node">The node to remove.<para>要移除的节点。</para></param>
    /// <returns>True if the node was removed, false if it wasn't found or is the root node.<para>如果节点被移除则为true，如果未找到或是根节点则为false。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public bool RemoveNode(DeviceTreeNode node)
    {
        if (node == null) throw new ArgumentNullException(nameof(node));

        if (node.Parent == null)
            return false;

        return node.Parent.RemoveChild(node);
    }

    /// <summary>
    /// Finds the first node that has a property with the specified name and value.
    /// Equivalent to libfdt's fdt_node_offset_by_prop_value() function.
    /// <para>查找具有指定名称和值的属性的第一个节点。等效于libfdt的fdt_node_offset_by_prop_value()函数。</para>
    /// </summary>
    /// <param name="propertyName">The name of the property to search for.<para>要搜索的属性名称。</para></param>
    /// <param name="value">The byte value of the property to match.<para>要匹配的属性字节值。</para></param>
    /// <returns>The first node with a matching property, or null if not found.<para>具有匹配属性的第一个节点，如果未找到则返回null。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="propertyName"/> is null.<para><paramref name="propertyName"/>为null。</para></exception>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.<para><paramref name="value"/>为null。</para></exception>
    public DeviceTreeNode? FindNodeByPropertyValue(string propertyName, byte[] value)
    {
        if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));
        if (value == null) throw new ArgumentNullException(nameof(value));

        foreach (var node in AllNodes)
        {
            var prop = node.Property(propertyName);
            if (prop != null && ValueEquals(prop.Value, value))
                return node;
        }

        return null;
    }

    /// <summary>
    /// Finds the first node starting from the specified node (inclusive) that has a property
    /// with the specified name and value.
    /// Equivalent to libfdt's fdt_node_offset_by_prop_value() function with a start offset.
    /// <para>从指定节点（包含）开始查找具有指定名称和值的属性的第一个节点。
    /// 等效于带起始偏移量的libfdt的fdt_node_offset_by_prop_value()函数。</para>
    /// </summary>
    /// <param name="propertyName">The name of the property to search for.<para>要搜索的属性名称。</para></param>
    /// <param name="value">The byte value of the property to match.<para>要匹配的属性字节值。</para></param>
    /// <param name="startNode">The node to start searching from (inclusive).<para>开始搜索的节点（包含）。</para></param>
    /// <returns>The first matching node starting from startNode, or null if not found.<para>从startNode开始的第一个匹配节点，如果未找到则返回null。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="propertyName"/> is null.<para><paramref name="propertyName"/>为null。</para></exception>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.<para><paramref name="value"/>为null。</para></exception>
    /// <exception cref="ArgumentNullException"><paramref name="startNode"/> is null.<para><paramref name="startNode"/>为null。</para></exception>
    public DeviceTreeNode? FindNodeByPropertyValue(string propertyName, byte[] value, DeviceTreeNode startNode)
    {
        if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));
        if (value == null) throw new ArgumentNullException(nameof(value));
        if (startNode == null) throw new ArgumentNullException(nameof(startNode));

        bool foundStart = false;
        foreach (var node in AllNodes)
        {
            if (!foundStart)
            {
                if (ReferenceEquals(node, startNode))
                    foundStart = true;
                else
                    continue;
            }

            var prop = node.Property(propertyName);
            if (prop != null && ValueEquals(prop.Value, value))
                return node;
        }

        return null;
    }

    /// <summary>
    /// Finds all nodes that have a property with the specified name and value.
    /// <para>查找具有指定名称和值的属性的所有节点。</para>
    /// </summary>
    /// <param name="propertyName">The name of the property to search for.<para>要搜索的属性名称。</para></param>
    /// <param name="value">The byte value of the property to match.<para>要匹配的属性字节值。</para></param>
    /// <returns>An enumerable of nodes with matching properties.<para>具有匹配属性的节点的可枚举集合。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="propertyName"/> is null.<para><paramref name="propertyName"/>为null。</para></exception>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.<para><paramref name="value"/>为null。</para></exception>
    public IEnumerable<DeviceTreeNode> FindAllNodesByPropertyValue(string propertyName, byte[] value)
    {
        if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));
        if (value == null) throw new ArgumentNullException(nameof(value));

        foreach (var node in AllNodes)
        {
            var prop = node.Property(propertyName);
            if (prop != null && ValueEquals(prop.Value, value))
                yield return node;
        }
    }

    /// <summary>
    /// Finds the first node that has a property with the specified name, regardless of value.
    /// Equivalent to libfdt's fdt_node_offset_by_prop_value() function with property name matching only.
    /// <para>查找具有指定名称属性的第一个节点，不考虑属性值。等效于仅匹配属性名称的libfdt的fdt_node_offset_by_prop_value()函数。</para>
    /// </summary>
    /// <param name="propertyName">The name of the property to search for.<para>要搜索的属性名称。</para></param>
    /// <returns>The first node with a property of the specified name, or null if not found.<para>具有指定名称属性的第一个节点，如果未找到则返回null。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="propertyName"/> is null.<para><paramref name="propertyName"/>为null。</para></exception>
    public DeviceTreeNode? FindNodeByProperty(string propertyName)
    {
        if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));

        foreach (var node in AllNodes)
        {
            if (node.Property(propertyName) != null)
                return node;
        }

        return null;
    }

    /// <summary>
    /// Finds all nodes that have a property with the specified name, regardless of value.
    /// <para>查找具有指定名称属性的所有节点，不考虑属性值。</para>
    /// </summary>
    /// <param name="propertyName">The name of the property to search for.<para>要搜索的属性名称。</para></param>
    /// <returns>An enumerable of nodes that have a property with the specified name.<para>具有指定名称属性的节点的可枚举集合。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="propertyName"/> is null.<para><paramref name="propertyName"/>为null。</para></exception>
    public IEnumerable<DeviceTreeNode> FindAllNodesByProperty(string propertyName)
    {
        if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));

        foreach (var node in AllNodes)
        {
            if (node.Property(propertyName) != null)
                yield return node;
        }
    }

    private static bool ValueEquals(ReadOnlySpan<byte> propertyValue, byte[] searchValue)
    {
        if (propertyValue.Length != searchValue.Length)
            return false;

        for (int i = 0; i < propertyValue.Length; i++)
        {
            if (propertyValue[i] != searchValue[i])
                return false;
        }

        return true;
    }

    /// <summary>
    /// Validates the device tree structure.
    /// <para>验证设备树结构。</para>
    /// </summary>
    /// <returns>A validation result indicating any issues.<para>指示任何问题的验证结果。</para></returns>
    public DeviceTreeValidationResult Validate()
    {
        var result = DeviceTreeValidator.Validate(this);
        return new DeviceTreeValidationResult
        {
            IsValid = result.IsValid,
            Errors = result.Errors.Where(e => e.ErrorType == ValidationErrorType.Error)
                .Select(e => new DeviceTreeValidationError
                {
                    Code = e.Category ?? string.Empty,
                    Message = e.Message,
                    NodePath = e.Path,
                    Severity = ValidationSeverity.Error
                }).ToList(),
            Warnings = result.Errors.Where(e => e.ErrorType == ValidationErrorType.Warning)
                .Select(e => new DeviceTreeValidationError
                {
                    Code = e.Category ?? string.Empty,
                    Message = e.Message,
                    NodePath = e.Path,
                    Severity = ValidationSeverity.Warning
                }).ToList()
        };
    }

    /// <summary>
    /// Finds the first node with a compatible property matching any of the specified strings.
    /// <para>查找具有与指定字符串匹配的compatible属性的第一个节点。</para>
    /// </summary>
    /// <param name="compatibles">The compatible strings to search for.<para>要搜索的兼容字符串。</para></param>
    /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindCompatible(params string[] compatibles)
    {
        foreach (var compatible in compatibles)
        {
            if (CompatibleToNodes.TryGetValue(compatible, out var nodes))
            {
                return nodes.FirstOrDefault();
            }
        }
        return null;
    }

    /// <summary>
    /// Finds all nodes with a compatible property matching any of the specified strings.
    /// <para>查找具有与指定字符串匹配的compatible属性的所有节点。</para>
    /// </summary>
    /// <param name="compatibles">The compatible strings to search for.<para>要搜索的兼容字符串。</para></param>
    /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
    public IEnumerable<DeviceTreeNode> FindAllCompatible(params string[] compatibles)
    {
        var result = new HashSet<DeviceTreeNode>();
        foreach (var compatible in compatibles)
        {
            if (CompatibleToNodes.TryGetValue(compatible, out var nodes))
            {
                foreach (var node in nodes)
                {
                    result.Add(node);
                }
            }
        }
        return result;
    }

    /// <summary>
    /// Finds all nodes whose compatible property contains a value starting with the specified prefix.
    /// For example, "arm," will match "arm,cortex-a53", "arm,cortex-a72", etc.
    /// <para>查找compatible属性包含以指定前缀开头的值的所有节点。例如，"arm,"将匹配"arm,cortex-a53"、"arm,cortex-a72"等。</para>
    /// </summary>
    /// <param name="prefix">The compatible prefix to search for.<para>要搜索的兼容前缀。</para></param>
    /// <returns>An enumerable of matching nodes.<para>匹配节点的可枚举集合。</para></returns>
    public IEnumerable<DeviceTreeNode> FindCompatibleByPrefix(string prefix)
    {
        var result = new HashSet<DeviceTreeNode>();
        foreach (var kvp in CompatibleToNodes)
        {
            if (kvp.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                foreach (var node in kvp.Value)
                    result.Add(node);
            }
        }
        return result;
    }

    /// <summary>
    /// Determines whether any node in the tree has a compatible property matching the specified string.
    /// <para>确定树中是否有节点的compatible属性与指定字符串匹配。</para>
    /// </summary>
    /// <param name="compatible">The compatible string to check.<para>要检查的兼容字符串。</para></param>
    /// <returns>true if at least one node matches; otherwise, false.<para>如果至少一个节点匹配则返回true，否则返回false。</para></returns>
    public bool HasCompatible(string compatible)
    {
        return CompatibleToNodes.ContainsKey(compatible);
    }

    /// <summary>
    /// Allocates a new unique phandle value that is not used by any existing node.
    /// <para>分配一个未被任何现有节点使用的新的唯一phandle值。</para>
    /// </summary>
    /// <returns>A new unique phandle value.<para>新的唯一phandle值。</para></returns>
    public uint AllocatePhandle()
    {
        uint max = 0;
        foreach (var node in AllNodes)
        {
            if (node.Phandle.HasValue && node.Phandle.Value > max)
                max = node.Phandle.Value;
        }
        return max + 1;
    }

    /// <summary>
    /// Assigns a unique phandle to the specified node if it does not already have one.
    /// <para>如果指定节点还没有phandle，则为其分配一个唯一的phandle。</para>
    /// </summary>
    /// <param name="node">The node to assign a phandle to.<para>要分配phandle的节点。</para></param>
    /// <returns>The assigned phandle value.<para>分配的phandle值。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.</exception>
    public uint EnsurePhandle(DeviceTreeNode node)
    {
        if (node == null) throw new ArgumentNullException(nameof(node));
        if (node.Phandle.HasValue)
            return node.Phandle.Value;

        var phandle = AllocatePhandle();
        node.Phandle = phandle;
        node.SetPropertyCells("phandle", phandle);
        InvalidateCaches();
        return phandle;
    }

    /// <summary>
    /// Validates that all phandle references in the tree point to existing nodes.
    /// Returns a dictionary of invalid references: property path -> invalid phandle value.
    /// <para>验证树中所有phandle引用都指向现有节点。返回无效引用的字典：属性路径 -> 无效phandle值。</para>
    /// </summary>
    /// <returns>A dictionary of invalid phandle references.<para>无效phandle引用的字典。</para></returns>
    public Dictionary<string, uint> ValidatePhandleReferences()
    {
        var validPhandles = new HashSet<uint>();
        foreach (var node in AllNodes)
        {
            if (node.Phandle.HasValue)
                validPhandles.Add(node.Phandle.Value);
        }

        var invalidRefs = new Dictionary<string, uint>();
        foreach (var node in AllNodes)
        {
            foreach (var prop in node.Properties)
            {
                if (prop.Name.EndsWith("-phandle", StringComparison.OrdinalIgnoreCase) ||
                    prop.Name.EndsWith(",phandle", StringComparison.OrdinalIgnoreCase) ||
                    prop.Name.Equals("phandle", StringComparison.OrdinalIgnoreCase) ||
                    prop.Name.Equals("linux,phandle", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var data = prop.AsBytes();
                if (data.Length >= 4 && data.Length % 4 == 0)
                {
                    for (int i = 0; i < data.Length; i += 4)
                    {
                        var cellValue = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                        if (cellValue > 0 && cellValue < 0x10000 && !validPhandles.Contains(cellValue))
                        {
                            var propPath = node.Path + ":" + prop.Name;
                            if (!invalidRefs.ContainsKey(propPath))
                                invalidRefs[propPath] = cellValue;
                        }
                    }
                }
            }
        }
        return invalidRefs;
    }

    /// <summary>
    /// Gets all nodes in the tree in depth-first order.
    /// Uses caching to avoid repeated tree traversals.
    /// <para>以深度优先顺序获取树中的所有节点。使用缓存以避免重复的树遍历。</para>
    /// </summary>
    public IEnumerable<DeviceTreeNode> AllNodes
    {
        get
        {
            if (_allNodesCache == null)
            {
                _allNodesCache = new List<DeviceTreeNode>(Root.AllNodes().ToList());
            }
            return _allNodesCache;
        }
    }

    /// <summary>
    /// Gets all nodes as a readonly list for scenarios requiring indexed access.
    /// This is more efficient than repeatedly enumerating AllNodes.
    /// <para>将所有节点作为只读列表获取，用于需要索引访问的场景。这比重复枚举AllNodes更有效。</para>
    /// </summary>
    public IReadOnlyList<DeviceTreeNode> AllNodesList
    {
        get
        {
            if (_allNodesCache == null)
            {
                _allNodesCache = new List<DeviceTreeNode>(Root.AllNodes().ToList());
            }
            return _allNodesCache;
        }
    }

    /// <summary>
    /// Gets all nodes in the tree using a breadth-first, non-recursive traversal.
    /// This prevents <see cref="StackOverflowException"/> on very deep trees.
    /// <para>使用广度优先的非递归遍历获取树中的所有节点。这可以防止在非常深的树上发生<see cref="StackOverflowException"/>。</para>
    /// </summary>
    public IEnumerable<DeviceTreeNode> AllNodesNonRecursive
    {
        get { return Root.AllNodesNonRecursive(); }
    }

    /// <summary>
    /// Finds a node by path using a non-recursive algorithm.
    /// This prevents <see cref="StackOverflowException"/> on very deep trees.
    /// <para>使用非递归算法按路径查找节点。这可以防止在非常深的树上发生<see cref="StackOverflowException"/>。</para>
    /// </summary>
    /// <param name="path">The node path (e.g., "/soc@0/serial@10000").<para>节点路径（例如："/soc@0/serial@10000"）。</para></param>
    /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindNodeNonRecursive(string path)
    {
        if (string.IsNullOrEmpty(path) || path == "/")
            return Root;

        return Root.FindNodeNonRecursive(path);
    }

    /// <summary>
    /// Gets the count of all nodes in the tree.
    /// <para>获取树中所有节点的数量。</para>
    /// </summary>
    public int NodeCount => AllNodesList.Count;

    /// <summary>
    /// Invalidates the cached AllNodes list.
    /// Call this after modifying the tree structure.
    /// <para>使缓存的AllNodes列表失效。在修改树结构后调用此方法。</para>
    /// </summary>
    public void InvalidateAllNodesCache()
    {
        _allNodesCache = null;
        _nodeStructureVersion++;
    }

    /// <summary>
    /// Gets the /chosen node, or null if not present.
    /// <para>获取/chosen节点，如果不存在则返回null。</para>
    /// </summary>
    public DeviceTreeNode? ChosenNode => Root.FindChild("chosen");

    /// <summary>
    /// Gets the /memory node, or null if not present.
    /// <para>获取/memory节点，如果不存在则返回null。</para>
    /// </summary>
    public DeviceTreeNode? MemoryNode => Root.FindChild("memory") ?? Root.FindChildByFullName("memory@0");

    /// <summary>
    /// Gets the /cpus node, or null if not present.
    /// <para>获取/cpus节点，如果不存在则返回null。</para>
    /// </summary>
    public DeviceTreeNode? CpusNode => Root.FindChild("cpus");

    /// <summary>
    /// Gets the /aliases node, or null if not present.
    /// <para>获取/aliases节点，如果不存在则返回null。</para>
    /// </summary>
    public DeviceTreeNode? AliasesNode => Root.FindChild("aliases");

    /// <summary>
    /// Gets the /__symbols__ node, or null if not present.
    /// <para>获取/__symbols__节点，如果不存在则返回null。</para>
    /// </summary>
    public DeviceTreeNode? SymbolsNode => Root.FindChild("__symbols__");

    /// <summary>
    /// Gets the CPU child nodes under /cpus.
    /// <para>获取/cpus下的CPU子节点。</para>
    /// </summary>
    public IEnumerable<DeviceTreeNode> CpuNodes
    {
        get
        {
            var cpus = CpusNode;
            return cpus is not null
                ? cpus.Children.Where(c => c.Name.StartsWith("cpu"))
                : Enumerable.Empty<DeviceTreeNode>();
        }
    }

    /// <summary>
    /// Resolves an alias name to its path string.
    /// <para>将别名解析为其路径字符串。</para>
    /// </summary>
    /// <param name="alias">The alias name.<para>别名。</para></param>
    /// <returns>The resolved path, or null if the alias is not found.<para>解析后的路径，如果未找到别名则返回null。</para></returns>
    public string? ResolveAlias(string alias)
    {
        var aliases = AliasesNode;
        if (aliases is null) return null;

        var prop = aliases.Property(alias);
        return prop?.AsString();
    }

    /// <summary>
    /// Resolves an alias name to the corresponding node.
    /// <para>将别名解析为相应的节点。</para>
    /// </summary>
    /// <param name="alias">The alias name.<para>别名。</para></param>
    /// <returns>The resolved node, or null if the alias is not found.<para>解析后的节点，如果未找到别名则返回null。</para></returns>
    public DeviceTreeNode? ResolveAliasNode(string alias)
    {
        var path = ResolveAlias(alias);
        return path is not null ? FindNode(path) : null;
    }

    /// <summary>
    /// Adds a memory reservation entry.
    /// <para>添加内存保留条目。</para>
    /// </summary>
    /// <param name="address">The physical address of the reserved region.<para>保留区域的物理地址。</para></param>
    /// <param name="size">The size of the reserved region in bytes.<para>保留区域的大小（字节）。</para></param>
    public void AddMemoryReservation(ulong address, ulong size)
    {
        MemoryReservations.Add(new MemoryReservation(address, size));
    }

    /// <summary>
    /// Removes a memory reservation entry at the specified index.
    /// Equivalent to libfdt's fdt_del_mem_rsv() function.
    /// <para>移除指定索引处的内存保留条目。等效于libfdt的fdt_del_mem_rsv()函数。</para>
    /// </summary>
    /// <param name="index">The zero-based index of the reservation to remove.<para>要移除的保留条目的从零开始的索引。</para></param>
    /// <returns>true if the reservation was removed; false if the index is out of range.<para>如果保留条目被移除则返回true，如果索引超出范围则返回false。</para></returns>
    public bool RemoveMemoryReservation(int index)
    {
        if (index < 0 || index >= MemoryReservations.Count)
            return false;

        MemoryReservations.RemoveAt(index);
        return true;
    }

    /// <summary>
    /// Finds a memory reservation entry by address.
    /// <para>按地址查找内存保留条目。</para>
    /// </summary>
    /// <param name="address">The physical address to search for.<para>要搜索的物理地址。</para></param>
    /// <returns>The index of the reservation if found; otherwise, -1.<para>如果找到则返回保留条目的索引，否则返回-1。</para></returns>
    public int FindMemoryReservation(ulong address)
    {
        for (int i = 0; i < MemoryReservations.Count; i++)
        {
            if (MemoryReservations[i].Address == address)
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Finds a memory reservation entry that overlaps with the specified address range.
    /// <para>查找与指定地址范围重叠的内存保留条目。</para>
    /// </summary>
    /// <param name="address">The start address of the range.<para>范围的起始地址。</para></param>
    /// <param name="size">The size of the range.<para>范围的大小。</para></param>
    /// <returns>The index of the first overlapping reservation if found; otherwise, -1.<para>如果找到则返回第一个重叠保留条目的索引，否则返回-1。</para></returns>
    public int FindOverlappingMemoryReservation(ulong address, ulong size)
    {
        var end = address + size;
        for (int i = 0; i < MemoryReservations.Count; i++)
        {
            var res = MemoryReservations[i];
            var resEnd = res.Address + res.Size;
            if (address < resEnd && end > res.Address)
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Removes a memory reservation entry by address.
    /// <para>按地址移除内存保留条目。</para>
    /// </summary>
    /// <param name="address">The physical address of the reservation to remove.<para>要移除的保留条目的物理地址。</para></param>
    /// <returns>true if the reservation was removed; false if not found.<para>如果保留条目被移除则返回true，否则返回false。</para></returns>
    public bool RemoveMemoryReservationByAddress(ulong address)
    {
        var index = FindMemoryReservation(address);
        if (index < 0) return false;
        MemoryReservations.RemoveAt(index);
        return true;
    }

    /// <summary>
    /// Updates a memory reservation entry at the specified index.
    /// <para>更新指定索引处的内存保留条目。</para>
    /// </summary>
    /// <param name="index">The zero-based index of the reservation to update.<para>要更新的保留条目的从零开始的索引。</para></param>
    /// <param name="address">The new physical address.<para>新的物理地址。</para></param>
    /// <param name="size">The new size in bytes.<para>新的字节大小。</para></param>
    /// <returns>true if the reservation was updated; false if the index is out of range.<para>如果保留条目被更新则返回true，如果索引超出范围则返回false。</para></returns>
    public bool UpdateMemoryReservation(int index, ulong address, ulong size)
    {
        if (index < 0 || index >= MemoryReservations.Count)
            return false;

        MemoryReservations[index] = new MemoryReservation(address, size);
        return true;
    }

    /// <summary>
    /// Marks the specified node as NOP in the DTB binary format.
    /// The node will be replaced with an FDT_NOP token when written to DTB.
    /// Equivalent to libfdt's fdt_nop_node() function.
    /// <para>将指定节点在DTB二进制格式中标记为NOP。写入DTB时该节点将被替换为FDT_NOP令牌。
    /// 等效于libfdt的fdt_nop_node()函数。</para>
    /// </summary>
    /// <param name="node">The node to mark as NOP.<para>要标记为NOP的节点。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.</exception>
    public void NopNode(DeviceTreeNode node)
    {
        if (node == null) throw new ArgumentNullException(nameof(node));
        node.IsNop = true;
    }

    /// <summary>
    /// Marks the specified property as NOP in the DTB binary format.
    /// The property will be replaced with an FDT_NOP token when written to DTB.
    /// Equivalent to libfdt's fdt_nop_property() function.
    /// <para>将指定属性在DTB二进制格式中标记为NOP。写入DTB时该属性将被替换为FDT_NOP令牌。
    /// 等效于libfdt的fdt_nop_property()函数。</para>
    /// </summary>
    /// <param name="property">The property to mark as NOP.<para>要标记为NOP的属性。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="property"/> is null.</exception>
    public void NopProperty(DeviceTreeProperty property)
    {
        if (property == null) throw new ArgumentNullException(nameof(property));
        property.IsNop = true;
    }

    /// <summary>
    /// Parses a Device Tree from binary DTB data.
    /// <para>从二进制DTB数据解析设备树。</para>
    /// </summary>
    /// <param name="data">The binary DTB data.<para>二进制DTB数据。</para></param>
    /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
    /// <exception cref="InvalidFormatException">The data is not a valid DTB.</exception>
    public static DeviceTree FromDtb(byte[] data)
    {
        return DtbFormat.Read(data);
    }

    /// <summary>
    /// Parses a Device Tree from binary DTB data.
    /// <para>从二进制DTB数据解析设备树。</para>
    /// </summary>
    /// <param name="data">The binary DTB data.<para>二进制DTB数据。</para></param>
    /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
    /// <exception cref="InvalidFormatException">The data is not a valid DTB.</exception>
    public static DeviceTree FromDtb(ReadOnlySpan<byte> data)
    {
        return DtbFormat.Read(data);
    }

    /// <summary>
    /// Parses a Device Tree from DTS source text.
    /// <para>从DTS源文本解析设备树。</para>
    /// </summary>
    /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
    /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
    /// <exception cref="InvalidFormatException">The text is not valid DTS.</exception>
    public static DeviceTree FromDts(string text)
    {
        return DtsFormat.Parse(text);
    }

    /// <summary>
    /// Parses a Device Tree from DTS source text with preprocessor support.
    /// <para>使用预处理器支持从DTS源文本解析设备树。</para>
    /// </summary>
    /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
    /// <param name="includePaths">
    /// Search paths for #include directives.
    /// <para>#include指令的搜索路径。</para>
    /// </param>
    /// <param name="defines">
    /// Predefined macro definitions.
    /// <para>预定义的宏定义。</para>
    /// </param>
    /// <returns>The parsed Device Tree.<para>解析后的设备树。</para></returns>
    /// <exception cref="InvalidFormatException">The text is not valid DTS or preprocessing fails.</exception>
    public static DeviceTree FromDts(string text, IEnumerable<string>? includePaths, Dictionary<string, string>? defines = null)
    {
        return DtsFormat.Parse(text, includePaths, defines);
    }

    /// <summary>
    /// Attempts to parse a Device Tree from binary DTB data.
    /// Returns true if parsing succeeds; otherwise, sets the exception parameter.
    /// <para>尝试从二进制DTB数据解析设备树。如果解析成功则返回true；否则设置异常参数。</para>
    /// </summary>
    /// <param name="data">The binary DTB data.<para>二进制DTB数据。</para></param>
    /// <param name="tree">The parsed Device Tree, or null if parsing fails.<para>解析后的设备树，如果解析失败则为null。</para></param>
    /// <returns>true if parsing succeeded; otherwise, false.<para>如果解析成功则为true；否则为false。</para></returns>
    public static bool TryFromDtb(byte[] data, out DeviceTree? tree)
    {
        try
        {
            tree = FromDtb(data);
            return true;
        }
        catch
        {
            tree = null;
            return false;
        }
    }

    /// <summary>
    /// Attempts to parse a Device Tree from DTS source text.
    /// Returns true if parsing succeeds; otherwise, sets the exception parameter.
    /// <para>尝试从DTS源文本解析设备树。如果解析成功则返回true；否则设置异常参数。</para>
    /// </summary>
    /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
    /// <param name="tree">The parsed Device Tree, or null if parsing fails.<para>解析后的设备树，如果解析失败则为null。</para></param>
    /// <returns>true if parsing succeeded; otherwise, false.<para>如果解析成功则为true；否则为false。</para></returns>
    public static bool TryFromDts(string text, out DeviceTree? tree)
    {
        try
        {
            tree = FromDts(text);
            return true;
        }
        catch
        {
            tree = null;
            return false;
        }
    }

    /// <summary>
    /// Attempts to parse a Device Tree from binary DTB data with detailed error information.
    /// <para>尝试从二进制DTB数据解析设备树，并提供详细错误信息。</para>
    /// </summary>
    /// <param name="data">The binary DTB data.<para>二进制DTB数据。</para></param>
    /// <param name="tree">The parsed Device Tree, or null if parsing fails.<para>解析后的设备树，如果解析失败则为null。</para></param>
    /// <param name="error">The exception that caused the failure, or null if parsing succeeded.<para>导致失败的异常，如果解析成功则为null。</para></param>
    /// <returns>true if parsing succeeded; otherwise, false.<para>如果解析成功则为true；否则为false。</para></returns>
    public static bool TryFromDtb(byte[] data, out DeviceTree? tree, out Exception? error)
    {
        try
        {
            tree = FromDtb(data);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            tree = null;
            error = ex;
            return false;
        }
    }

    /// <summary>
    /// Attempts to parse a Device Tree from DTS source text with detailed error information.
    /// <para>尝试从DTS源文本解析设备树，并提供详细错误信息。</para>
    /// </summary>
    /// <param name="text">The DTS source text.<para>DTS源文本。</para></param>
    /// <param name="tree">The parsed Device Tree, or null if parsing fails.<para>解析后的设备树，如果解析失败则为null。</para></param>
    /// <param name="error">The exception that caused the failure, or null if parsing succeeded.<para>导致失败的异常，如果解析成功则为null。</para></param>
    /// <returns>true if parsing succeeded; otherwise, false.<para>如果解析成功则为true；否则为false。</para></returns>
    public static bool TryFromDts(string text, out DeviceTree? tree, out Exception? error)
    {
        try
        {
            tree = FromDts(text);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            tree = null;
            error = ex;
            return false;
        }
    }

    /// <summary>
    /// Gets the number of memory reservation entries.
    /// Equivalent to libfdt's fdt_num_mem_rsvmap() function.
    /// <para>获取内存保留条目的数量。等效于libfdt的fdt_num_mem_rsvmap()函数。</para>
    /// </summary>
    public int MemoryReservationCount => MemoryReservations.Count;

    /// <summary>
    /// Checks if the device tree blob header is valid by verifying the magic number.
    /// Equivalent to libfdt's fdt_check_header() function.
    /// <para>通过验证魔数检查设备树blob头部是否有效。等效于libfdt的fdt_check_header()函数。</para>
    /// </summary>
    /// <param name="data">The binary DTB data to check.<para>要检查的二进制DTB数据。</para></param>
    /// <returns>true if the header is valid; otherwise, false.<para>如果头部有效则为true；否则为false。</para></returns>
    public static bool IsValidDtb(ReadOnlySpan<byte> data)
    {
        if (data.Length < FdtConstants.V1HeaderSize)
            return false;

        var magic = BinaryPrimitives.ReadUInt32BigEndian(data);
        return magic == FdtConstants.FdtMagic;
    }

    /// <summary>
    /// Checks if the device tree blob header is valid by verifying the magic number.
    /// <para>通过验证魔数检查设备树blob头部是否有效。</para>
    /// </summary>
    /// <param name="data">The binary DTB data to check.<para>要检查的二进制DTB数据。</para></param>
    /// <returns>true if the header is valid; otherwise, false.<para>如果头部有效则为true；否则为false。</para></returns>
    public static bool IsValidDtb(byte[] data)
    {
        if (data is null || data.Length < FdtConstants.V1HeaderSize)
            return false;

        return IsValidDtb(data.AsSpan());
    }

    /// <summary>
    /// Gets the total size of the DTB blob as declared in its header.
    /// Equivalent to libfdt's fdt_totalsize() macro.
    /// <para>获取DTB blob在其头部声明的总大小。等效于libfdt的fdt_totalsize()宏。</para>
    /// </summary>
    /// <param name="data">The binary DTB data.<para>二进制DTB数据。</para></param>
    /// <returns>The total size in bytes, or 0 if the data is invalid.<para>总大小（字节），如果数据无效则为0。</para></returns>
    public static uint GetDtbTotalSize(ReadOnlySpan<byte> data)
    {
        if (data.Length < 8)
            return 0;

        var magic = BinaryPrimitives.ReadUInt32BigEndian(data);
        if (magic != FdtConstants.FdtMagic)
            return 0;

        return BinaryPrimitives.ReadUInt32BigEndian(data.Slice(4));
    }

    /// <summary>
    /// Gets the FDT version from the DTB header.
    /// <para>从DTB头部获取FDT版本。</para>
    /// </summary>
    /// <param name="data">The binary DTB data.<para>二进制DTB数据。</para></param>
    /// <returns>The FDT version, or 0 if the data is invalid.<para>FDT版本，如果数据无效则为0。</para></returns>
    public static uint GetDtbVersion(ReadOnlySpan<byte> data)
    {
        if (data.Length < FdtConstants.V1HeaderSize)
            return 0;

        var magic = BinaryPrimitives.ReadUInt32BigEndian(data);
        if (magic != FdtConstants.FdtMagic)
            return 0;

        return BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20));
    }

    /// <summary>
    /// Serializes this Device Tree to binary DTB format.
    /// <para>将此设备树序列化为二进制DTB格式。</para>
    /// </summary>
    /// <returns>The binary DTB data.<para>二进制DTB数据。</para></returns>
    public byte[] ToDtb()
    {
        return DtbFormat.Write(this);
    }

    /// <summary>
    /// Converts this Device Tree to the specified FDT format version.
    /// <para>将此设备树转换为指定的FDT格式版本。</para>
    /// </summary>
    /// <param name="targetVersion">The target FDT version to convert to.<para>要转换到的目标FDT版本。</para></param>
    /// <returns>A new Device Tree instance converted to the target version.<para>转换为目标版本的新设备树实例。</para></returns>
    /// <exception cref="VersionException">The target version is not supported.</exception>
    /// <exception cref="InvalidFormatException">Conversion is not possible due to incompatible features.</exception>
    /// <example>
    /// <code>
    /// var tree = DeviceTree.FromDtb(oldDtbData);
    /// var converted = tree.ConvertToVersion(17);
    /// var newDtb = converted.ToDtb();
    /// </code>
    /// </example>
    public DeviceTree ConvertToVersion(uint targetVersion)
    {
        if (targetVersion < FdtConstants.FdtFirstSupportedVersion || targetVersion > FdtConstants.FdtLastSupportedVersion)
            throw new VersionException($"Target version {targetVersion} is not supported. Supported versions: {FdtConstants.FdtFirstSupportedVersion}-{FdtConstants.FdtLastSupportedVersion}");

        if (Version == targetVersion)
            return this;

        var converted = new DeviceTree
        {
            BootCpuId = BootCpuId,
            Version = targetVersion
        };

        foreach (var reservation in MemoryReservations)
            converted.MemoryReservations.Add(reservation);

        ConvertNode(Root, converted.Root, targetVersion);

        return converted;
    }

    private static void ConvertNode(DeviceTreeNode source, DeviceTreeNode target, uint targetVersion)
    {
        foreach (var prop in source.Properties)
        {
            if (targetVersion < 3 && prop.Name == "#address-cells")
                continue;
            if (targetVersion < 3 && prop.Name == "#size-cells")
                continue;
            if (targetVersion < 2 && prop.Name == "linux,phandle")
                continue;
            if (targetVersion < 17 && prop.Name == "__symbols__")
                continue;
            if (targetVersion < 16 && prop.Name == "__fixups__")
                continue;
            if (targetVersion < 16 && prop.Name == "__local_fixups__")
                continue;

            if (targetVersion < 2 && prop.Name == "phandle")
            {
                target.AddProperty(new DeviceTreeProperty("linux,phandle", prop.Value.ToArray()));
                continue;
            }

            if (targetVersion >= 2 && prop.Name == "linux,phandle")
            {
                var existingPhandle = target.Property("phandle");
                if (existingPhandle == null)
                    target.AddProperty(new DeviceTreeProperty("phandle", prop.Value.ToArray()));
                continue;
            }

            target.AddProperty(new DeviceTreeProperty(prop.Name, prop.Value.ToArray()));
        }

        foreach (var child in source.Children)
        {
            if (targetVersion < 17 && child.Name == "__symbols__")
                continue;
            if (targetVersion < 16 && child.Name == "__fixups__")
                continue;
            if (targetVersion < 16 && child.Name == "__local_fixups__")
                continue;

            var newChild = new DeviceTreeNode(child.Name, child.UnitAddress);
            target.AddChild(newChild);
            ConvertNode(child, newChild, targetVersion);
        }
    }

    /// <summary>
    /// Packs this Device Tree to use minimal space by removing alignment padding.
    /// This is similar to libfdt's fdt_pack() function.
    /// </summary>
    /// <returns>A new Device Tree packed to minimal size.</returns>
    public DeviceTree Pack()
    {
        var packed = new DeviceTree
        {
            BootCpuId = BootCpuId,
            Version = Version
        };

        foreach (var reservation in MemoryReservations)
            packed.MemoryReservations.Add(reservation);

        PackNode(Root, packed.Root);

        return packed;
    }

    private static void PackNode(DeviceTreeNode source, DeviceTreeNode target)
    {
        foreach (var prop in source.Properties)
            target.AddProperty(new DeviceTreeProperty(prop.Name, prop.Value.ToArray()));

        foreach (var child in source.Children)
        {
            var newChild = new DeviceTreeNode(child.Name, child.UnitAddress);
            target.AddChild(newChild);
            PackNode(child, newChild);
        }
    }

    /// <summary>Serializes this Device Tree to DTS source text.<para>将此设备树序列化为DTS源文本。</para></summary>
    /// <returns>The DTS source text.<para>DTS源文本。</para></returns>
    public string ToDts()
    {
        return DtsFormat.Write(this);
    }

    /// <summary>
    /// Serializes this Device Tree to DTS source text with the specified formatting options.
    /// <para>使用指定的格式选项将此设备树序列化为DTS源文本。</para>
    /// </summary>
    /// <param name="options">The formatting options.<para>格式选项。</para></param>
    /// <returns>The DTS source text.<para>DTS源文本。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.<para><paramref name="options"/>为null。</para></exception>
    public string ToDts(DtsWriteOptions options)
    {
        if (options is null)
            throw new ArgumentNullException(nameof(options));
        return DtsFormat.Write(this, options);
    }

    /// <summary>
    /// Creates a deep clone of this Device Tree.
    /// </summary>
    /// <returns>A new Device Tree that is a deep copy of this instance.</returns>
    public DeviceTree Clone()
    {
        var clone = new DeviceTree
        {
            BootCpuId = BootCpuId,
            Version = Version
        };

        foreach (var reservation in MemoryReservations)
            clone.MemoryReservations.Add(new MemoryReservation(reservation.Address, reservation.Size));

        CloneNode(Root, clone.Root);

        return clone;
    }

    private static void CloneNode(DeviceTreeNode source, DeviceTreeNode target)
    {
        foreach (var prop in source.Properties)
            target.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));

        foreach (var child in source.Children)
        {
            var newChild = new DeviceTreeNode(child.Name, child.UnitAddress);
            target.AddChild(newChild);
            CloneNode(child, newChild);
        }
    }

    /// <summary>Loads a Device Tree from a DTB file.<para>从DTB文件加载设备树。</para></summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    /// <returns>The loaded Device Tree.<para>加载的设备树。</para></returns>
    public static DeviceTree LoadDtbFile(string path)
    {
        var data = System.IO.File.ReadAllBytes(path);
        return FromDtb(data);
    }

    /// <summary>Loads a Device Tree from a DTS file.<para>从DTS文件加载设备树。</para></summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    /// <returns>The loaded Device Tree.<para>加载的设备树。</para></returns>
    public static DeviceTree LoadDtsFile(string path)
    {
        var text = System.IO.File.ReadAllText(path);
        return FromDts(text);
    }

    /// <summary>
    /// Loads a Device Tree from a DTS file with preprocessor support.
    /// <para>使用预处理器支持从DTS文件加载设备树。</para>
    /// </summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    /// <param name="includePaths">
    /// Additional search paths for #include directives.
    /// <para>#include指令的额外搜索路径。</para>
    /// </param>
    /// <param name="defines">
    /// Predefined macro definitions.
    /// <para>预定义的宏定义。</para>
    /// </param>
    /// <returns>The loaded Device Tree.<para>加载的设备树。</para></returns>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidFormatException">The file is not valid DTS or preprocessing fails.</exception>
    public static DeviceTree LoadDtsFile(string path, IEnumerable<string>? includePaths, Dictionary<string, string>? defines = null)
    {
        return DtsFormat.ParseFile(path, includePaths, defines);
    }

    /// <summary>
    /// Saves this Device Tree to a DTB file.
    /// <para>将此设备树保存到DTB文件。</para>
    /// </summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    public void SaveDtbFile(string path)
    {
        var data = ToDtb();
        System.IO.File.WriteAllBytes(path, data);
    }

    /// <summary>
    /// Saves this Device Tree to a DTS file.
    /// <para>将此设备树保存到DTS文件。</para>
    /// </summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    public void SaveDtsFile(string path)
    {
        var text = ToDts();
        System.IO.File.WriteAllText(path, text);
    }

    /// <summary>
    /// Determines whether this Device Tree equals another.
    /// <para>确定此设备树是否等于另一个设备树。</para>
    /// </summary>
    /// <param name="other">The other Device Tree to compare.<para>要比较的另一个设备树。</para></param>
    /// <returns>true if the trees are equal; otherwise, false.<para>如果设备树相等则返回true，否则返回false。</para></returns>
    public bool Equals(DeviceTree? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (Version != other.Version) return false;
        if (BootCpuId != other.BootCpuId) return false;
        if (MemoryReservations.Count != other.MemoryReservations.Count) return false;
        return Root.DeepEquals(other.Root);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as DeviceTree);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        int hash = 17;
        hash = hash * 31 + (int)Version;
        hash = hash * 31 + (int)BootCpuId;
        hash = hash * 31 + (Root?.GetHashCode() ?? 0);
        return hash;
    }

    /// <summary>
    /// Returns a string representation of this Device Tree.
    /// <para>返回此设备树的字符串表示。</para>
    /// </summary>
    /// <returns>A string describing the tree with node count and version.<para>描述树的字符串，包含节点数量和版本。</para></returns>
    public override string ToString()
    {
        return $"DeviceTree (v{Version}, {NodeCount} nodes)";
    }

    #region Async Operations

    /// <summary>
    /// Loads a Device Tree from a DTB file asynchronously.
    /// <para>异步从DTB文件加载设备树。</para>
    /// </summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    /// <param name="cancellationToken">The cancellation token.<para>取消令牌。</para></param>
    /// <returns>The loaded Device Tree.<para>加载的设备树。</para></returns>
    public static async Task<DeviceTree> LoadDtbFileAsync(string path, System.Threading.CancellationToken cancellationToken = default)
    {
        var data = await AsyncFileHelper.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        return FromDtb(data);
    }

    /// <summary>
    /// Loads a Device Tree from a DTS file asynchronously.
    /// <para>异步从DTS文件加载设备树。</para>
    /// </summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    /// <param name="cancellationToken">The cancellation token.<para>取消令牌。</para></param>
    /// <returns>The loaded Device Tree.<para>加载的设备树。</para></returns>
    public static async Task<DeviceTree> LoadDtsFileAsync(string path, System.Threading.CancellationToken cancellationToken = default)
    {
        var text = await AsyncFileHelper.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return FromDts(text);
    }

    /// <summary>
    /// Saves this Device Tree to a DTB file asynchronously.
    /// <para>异步将此设备树保存到DTB文件。</para>
    /// </summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    /// <param name="cancellationToken">The cancellation token.<para>取消令牌。</para></param>
    /// <returns>A task representing the asynchronous operation.<para>表示异步操作的任务。</para></returns>
    public async Task SaveDtbFileAsync(string path, System.Threading.CancellationToken cancellationToken = default)
    {
        var data = ToDtb();
        await AsyncFileHelper.WriteAllBytesAsync(path, data, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Saves this Device Tree to a DTS file asynchronously.
    /// <para>异步将此设备树保存到DTS文件。</para>
    /// </summary>
    /// <param name="path">The file path.<para>文件路径。</para></param>
    /// <param name="cancellationToken">The cancellation token.<para>取消令牌。</para></param>
    /// <returns>A task representing the asynchronous operation.<para>表示异步操作的任务。</para></returns>
    public async Task SaveDtsFileAsync(string path, System.Threading.CancellationToken cancellationToken = default)
    {
        var text = ToDts();
        await AsyncFileHelper.WriteAllTextAsync(path, text, cancellationToken).ConfigureAwait(false);
    }

    #endregion
}
