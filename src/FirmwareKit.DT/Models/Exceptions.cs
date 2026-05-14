namespace FirmwareKit.DT.Models;

/// <summary>
/// Specifies error codes for Device Tree operations, compatible with libfdt error codes.
/// <para>指定设备树操作的错误代码，与libfdt错误代码兼容。</para>
/// </summary>
public enum FdtErrorCode
{
    /// <summary>No error occurred.<para>未发生错误。</para></summary>
    Ok = 0,

    /// <summary>The requested node or property does not exist.<para>请求的节点或属性不存在。</para></summary>
    NotFound = 1,

    /// <summary>Attempted to create a node or property which already exists.<para>尝试创建已存在的节点或属性。</para></summary>
    Exists = 2,

    /// <summary>Operation needed to expand the device tree, but the buffer did not have sufficient space.<para>操作需要扩展设备树，但缓冲区没有足够的空间。</para></summary>
    NoSpace = 3,

    /// <summary>Function was passed a structure block offset which is out-of-bounds.<para>函数接收到越界的结构块偏移量。</para></summary>
    BadOffset = 4,

    /// <summary>Function was passed a badly formatted path (e.g. missing a leading /).<para>函数接收到格式错误的路径（例如缺少前导/）。</para></summary>
    BadPath = 5,

    /// <summary>Function was passed an invalid phandle (value 0, -1, or malformed).<para>函数接收到无效的phandle（值0、-1或格式错误）。</para></summary>
    BadPhandle = 6,

    /// <summary>Function was passed an incomplete device tree created by sequential-write functions.<para>函数接收到由顺序写入函数创建的不完整设备树。</para></summary>
    BadState = 7,

    /// <summary>FDT or a sub-block is improperly terminated (overflows, goes outside allowed bounds, or isn't properly terminated).<para>FDT或子块未正确终止（溢出、超出允许范围或未正确终止）。</para></summary>
    Truncated = 8,

    /// <summary>Given device tree appears not to be a device tree at all - missing the flattened device tree magic number.<para>给定的设备树似乎不是设备树——缺少扁平化设备树魔数。</para></summary>
    BadMagic = 9,

    /// <summary>Given device tree has a version which can't be handled by the requested operation.<para>给定的设备树版本无法由请求的操作处理。</para></summary>
    BadVersion = 10,

    /// <summary>Given device tree has a corrupt structure block or other serious error (e.g. misnested nodes).<para>给定的设备树具有损坏的结构块或其他严重错误（例如节点嵌套错误）。</para></summary>
    BadStructure = 11,

    /// <summary>For read-write functions, the given device tree has its sub-blocks in an order that the function can't handle.<para>对于读写函数，给定的设备树的子块顺序无法由函数处理。</para></summary>
    BadLayout = 12,

    /// <summary>libfdt internal assertion failure - indicates a bug in the library itself.<para>libfdt内部断言失败——表示库本身存在缺陷。</para></summary>
    Internal = 13,

    /// <summary>Device tree has a #address-cells, #size-cells or similar property with a bad format or value.<para>设备树的#address-cells、#size-cells或类似属性格式或值错误。</para></summary>
    BadNCells = 14,

    /// <summary>Device tree has a property with an unexpected value (e.g. string not NUL-terminated within length).<para>设备树具有意外值的属性（例如字符串在长度内未以NUL终止）。</para></summary>
    BadValue = 15,

    /// <summary>The device tree overlay cannot be applied due to some unexpected or missing value, property or node.<para>由于某些意外或缺失的值、属性或节点，无法应用设备树叠加层。</para></summary>
    BadOverlay = 16,

    /// <summary>The device tree doesn't have any phandle available anymore without causing an overflow.<para>设备树不再有任何可用的phandle，否则会导致溢出。</para></summary>
    NoPhandles = 17,

    /// <summary>The function was passed a flags field that contains invalid flags.<para>函数接收到包含无效标志的标志字段。</para></summary>
    BadFlags = 18,

    /// <summary>The device tree header is not properly aligned (must be 8-byte aligned).<para>设备树头部未正确对齐（必须8字节对齐）。</para></summary>
    Alignment = 19,

    /// <summary>The specified property value type is invalid.<para>指定的属性值类型无效。</para></summary>
    InvalidPropertyType = 20,

    /// <summary>The operation is not supported in the current context.<para>当前上下文不支持该操作。</para></summary>
    NotSupported = 21,

    /// <summary>General unspecified error.<para>一般未指定错误。</para></summary>
    Unknown = 99
}

