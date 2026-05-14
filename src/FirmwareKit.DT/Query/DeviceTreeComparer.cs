using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Query;

/// <summary>
/// Provides equality comparison for <see cref="DeviceTree"/> instances, comparing root nodes,
/// memory reservations, version, and boot CPU ID.
/// <para>提供<see cref="DeviceTree"/>实例的相等性比较，比较根节点、内存保留、版本和启动CPU ID。</para>
/// </summary>
public sealed class DeviceTreeComparer : IEqualityComparer<DeviceTree>
{
    private readonly bool _ignoreOrder;
    private readonly DeviceTreeNodeComparer _nodeComparer;

    /// <summary>
    /// Gets a default instance that compares trees with order sensitivity.
    /// <para>获取默认实例，该实例在比较时考虑顺序。</para>
    /// </summary>
    public static DeviceTreeComparer Default { get; } = new();

    /// <summary>
    /// Gets an instance that compares trees ignoring the order of memory reservations and child nodes.
    /// <para>获取一个实例，该实例在比较时忽略内存保留和子节点的顺序。</para>
    /// </summary>
    public static DeviceTreeComparer OrderInsensitive { get; } = new(ignoreOrder: true);

    /// <summary>
    /// Initializes a new instance of the <see cref="DeviceTreeComparer"/> class.
    /// <para>初始化<see cref="DeviceTreeComparer"/>类的新实例。</para>
    /// </summary>
    /// <param name="ignoreOrder">
    /// If true, the order of memory reservations and child nodes is ignored during comparison;
    /// otherwise, order is considered significant.
    /// <para>如果为true，比较时忽略内存保留和子节点的顺序；否则，顺序被视为重要。</para>
    /// </param>
    public DeviceTreeComparer(bool ignoreOrder = false)
    {
        _ignoreOrder = ignoreOrder;
        _nodeComparer = new DeviceTreeNodeComparer(ignoreOrder);
    }

    /// <summary>
    /// Determines whether two <see cref="DeviceTree"/> instances are equal by performing a deep comparison
    /// of root nodes, memory reservations, version, and boot CPU ID.
    /// <para>通过对根节点、内存保留、版本和启动CPU ID执行深度比较，确定两个<see cref="DeviceTree"/>实例是否相等。</para>
    /// </summary>
    /// <param name="x">The first Device Tree to compare.<para>要比较的第一个设备树。</para></param>
    /// <param name="y">The second Device Tree to compare.<para>要比较的第二个设备树。</para></param>
    /// <returns>true if the Device Trees are equal; otherwise, false.<para>如果设备树相等则返回true，否则返回false。</para></returns>
    public bool Equals(DeviceTree? x, DeviceTree? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        if (x.Version != y.Version) return false;
        if (x.BootCpuId != y.BootCpuId) return false;

        if (!EqualsMemoryReservations(x.MemoryReservations, y.MemoryReservations)) return false;

        return _nodeComparer.Equals(x.Root, y.Root);
    }

    /// <summary>
    /// Returns a hash code for the specified <see cref="DeviceTree"/>.
    /// <para>返回指定<see cref="DeviceTree"/>的哈希代码。</para>
    /// </summary>
    /// <param name="obj">The Device Tree for which a hash code is to be returned.<para>要返回哈希代码的设备树。</para></param>
    /// <returns>A hash code for the specified Device Tree.<para>指定设备树的哈希代码。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is null.<para><paramref name="obj"/>为null。</para></exception>
    public int GetHashCode(DeviceTree obj)
    {
        if (obj is null) throw new ArgumentNullException(nameof(obj));

        int hash = 17;
        hash = hash * 31 + obj.Version.GetHashCode();
        hash = hash * 31 + obj.BootCpuId.GetHashCode();

        foreach (var reservation in obj.MemoryReservations)
        {
            hash = hash * 31 + reservation.GetHashCode();
        }

        hash = hash * 31 + _nodeComparer.GetHashCode(obj.Root);
        return hash;
    }

