using FirmwareKit.DT.Diagnostics;
using FirmwareKit.DT.Models;
using FirmwareKit.DT.Parsing;
using FirmwareKit.DT.Validation;

namespace FirmwareKit.DT.Query
{
    /// <summary>
    /// Provides a consistent and unified API for Device Tree operations.
    /// This class implements all the standardized interfaces with consistent naming and parameter ordering.
    /// <para>提供设备树操作的一致统一API。此类实现所有标准化接口，具有一致的命名和参数顺序。</para>
    /// </summary>
    public class ConsistentDeviceTreeApi : IDeviceTreeOperations, IDeviceTreeMemoryOperations, IDeviceTreeVersionOperations
    {
        private readonly DeviceTree _deviceTree;
        private readonly DeviceTreeBuffer? _buffer;

        /// <summary>
        /// Initializes a new instance of the ConsistentDeviceTreeApi class.
        /// <para>初始化ConsistentDeviceTreeApi类的新实例。</para>
        /// </summary>
        /// <param name="deviceTree">The underlying device tree.<para>底层设备树。</para></param>
        public ConsistentDeviceTreeApi(DeviceTree deviceTree)
        {
            _deviceTree = deviceTree ?? throw new ArgumentNullException(nameof(deviceTree));
        }

        /// <summary>
        /// Initializes a new instance of the ConsistentDeviceTreeApi class with buffer management.
        /// <para>使用缓冲区管理初始化ConsistentDeviceTreeApi类的新实例。</para>
        /// </summary>
        /// <param name="deviceTree">The underlying device tree.<para>底层设备树。</para></param>
        /// <param name="buffer">The device tree buffer.<para>设备树缓冲区。</para></param>
        public ConsistentDeviceTreeApi(DeviceTree deviceTree, DeviceTreeBuffer buffer)
        {
            _deviceTree = deviceTree ?? throw new ArgumentNullException(nameof(deviceTree));
            _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        }

        #region IDeviceTreeOperations Implementation

        /// <inheritdoc/>
        public DeviceTreeNode Root => _deviceTree.Root;

        /// <inheritdoc/>
        public uint Version => _deviceTree.Version;

        /// <inheritdoc/>
        public DeviceTreeNode? FindNode(string path)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("Path cannot be null or empty", nameof(path));

            return _deviceTree.FindNode(path);
        }

        /// <inheritdoc/>
        public DeviceTreeNode? FindNodeByPhandle(uint phandle)
        {
            if (phandle == FdtConstants.InvalidPhandle)
                throw new ArgumentException("Invalid phandle value", nameof(phandle));

            return _deviceTree.FindNodeByPhandle(phandle);
        }

        /// <inheritdoc/>
        public DeviceTreeNode? FindNodeByAlias(string alias)
        {
            if (string.IsNullOrEmpty(alias))
                throw new ArgumentException("Alias cannot be null or empty", nameof(alias));

            var aliasesNode = _deviceTree.FindNode("/aliases");
            if (aliasesNode == null)
                return null;

            var aliasProperty = aliasesNode.Property(alias);
            if (aliasProperty == null)
                return null;

            var targetPath = aliasProperty.AsString();
            if (targetPath == null)
                return null;

            return _deviceTree.FindNode(targetPath);
        }

