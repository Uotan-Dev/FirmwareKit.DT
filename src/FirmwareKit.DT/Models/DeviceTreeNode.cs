namespace FirmwareKit.DT.Models;

/// <summary>
/// Represents a node in a Device Tree, containing properties and child nodes.
/// <para>表示设备树中的一个节点，包含属性和子节点。</para>
/// </summary>
public sealed class DeviceTreeNode : IEquatable<DeviceTreeNode>
{
    private readonly List<DeviceTreeProperty> _properties = new();
    private readonly List<DeviceTreeNode> _children = new();
    private readonly List<string> _labels = new();
    private Dictionary<string, DeviceTreeProperty>? _propertyIndex;
    private Dictionary<string, DeviceTreeNode>? _childIndex;
    private bool _indicesBuilt;
    private readonly object _indexLock = new();
    private WeakReference<DeviceTree>? _owner;
    private string? _cachedPath;
    private int _suppressIndexUpdates;

    /// <summary>
    /// Suppresses index updates temporarily. Call SuppressIndexUpdates(false) to resume.
    /// <para>临时抑制索引更新。调用SuppressIndexUpdates(false)恢复。</para>
    /// </summary>
    /// <param name="suppress">true to suppress, false to resume.<para>true表示抑制，false表示恢复。</para></param>
    public void SuppressIndexUpdates(bool suppress)
    {
        if (suppress)
        {
            _suppressIndexUpdates++;
        }
        else if (_suppressIndexUpdates > 0)
        {
            _suppressIndexUpdates--;
        }
    }

    /// <summary>
    /// Adds a property directly without triggering cache invalidation.
    /// Should only be used during batch operations like parsing.
    /// </summary>
    internal void AddPropertyDirect(DeviceTreeProperty property)
    {
        _properties.Add(property);
    }

    /// <summary>
    /// Adds a child node directly without triggering cache invalidation.
    /// Should only be used during batch operations like parsing.
    /// </summary>
    internal DeviceTreeNode AddChildDirect(string name, string? unitAddress)
    {
        var child = new DeviceTreeNode(name, unitAddress) { Parent = this };
        _children.Add(child);
        return child;
    }

    internal void SetOwner(DeviceTree? owner)
    {
        if (owner == null)
        {
            _owner = null;
        }
        else
        {
            _owner = new WeakReference<DeviceTree>(owner);
        }
    }

    internal void InvalidateOwnerCache()
    {
        if (_owner != null && _owner.TryGetTarget(out var owner))
        {
            if (!owner.IsBatchUpdating)
            {
                owner.InvalidateCaches();
            }
        }
    }

    private void InvalidatePathCache()
    {
        if (_suppressIndexUpdates > 0)
            return;

        var stack = new Stack<DeviceTreeNode>();
        stack.Push(this);

        while (stack.Count > 0)
        {
            var node = stack.Pop();
            node._cachedPath = null;

            // Push children in reverse order to maintain order
            for (int i = node._children.Count - 1; i >= 0; i--)
            {
                stack.Push(node._children[i]);
            }
        }
    }

    /// <summary>
    /// Gets the node name (without the unit address).
    /// <para>获取节点名称（不含单元地址）。</para>
    /// </summary>
    public string Name { get; internal set; }

    /// <summary>
    /// Gets the unit address portion of the node name, or null if not present.
    /// <para>获取节点名称中的单元地址部分，如果不存在则返回null。</para>
    /// </summary>
    public string? UnitAddress { get; internal set; }

    /// <summary>
    /// Gets or sets the comment text that precedes this node in DTS source.
    /// <para>获取或设置在DTS源中位于此节点之前的注释文本。</para>
    /// </summary>
    public string? PrecedingComment { get; set; }

    /// <summary>
    /// Gets the list of labels attached to this node.
    /// Labels are defined in DTS with the syntax "label: node@addr { ... }".
    /// <para>获取附加到此节点的标签列表。标签在DTS中使用"label: node@addr { ... }"语法定义。</para>
    /// </summary>
    public IReadOnlyList<string> Labels => _labels;

    /// <summary>
    /// Adds a label to this node.
    /// <para>向此节点添加标签。</para>
    /// </summary>
    /// <param name="label">The label to add.<para>要添加的标签。</para></param>
    /// <returns>This node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is null.</exception>
    public DeviceTreeNode AddLabel(string label)
    {
        if (label == null) throw new ArgumentNullException(nameof(label));
        if (!_labels.Contains(label))
            _labels.Add(label);
        return this;
    }

    /// <summary>
    /// Removes a label from this node.
    /// <para>从此节点移除标签。</para>
    /// </summary>
    /// <param name="label">The label to remove.<para>要移除的标签。</para></param>
    /// <returns>true if the label was removed; false if it was not found.<para>如果标签被移除则返回true，否则返回false。</para></returns>
    public bool RemoveLabel(string label)
    {
        return _labels.Remove(label);
    }