    private bool EqualsMemoryReservations(List<MemoryReservation> x, List<MemoryReservation> y)
    {
        if (x.Count != y.Count) return false;

        if (_ignoreOrder)
        {
            var ySet = new HashSet<MemoryReservation>(y);
            return x.All(ySet.Contains) && y.All(r => x.Contains(r));
        }

        for (int i = 0; i < x.Count; i++)
        {
            if (!x[i].Equals(y[i])) return false;
        }

        return true;
    }
}

/// <summary>
/// Provides equality comparison for <see cref="DeviceTreeNode"/> instances, performing a deep comparison
/// of name, unit address, properties, labels, and child nodes recursively.
/// <para>提供<see cref="DeviceTreeNode"/>实例的相等性比较，递归执行名称、单元地址、属性、标签和子节点的深度比较。</para>
/// </summary>
public sealed class DeviceTreeNodeComparer : IEqualityComparer<DeviceTreeNode>
{
    private readonly bool _ignoreOrder;
    private readonly bool _compareLabels;
    private readonly DeviceTreePropertyComparer _propertyComparer;

    /// <summary>
    /// Gets a default instance that compares nodes with order sensitivity and label comparison enabled.
    /// <para>获取默认实例，该实例在比较时考虑顺序并启用标签比较。</para>
    /// </summary>
    public static DeviceTreeNodeComparer Default { get; } = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="DeviceTreeNodeComparer"/> class.
    /// <para>初始化<see cref="DeviceTreeNodeComparer"/>类的新实例。</para>
    /// </summary>
    /// <param name="ignoreOrder">
    /// If true, the order of properties and child nodes is ignored during comparison;
    /// otherwise, order is considered significant.
    /// <para>如果为true，比较时忽略属性和子节点的顺序；否则，顺序被视为重要。</para>
    /// </param>
    /// <param name="compareLabels">
    /// If true, labels attached to nodes are included in the comparison;
    /// otherwise, labels are ignored.
    /// <para>如果为true，附加到节点的标签将包含在比较中；否则，标签将被忽略。</para>
    /// </param>
    public DeviceTreeNodeComparer(bool ignoreOrder = false, bool compareLabels = true)
    {
        _ignoreOrder = ignoreOrder;
        _compareLabels = compareLabels;
        _propertyComparer = DeviceTreePropertyComparer.Default;
    }

    /// <summary>
    /// Determines whether two <see cref="DeviceTreeNode"/> instances are equal by performing a deep comparison
    /// of name, unit address, properties, labels, and all descendant nodes recursively.
    /// <para>通过对名称、单元地址、属性、标签及所有后代节点执行递归深度比较，确定两个<see cref="DeviceTreeNode"/>实例是否相等。</para>
    /// </summary>
    /// <param name="x">The first node to compare.<para>要比较的第一个节点。</para></param>
    /// <param name="y">The second node to compare.<para>要比较的第二个节点。</para></param>
    /// <returns>true if the nodes are equal; otherwise, false.<para>如果节点相等则返回true，否则返回false。</para></returns>
    public bool Equals(DeviceTreeNode? x, DeviceTreeNode? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        if (x.Name != y.Name) return false;
        if (x.UnitAddress != y.UnitAddress) return false;

        if (!EqualsProperties(x.Properties, y.Properties)) return false;

        if (_compareLabels && !EqualsLabels(x.Labels, y.Labels)) return false;

        return EqualsChildren(x.Children, y.Children);
    }

