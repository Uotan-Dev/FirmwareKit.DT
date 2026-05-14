using FirmwareKit.DT.Models;

namespace FirmwareKit.DT
{
    /// <summary>
    /// Defines a unified interface for Device Tree operations with consistent API design.
    /// This interface provides a standardized way to interact with device trees.
    /// <para>定义具有一致API设计的设备树操作统一接口。此接口提供与设备树交互的标准化方式。</para>
    /// </summary>
    public interface IDeviceTreeOperations
    {
        /// <summary>
        /// Gets the root node of the device tree.
        /// <para>获取设备树的根节点。</para>
        /// </summary>
        DeviceTreeNode Root { get; }

        /// <summary>
        /// Gets the version of the device tree.
        /// <para>获取设备树的版本。</para>
        /// </summary>
        uint Version { get; }

        /// <summary>
        /// Finds a node by its full path.
        /// <para>按完整路径查找节点。</para>
        /// </summary>
        /// <param name="path">The path of the node to find.<para>要查找的节点路径。</para></param>
        /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则为null。</para></returns>
        DeviceTreeNode? FindNode(string path);

        /// <summary>
        /// Finds a node by its phandle.
        /// <para>按phandle查找节点。</para>
        /// </summary>
        /// <param name="phandle">The phandle of the node to find.<para>要查找的节点的phandle。</para></param>
        /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则为null。</para></returns>
        DeviceTreeNode? FindNodeByPhandle(uint phandle);

        /// <summary>
        /// Finds a node by its alias.
        /// <para>按别名查找节点。</para>
        /// </summary>
        /// <param name="alias">The alias of the node to find.<para>要查找的节点别名。</para></param>
        /// <returns>The found node, or null if not found.<para>找到的节点，如果未找到则为null。</para></returns>
        DeviceTreeNode? FindNodeByAlias(string alias);

        /// <summary>
        /// Gets a property value from a node.
        /// <para>从节点获取属性值。</para>
        /// </summary>
        /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
        /// <param name="propertyName">The name of the property.<para>属性名称。</para></param>
        /// <returns>The property value, or null if not found.<para>属性值，如果未找到则为null。</para></returns>
        DeviceTreeProperty? GetProperty(DeviceTreeNode node, string propertyName);

        /// <summary>
        /// Sets a property value on a node.
        /// <para>设置节点的属性值。</para>
        /// </summary>
        /// <param name="node">The node to set the property on.<para>要设置属性的节点。</para></param>
        /// <param name="propertyName">The name of the property.<para>属性名称。</para></param>
        /// <param name="value">The value to set.<para>要设置的值。</para></param>
        void SetProperty(DeviceTreeNode node, string propertyName, byte[] value);

        /// <summary>
        /// Removes a property from a node.
        /// <para>从节点移除属性。</para>
        /// </summary>
        /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
        /// <param name="propertyName">The name of the property to remove.<para>要移除的属性名称。</para></param>
        /// <returns>True if the property was removed, false if it didn't exist.<para>如果属性被移除则为true，如果不存在则为false。</para></returns>
        bool RemoveProperty(DeviceTreeNode node, string propertyName);

        /// <summary>
        /// Adds a new child node to a parent node.
        /// <para>向父节点添加新的子节点。</para>
        /// </summary>
        /// <param name="parent">The parent node.<para>父节点。</para></param>
        /// <param name="name">The name of the new node.<para>新节点的名称。</para></param>
        /// <returns>The newly created node.<para>新创建的节点。</para></returns>
        DeviceTreeNode AddNode(DeviceTreeNode parent, string name);

        /// <summary>
        /// Removes a node from the device tree.
        /// <para>从设备树中移除节点。</para>
        /// </summary>
        /// <param name="node">The node to remove.<para>要移除的节点。</para></param>
        /// <returns>True if the node was removed, false if it wasn't found.<para>如果节点被移除则为true，如果未找到则为false。</para></returns>
        bool RemoveNode(DeviceTreeNode node);

        /// <summary>
        /// Validates the device tree structure.
        /// <para>验证设备树结构。</para>
        /// </summary>
        /// <returns>A validation result indicating any issues.<para>指示任何问题的验证结果。</para></returns>
        DeviceTreeValidationResult Validate();

        /// <summary>
        /// Converts the device tree to DTB format.
        /// <para>将设备树转换为DTB格式。</para>
        /// </summary>
        /// <returns>The device tree in DTB format.<para>DTB格式的设备树。</para></returns>
        byte[] ToDtb();

        /// <summary>
        /// Converts the device tree to DTS format.
        /// <para>将设备树转换为DTS格式。</para>
        /// </summary>
        /// <returns>The device tree in DTS format.<para>DTS格式的设备树。</para></returns>
        string ToDts();
    }

    /// <summary>
    /// Defines operations for device tree memory management.
    /// <para>定义设备树内存管理操作。</para>
    /// </summary>
    public interface IDeviceTreeMemoryOperations
    {
        /// <summary>
        /// Resizes the device tree buffer.
        /// <para>调整设备树缓冲区大小。</para>
        /// </summary>
        /// <param name="newSize">The new size of the buffer.<para>缓冲区的新大小。</para></param>
        void Resize(int newSize);

