namespace FirmwareKit.DT.Models;

/// <summary>
/// Defines the FDT (Flattened Device Tree) token types used in the binary structure block.
/// These tokens are used to encode the structure of the device tree in the DTB binary format.
/// <para>定义FDT（扁平设备树）二进制结构块中使用的令牌类型。这些令牌用于在DTB二进制格式中编码设备树的结构。</para>
/// </summary>
public enum FdtToken : uint
{
    /// <summary>
    /// Start of a node, followed by null-terminated name and padding to 4-byte alignment.
    /// <para>节点开始标记，后跟以null结尾的名称并填充至4字节对齐。</para>
    /// </summary>
    FDT_BEGIN_NODE = 0x00000001,

    /// <summary>
    /// End of a node.
    /// <para>节点结束标记。</para>
    /// </summary>
    FDT_END_NODE = 0x00000002,

    /// <summary>
    /// A property, followed by length (4 bytes), name offset (4 bytes), and value data.
    /// <para>属性标记，后跟长度（4字节）、名称偏移（4字节）和值数据。</para>
    /// </summary>
    FDT_PROP = 0x00000003,

    /// <summary>
    /// No-op token, should be ignored by parsers. Used for padding or marking deleted entries.
    /// <para>无操作令牌，解析器应忽略。用于填充或标记已删除的条目。</para>
    /// </summary>
    FDT_NOP = 0x00000004,

    /// <summary>
    /// End of the structure block.
    /// <para>结构块结束标记。</para>
    /// </summary>
    FDT_END = 0x00000009
}