/// <summary>
/// Base exception for all Device Tree operations.
/// <para>所有设备树操作的基异常。</para>
/// </summary>
public class DeviceTreeException : Exception
{
    /// <summary>
    /// Gets the error code associated with this exception.
    /// <para>获取与此异常关联的错误代码。</para>
    /// </summary>
    public FdtErrorCode ErrorCode { get; }

    /// <summary>
    /// Initializes a new instance with a message and error code.
    /// <para>使用消息和错误代码初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    /// <param name="errorCode">The error code.<para>错误代码。</para></param>
    public DeviceTreeException(string message, FdtErrorCode errorCode = FdtErrorCode.Unknown) : base(message)
    {
        ErrorCode = errorCode;
    }

    /// <summary>
    /// Initializes a new instance with a message and inner exception.
    /// <para>使用消息和内部异常初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    /// <param name="innerException">The inner exception.<para>内部异常。</para></param>
    public DeviceTreeException(string message, Exception innerException) : base(message, innerException)
    {
        ErrorCode = FdtErrorCode.Unknown;
    }

    /// <summary>
    /// Initializes a new instance with a message, error code, and inner exception.
    /// <para>使用消息、错误代码和内部异常初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    /// <param name="errorCode">The error code.<para>错误代码。</para></param>
    /// <param name="innerException">The inner exception.<para>内部异常。</para></param>
    public DeviceTreeException(string message, FdtErrorCode errorCode, Exception innerException) : base(message, innerException)
    {
        ErrorCode = errorCode;
    }

    /// <summary>
    /// Gets the default error message for the specified error code.
    /// <para>获取指定错误代码的默认错误消息。</para>
    /// </summary>
    /// <param name="errorCode">The error code.<para>错误代码。</para></param>
    /// <returns>The default error message.<para>默认错误消息。</para></returns>
    public static string GetDefaultMessage(FdtErrorCode errorCode)
    {
        return errorCode switch
        {
            FdtErrorCode.Ok => "No error",
            FdtErrorCode.NotFound => "The requested node or property does not exist",
            FdtErrorCode.Exists => "Attempted to create a node or property which already exists",
            FdtErrorCode.NoSpace => "Operation needed to expand the device tree, but the buffer did not have sufficient space",
            FdtErrorCode.BadOffset => "Function was passed a structure block offset which is out-of-bounds",
            FdtErrorCode.BadPath => "Function was passed a badly formatted path (e.g. missing a leading /)",
            FdtErrorCode.BadPhandle => "Function was passed an invalid phandle (value 0, -1, or malformed)",
            FdtErrorCode.BadState => "Function was passed an incomplete device tree created by sequential-write functions",
            FdtErrorCode.Truncated => "FDT or a sub-block is improperly terminated",
            FdtErrorCode.BadMagic => "Given device tree appears not to be a device tree - missing the magic number",
            FdtErrorCode.BadVersion => "Given device tree has an unsupported version",
            FdtErrorCode.BadStructure => "Given device tree has a corrupt structure block",
            FdtErrorCode.BadLayout => "Device tree sub-blocks are in an unsupported order",
            FdtErrorCode.Internal => "Internal libfdt assertion failure",
            FdtErrorCode.BadNCells => "Device tree has #address-cells, #size-cells or similar with bad format or value",
            FdtErrorCode.BadValue => "Device tree has a property with an unexpected value",
            FdtErrorCode.BadOverlay => "Device tree overlay cannot be applied",
            FdtErrorCode.NoPhandles => "Device tree has no phandle space available",
            FdtErrorCode.BadFlags => "Function was passed invalid flags",
            FdtErrorCode.Alignment => "Device tree header is not properly aligned (must be 8-byte aligned)",
            FdtErrorCode.InvalidPropertyType => "Specified property value type is invalid",
            FdtErrorCode.NotSupported => "Operation is not supported in the current context",
            _ => "Unknown error"
        };
    }
}

/// <summary>
/// Thrown when a Device Tree file has an invalid format.
/// <para>当设备树文件格式无效时抛出。</para>
/// </summary>
public class InvalidFormatException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public InvalidFormatException(string message) : base(message, FdtErrorCode.BadStructure) { }

    /// <summary>
    /// Initializes a new instance with a message and error code.
    /// <para>使用消息和错误代码初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    /// <param name="errorCode">The error code.<para>错误代码。</para></param>
    public InvalidFormatException(string message, FdtErrorCode errorCode) : base(message, errorCode) { }

    /// <summary>
    /// Initializes a new instance with a message and inner exception.
    /// <para>使用消息和内部异常初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    /// <param name="innerException">The inner exception.<para>内部异常。</para></param>
    public InvalidFormatException(string message, Exception innerException) : base(message, FdtErrorCode.BadStructure, innerException) { }
}

