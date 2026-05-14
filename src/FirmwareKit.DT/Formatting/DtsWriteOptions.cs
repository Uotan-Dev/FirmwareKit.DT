namespace FirmwareKit.DT.Formatting;

/// <summary>
/// Specifies options for controlling DTS (Device Tree Source) output formatting.
/// <para>指定用于控制DTS（设备树源码）输出格式的选项。</para>
/// </summary>
/// <example>
/// <code>
/// var options = new DtsWriteOptions
/// {
///     UsePhandleReferences = true,
///     IncludeComments = true,
///     SortProperties = false
/// };
/// var dts = tree.ToDts(options);
/// </code>
/// </example>
public sealed class DtsWriteOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether phandle values should be rendered
    /// as <c>&amp;label</c> references when the target node has a label.
    /// When false, phandle values are rendered as hex cell values.
    /// <para>获取或设置一个值，指示当目标节点具有标签时，phandle值是否应渲染为<c>&amp;label</c>引用。
    /// 为false时，phandle值渲染为十六进制单元格值。</para>
    /// </summary>
    /// <value>The default value is <c>true</c>.<para>默认值为<c>true</c>。</para></value>
    public bool UsePhandleReferences { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether comments (preceding comments on nodes and properties)
    /// should be included in the DTS output.
    /// <para>获取或设置一个值，指示DTS输出中是否应包含注释（节点和属性的前置注释）。</para>
    /// </summary>
    /// <value>The default value is <c>true</c>.<para>默认值为<c>true</c>。</para></value>
    public bool IncludeComments { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether properties within each node
    /// should be sorted alphabetically by name in the DTS output.
    /// <para>获取或设置一个值，指示DTS输出中每个节点内的属性是否应按名称字母顺序排序。</para>
    /// </summary>
    /// <value>The default value is <c>false</c>.<para>默认值为<c>false</c>。</para></value>
    public bool SortProperties { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether cell values should be formatted as hexadecimal.
    /// When false, cell values are formatted as decimal numbers.
    /// <para>获取或设置一个值，指示单元格值是否应格式化为十六进制。为false时，单元格值格式化为十进制数。</para>
    /// </summary>
    /// <value>The default value is <c>true</c>.<para>默认值为<c>true</c>。</para></value>
    public bool UseHexForCells { get; set; } = true;

    /// <summary>
    /// Gets or sets the number of spaces per indent level. A value of 0 uses tab characters.
    /// <para>获取或设置每个缩进级别的空格数。值为0时使用制表符。</para>
    /// </summary>
    /// <value>The default value is <c>0</c> (tabs).<para>默认值为<c>0</c>（制表符）。</para></value>
    public int IndentSize { get; set; }

    /// <summary>
    /// Gets the default write options with all settings at their default values.
    /// <para>获取所有设置为默认值的默认写入选项。</para>
    /// </summary>
    public static DtsWriteOptions Default { get; } = new();
}