        /// <inheritdoc/>
        public DeviceTreeProperty? GetProperty(DeviceTreeNode node, string propertyName)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));

            if (string.IsNullOrEmpty(propertyName))
                throw new ArgumentException("Property name cannot be null or empty", nameof(propertyName));

            return node.Property(propertyName);
        }

        /// <inheritdoc/>
        public void SetProperty(DeviceTreeNode node, string propertyName, byte[] value)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));

            if (string.IsNullOrEmpty(propertyName))
                throw new ArgumentException("Property name cannot be null or empty", nameof(propertyName));

            if (value == null)
                throw new ArgumentNullException(nameof(value));

            var existingProperty = node.Property(propertyName);
            if (existingProperty != null)
            {
                node.RemoveProperty(propertyName);
            }
            node.SetProperty(propertyName, value);
        }

        /// <inheritdoc/>
        public bool RemoveProperty(DeviceTreeNode node, string propertyName)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));

            if (string.IsNullOrEmpty(propertyName))
                throw new ArgumentException("Property name cannot be null or empty", nameof(propertyName));

            var property = node.Property(propertyName);
            if (property != null)
            {
                return node.RemoveProperty(propertyName);
            }

            return false;
        }

        /// <inheritdoc/>
        public DeviceTreeNode AddNode(DeviceTreeNode parent, string name)
        {
            if (parent == null)
                throw new ArgumentNullException(nameof(parent));

            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("Node name cannot be null or empty", nameof(name));

            var node = new DeviceTreeNode { Name = name, Parent = parent };
            parent.AddChild(node);
            return node;
        }

        /// <inheritdoc/>
        public bool RemoveNode(DeviceTreeNode node)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));

            if (node.Parent == null)
                return false;

            return node.Parent.RemoveChild(node);
        }

        /// <inheritdoc/>
        public DeviceTreeValidationResult Validate()
        {
            var result = DeviceTreeValidator.Validate(_deviceTree);
            return new DeviceTreeValidationResult
            {
                IsValid = result.IsValid,
                Errors = result.Errors.Where(e => e.ErrorType == ValidationErrorType.Error)
                    .Select(e => new DeviceTreeValidationError
                    {
                        Code = e.Category,
                        Message = e.Message,
                        NodePath = e.Path,
                        PropertyName = null
                    }).ToList(),
                Warnings = result.Errors.Where(e => e.ErrorType == ValidationErrorType.Warning)
                    .Select(e => new DeviceTreeValidationError
                    {
                        Code = e.Category,
                        Message = e.Message,
                        NodePath = e.Path,
                        PropertyName = null
                    }).ToList()
            };
        }

        /// <inheritdoc/>
        public byte[] ToDtb()
        {
            return _deviceTree.ToDtb();
        }

        /// <inheritdoc/>
        public string ToDts()
        {
            return _deviceTree.ToDts();
        }

        #endregion

        #region IDeviceTreeMemoryOperations Implementation

        /// <inheritdoc/>
        public void Resize(int newSize)
        {
            if (_buffer == null)
                throw new InvalidOperationException("Buffer management is not available for this instance");

            _buffer.Resize(newSize);
        }

        /// <inheritdoc/>
        public void Pack()
        {
            if (_buffer == null)
                throw new InvalidOperationException("Buffer management is not available for this instance");

            _buffer.Pack();
        }

        /// <inheritdoc/>
        public void OpenInto(ReadOnlySpan<byte> sourceData, int extraSpace = 0)
        {
            if (_buffer == null)
                throw new InvalidOperationException("Buffer management is not available for this instance");

            _buffer.OpenInto(sourceData, extraSpace);
        }

        /// <inheritdoc/>
        public int BufferSize => _buffer?.Size ?? 0;

        /// <inheritdoc/>
        public int FreeSpace => _buffer?.Size - _deviceTree.ToDtb().Length ?? 0;

        #endregion

        #region IDeviceTreeVersionOperations Implementation

        /// <inheritdoc/>
        public uint MinimumSupportedVersion => FdtVersionCompatibility.FdtFirstSupportedVersion;

        /// <inheritdoc/>
        public uint MaximumSupportedVersion => FdtVersionCompatibility.FdtLastSupportedVersion;

        /// <inheritdoc/>
        public bool IsVersionSupported(uint version)
        {
            return FdtVersionCompatibility.IsVersionSupported(version);
        }

        /// <inheritdoc/>
        public byte[] ConvertToVersion(uint targetVersion)
        {
            if (!IsVersionSupported(targetVersion))
                throw new ArgumentException($"Target version {targetVersion} is not supported", nameof(targetVersion));

            var currentData = _deviceTree.ToDtb();
            return FdtVersionCompatibility.ConvertToLatestVersion(currentData);
        }

        /// <inheritdoc/>
        public IDeviceTreeOperations ParseWithCompatibility(ReadOnlySpan<byte> data)
        {
            var tree = FdtVersionCompatibility.ParseWithCompatibility(data);
            return new ConsistentDeviceTreeApi(tree);
        }

        #endregion

        #region Static Factory Methods

        /// <summary>
        /// Creates a new empty device tree with consistent API.
        /// <para>创建具有一致API的新空设备树。</para>
        /// </summary>
        /// <returns>A new ConsistentDeviceTreeApi instance.<para>新的ConsistentDeviceTreeApi实例。</para></returns>
        public static ConsistentDeviceTreeApi Create()
        {
            var tree = new DeviceTree();
            return new ConsistentDeviceTreeApi(tree);
        }

        /// <summary>
        /// Creates a device tree from DTB data with consistent API.
        /// <para>从DTB数据创建具有一致API的设备树。</para>
        /// </summary>
        /// <param name="dtbData">The DTB data to parse.<para>要解析的DTB数据。</para></param>
        /// <returns>A new ConsistentDeviceTreeApi instance.<para>新的ConsistentDeviceTreeApi实例。</para></returns>
        public static ConsistentDeviceTreeApi FromDtb(ReadOnlySpan<byte> dtbData)
        {
            var tree = DeviceTree.FromDtb(dtbData);
            return new ConsistentDeviceTreeApi(tree);
        }

        /// <summary>
        /// Creates a device tree from DTS data with consistent API.
        /// <para>从DTS数据创建具有一致API的设备树。</para>
        /// </summary>
        /// <param name="dtsData">The DTS data to parse.<para>要解析的DTS数据。</para></param>
        /// <returns>A new ConsistentDeviceTreeApi instance.<para>新的ConsistentDeviceTreeApi实例。</para></returns>
        public static ConsistentDeviceTreeApi FromDts(string dtsData)
        {
            var tree = DeviceTree.FromDts(dtsData);
            return new ConsistentDeviceTreeApi(tree);
        }

        /// <summary>
        /// Creates a device tree with buffer management capabilities.
        /// <para>创建具有缓冲区管理功能的设备树。</para>
        /// </summary>
        /// <param name="initialSize">The initial buffer size.<para>初始缓冲区大小。</para></param>
        /// <returns>A new ConsistentDeviceTreeApi instance with buffer management.<para>具有缓冲区管理的新的ConsistentDeviceTreeApi实例。</para></returns>
        public static ConsistentDeviceTreeApi CreateWithBuffer(int initialSize = 1024)
        {
            var buffer = new DeviceTreeBuffer(initialSize);
            var tree = new DeviceTree();
            return new ConsistentDeviceTreeApi(tree, buffer);
        }

        #endregion

        #region Convenience Methods

        /// <summary>
        /// Sets a string property on a node.
        /// <para>设置节点上的字符串属性。</para>
        /// </summary>
        /// <param name="node">The node to set the property on.<para>要设置属性的节点。</para></param>
        /// <param name="propertyName">The name of the property.<para>属性名称。</para></param>
        /// <param name="value">The string value to set.<para>要设置的字符串值。</para></param>
        public void SetPropertyString(DeviceTreeNode node, string propertyName, string value)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(value);
            SetProperty(node, propertyName, bytes);
        }

        /// <summary>
        /// Sets a 32-bit integer property on a node.
        /// <para>设置节点上的32位整数属性。</para>
        /// </summary>
        /// <param name="node">The node to set the property on.<para>要设置属性的节点。</para></param>
        /// <param name="propertyName">The name of the property.<para>属性名称。</para></param>
        /// <param name="value">The integer value to set.<para>要设置的整数值。</para></param>
        public void SetPropertyU32(DeviceTreeNode node, string propertyName, uint value)
        {
            var bytes = new byte[4];
            Endianness.WriteFdt32(bytes, 0, value);
            SetProperty(node, propertyName, bytes);
        }

        /// <summary>
        /// Gets a string property from a node.
        /// <para>从节点获取字符串属性。</para>
        /// </summary>
        /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
        /// <param name="propertyName">The name of the property.<para>属性名称。</para></param>
        /// <returns>The string value, or null if not found.<para>字符串值，如果未找到则为null。</para></returns>
        public string? GetPropertyString(DeviceTreeNode node, string propertyName)
        {
            var property = GetProperty(node, propertyName);
            return property?.AsString();
        }

        /// <summary>
        /// Gets a 32-bit integer property from a node.
        /// <para>从节点获取32位整数属性。</para>
        /// </summary>
        /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
        /// <param name="propertyName">The name of the property.<para>属性名称。</para></param>
        /// <returns>The integer value, or null if not found.<para>整数值，如果未找到则为null。</para></returns>
        public uint? GetPropertyU32(DeviceTreeNode node, string propertyName)
        {
            var property = GetProperty(node, propertyName);
            return property?.AsUInt32();
        }

        #endregion
    }
}