/// <summary>
/// Thrown when a requested node is not found in the Device Tree.
/// <para>当在设备树中找不到请求的节点时抛出。</para>
/// </summary>
public class NodeNotFoundException : DeviceTreeException
{
    /// <summary>Gets the path of the node that was not found.<para>获取未找到的节点路径。</para></summary>
    public string NodePath { get; }

    /// <summary>
    /// Initializes a new instance with the node path.
    /// <para>使用节点路径初始化新实例。</para>
    /// </summary>
    /// <param name="path">The path of the node that was not found.<para>未找到的节点路径。</para></param>
    public NodeNotFoundException(string path) : base($"Node not found: {path}", FdtErrorCode.NotFound)
    {
        NodePath = path;
    }
}

/// <summary>
/// Thrown when a requested property is not found on a Device Tree node.
/// <para>当在设备树节点上找不到请求的属性时抛出。</para>
/// </summary>
public class PropertyNotFoundException : DeviceTreeException
{
    /// <summary>Gets the name of the property that was not found.<para>获取未找到的属性名称。</para></summary>
    public string PropertyName { get; }

    /// <summary>Gets the path of the node where the property was expected.<para>获取预期属性的节点路径。</para></summary>
    public string NodePath { get; }

    /// <summary>
    /// Initializes a new instance with the node path and property name.
    /// <para>使用节点路径和属性名称初始化新实例。</para>
    /// </summary>
    /// <param name="nodeName">The node path.<para>节点路径。</para></param>
    /// <param name="propertyName">The property name.<para>属性名称。</para></param>
    public PropertyNotFoundException(string nodeName, string propertyName)
        : base($"Property '{propertyName}' not found in node '{nodeName}'", FdtErrorCode.NotFound)
    {
        NodePath = nodeName;
        PropertyName = propertyName;
    }
}

/// <summary>
/// Thrown when a phandle value is invalid.
/// <para>当phandle值无效时抛出。</para>
/// </summary>
public class PhandleException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public PhandleException(string message) : base(message, FdtErrorCode.BadPhandle) { }
}

/// <summary>
/// Thrown when the device tree has a version compatibility issue.
/// <para>当设备树存在版本兼容性问题时抛出。</para>
/// </summary>
public class VersionException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public VersionException(string message) : base(message, FdtErrorCode.BadVersion) { }
}

/// <summary>
/// Thrown when a property value is invalid.
/// <para>当属性值无效时抛出。</para>
/// </summary>
public class PropertyValueException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public PropertyValueException(string message) : base(message, FdtErrorCode.BadValue) { }
}

/// <summary>
/// Thrown when there is insufficient buffer space for an operation.
/// <para>当操作缓冲区空间不足时抛出。</para>
/// </summary>
public class InsufficientSpaceException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public InsufficientSpaceException(string message) : base(message, FdtErrorCode.NoSpace) { }
}

/// <summary>
/// Thrown when an alignment error occurs.
/// <para>当发生对齐错误时抛出。</para>
/// </summary>
public class AlignmentException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public AlignmentException(string message) : base(message, FdtErrorCode.Alignment) { }
}

/// <summary>
/// Thrown when an operation is not supported.
/// <para>当操作不受支持时抛出。</para>
/// </summary>
public class NotSupportedException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public NotSupportedException(string message) : base(message, FdtErrorCode.NotSupported) { }
}

/// <summary>
/// Thrown when a property type is invalid.
/// <para>当属性类型无效时抛出。</para>
/// </summary>
public class InvalidPropertyTypeException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public InvalidPropertyTypeException(string message) : base(message, FdtErrorCode.InvalidPropertyType) { }
}

/// <summary>
/// Thrown when a node or property already exists.
/// <para>当节点或属性已存在时抛出。</para>
/// </summary>
public class AlreadyExistsException : DeviceTreeException
{
    /// <summary>
    /// Gets the name of the node or property that already exists.
    /// <para>获取已存在的节点或属性名称。</para>
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Initializes a new instance with the name of the existing item.
    /// <para>使用已存在项的名称初始化新实例。</para>
    /// </summary>
    /// <param name="name">The name of the existing item.<para>已存在项的名称。</para></param>
    public AlreadyExistsException(string name) : base($"'{name}' already exists", FdtErrorCode.Exists)
    {
        Name = name;
    }
}