    /// <summary>
    /// Determines whether this node has the specified label.
    /// <para>确定此节点是否具有指定的标签。</para>
    /// </summary>
    /// <param name="label">The label to check.<para>要检查的标签。</para></param>
    /// <returns>true if the node has the label; otherwise, false.<para>如果节点具有该标签则返回true，否则返回false。</para></returns>
    public bool HasLabel(string label)
    {
        return _labels.Contains(label);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this node is marked as NOP in the DTB binary format.
    /// When set to true, the node will be written as an FDT_NOP token instead of FDT_BEGIN_NODE.
    /// This is equivalent to libfdt's fdt_nop_node() function.
    /// <para>获取或设置一个值，指示此节点在DTB二进制格式中是否被标记为NOP。设置为true时，
    /// 节点将被写为FDT_NOP令牌而不是FDT_BEGIN_NODE。这等效于libfdt的fdt_nop_node()函数。</para>
    /// </summary>
    public bool IsNop { get; set; }

    /// <summary>
    /// Gets or sets the parent node, or null for the root node.
    /// <para>获取或设置父节点，根节点的父节点为null。</para>
    /// </summary>
    public DeviceTreeNode? Parent
    {
        get => _parent;
        internal set
        {
            if (_parent != value)
            {
                _parent = value;
                InvalidatePathCache();
            }
        }
    }
    private DeviceTreeNode? _parent;

    private uint? _phandle;

    /// <summary>
    /// Gets or sets the phandle value for this node, used for cross-referencing.
    /// <para>获取或设置此节点的phandle值，用于交叉引用。</para>
    /// </summary>
    public uint? Phandle
    {
        get
        {
            if (_phandle.HasValue)
                return _phandle;

            // Lazy load from properties
            var phandleProp = Property("phandle") ?? Property("linux,phandle");
            if (phandleProp != null && phandleProp.Length >= 4)
            {
                _phandle = phandleProp.AsUInt32();
                return _phandle;
            }
            return null;
        }
        set => _phandle = value;
    }

    /// <summary>
    /// Gets the list of properties attached to this node.
    /// <para>获取附加到此节点的属性列表。</para>
    /// </summary>
    public IReadOnlyList<DeviceTreeProperty> Properties => _properties;

    /// <summary>
    /// Gets the list of child nodes.
    /// <para>获取子节点列表。</para>
    /// </summary>
    public IReadOnlyList<DeviceTreeNode> Children => _children;

    /// <summary>
    /// Gets the full name including the unit address (e.g., "serial@10000").
    /// <para>获取包含单元地址的完整名称（例如："serial@10000"）。</para>
    /// </summary>
    public string FullName => string.IsNullOrEmpty(UnitAddress) ? Name : $"{Name}@{UnitAddress}";

    /// <summary>
    /// Gets the full path from the root to this node (e.g., "/soc@0/serial@10000").
    /// <para>获取从根节点到此节点的完整路径（例如："/soc@0/serial@10000"）。</para>
    /// </summary>
    public string Path
    {
        get
        {
            if (_cachedPath != null)
                return _cachedPath;

            if (Parent is null)
                return _cachedPath = "/";

            var parts = new List<string>();
            var node = this;
            while (node is not null && node.Parent is not null)
            {
                parts.Insert(0, node.FullName);
                node = node.Parent;
            }

            return _cachedPath = "/" + string.Join("/", parts);
        }
    }

    /// <summary>
    /// Gets the root node of the tree.
    /// <para>获取树的根节点。</para>
    /// </summary>
    public DeviceTreeNode? Root
    {
        get
        {
            var node = this;
            while (node.Parent is not null)
                node = node.Parent;
            return node;
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DeviceTreeNode"/> class with the specified name.
    /// <para>使用指定的名称初始化<see cref="DeviceTreeNode"/>类的新实例。</para>
    /// </summary>
    /// <param name="name">The node name.<para>节点名称。</para></param>
    /// <param name="unitAddress">The optional unit address.<para>可选的单元地址。</para></param>
    public DeviceTreeNode(string name, string? unitAddress = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        UnitAddress = unitAddress;
    }

    /// <summary>
    /// Initializes a new empty <see cref="DeviceTreeNode"/> (for root nodes).
    /// <para>初始化一个新的空<see cref="DeviceTreeNode"/>（用于根节点）。</para>
    /// </summary>
    public DeviceTreeNode()
    {
        Name = string.Empty;
    }

    private void BuildIndices()
    {
        if (_indicesBuilt) return;
        lock (_indexLock)
        {
            if (_indicesBuilt) return;
            _propertyIndex = _properties.ToDictionary(p => p.Name);
            _childIndex = new Dictionary<string, DeviceTreeNode>();
            foreach (var child in _children)
            {
                _childIndex[child.Name] = child;
                if (!string.IsNullOrEmpty(child.UnitAddress))
                {
                    _childIndex[child.FullName] = child;
                }
            }
            _indicesBuilt = true;
        }
    }

    private void InvalidateIndices()
    {
        if (_suppressIndexUpdates > 0)
            return;

        _indicesBuilt = false;
        _propertyIndex = null;
        _childIndex = null;
    }

    /// <summary>
    /// Builds indices for faster property and child node lookups.
    /// <para>为更快的属性和子节点查找构建索引。</para>
    /// This is automatically called on first access, but can be called explicitly
    /// to optimize performance when multiple lookups are expected.
    /// </summary>
    public void EnsureIndicesBuilt()
    {
        BuildIndices();
    }

    /// <summary>
    /// Builds indices for this node and all descendant nodes recursively.
    /// <para>递归为此节点及其所有子节点构建索引。</para>
    /// </summary>
    public void EnsureAllIndicesBuilt()
    {
        BuildIndices();
        foreach (var child in _children)
        {
            child.EnsureAllIndicesBuilt();
        }
    }

    /// <summary>
    /// Finds a property by name.
    /// <para>按名称查找属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <returns>The property, or null if not found.<para>找到的属性，如果未找到则返回null。</para></returns>
    public DeviceTreeProperty? Property(string name)
    {
        if (_indicesBuilt && _propertyIndex != null)
        {
            _propertyIndex.TryGetValue(name, out var result);
            return result;
        }
        return _properties.FirstOrDefault(p => p.Name == name);
    }

    /// <summary>
    /// Gets a required property by name, throwing if not found.
    /// <para>按名称获取必需的属性，如果未找到则抛出异常。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <returns>The property.<para>属性。</para></returns>
    /// <exception cref="PropertyNotFoundException">The property is not found.</exception>
    public DeviceTreeProperty RequiredProperty(string name)
    {
        return Property(name) ?? throw new PropertyNotFoundException(FullName, name);
    }

    /// <summary>
    /// Determines whether this node has a property with the specified name.
    /// <para>确定此节点是否具有指定名称的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <returns>true if the property exists; otherwise, false.<para>如果属性存在则返回true，否则返回false。</para></returns>
    public bool HasProperty(string name)
    {
        if (_indicesBuilt && _propertyIndex != null)
        {
            return _propertyIndex.ContainsKey(name);
        }
        return _properties.Any(p => p.Name == name);
    }

    /// <summary>
    /// Adds or replaces a property on this node.
    /// <para>在此节点上添加或替换属性。</para>
    /// </summary>
    /// <param name="property">The property to add.<para>要添加的属性。</para></param>
    /// <returns>This node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
    public DeviceTreeNode AddProperty(DeviceTreeProperty property)
    {
        if (property is null)
            throw new ArgumentNullException(nameof(property));

        InvalidateIndices();
        InvalidateOwnerCache();
        var existing = _properties.FirstOrDefault(p => p.Name == property.Name);
        if (existing is not null)
            _properties.Remove(existing);

        _properties.Add(property);
        return this;
    }

    /// <summary>
    /// Sets a property value by name, creating or replacing as needed.
    /// <para>按名称设置属性值，根据需要创建或替换。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="value">The raw value bytes.<para>原始值字节。</para></param>
    /// <returns>This node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
    public DeviceTreeNode SetProperty(string name, byte[] value)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (value is null)
            throw new ArgumentNullException(nameof(value));

        InvalidateIndices();
        InvalidateOwnerCache();
        var existing = _properties.FirstOrDefault(p => p.Name == name);
        if (existing is not null)
        {
            existing.SetValue(value);
        }
        else
        {
            _properties.Add(new DeviceTreeProperty(name, value));
        }
        return this;
    }

    /// <summary>
    /// Sets a string property by name.
    /// <para>按名称设置字符串属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="value">The string value.<para>字符串值。</para></param>
    /// <returns>This node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
    public DeviceTreeNode SetPropertyString(string name, string value)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (value is null)
            throw new ArgumentNullException(nameof(value));

        InvalidateOwnerCache();
        var existing = _properties.FirstOrDefault(p => p.Name == name);
        if (existing is not null)
        {
            existing.SetString(value);
        }
        else
        {
            _properties.Add(DeviceTreeProperty.CreateString(name, value));
        }
        return this;
    }

    /// <summary>
    /// Sets a string list property by name, creating a null-separated list of strings.
    /// <para>按名称设置字符串列表属性，创建以null分隔的字符串列表。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="values">The string values.<para>字符串值。</para></param>
    /// <returns>This node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="values"/> is null.<para><paramref name="name"/>或<paramref name="values"/>为null。</para></exception>
    public DeviceTreeNode SetPropertyString(string name, params string[] values)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (values is null)
            throw new ArgumentNullException(nameof(values));

        InvalidateOwnerCache();
        var existing = _properties.FirstOrDefault(p => p.Name == name);
        if (existing is not null)
        {
            existing.SetValue(DeviceTreeProperty.CreateStringList(name, values).AsBytes());
        }
        else
        {
            _properties.Add(DeviceTreeProperty.CreateStringList(name, values));
        }
        return this;
    }