        /// <summary>
        /// Packs the device tree to remove unused space.
        /// <para>打包设备树以移除未使用的空间。</para>
        /// </summary>
        void Pack();

        /// <summary>
        /// Opens an existing device tree into a buffer.
        /// <para>将现有设备树打开到缓冲区中。</para>
        /// </summary>
        /// <param name="sourceData">The source device tree data.<para>源设备树数据。</para></param>
        /// <param name="extraSpace">Extra space to allocate.<para>要分配的额外空间。</para></param>
        void OpenInto(ReadOnlySpan<byte> sourceData, int extraSpace = 0);

        /// <summary>
        /// Gets the current size of the device tree buffer.
        /// <para>获取设备树缓冲区的当前大小。</para>
        /// </summary>
        int BufferSize { get; }

        /// <summary>
        /// Gets the amount of free space in the buffer.
        /// <para>获取缓冲区中的可用空间量。</para>
        /// </summary>
        int FreeSpace { get; }
    }

    /// <summary>
    /// Defines operations for device tree version compatibility.
    /// <para>定义设备树版本兼容性操作。</para>
    /// </summary>
    public interface IDeviceTreeVersionOperations
    {
        /// <summary>
        /// Gets the minimum supported FDT version.
        /// <para>获取最低支持的FDT版本。</para>
        /// </summary>
        uint MinimumSupportedVersion { get; }

        /// <summary>
        /// Gets the maximum supported FDT version.
        /// <para>获取最高支持的FDT版本。</para>
        /// </summary>
        uint MaximumSupportedVersion { get; }

        /// <summary>
        /// Checks if a version is supported.
        /// <para>检查版本是否受支持。</para>
        /// </summary>
        /// <param name="version">The version to check.<para>要检查的版本。</para></param>
        /// <returns>True if supported, false otherwise.<para>如果受支持则为true，否则为false。</para></returns>
        bool IsVersionSupported(uint version);

        /// <summary>
        /// Converts the device tree to a specific version.
        /// <para>将设备树转换为特定版本。</para>
        /// </summary>
        /// <param name="targetVersion">The target version.<para>目标版本。</para></param>
        /// <returns>The converted device tree data.<para>转换后的设备树数据。</para></returns>
        byte[] ConvertToVersion(uint targetVersion);

        /// <summary>
        /// Parses device tree data with version compatibility.
        /// <para>按版本兼容性解析设备树数据。</para>
        /// </summary>
        /// <param name="data">The device tree data to parse.<para>要解析的设备树数据。</para></param>
        /// <returns>The parsed device tree.<para>解析后的设备树。</para></returns>
        IDeviceTreeOperations ParseWithCompatibility(ReadOnlySpan<byte> data);
    }

    /// <summary>
    /// Represents the result of device tree validation.
    /// <para>表示设备树验证的结果。</para>
    /// </summary>
    public class DeviceTreeValidationResult
    {
        /// <summary>
        /// Gets a value indicating whether the validation was successful.
        /// <para>获取一个值，指示验证是否成功。</para>
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Gets the collection of validation errors.
        /// <para>获取验证错误集合。</para>
        /// </summary>
        public IReadOnlyList<DeviceTreeValidationError> Errors { get; set; } = Array.Empty<DeviceTreeValidationError>();

        /// <summary>
        /// Gets the collection of validation warnings.
        /// <para>获取验证警告集合。</para>
        /// </summary>
        public IReadOnlyList<DeviceTreeValidationError> Warnings { get; set; } = Array.Empty<DeviceTreeValidationError>();
    }

    /// <summary>
    /// Represents a device tree validation error or warning.
    /// <para>表示设备树验证错误或警告。</para>
    /// </summary>
    public class DeviceTreeValidationError
    {
        /// <summary>
        /// Gets the error code.
        /// <para>获取错误代码。</para>
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets the error message.
        /// <para>获取错误消息。</para>
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets the path of the node where the error occurred.
        /// <para>获取发生错误的节点路径。</para>
        /// </summary>
        public string? NodePath { get; set; }

        /// <summary>
        /// Gets the name of the property where the error occurred.
        /// <para>获取发生错误的属性名称。</para>
        /// </summary>
        public string? PropertyName { get; set; }

        /// <summary>
        /// Gets the severity of the error.
        /// <para>获取错误的严重程度。</para>
        /// </summary>
        public ValidationSeverity Severity { get; set; }
    }

    /// <summary>
    /// Specifies the severity of a validation error.
    /// <para>指定验证错误的严重程度。</para>
    /// </summary>
    public enum ValidationSeverity
    {
        /// <summary>
        /// Informational message.
        /// <para>信息消息。</para>
        /// </summary>
        Info,

        /// <summary>
        /// Warning message.
        /// <para>警告消息。</para>
        /// </summary>
        Warning,

        /// <summary>
        /// Error message.
        /// <para>错误消息。</para>
        /// </summary>
        Error
    }
}