/// <summary>
/// Thrown when a path is invalid.
/// <para>当路径无效时抛出。</para>
/// </summary>
public class InvalidPathException : DeviceTreeException
{
    /// <summary>
    /// Gets the invalid path.
    /// <para>获取无效路径。</para>
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Initializes a new instance with the invalid path.
    /// <para>使用无效路径初始化新实例。</para>
    /// </summary>
    /// <param name="path">The invalid path.<para>无效路径。</para></param>
    public InvalidPathException(string path) : base($"Invalid path: {path}", FdtErrorCode.BadPath)
    {
        Path = path;
    }
}

/// <summary>
/// Thrown when an offset is invalid.
/// <para>当偏移量无效时抛出。</para>
/// </summary>
public class InvalidOffsetException : DeviceTreeException
{
    /// <summary>
    /// Gets the invalid offset.
    /// <para>获取无效偏移量。</para>
    /// </summary>
    public int Offset { get; }

    /// <summary>
    /// Initializes a new instance with the invalid offset.
    /// <para>使用无效偏移量初始化新实例。</para>
    /// </summary>
    /// <param name="offset">The invalid offset.<para>无效偏移量。</para></param>
    public InvalidOffsetException(int offset) : base($"Invalid offset: {offset}", FdtErrorCode.BadOffset)
    {
        Offset = offset;
    }
}

/// <summary>
/// Thrown when the device tree is in an invalid state.
/// <para>当设备树处于无效状态时抛出。</para>
/// </summary>
public class InvalidStateException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public InvalidStateException(string message) : base(message, FdtErrorCode.BadState) { }
}

/// <summary>
/// Thrown when the device tree is truncated.
/// <para>当设备树被截断时抛出。</para>
/// </summary>
public class TruncatedException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public TruncatedException(string message) : base(message, FdtErrorCode.Truncated) { }
}

/// <summary>
/// Thrown when the device tree has a bad magic number.
/// <para>当设备树魔数错误时抛出。</para>
/// </summary>
public class BadMagicException : DeviceTreeException
{
    /// <summary>
    /// Gets the actual magic number.
    /// <para>获取实际的魔数。</para>
    /// </summary>
    public uint ActualMagic { get; }

    /// <summary>
    /// Gets the expected magic number.
    /// <para>获取预期的魔数。</para>
    /// </summary>
    public uint ExpectedMagic { get; }

    /// <summary>
    /// Initializes a new instance with the actual and expected magic numbers.
    /// <para>使用实际和预期的魔数初始化新实例。</para>
    /// </summary>
    /// <param name="actualMagic">The actual magic number.<para>实际的魔数。</para></param>
    /// <param name="expectedMagic">The expected magic number.<para>预期的魔数。</para></param>
    public BadMagicException(uint actualMagic, uint expectedMagic = FdtConstants.FdtMagic)
        : base($"Bad magic number: 0x{actualMagic:X8} (expected 0x{expectedMagic:X8})", FdtErrorCode.BadMagic)
    {
        ActualMagic = actualMagic;
        ExpectedMagic = expectedMagic;
    }
}

/// <summary>
/// Thrown when the device tree has a bad layout.
/// <para>当设备树布局错误时抛出。</para>
/// </summary>
public class BadLayoutException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public BadLayoutException(string message) : base(message, FdtErrorCode.BadLayout) { }
}

/// <summary>
/// Thrown when an internal error occurs.
/// <para>当发生内部错误时抛出。</para>
/// </summary>
public class InternalException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public InternalException(string message) : base(message, FdtErrorCode.Internal) { }
}

/// <summary>
/// Thrown when there are bad #address-cells or #size-cells properties.
/// <para>当#address-cells或#size-cells属性错误时抛出。</para>
/// </summary>
public class BadNCellsException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public BadNCellsException(string message) : base(message, FdtErrorCode.BadNCells) { }
}

/// <summary>
/// Thrown when invalid flags are passed.
/// <para>当传递无效标志时抛出。</para>
/// </summary>
public class BadFlagsException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public BadFlagsException(string message) : base(message, FdtErrorCode.BadFlags) { }
}

/// <summary>
/// Thrown when no phandles are available.
/// <para>当没有可用的phandle时抛出。</para>
/// </summary>
public class NoPhandlesException : DeviceTreeException
{
    /// <summary>
    /// Initializes a new instance with a message.
    /// <para>使用消息初始化新实例。</para>
    /// </summary>
    /// <param name="message">The error message.<para>错误消息。</para></param>
    public NoPhandlesException(string message) : base(message, FdtErrorCode.NoPhandles) { }
}