    /// <summary>
    /// Returns a hash code for the specified <see cref="DeviceTreeNode"/>.
    /// <para>返回指定<see cref="DeviceTreeNode"/>的哈希代码。</para>
    /// </summary>
    /// <param name="obj">The node for which a hash code is to be returned.<para>要返回哈希代码的节点。</para></param>
    /// <returns>A hash code for the specified node.<para>指定节点的哈希代码。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is null.<para><paramref name="obj"/>为null。</para></exception>
    public int GetHashCode(DeviceTreeNode obj)
    {
        if (obj is null) throw new ArgumentNullException(nameof(obj));

        int hash = 17;
        hash = hash * 31 + (obj.Name?.GetHashCode() ?? 0);
        hash = hash * 31 + (obj.UnitAddress?.GetHashCode() ?? 0);

        foreach (var prop in obj.Properties)
        {
            hash = hash * 31 + _propertyComparer.GetHashCode(prop);
        }

        if (_compareLabels)
        {
            foreach (var label in obj.Labels)
            {
                hash = hash * 31 + label.GetHashCode();
            }
        }

        foreach (var child in obj.Children)
        {
            hash = hash * 31 + GetHashCode(child);
        }

        return hash;
    }

    private bool EqualsProperties(IReadOnlyList<DeviceTreeProperty> x, IReadOnlyList<DeviceTreeProperty> y)
    {
        if (x.Count != y.Count) return false;

        if (_ignoreOrder)
        {
            var yDict = y.ToDictionary(p => p.Name, p => p);
            foreach (var xProp in x)
            {
                if (!yDict.TryGetValue(xProp.Name, out var yProp)) return false;
                if (!_propertyComparer.Equals(xProp, yProp)) return false;
            }

            return true;
        }

        for (int i = 0; i < x.Count; i++)
        {
            if (!_propertyComparer.Equals(x[i], y[i])) return false;
        }

        return true;
    }

    private static bool EqualsLabels(IReadOnlyList<string> x, IReadOnlyList<string> y)
    {
        if (x.Count != y.Count) return false;

        var ySet = new HashSet<string>(y);
        return x.All(ySet.Contains);
    }

    private bool EqualsChildren(IReadOnlyList<DeviceTreeNode> x, IReadOnlyList<DeviceTreeNode> y)
    {
        if (x.Count != y.Count) return false;

        if (_ignoreOrder)
        {
            var yDict = new Dictionary<string, DeviceTreeNode>();
            foreach (var child in y)
            {
                yDict[child.FullName] = child;
            }

            foreach (var xChild in x)
            {
                if (!yDict.TryGetValue(xChild.FullName, out var yChild)) return false;
                if (!Equals(xChild, yChild)) return false;
            }

            return true;
        }

        for (int i = 0; i < x.Count; i++)
        {
            if (!Equals(x[i], y[i])) return false;
        }

        return true;
    }
}

/// <summary>
/// Provides equality comparison for <see cref="DeviceTreeProperty"/> instances by comparing
/// property names and value bytes.
/// <para>提供<see cref="DeviceTreeProperty"/>实例的相等性比较，通过比较属性名称和值字节。</para>
/// </summary>
public sealed class DeviceTreePropertyComparer : IEqualityComparer<DeviceTreeProperty>
{
    /// <summary>
    /// Gets the default instance of the <see cref="DeviceTreePropertyComparer"/> class.
    /// <para>获取<see cref="DeviceTreePropertyComparer"/>类的默认实例。</para>
    /// </summary>
    public static DeviceTreePropertyComparer Default { get; } = new();

    /// <summary>
    /// Determines whether two <see cref="DeviceTreeProperty"/> instances are equal by comparing
    /// their names and value bytes.
    /// <para>通过比较名称和值字节，确定两个<see cref="DeviceTreeProperty"/>实例是否相等。</para>
    /// </summary>
    /// <param name="x">The first property to compare.<para>要比较的第一个属性。</para></param>
    /// <param name="y">The second property to compare.<para>要比较的第二个属性。</para></param>
    /// <returns>true if the properties are equal; otherwise, false.<para>如果属性相等则返回true，否则返回false。</para></returns>
    public bool Equals(DeviceTreeProperty? x, DeviceTreeProperty? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        if (x.Name != y.Name) return false;
        if (x.Value.Length != y.Value.Length) return false;
        return x.Value.SequenceEqual(y.Value);
    }

