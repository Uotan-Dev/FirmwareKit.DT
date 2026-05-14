namespace FirmwareKit.DT.Models;

/// <summary>
/// Provides constants for the Flattened Device Tree (FDT) binary format as defined in
/// the Device Tree Specification v0.4 and the libfdt reference implementation.
/// <para>提供扁平设备树（FDT）二进制格式的常量，如设备树规范v0.4和libfdt参考实现中所定义。</para>
/// </summary>
public static class FdtConstants
{
    /// <summary>
    /// The FDT magic number (0xD00DFEED) that identifies a valid Flattened Device Tree.
    /// <para>标识有效扁平设备树的FDT魔数（0xD00DFEED）。</para>
    /// </summary>
    public const uint FdtMagic = 0xD00DFEED;

    /// <summary>
    /// The size of the FDT header in bytes for version 17 and later (40 bytes).
    /// <para>版本17及更高版本的FDT头部大小（40字节）。</para>
    /// </summary>
    public const int HeaderSize = 40;

    /// <summary>
    /// The current FDT format version (17) as defined by the Device Tree Specification.
    /// <para>设备树规范定义的当前FDT格式版本（17）。</para>
    /// </summary>
    public const uint FdtVersion = 17;

    /// <summary>
    /// The last compatible FDT format version (16).
    /// <para>最后兼容的FDT格式版本（16）。</para>
    /// </summary>
    public const uint FdtLastCompVersion = 16;

    /// <summary>
    /// The first supported FDT format version (2).
    /// Version 1 is not practically used and lacks critical fields.
    /// <para>最低支持的FDT格式版本（2）。版本1实际上未使用且缺少关键字段。</para>
    /// </summary>
    public const uint FdtFirstSupportedVersion = 2;

    /// <summary>
    /// The last supported FDT format version (17).
    /// <para>最高支持的FDT格式版本（17）。</para>
    /// </summary>
    public const uint FdtLastSupportedVersion = 17;

    /// <summary>
    /// The byte alignment for structure block data (4 bytes).
    /// <para>结构块数据的字节对齐（4字节）。</para>
    /// </summary>
    public const int Alignment = 4;

    /// <summary>
    /// The byte alignment for the memory reservation block (8 bytes).
    /// <para>内存保留块的字节对齐（8字节）。</para>
    /// </summary>
    public const int MemoryReservationAlignment = 8;

    /// <summary>
    /// The size of a single memory reservation entry in bytes (16 bytes: 8 address + 8 size).
    /// <para>单个内存保留条目的大小（16字节：8字节地址 + 8字节大小）。</para>
    /// </summary>
    public const int MemoryReservationEntrySize = 16;

    /// <summary>
    /// Maximum valid phandle value (0xFFFFFFFE). Value 0 is invalid, 0xFFFFFFFF is reserved.
    /// <para>最大有效phandle值（0xFFFFFFFE）。值0无效，0xFFFFFFFF为保留值。</para>
    /// </summary>
    public const uint MaxPhandle = 0xFFFFFFFE;

    /// <summary>
    /// Invalid phandle value (0). Used to indicate an unset or invalid phandle.
    /// <para>无效的phandle值（0）。用于指示未设置或无效的phandle。</para>
    /// </summary>
    public const uint InvalidPhandle = 0;

    /// <summary>
    /// FDT structure block alignment requirement (4 bytes).
    /// <para>FDT结构块对齐要求（4字节）。</para>
    /// </summary>
    public const int StructureBlockAlignment = 4;

    /// <summary>
    /// FDT strings block alignment requirement (4 bytes).
    /// <para>FDT字符串块对齐要求（4字节）。</para>
    /// </summary>
    public const int StringsBlockAlignment = 4;

    /// <summary>
    /// FDT overall alignment requirement (8 bytes).
    /// <para>FDT整体对齐要求（8字节）。</para>
    /// </summary>
    public const int OverallAlignment = 8;

    /// <summary>
    /// FDT header size for version 1 (28 bytes). Fields: magic, totalsize, off_dt_struct, off_dt_strings, off_mem_rsvmap, version, last_comp_version.
    /// <para>版本1的FDT头部大小（28字节）。字段：magic, totalsize, off_dt_struct, off_dt_strings, off_mem_rsvmap, version, last_comp_version。</para>
    /// </summary>
    public const int V1HeaderSize = 28;

    /// <summary>
    /// FDT header size for version 2 (32 bytes). Adds: boot_cpuid_phys.
    /// <para>版本2的FDT头部大小（32字节）。新增：boot_cpuid_phys。</para>
    /// </summary>
    public const int V2HeaderSize = 32;

