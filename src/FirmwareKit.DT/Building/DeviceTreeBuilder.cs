using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Building
{
    /// <summary>
    /// Provides a builder for constructing Device Tree instances.
    /// <para>提供用于构建设备树实例的构建器。</para>
    /// </summary>
    public class DeviceTreeBuilder
    {
        private readonly DeviceTree _tree;
        private DeviceTreeNodeBuilder? _currentNodeBuilder;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeviceTreeBuilder"/> class.
        /// <para>初始化<see cref="DeviceTreeBuilder"/>类的新实例。</para>
        /// </summary>
        public DeviceTreeBuilder()
        {
            _tree = new DeviceTree();
        }

        /// <summary>
        /// Sets the boot CPU ID for the device tree.
        /// <para>设置设备树的启动CPU ID。</para>
        /// </summary>
        /// <param name="bootCpuId">The boot CPU ID.<para>启动CPU ID。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeBuilder WithBootCpuId(uint bootCpuId)
        {
            _tree.BootCpuId = bootCpuId;
            return this;
        }

        /// <summary>
        /// Sets the version for the device tree.
        /// <para>设置设备树的版本。</para>
        /// </summary>
        /// <param name="version">The version number.<para>版本号。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeBuilder WithVersion(uint version)
        {
            _tree.Version = version;
            return this;
        }

        /// <summary>
        /// Adds a memory reservation entry.
        /// <para>添加内存保留条目。</para>
        /// </summary>
        /// <param name="address">The physical address of the reservation.<para>保留的物理地址。</para></param>
        /// <param name="size">The size of the reservation.<para>保留的大小。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeBuilder AddMemoryReservation(ulong address, ulong size)
        {
            _tree.MemoryReservations.Add(new MemoryReservation(address, size));
            return this;
        }

        /// <summary>
        /// Gets the root node builder.
        /// <para>获取根节点构建器。</para>
        /// </summary>
        /// <returns>A node builder for the root node.<para>根节点的节点构建器。</para></returns>
        public DeviceTreeNodeBuilder RootNode()
        {
            _currentNodeBuilder = new DeviceTreeNodeBuilder(_tree.Root, this);
            return _currentNodeBuilder;
        }

        /// <summary>
        /// Adds a new node as a child of the root.
        /// <para>添加一个新节点作为根节点的子节点。</para>
        /// </summary>
        /// <param name="name">The node name.<para>节点名称。</para></param>
        /// <param name="unitAddress">The optional unit address.<para>可选的单元地址。</para></param>
        /// <returns>A node builder for the new node.<para>新节点的节点构建器。</para></returns>
        public DeviceTreeNodeBuilder AddNode(string name, string? unitAddress = null)
        {
            var node = new DeviceTreeNode(name, unitAddress);
            _tree.Root.AddChild(node);
            _currentNodeBuilder = new DeviceTreeNodeBuilder(node, this);
            return _currentNodeBuilder;
        }

        /// <summary>
        /// Builds the device tree.
        /// <para>构建设备树。</para>
        /// </summary>
        /// <returns>The constructed DeviceTree.<para>构建的设备树。</para></returns>
        public DeviceTree Build()
        {
            return _tree;
        }

        /// <summary>
        /// Converts the builder to a DeviceTree.
        /// <para>将构建器转换为设备树。</para>
        /// </summary>
        /// <param name="builder">The builder to convert.<para>要转换的构建器。</para></param>
        public static implicit operator DeviceTree(DeviceTreeBuilder builder)
        {
            return builder.Build();
        }
    }

    /// <summary>
    /// Provides a builder for constructing Device Tree node instances.
    /// <para>提供用于构建设备树节点实例的构建器。</para>
    /// </summary>
    public class DeviceTreeNodeBuilder
    {
        private readonly DeviceTreeNode _node;
        private readonly DeviceTreeBuilder _treeBuilder;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeviceTreeNodeBuilder"/> class.
        /// <para>初始化<see cref="DeviceTreeNodeBuilder"/>类的新实例。</para>
        /// </summary>
        /// <param name="node">The node being built.<para>正在构建的节点。</para></param>
        /// <param name="treeBuilder">The parent tree builder.<para>父树构建器。</para></param>
        public DeviceTreeNodeBuilder(DeviceTreeNode node, DeviceTreeBuilder treeBuilder)
        {
            _node = node;
            _treeBuilder = treeBuilder;
        }

        /// <summary>
        /// Adds a property with a byte array value.
        /// <para>添加具有字节数组值的属性。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="value">The property value.<para>属性值。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeNodeBuilder WithProperty(string name, byte[] value)
        {
            _node.AddProperty(new DeviceTreeProperty(name, value));
            return this;
        }

        /// <summary>
        /// Adds a string property.
        /// <para>添加字符串属性。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="value">The string value.<para>字符串值。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeNodeBuilder WithStringProperty(string name, string value)
        {
            _node.AddProperty(DeviceTreeProperty.CreateString(name, value));
            return this;
        }

        /// <summary>
        /// Adds a string list property.
        /// <para>添加字符串列表属性。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="values">The string values.<para>字符串值。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeNodeBuilder WithStringListProperty(string name, params string[] values)
        {
            _node.AddProperty(DeviceTreeProperty.CreateStringList(name, values));
            return this;
        }

        /// <summary>
        /// Adds a cells property with uint32 values.
        /// <para>添加具有uint32值的cells属性。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="cells">The cell values.<para>单元格值。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeNodeBuilder WithCellsProperty(string name, params uint[] cells)
        {
            _node.AddProperty(DeviceTreeProperty.CreateCells(name, cells));
            return this;
        }

        /// <summary>
        /// Adds a uint64 property.
        /// <para>添加uint64属性。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="value">The uint64 value.<para>uint64值。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeNodeBuilder WithU64Property(string name, ulong value)
        {
            _node.AddProperty(DeviceTreeProperty.CreateU64(name, value));
            return this;
        }

        /// <summary>
        /// Adds an empty property (no value).
        /// <para>添加空属性（无值）。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeNodeBuilder WithEmptyProperty(string name)
        {
            _node.AddProperty(DeviceTreeProperty.CreateEmpty(name));
            return this;
        }

        /// <summary>
        /// Sets the phandle for this node and adds the phandle property.
        /// <para>设置此节点的phandle并添加phandle属性。</para>
        /// </summary>
        /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
        /// <returns>This builder for fluent chaining.<para>此构建器，用于流畅链式调用。</para></returns>
        public DeviceTreeNodeBuilder WithPhandle(uint phandle)
        {
            _node.Phandle = phandle;
            _node.AddProperty(DeviceTreeProperty.CreateCells("phandle", phandle));
            return this;
        }

        /// <summary>
        /// Adds a child node to this node.
        /// <para>向此节点添加子节点。</para>
        /// </summary>
        /// <param name="name">The child node name.<para>子节点名称。</para></param>
        /// <param name="unitAddress">The optional unit address.<para>可选的单元地址。</para></param>
        /// <returns>A node builder for the new child node.<para>新子节点的节点构建器。</para></returns>
        public DeviceTreeNodeBuilder AddChildNode(string name, string? unitAddress = null)
        {
            var child = new DeviceTreeNode(name, unitAddress);
            _node.AddChild(child);
            return new DeviceTreeNodeBuilder(child, _treeBuilder);
        }

        /// <summary>
        /// Returns to the parent tree builder.
        /// <para>返回父树构建器。</para>
        /// </summary>
        /// <returns>The parent tree builder.<para>父树构建器。</para></returns>
        public DeviceTreeBuilder EndNode()
        {
            return _treeBuilder;
        }

        /// <summary>
        /// Builds the device tree.
        /// <para>构建设备树。</para>
        /// </summary>
        /// <returns>The constructed DeviceTree.<para>构建的设备树。</para></returns>
        public DeviceTree Build()
        {
            return _treeBuilder.Build();
        }
    }

    /// <summary>
    /// Provides fluent extension methods for building Device Trees.
    /// <para>提供用于构建设备树的流畅扩展方法。</para>
    /// </summary>
    public static class DeviceTreeFluentExtensions
    {
        /// <summary>
        /// Adds a property with byte array value to the root node.
        /// <para>向根节点添加一个字节数组值的属性。</para>
        /// </summary>
        /// <param name="tree">The Device Tree.<para>设备树。</para></param>
        /// <param name="name">The property name.<para>名称。</para></param>
        /// <param name="value">The property value.<para>值。</para></param>
        /// <returns>The Device Tree for fluent chaining.<para>此树，用于流畅链式调用。</para></returns>
        public static DeviceTree WithRootProperty(this DeviceTree tree, string name, byte[] value)
        {
            tree.Root.AddProperty(new DeviceTreeProperty(name, value));
            return tree;
        }

        /// <summary>
        /// Adds a string property to the root node.
        /// <para>向根节点添加一个字符串属性。</para>
        /// </summary>
        /// <param name="tree">The Device Tree.<para>设备树。</para></param>
        /// <param name="name">The property name.<para>名称。</para></param>
        /// <param name="value">The string value.<para>值。</para></param>
        /// <returns>The Device Tree for fluent chaining.<para>此树，用于流畅链式调用。</para></returns>
        public static DeviceTree WithRootString(this DeviceTree tree, string name, string value)
        {
            tree.Root.AddProperty(DeviceTreeProperty.CreateString(name, value));
            return tree;
        }

        /// <summary>
        /// Adds a cells property to the root node.
        /// <para>向根节点添加一个单元格属性。</para>
        /// </summary>
        /// <param name="tree">The Device Tree.<para>设备树。</para></param>
        /// <param name="name">The property name.<para>名称。</para></param>
        /// <param name="cells">The cell values.<para>单元格值。</para></param>
        /// <returns>The Device Tree for fluent chaining.<para>此树，用于流畅链式调用。</para></returns>
        public static DeviceTree WithRootCells(this DeviceTree tree, string name, params uint[] cells)
        {
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells(name, cells));
            return tree;
        }

        /// <summary>
        /// Adds a child node to the parent node.
        /// <para>向父节点添加一个子节点。</para>
        /// </summary>
        /// <param name="parent">The parent node.<para>父节点。</para></param>
        /// <param name="name">The child node name.<para>名称。</para></param>
        /// <param name="unitAddress">The unit address (optional).<para>单元地址（可选）。</para></param>
        /// <returns>The newly created child node.<para>创建的子节点。</para></returns>
        public static DeviceTreeNode AddChild(this DeviceTreeNode parent, string name, string? unitAddress = null)
        {
            var child = new DeviceTreeNode(name, unitAddress) { Parent = parent };
            parent.AddChild(child);
            return child;
        }

        /// <summary>
        /// Adds a property with byte array value to the node.
        /// <para>向节点添加一个字节数组值的属性。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <param name="name">The property name.<para>名称。</para></param>
        /// <param name="value">The property value.<para>值。</para></param>
        /// <returns>The node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
        public static DeviceTreeNode WithProperty(this DeviceTreeNode node, string name, byte[] value)
        {
            node.AddProperty(new DeviceTreeProperty(name, value));
            return node;
        }

        /// <summary>
        /// Adds a string property to the node.
        /// <para>向节点添加一个字符串属性。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <param name="name">The property name.<para>名称。</para></param>
        /// <param name="value">The string value.<para>值。</para></param>
        /// <returns>The node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
        public static DeviceTreeNode WithString(this DeviceTreeNode node, string name, string value)
        {
            node.AddProperty(DeviceTreeProperty.CreateString(name, value));
            return node;
        }

        /// <summary>
        /// Adds a string list property to the node.
        /// <para>向节点添加一个字符串列表属性。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <param name="name">The property name.<para>名称。</para></param>
        /// <param name="values">The string values.<para>值集合。</para></param>
        /// <returns>The node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
        public static DeviceTreeNode WithStringList(this DeviceTreeNode node, string name, params string[] values)
        {
            node.AddProperty(DeviceTreeProperty.CreateStringList(name, values));
            return node;
        }

        /// <summary>
        /// Adds a cells property to the node.
        /// <para>向节点添加一个单元格属性。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <param name="name">The property name.<para>名称。</para></param>
        /// <param name="cells">The cell values.<para>单元格值。</para></param>
        /// <returns>The node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
        public static DeviceTreeNode WithCells(this DeviceTreeNode node, string name, params uint[] cells)
        {
            node.AddProperty(DeviceTreeProperty.CreateCells(name, cells));
            return node;
        }

        /// <summary>
        /// Adds a phandle to the node.
        /// <para>向节点添加一个 phandle。</para>
        /// </summary>
        /// <param name="node">The node.<para>节点。</para></param>
        /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
        /// <returns>The node for fluent chaining.<para>此节点，用于流畅链式调用。</para></returns>
        public static DeviceTreeNode WithPhandle(this DeviceTreeNode node, uint phandle)
        {
            node.Phandle = phandle;
            node.AddProperty(DeviceTreeProperty.CreateCells("phandle", phandle));
            return node;
        }
    }
}