    /// <summary>
    /// Returns a hash code for the specified <see cref="DeviceTreeProperty"/>.
    /// <para>返回指定<see cref="DeviceTreeProperty"/>的哈希代码。</para>
    /// </summary>
    /// <param name="obj">The property for which a hash code is to be returned.<para>要返回哈希代码的属性。</para></param>
    /// <returns>A hash code for the specified property.<para>指定属性的哈希代码。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is null.<para><paramref name="obj"/>为null。</para></exception>
    public int GetHashCode(DeviceTreeProperty obj)
    {
        if (obj is null) throw new ArgumentNullException(nameof(obj));

        int hash = 17;
        hash = hash * 31 + (obj.Name?.GetHashCode() ?? 0);

        var value = obj.Value;
        for (int i = 0; i < value.Length && i < 32; i++)
        {
            hash = hash * 31 + value[i];
        }

        return hash;
    }
}

/// <summary>
/// Provides structural equality comparison for <see cref="DeviceTreeNode"/> instances,
/// comparing only node names and unit addresses without comparing property values.
/// This is useful for checking whether two trees have the same node hierarchy.
/// <para>提供<see cref="DeviceTreeNode"/>实例的结构相等性比较，仅比较节点名称和单元地址而不比较属性值。
/// 这对于检查两个树是否具有相同的节点层次结构非常有用。</para>
/// </summary>
public sealed class DeviceTreeStructuralComparer : IEqualityComparer<DeviceTreeNode>
{
    /// <summary>
    /// Gets the default instance of the <see cref="DeviceTreeStructuralComparer"/> class.
    /// <para>获取<see cref="DeviceTreeStructuralComparer"/>类的默认实例。</para>
    /// </summary>
    public static DeviceTreeStructuralComparer Default { get; } = new();

    /// <summary>
    /// Determines whether two <see cref="DeviceTreeNode"/> instances have the same structure
    /// by comparing node names, unit addresses, and recursively comparing child nodes,
    /// without comparing property values.
    /// <para>通过比较节点名称、单元地址并递归比较子节点，确定两个<see cref="DeviceTreeNode"/>实例是否具有相同的结构，而不比较属性值。</para>
    /// </summary>
    /// <param name="x">The first node to compare.<para>要比较的第一个节点。</para></param>
    /// <param name="y">The second node to compare.<para>要比较的第二个节点。</para></param>
    /// <returns>true if the nodes have the same structure; otherwise, false.<para>如果节点具有相同的结构则返回true，否则返回false。</para></returns>
    public bool Equals(DeviceTreeNode? x, DeviceTreeNode? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        if (x.Name != y.Name) return false;
        if (x.UnitAddress != y.UnitAddress) return false;

        if (x.Children.Count != y.Children.Count) return false;

        for (int i = 0; i < x.Children.Count; i++)
        {
            if (!Equals(x.Children[i], y.Children[i])) return false;
        }

        return true;
    }

    /// <summary>
    /// Returns a hash code for the specified <see cref="DeviceTreeNode"/> based on its structural
    /// identity (name and unit address).
    /// <para>基于指定<see cref="DeviceTreeNode"/>的结构标识（名称和单元地址）返回哈希代码。</para>
    /// </summary>
    /// <param name="obj">The node for which a hash code is to be returned.<para>要返回哈希代码的节点。</para></param>
    /// <returns>A hash code based on the node's structural identity.<para>基于节点结构标识的哈希代码。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is null.<para><paramref name="obj"/>为null。</para></exception>
    public int GetHashCode(DeviceTreeNode obj)
    {
        if (obj is null) throw new ArgumentNullException(nameof(obj));

        int hash = 17;
        hash = hash * 31 + (obj.Name?.GetHashCode() ?? 0);
        hash = hash * 31 + (obj.UnitAddress?.GetHashCode() ?? 0);

        foreach (var child in obj.Children)
        {
            hash = hash * 31 + GetHashCode(child);
        }

        return hash;
    }
}