    /// <summary>
    /// FDT header size for version 3 (36 bytes). Adds: size_dt_strings.
    /// <para>版本3的FDT头部大小（36字节）。新增：size_dt_strings。</para>
    /// </summary>
    public const int V3HeaderSize = 36;

    /// <summary>
    /// FDT header size for versions 4-16 (36 bytes). Same as v3.
    /// <para>版本4-16的FDT头部大小（36字节）。与v3相同。</para>
    /// </summary>
    public const int V16HeaderSize = 36;

    /// <summary>
    /// FDT header size for version 17 (40 bytes). Adds: size_dt_struct.
    /// <para>版本17的FDT头部大小（40字节）。新增：size_dt_struct。</para>
    /// </summary>
    public const int V17HeaderSize = 40;

    /// <summary>
    /// PHY node phandle reserved value (0xFFFFFFFF).
    /// <para>PHY节点phandle保留值（0xFFFFFFFF）。</para>
    /// </summary>
    public const uint PHYPhandle = 0xFFFFFFFF;

    /// <summary>
    /// FDT structure block tag: Begin Node (0x00000001). Followed by null-terminated node name and padding.
    /// <para>FDT结构块标记：节点开始（0x00000001）。后跟以null结尾的节点名称和填充。</para>
    /// </summary>
    public const uint FdtBeginNode = 0x00000001;

    /// <summary>
    /// FDT structure block tag: End Node (0x00000002).
    /// <para>FDT结构块标记：节点结束（0x00000002）。</para>
    /// </summary>
    public const uint FdtEndNode = 0x00000002;

    /// <summary>
    /// FDT structure block tag: Property (0x00000003). Followed by len, nameoff, and value data.
    /// <para>FDT结构块标记：属性（0x00000003）。后跟len、nameoff和值数据。</para>
    /// </summary>
    public const uint FdtProp = 0x00000003;

    /// <summary>
    /// FDT structure block tag: NOP (0x00000004). Should be ignored by parsers.
    /// <para>FDT结构块标记：无操作（0x00000004）。解析器应忽略此标记。</para>
    /// </summary>
    public const uint FdtNop = 0x00000004;

    /// <summary>
    /// FDT structure block tag: End (0x00000009). Marks the end of the structure block.
    /// <para>FDT结构块标记：结束（0x00000009）。标记结构块的结束。</para>
    /// </summary>
    public const uint FdtEnd = 0x00000009;

    /// <summary>
    /// The size of a property header in the structure block (8 bytes: 4 len + 4 nameoff).
    /// <para>结构块中属性头的大小（8字节：4字节长度 + 4字节名称偏移）。</para>
    /// </summary>
    public const int PropertyHeaderSize = 8;

    /// <summary>
    /// The size of an FDT token in bytes (4 bytes, uint32).
    /// <para>FDT标记的字节大小（4字节，uint32）。</para>
    /// </summary>
    public const int TokenSize = 4;

    /// <summary>
    /// The default number of #address-cells as specified by the Device Tree Specification.
    /// <para>设备树规范指定的默认#address-cells值。</para>
    /// </summary>
    public const int DefaultAddressCells = 2;

    /// <summary>
    /// The default number of #size-cells as specified by the Device Tree Specification.
    /// <para>设备树规范指定的默认#size-cells值。</para>
    /// </summary>
    public const int DefaultSizeCells = 1;

    /// <summary>
    /// The default number of #interrupt-cells.
    /// <para>默认的#interrupt-cells值。</para>
    /// </summary>
    public const int DefaultInterruptCells = 1;

    /// <summary>
    /// The recommended minimum buffer size for fdt_create operations.
    /// <para>fdt_create操作的推荐最小缓冲区大小。</para>
    /// </summary>
    public const int MinCreateBufferSize = 256;

    /// <summary>
    /// Gets the header size for a specific FDT version.
    /// <para>获取特定FDT版本的头部大小。</para>
    /// </summary>
    /// <param name="version">The FDT version number.<para>FDT版本号。</para></param>
    /// <returns>The header size in bytes for the specified version.<para>指定版本的头部大小（字节）。</para></returns>
    public static int GetHeaderSize(uint version)
    {
        return version switch
        {
            <= 1 => V1HeaderSize,
            2 => V2HeaderSize,
            <= 16 => V3HeaderSize,
            _ => V17HeaderSize
        };
    }
}