    /// <summary>
    /// Sets a cell list property by name.
    /// <para>按名称设置单元格列表属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="cells">The cell values.<para>单元格值。</para></param>
    /// <returns>This node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
    public DeviceTreeNode SetPropertyCells(string name, params uint[] cells)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (cells is null)
            throw new ArgumentNullException(nameof(cells));

        InvalidateOwnerCache();
        var existing = _properties.FirstOrDefault(p => p.Name == name);
        if (existing is not null)
        {
            existing.SetCells(cells);
        }
        else
        {
            _properties.Add(DeviceTreeProperty.CreateCells(name, cells));
        }
        return this;
    }

    /// <summary>
    /// Removes a property by name.
    /// <para>按名称移除属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <returns>true if the property was removed; false if it was not found.<para>如果属性被移除则返回true，否则返回false。</para></returns>
    public bool RemoveProperty(string name)
    {
        InvalidateIndices();
        InvalidateOwnerCache();
        var prop = _properties.FirstOrDefault(p => p.Name == name);
        return prop is not null && _properties.Remove(prop);
    }

    /// <summary>
    /// Removes a property by name and returns the removed property.
    /// <para>按名称移除属性并返回被移除的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <returns>The removed property, or null if not found.<para>被移除的属性，如果未找到则返回null。</para></returns>
    public DeviceTreeProperty? RemovePropertyAndReturn(string name)
    {
        InvalidateIndices();
        InvalidateOwnerCache();
        var prop = _properties.FirstOrDefault(p => p.Name == name);
        if (prop is not null && _properties.Remove(prop))
        {
            return prop;
        }
        return null;
    }

    /// <summary>
    /// Removes all properties from this node.
    /// <para>从此节点移除所有属性。</para>
    /// </summary>
    public void ClearProperties()
    {
        if (_properties.Count == 0)
            return;

        InvalidateIndices();
        InvalidateOwnerCache();
        _properties.Clear();
    }

    /// <summary>
    /// Removes all child nodes from this node.
    /// <para>从此节点移除所有子节点。</para>
    /// </summary>
    public void ClearChildren()
    {
        if (_children.Count == 0)
            return;

        InvalidateIndices();
        InvalidateOwnerCache();

        // Clear parent references before removing
        foreach (var child in _children)
        {
            child.Parent = null;
        }
        _children.Clear();
    }

    /// <summary>
    /// Removes a child node by name.
    /// <para>按名称移除子节点。</para>
    /// </summary>
    /// <param name="name">The child node name (with or without unit address).<para>子节点名称（包含或不包含单元地址）。</para></param>
    /// <returns>true if the child node was removed; false if it was not found.<para>如果子节点被移除则返回true，否则返回false。</para></returns>
    public bool RemoveChild(string name)
    {
        InvalidateIndices();
        InvalidateOwnerCache();
        var child = _children.FirstOrDefault(c => c.Name == name || c.FullName == name);
        if (child is not null)
        {
            child.Parent = null;
            return _children.Remove(child);
        }
        return false;
    }

    /// <summary>
    /// Removes a child node by name and returns the removed node.
    /// <para>按名称移除子节点并返回被移除的节点。</para>
    /// </summary>
    /// <param name="name">The child node name (with or without unit address).<para>子节点名称（包含或不包含单元地址）。</para></param>
    /// <returns>The removed child node, or null if not found.<para>被移除的子节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? RemoveChildAndReturn(string name)
    {
        InvalidateIndices();
        InvalidateOwnerCache();
        var child = _children.FirstOrDefault(c => c.Name == name || c.FullName == name);
        if (child is not null && _children.Remove(child))
        {
            child.Parent = null;
            return child;
        }
        return null;
    }

    /// <summary>
    /// Removes a specific child node.
    /// <para>移除指定的子节点。</para>
    /// </summary>
    /// <param name="child">The child node to remove.<para>要移除的子节点。</para></param>
    /// <returns>true if the child node was removed; false if it was not found.<para>如果子节点被移除则返回true，否则返回false。</para></returns>
    public bool RemoveChild(DeviceTreeNode child)
    {
        if (child == null)
            throw new ArgumentNullException(nameof(child));

        InvalidateIndices();
        InvalidateOwnerCache();

        if (_children.Remove(child))
        {
            child.Parent = null;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Removes this node from its parent.
    /// <para>将此节点从其父节点移除。</para>
    /// </summary>
    /// <returns>true if the node was removed; false if it has no parent.<para>如果节点被移除则返回true，如果没有父节点则返回false。</para></returns>
    public bool RemoveFromParent()
    {
        if (Parent == null)
            return false;

        return Parent.RemoveChild(this);
    }

    /// <summary>
    /// Removes this node and all its descendants from the tree.
    /// <para>将此节点及其所有后代从树中移除。</para>
    /// </summary>
    /// <returns>true if the node was removed; false if it has no parent.<para>如果节点被移除则返回true，如果没有父节点则返回false。</para></returns>
    public bool RemoveRecursive()
    {
        if (Parent == null)
            return false;

        // First remove all children recursively
        foreach (var child in _children.ToArray()) // ToArray to avoid modification during iteration
        {
            child.RemoveRecursive();
        }

        // Then remove this node from parent
        return Parent.RemoveChild(this);
    }

    /// <summary>
    /// Marks this node as a NOP (no operation) placeholder in the DTB binary format.
    /// Equivalent to libfdt's fdt_nop_node() function.
    /// <para>将此节点在DTB二进制格式中标记为NOP（无操作）占位符。等效于libfdt的fdt_nop_node()函数。</para>
    /// </summary>
    public void MarkAsNop()
    {
        IsNop = true;
    }

    /// <summary>
    /// Removes the NOP marking from this node.
    /// <para>从此节点移除NOP标记。</para>
    /// </summary>
    public void UnmarkNop()
    {
        IsNop = false;
    }

    /// <summary>
    /// Gets a child node by name, throwing if not found.
    /// <para>按名称获取子节点，如果未找到则抛出异常。</para>
    /// </summary>
    /// <param name="name">The child node name (with or without unit address).<para>子节点名称（包含或不包含单元地址）。</para></param>
    /// <returns>The child node.<para>子节点。</para></returns>
    /// <exception cref="NodeNotFoundException">The child node is not found.</exception>
    public DeviceTreeNode Child(string name)
    {
        return _children.FirstOrDefault(c => c.Name == name || c.FullName == name)
            ?? throw new NodeNotFoundException($"{Path}/{name}");
    }

    /// <summary>
    /// Gets a child node by name, throwing if not found.
    /// <para>按名称获取子节点，如果未找到则抛出异常。</para>
    /// This is an alias for <see cref="Child"/> to provide a more consistent naming pattern.
    /// </summary>
    /// <param name="name">The child node name (with or without unit address).<para>子节点名称（包含或不包含单元地址）。</para></param>
    /// <returns>The child node.<para>子节点。</para></returns>
    /// <exception cref="NodeNotFoundException">The child node is not found.</exception>
    public DeviceTreeNode GetChild(string name) => Child(name);

    /// <summary>
    /// Finds a child node by name.
    /// <para>按名称查找子节点。</para>
    /// </summary>
    /// <param name="name">The child node name.<para>子节点名称。</para></param>
    /// <returns>The child node, or null if not found.<para>找到的子节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindChild(string name)
    {
        if (_indicesBuilt && _childIndex != null)
        {
            if (_childIndex.TryGetValue(name, out var result))
                return result;
        }
        return _children.FirstOrDefault(c => c.Name == name || c.FullName == name);
    }

    /// <summary>
    /// Gets a required property by name, throwing if not found.
    /// <para>按名称获取必需的属性，如果未找到则抛出异常。</para>
    /// This is an alias for <see cref="RequiredProperty"/> to provide a more consistent naming pattern.
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <returns>The property.<para>属性。</para></returns>
    /// <exception cref="PropertyNotFoundException">The property is not found.</exception>
    public DeviceTreeProperty GetProperty(string name) => RequiredProperty(name);

    /// <summary>
    /// Finds a child node by its full name (including unit address).
    /// <para>按完整名称（包含单元地址）查找子节点。</para>
    /// </summary>
    /// <param name="fullName">The full name (e.g., "serial@10000").<para>完整名称（例如："serial@10000"）。</para></param>
    /// <returns>The child node, or null if not found.<para>找到的子节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindChildByFullName(string fullName)
    {
        if (_indicesBuilt && _childIndex != null)
        {
            if (_childIndex.TryGetValue(fullName, out var result))
                return result;
        }
        return _children.FirstOrDefault(c => c.FullName == fullName);
    }

    /// <summary>
    /// Adds a child node to this node.
    /// <para>向此节点添加子节点。</para>
    /// </summary>
    /// <param name="child">The child node to add.<para>要添加的子节点。</para></param>
    /// <returns>This node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="child"/> is null.</exception>
    public DeviceTreeNode AddChild(DeviceTreeNode child)
    {
        InvalidateIndices();
        InvalidateOwnerCache();
        if (child is null) throw new ArgumentNullException(nameof(child));

        child.Parent = this;
        _children.Add(child);
        return this;
    }

    /// <summary>
    /// Creates and adds a new child node.
    /// <para>创建并添加新的子节点。</para>
    /// </summary>
    /// <param name="name">The child node name.<para>子节点名称。</para></param>
    /// <param name="unitAddress">The optional unit address.<para>可选的单元地址。</para></param>
    /// <returns>The newly created child node.<para>新创建的子节点。</para></returns>
    public DeviceTreeNode AddChild(string name, string? unitAddress = null)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));

        InvalidateIndices();
        InvalidateOwnerCache();
        var child = new DeviceTreeNode(name, unitAddress) { Parent = this };
        _children.Add(child);
        return child;
    }

    /// <summary>
    /// Finds a node by path relative to the root.
    /// <para>按相对于根节点的路径查找节点。</para>
    /// </summary>
    /// <param name="path">The path (e.g., "soc@0/serial@10000").<para>路径（例如："soc@0/serial@10000"）。</para></param>
    /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindNode(string path)
    {
        if (string.IsNullOrEmpty(path) || path == "/")
            return Root;

        var parts = path.TrimStart('/').Split('/');
        DeviceTreeNode? current = Root;

        foreach (var part in parts)
        {
            if (string.IsNullOrEmpty(part)) continue;
            if (current is null) return null;

            current = current.FindChildByFullName(part) ?? current.FindChild(part);
        }

        return current;
    }

    /// <summary>
    /// Finds all descendant nodes matching the specified name.
    /// <para>查找所有匹配指定名称的后代节点。</para>
    /// </summary>
    /// <param name="name">The node name to search for.<para>要搜索的节点名称。</para></param>
    /// <returns>An enumerable of matching nodes.<para>匹配节点的枚举。</para></returns>
    public IEnumerable<DeviceTreeNode> FindAllNodes(string name)
    {
        var stack = new Stack<DeviceTreeNode>(_children);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.Name == name || node.FullName == name)
                yield return node;
            for (int i = node._children.Count - 1; i >= 0; i--)
            {
                stack.Push(node._children[i]);
            }
        }
    }

    /// <summary>
    /// Finds a node by its phandle value.
    /// <para>按phandle值查找节点。</para>
    /// </summary>
    /// <param name="phandle">The phandle value to search for.<para>要搜索的phandle值。</para></param>
    /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindNodeByPhandle(uint phandle)
    {
        if (Phandle == phandle)
            return this;

        var stack = new Stack<DeviceTreeNode>(_children);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.Phandle == phandle)
                return node;
            for (int i = node._children.Count - 1; i >= 0; i--)
            {
                stack.Push(node._children[i]);
            }
        }

        return null;
    }

    /// <summary>
    /// Returns all descendant nodes (not including this node).
    /// <para>返回所有后代节点（不包含此节点）。</para>
    /// </summary>
    /// <returns>An enumerable of descendant nodes.<para>后代节点的枚举。</para></returns>
    public IEnumerable<DeviceTreeNode> Descendants()
    {
        var stack = new Stack<DeviceTreeNode>(_children);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            yield return node;
            // Push children in reverse order to maintain original order
            for (int i = node._children.Count - 1; i >= 0; i--)
            {
                stack.Push(node._children[i]);
            }
        }
    }

    /// <summary>
    /// Returns all nodes in the subtree including this node.
    /// <para>返回子树中所有节点（包含此节点）。</para>
    /// </summary>
    /// <returns>An enumerable of all nodes.<para>所有节点的枚举。</para></returns>
    public IEnumerable<DeviceTreeNode> AllNodes()
    {
        yield return this;
        var stack = new Stack<DeviceTreeNode>(_children);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            yield return node;
            for (int i = node._children.Count - 1; i >= 0; i--)
            {
                stack.Push(node._children[i]);
            }
        }
    }

    /// <summary>
    /// Returns all descendant nodes using a breadth-first, non-recursive traversal.
    /// This prevents <see cref="StackOverflowException"/> on very deep trees.
    /// <para>使用广度优先的非递归遍历返回所有后代节点。这可以防止在非常深的树上发生<see cref="StackOverflowException"/>。</para>
    /// </summary>
    /// <returns>An enumerable of descendant nodes in breadth-first order.<para>按广度优先顺序排列的后代节点的可枚举集合。</para></returns>
    public IEnumerable<DeviceTreeNode> DescendantsNonRecursive()
    {
        var queue = new Queue<DeviceTreeNode>(_children);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            yield return node;
            foreach (var child in node._children)
            {
                queue.Enqueue(child);
            }
        }
    }

    /// <summary>
    /// Returns all nodes in the subtree including this node using a breadth-first, non-recursive traversal.
    /// This prevents <see cref="StackOverflowException"/> on very deep trees.
    /// <para>使用广度优先的非递归遍历返回子树中所有节点（包含此节点）。这可以防止在非常深的树上发生<see cref="StackOverflowException"/>。</para>
    /// </summary>
    /// <returns>An enumerable of all nodes in breadth-first order.<para>按广度优先顺序排列的所有节点的可枚举集合。</para></returns>
    public IEnumerable<DeviceTreeNode> AllNodesNonRecursive()
    {
        yield return this;
        var queue = new Queue<DeviceTreeNode>(_children);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            yield return node;
            foreach (var child in node._children)
            {
                queue.Enqueue(child);
            }
        }
    }

    /// <summary>
    /// Finds a node by path relative to the root using a non-recursive algorithm.
    /// This prevents <see cref="StackOverflowException"/> on very deep trees.
    /// <para>使用非递归算法按相对于根节点的路径查找节点。这可以防止在非常深的树上发生<see cref="StackOverflowException"/>。</para>
    /// </summary>
    /// <param name="path">The path (e.g., "soc@0/serial@10000").<para>路径（例如："soc@0/serial@10000"）。</para></param>
    /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则返回null。</para></returns>
    public DeviceTreeNode? FindNodeNonRecursive(string path)
    {
        if (string.IsNullOrEmpty(path) || path == "/")
            return Root;

        var parts = path.TrimStart('/').Split('/');
        DeviceTreeNode? current = Root;

        foreach (var part in parts)
        {
            if (string.IsNullOrEmpty(part)) continue;
            if (current is null) return null;

            current = current.FindChildByFullName(part) ?? current.FindChild(part);
        }

        return current;
    }

    /// <summary>
    /// Gets the #address-cells property value, defaulting to 2.
    /// <para>获取#address-cells属性值，默认为2。</para>
    /// </summary>
    public uint AddressCells
    {
        get
        {
            var prop = Property("#address-cells");
            return prop?.AsUInt32() ?? 2;
        }
    }

    /// <summary>
    /// Gets the #size-cells property value, defaulting to 1.
    /// <para>获取#size-cells属性值，默认为1。</para>
    /// </summary>
    public uint SizeCells
    {
        get
        {
            var prop = Property("#size-cells");
            return prop?.AsUInt32() ?? 1;
        }
    }

    /// <summary>
    /// Gets the #interrupt-cells property value, defaulting to 0.
    /// <para>获取#interrupt-cells属性值，默认为0。</para>
    /// </summary>
    public uint InterruptCells
    {
        get
        {
            var prop = Property("#interrupt-cells");
            return prop?.AsUInt32() ?? 0;
        }
    }

    /// <summary>
    /// Gets the effective #address-cells value by traversing up the tree.
    /// Equivalent to libfdt's fdt_address_cells() function.
    /// <para>通过向上遍历树获取有效的#address-cells值。等效于libfdt的fdt_address_cells()函数。</para>
    /// </summary>
    /// <returns>The effective #address-cells value.<para>有效的#address-cells值。</para></returns>
    public uint GetAddressCells()
    {
        var current = this;
        while (current != null)
        {
            var prop = current.Property("#address-cells");
            if (prop != null)
                return prop.AsUInt32();
            current = current.Parent;
        }
        return 2;
    }

    /// <summary>
    /// Gets the effective #size-cells value by traversing up the tree.
    /// Equivalent to libfdt's fdt_size_cells() function.
    /// <para>通过向上遍历树获取有效的#size-cells值。等效于libfdt的fdt_size_cells()函数。</para>
    /// </summary>
    /// <returns>The effective #size-cells value.<para>有效的#size-cells值。</para></returns>
    public uint GetSizeCells()
    {
        var current = this;
        while (current != null)
        {
            var prop = current.Property("#size-cells");
            if (prop != null)
                return prop.AsUInt32();
            current = current.Parent;
        }
        return 1;
    }

    /// <summary>
    /// Renames this node. Equivalent to libfdt's fdt_set_name() function.
    /// <para>重命名此节点。等效于libfdt的fdt_set_name()函数。</para>
    /// </summary>
    /// <param name="newName">The new node name, optionally including unit address (e.g., "serial@10000").<para>新节点名称，可选包含单元地址（例如："serial@10000"）。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="newName"/> is null or empty.</exception>
    public void SetName(string newName)
    {
        if (string.IsNullOrEmpty(newName))
            throw new ArgumentNullException(nameof(newName));

        var (nodeName, unitAddress) = SplitNodeName(newName);
        Name = nodeName;
        UnitAddress = unitAddress;
        InvalidatePathCache();
    }

    /// <summary>
    /// Checks whether this node's compatible property contains the specified string.
    /// Equivalent to libfdt's fdt_node_check_compatible() function.
    /// <para>检查此节点的compatible属性是否包含指定的字符串。等效于libfdt的fdt_node_check_compatible()函数。</para>
    /// </summary>
    /// <param name="compatible">The compatible string to check.<para>要检查的兼容字符串。</para></param>
    /// <returns>true if the node is compatible with the specified string; otherwise, false.<para>如果节点与指定字符串兼容则返回true，否则返回false。</para></returns>
    public bool IsCompatible(string compatible)
    {
        if (string.IsNullOrEmpty(compatible))
            return false;

        var prop = Property("compatible");
        if (prop == null)
            return false;

        foreach (var str in prop.AsStringList())
        {
            if (string.Equals(str, compatible, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static (string Name, string? UnitAddress) SplitNodeName(string fullName)
    {
        var atIndex = fullName.IndexOf('@');
        if (atIndex < 0)
            return (fullName, null);

        return (fullName.Substring(0, atIndex), fullName.Substring(atIndex + 1));
    }

    /// <summary>
    /// Gets the parent's #address-cells and #size-cells values.
    /// <para>获取父节点的#address-cells和#size-cells值。</para>
    /// </summary>
    public (uint AddressCells, uint SizeCells) ParentCellSizes
    {
        get
        {
            if (Parent is null)
                return (2, 1);

            return (Parent.AddressCells, Parent.SizeCells);
        }
    }

    /// <summary>
    /// Parses the reg property into address/size pairs based on parent cell sizes.
    /// <para>根据父节点的单元格大小将reg属性解析为地址/大小对。</para>
    /// </summary>
    /// <returns>An enumerable of (address, size) tuples.<para>（地址，大小）元组的枚举。</para></returns>
    public IEnumerable<(ulong Address, ulong Size)> GetRegEntries()
    {
        var prop = Property("reg");
        if (prop is null)
            yield break;

        var (addrCells, sizeCells) = ParentCellSizes;
        var data = prop.AsBytes();
        var entrySize = (int)(addrCells + sizeCells) * 4;
        var offset = 0;

        while (offset + entrySize <= data.Length)
        {
            ulong address = 0;
            for (int i = 0; i < addrCells; i++)
            {
                address = (address << 32) | BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset + i * 4));
            }

            ulong size = 0;
            for (int i = 0; i < sizeCells; i++)
            {
                size = (size << 32) | BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset + (int)addrCells * 4 + i * 4));
            }

            yield return (address, size);
            offset += entrySize;
        }
    }

    /// <summary>
    /// Determines whether this node equals another.
    /// <para>确定此节点是否等于另一个节点。</para>
    /// </summary>
    /// <param name="other">The other node to compare.<para>要比较的另一个节点。</para></param>
    /// <returns>true if the nodes are equal; otherwise, false.<para>如果节点相等则返回true，否则返回false。</para></returns>
    public bool Equals(DeviceTreeNode? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (Name != other.Name || UnitAddress != other.UnitAddress) return false;
        if (_properties.Count != other._properties.Count) return false;
        if (_children.Count != other._children.Count) return false;

        for (int i = 0; i < _properties.Count; i++)
        {
            if (!_properties[i].Equals(other._properties[i]))
                return false;
        }

        for (int i = 0; i < _children.Count; i++)
        {
            if (!_children[i].Equals(other._children[i]))
                return false;
        }

        return true;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as DeviceTreeNode);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        int hash = 17;
        hash = hash * 31 + (Name?.GetHashCode() ?? 0);
        hash = hash * 31 + (UnitAddress?.GetHashCode() ?? 0);
        return hash;
    }

    /// <summary>
    /// Moves this node to a new parent node.
    /// <para>将此节点移动到新的父节点。</para>
    /// </summary>
    /// <param name="newParent">The new parent node.<para>新的父节点。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="newParent"/> is null.<para><paramref name="newParent"/>为null。</para></exception>
    /// <exception cref="InvalidOperationException">The node is the root node or the new parent is a descendant of this node.<para>节点是根节点或新父节点是此节点的后代。</para></exception>
    public void MoveTo(DeviceTreeNode newParent)
    {
        if (newParent is null) throw new ArgumentNullException(nameof(newParent));
        if (Parent is null) throw new InvalidOperationException("Cannot move the root node");
        if (IsAncestorOf(newParent)) throw new InvalidOperationException("Cannot move a node to one of its descendants");

        Parent.RemoveChild(this);
        newParent.AddChild(this);
    }

    /// <summary>
    /// Moves this node to a new parent node and renames it.
    /// <para>将此节点移动到新的父节点并重命名。</para>
    /// </summary>
    /// <param name="newParent">The new parent node.<para>新的父节点。</para></param>
    /// <param name="newName">The new name for the node.<para>节点的新名称。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="newParent"/> is null or <paramref name="newName"/> is null or empty.</exception>
    public void MoveTo(DeviceTreeNode newParent, string newName)
    {
        MoveTo(newParent);
        SetName(newName);
    }

    /// <summary>
    /// Renames this node by updating its name and/or unit address.
    /// <para>通过更新名称和/或单元地址来重命名此节点。</para>
    /// </summary>
    /// <param name="newName">The new name for the node (without unit address).<para>节点的新名称（不含单元地址）。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="newName"/> is null or empty.<para><paramref name="newName"/>为null或空。</para></exception>
    public void Rename(string newName)
    {
        if (string.IsNullOrEmpty(newName))
            throw new ArgumentNullException(nameof(newName));

        Name = newName;
        InvalidateIndices();
        InvalidateOwnerCache();
    }

    /// <summary>
    /// Renames this node by updating both name and unit address.
    /// <para>通过更新名称和单元地址来重命名此节点。</para>
    /// </summary>
    /// <param name="newName">The new name for the node (without unit address).<para>节点的新名称（不含单元地址）。</para></param>
    /// <param name="newUnitAddress">The new unit address.<para>新的单元地址。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="newName"/> is null or empty.<para><paramref name="newName"/>为null或空。</para></exception>
    public void Rename(string newName, string newUnitAddress)
    {
        if (string.IsNullOrEmpty(newName))
            throw new ArgumentNullException(nameof(newName));

        Name = newName;
        UnitAddress = newUnitAddress ?? string.Empty;
        InvalidateIndices();
        InvalidateOwnerCache();
    }

    /// <summary>
    /// Performs a deep comparison of this node with another node, comparing name, unit address,
    /// properties, labels, and all descendant nodes recursively.
    /// <para>对此节点与另一个节点执行深度比较，递归比较名称、单元地址、属性、标签及所有后代节点。</para>
    /// </summary>
    /// <param name="other">The other node to compare with.<para>要比较的另一个节点。</para></param>
    /// <returns>true if the nodes are deeply equal; otherwise, false.<para>如果节点深度相等则返回true，否则返回false。</para></returns>
    public bool DeepEquals(DeviceTreeNode other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        if (Name != other.Name || UnitAddress != other.UnitAddress)
            return false;

        if (_properties.Count != other._properties.Count)
            return false;

        if (_properties.Count > 4)
        {
            var otherProps = new Dictionary<string, byte[]>(other._properties.Count, StringComparer.Ordinal);
            foreach (var p in other._properties)
                otherProps[p.Name] = p.AsBytes();

            foreach (var thisProp in _properties)
            {
                if (!otherProps.TryGetValue(thisProp.Name, out var otherBytes))
                    return false;
                if (!thisProp.AsBytes().SequenceEqual(otherBytes))
                    return false;
            }
        }
        else
        {
            for (int i = 0; i < _properties.Count; i++)
            {
                var thisProp = _properties[i];
                var otherProp = other._properties.FirstOrDefault(p => p.Name == thisProp.Name);
                if (otherProp is null) return false;
                if (!thisProp.AsBytes().SequenceEqual(otherProp.AsBytes())) return false;
            }
        }

        if (_labels.Count != other._labels.Count)
            return false;

        foreach (var label in _labels)
        {
            if (!other._labels.Contains(label))
                return false;
        }

        if (_children.Count != other._children.Count)
            return false;

        for (int i = 0; i < _children.Count; i++)
        {
            if (!_children[i].DeepEquals(other._children[i]))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether this node is an ancestor of the specified node.
    /// <para>确定此节点是否为指定节点的祖先。</para>
    /// </summary>
    /// <param name="node">The potential descendant node.<para>潜在的后代节点。</para></param>
    /// <returns>true if this node is an ancestor of the specified node; otherwise, false.<para>如果此节点是指定节点的祖先则返回true，否则返回false。</para></returns>
    public bool IsAncestorOf(DeviceTreeNode node)
    {
        if (node is null) return false;
        var current = node.Parent;
        while (current is not null)
        {
            if (ReferenceEquals(current, this))
                return true;
            current = current.Parent;
        }
        return false;
    }

    /// <summary>
    /// Determines whether this node is a descendant of the specified node.
    /// <para>确定此节点是否为指定节点的后代。</para>
    /// </summary>
    /// <param name="node">The potential ancestor node.<para>潜在的祖先节点。</para></param>
    /// <returns>true if this node is a descendant of the specified node; otherwise, false.<para>如果此节点是指定节点的后代则返回true，否则返回false。</para></returns>
    public bool IsDescendantOf(DeviceTreeNode node)
    {
        return node?.IsAncestorOf(this) ?? false;
    }

    /// <summary>
    /// Creates a deep clone of this node and all its descendants.
    /// <para>创建此节点及其所有后代的深度克隆。</para>
    /// </summary>
    /// <returns>A new node that is a deep copy of this node.<para>此节点深度副本的新节点。</para></returns>
    public DeviceTreeNode DeepClone()
    {
        var clone = new DeviceTreeNode(Name, UnitAddress)
        {
            Phandle = Phandle,
            IsNop = IsNop,
            PrecedingComment = PrecedingComment
        };

        foreach (var label in _labels)
            clone.AddLabel(label);

        foreach (var prop in _properties)
            clone.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));

        foreach (var child in _children)
        {
            var clonedChild = child.DeepClone();
            clonedChild.Parent = clone;
            clone._children.Add(clonedChild);
        }

        return clone;
    }

    /// <summary>
    /// Gets the depth of this node in the tree (0 for root).
    /// <para>获取此节点在树中的深度（根节点为0）。</para>
    /// </summary>
    public int Depth
    {
        get
        {
            int depth = 0;
            var current = Parent;
            while (current is not null)
            {
                depth++;
                current = current.Parent;
            }
            return depth;
        }
    }

    /// <summary>
    /// Gets the total number of descendant nodes.
    /// <para>获取后代节点的总数。</para>
    /// </summary>
    public int DescendantCount
    {
        get
        {
            int count = 0;
            var stack = new Stack<DeviceTreeNode>(_children);
            while (stack.Count > 0)
            {
                var node = stack.Pop();
                count++;
                for (int i = node._children.Count - 1; i >= 0; i--)
                    stack.Push(node._children[i]);
            }
            return count;
        }
    }

    /// <summary>
    /// Gets the DeviceTree that owns this node, or null if not attached.
    /// <para>获取拥有此节点的DeviceTree，如果未附加则返回null。</para>
    /// </summary>
    public DeviceTree? Tree
    {
        get
        {
            if (_owner != null && _owner.TryGetTarget(out var tree))
                return tree;
            return null;
        }
    }

    /// <summary>Returns a string representation of this node.<para>返回此节点的字符串表示。</para></summary>
    /// <returns>The full name of the node.<para>节点的完整名称。</para></returns>
    public override string ToString() => string.IsNullOrEmpty(UnitAddress) ? Name : FullName;
}
