using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Semantics;

/// <summary>
/// Specifies the type of a nexus node in a Device Tree.
/// A nexus node is an intermediate node that maps specifier values from one domain to another.
/// <para>指定设备树中nexus节点的类型。
/// nexus节点是将说明符值从一个域映射到另一个域的中间节点。</para>
/// </summary>
public enum NexusType
{
    /// <summary>
    /// Interrupt nexus node, containing interrupt-map property.
    /// <para>中断nexus节点，包含interrupt-map属性。</para>
    /// </summary>
    Interrupt = 0,

    /// <summary>
    /// DMA nexus node, containing dma-ranges property.
    /// <para>DMA nexus节点，包含dma-ranges属性。</para>
    /// </summary>
    Dma = 1,

    /// <summary>
    /// Clock nexus node, containing #clock-cells property.
    /// <para>时钟nexus节点，包含#clock-cells属性。</para>
    /// </summary>
    Clock = 2,

    /// <summary>
    /// GPIO nexus node, containing #gpio-cells property.
    /// <para>GPIO nexus节点，包含#gpio-cells属性。</para>
    /// </summary>
    Gpio = 3,

    /// <summary>
    /// PHY nexus node, containing #phy-cells property.
    /// <para>PHY nexus节点，包含#phy-cells属性。</para>
    /// </summary>
    Phy = 4,

    /// <summary>
    /// Reset nexus node, containing #reset-cells property.
    /// <para>复位nexus节点，包含#reset-cells属性。</para>
    /// </summary>
    Reset = 5,

    /// <summary>
    /// Power domain nexus node, containing #power-domain-cells property.
    /// <para>电源域nexus节点，包含#power-domain-cells属性。</para>
    /// </summary>
    PowerDomain = 6,

    /// <summary>
    /// Custom nexus type for vendor-specific nexus nodes.
    /// <para>自定义nexus类型，用于供应商特定的nexus节点。</para>
    /// </summary>
    Custom = 99
}

/// <summary>
/// Provides comprehensive information about a nexus node in a Device Tree,
/// including its type, cells properties, and validity.
/// <para>提供设备树中nexus节点的综合信息，
/// 包括其类型、cells属性和有效性。</para>
/// </summary>
public sealed class NexusNodeInfo
{
    /// <summary>
    /// Gets the nexus node.
    /// <para>获取nexus节点。</para>
    /// </summary>
    public DeviceTreeNode Node { get; }

    /// <summary>
    /// Gets the type of nexus.
    /// <para>获取nexus类型。</para>
    /// </summary>
    public NexusType Type { get; }

    /// <summary>
    /// Gets the #address-cells value of this nexus node.
    /// <para>获取此nexus节点的#address-cells值。</para>
    /// </summary>
    public int AddressCells { get; }

    /// <summary>
    /// Gets the #interrupt-cells value for interrupt nexus nodes.
    /// <para>获取中断nexus节点的#interrupt-cells值。</para>
    /// </summary>
    public int InterruptCells { get; }

    /// <summary>
    /// Gets the #dma-cells value for DMA nexus nodes.
    /// <para>获取DMA nexus节点的#dma-cells值。</para>
    /// </summary>
    public int DmaCells { get; }

    /// <summary>
    /// Gets the #clock-cells value for clock nexus nodes.
    /// <para>获取时钟nexus节点的#clock-cells值。</para>
    /// </summary>
    public int ClockCells { get; }

    /// <summary>
    /// Gets the #gpio-cells value for GPIO nexus nodes.
    /// <para>获取GPIO nexus节点的#gpio-cells值。</para>
    /// </summary>
    public int GpioCells { get; }

    /// <summary>
    /// Gets a value indicating whether this node is a valid nexus node.
    /// A valid nexus node must have the appropriate #*-cells property and
    /// a mapping property (e.g., interrupt-map for interrupt nexus).
    /// <para>获取一个值，指示此节点是否为有效的nexus节点。
    /// 有效的nexus节点必须具有相应的#*-cells属性和映射属性
    /// （例如中断nexus的interrupt-map）。</para>
    /// </summary>
    public bool IsNexus { get; }

    /// <summary>
    /// Gets the #*-cells property name for this nexus type, or null if unknown.
    /// <para>获取此nexus类型的#*-cells属性名称，如果未知则返回null。</para>
    /// </summary>
    public string? CellsPropertyName { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="NexusNodeInfo"/> class.
    /// <para>初始化<see cref="NexusNodeInfo"/>类的新实例。</para>
    /// </summary>
    /// <param name="node">The nexus node.<para>nexus节点。</para></param>
    /// <param name="type">The type of nexus.<para>nexus类型。</para></param>
    /// <param name="addressCells">The #address-cells value.<para>#address-cells值。</para></param>
    /// <param name="interruptCells">The #interrupt-cells value.<para>#interrupt-cells值。</para></param>
    /// <param name="dmaCells">The #dma-cells value.<para>#dma-cells值。</para></param>
    /// <param name="clockCells">The #clock-cells value.<para>#clock-cells值。</para></param>
    /// <param name="gpioCells">The #gpio-cells value.<para>#gpio-cells值。</para></param>
    /// <param name="isNexus">Whether this node is a valid nexus node.<para>此节点是否为有效的nexus节点。</para></param>
    /// <param name="cellsPropertyName">The #*-cells property name.<para>#*-cells属性名称。</para></param>
    public NexusNodeInfo(
        DeviceTreeNode node,
        NexusType type,
        int addressCells,
        int interruptCells,
        int dmaCells,
        int clockCells,
        int gpioCells,
        bool isNexus,
        string? cellsPropertyName)
    {
        Node = node ?? throw new ArgumentNullException(nameof(node));
        Type = type;
        AddressCells = addressCells;
        InterruptCells = interruptCells;
        DmaCells = dmaCells;
        ClockCells = clockCells;
        GpioCells = gpioCells;
        IsNexus = isNexus;
        CellsPropertyName = cellsPropertyName;
    }

    /// <summary>
    /// Returns a string representation of the nexus node info.
    /// <para>返回nexus节点信息的字符串表示。</para>
    /// </summary>
    /// <returns>A string describing the nexus node info.<para>描述nexus节点信息的字符串。</para></returns>
    public override string ToString()
    {
        var cellsInfo = Type switch
        {
            NexusType.Interrupt => $"#interrupt-cells={InterruptCells}",
            NexusType.Dma => $"#dma-cells={DmaCells}",
            NexusType.Clock => $"#clock-cells={ClockCells}",
            NexusType.Gpio => $"#gpio-cells={GpioCells}",
            _ => CellsPropertyName != null ? $"{CellsPropertyName}=?" : "cells=unknown"
        };
        return $"[{Type}] {Node.FullName} #address-cells={AddressCells} {cellsInfo} valid={IsNexus}";
    }
}

/// <summary>
/// Represents the result of mapping an input specifier through a nexus node,
/// containing the input specifier, resolved parent, and output specifier.
/// <para>表示通过nexus节点映射输入说明符的结果，
/// 包含输入说明符、解析的父节点和输出说明符。</para>
/// </summary>
public readonly struct NexusMappingResult : IEquatable<NexusMappingResult>
{
    /// <summary>
    /// Gets the input specifier cells that were provided to the nexus mapping.
    /// <para>获取提供给nexus映射的输入说明符单元格。</para>
    /// </summary>
    public uint[] InputSpecifier { get; }

    /// <summary>
    /// Gets the resolved interrupt parent phandle for interrupt nexus mapping.
    /// For non-interrupt nexus types, this is 0.
    /// <para>获取中断nexus映射的已解析中断父phandle。
    /// 对于非中断nexus类型，此值为0。</para>
    /// </summary>
    public uint InterruptParent { get; }

    /// <summary>
    /// Gets the output specifier cells after mapping through the nexus node.
    /// <para>获取通过nexus节点映射后的输出说明符单元格。</para>
    /// </summary>
    public uint[] OutputSpecifier { get; }

    /// <summary>
    /// Gets the resolved target node referenced by the mapping.
    /// <para>获取映射引用的已解析目标节点。</para>
    /// </summary>
    public DeviceTreeNode TargetNode { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="NexusMappingResult"/> struct.
    /// <para>初始化<see cref="NexusMappingResult"/>结构的新实例。</para>
    /// </summary>
    /// <param name="inputSpecifier">The input specifier cells.<para>输入说明符单元格。</para></param>
    /// <param name="interruptParent">The resolved interrupt parent phandle.<para>已解析的中断父phandle。</para></param>
    /// <param name="outputSpecifier">The output specifier cells after mapping.<para>映射后的输出说明符单元格。</para></param>
    /// <param name="targetNode">The resolved target node.<para>已解析的目标节点。</para></param>
    public NexusMappingResult(uint[] inputSpecifier, uint interruptParent, uint[] outputSpecifier, DeviceTreeNode targetNode)
    {
        InputSpecifier = inputSpecifier;
        InterruptParent = interruptParent;
        OutputSpecifier = outputSpecifier;
        TargetNode = targetNode;
    }

    /// <summary>
    /// Determines whether this instance equals another.
    /// <para>确定此实例是否等于另一个实例。</para>
    /// </summary>
    /// <param name="other">The other instance to compare.<para>要比较的另一个实例。</para></param>
    /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
    public bool Equals(NexusMappingResult other) =>
        InterruptParent == other.InterruptParent &&
        ReferenceEquals(TargetNode, other.TargetNode) &&
        InputSpecifier.SequenceEqual(other.InputSpecifier) &&
        OutputSpecifier.SequenceEqual(other.OutputSpecifier);

    /// <summary>
    /// Determines whether this instance equals the specified object.
    /// <para>确定此实例是否等于指定的对象。</para>
    /// </summary>
    /// <param name="obj">The object to compare.<para>要比较的对象。</para></param>
    /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
    public override bool Equals(object? obj) => obj is NexusMappingResult other && Equals(other);

    /// <summary>
    /// Gets the hash code for this instance.
    /// <para>获取此实例的哈希代码。</para>
    /// </summary>
    /// <returns>The hash code.<para>哈希代码。</para></returns>
    public override int GetHashCode()
    {
        int hash = (int)InterruptParent;
        hash = hash * 31 + (TargetNode?.GetHashCode() ?? 0);
        foreach (var cell in InputSpecifier)
            hash = hash * 31 + cell.GetHashCode();
        foreach (var cell in OutputSpecifier)
            hash = hash * 31 + cell.GetHashCode();
        return hash;
    }

    /// <summary>
    /// Returns a string representation of the nexus mapping result.
    /// <para>返回nexus映射结果的字符串表示。</para>
    /// </summary>
    /// <returns>A string representation.<para>字符串表示。</para></returns>
    public override string ToString()
    {
        var inputStr = FormatCells(InputSpecifier);
        var outputStr = FormatCells(OutputSpecifier);
        var parentStr = InterruptParent != 0 ? $" parent=0x{InterruptParent:X}" : "";
        return $"[{inputStr} ->{parentStr} {outputStr}] target={TargetNode.FullName}";
    }

    /// <summary>
    /// Determines whether two NexusMappingResult instances are equal.
    /// <para>确定两个NexusMappingResult实例是否相等。</para>
    /// </summary>
    /// <param name="left">The left instance.<para>左侧实例。</para></param>
    /// <param name="right">The right instance.<para>右侧实例。</para></param>
    /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
    public static bool operator ==(NexusMappingResult left, NexusMappingResult right) => left.Equals(right);

    /// <summary>
    /// Determines whether two NexusMappingResult instances are not equal.
    /// <para>确定两个NexusMappingResult实例是否不相等。</para>
    /// </summary>
    /// <param name="left">The left instance.<para>左侧实例。</para></param>
    /// <param name="right">The right instance.<para>右侧实例。</para></param>
    /// <returns>true if not equal; otherwise, false.<para>如果不相等则为true；否则为false。</para></returns>
    public static bool operator !=(NexusMappingResult left, NexusMappingResult right) => !left.Equals(right);

    private static string FormatCells(uint[] cells) =>
        cells.Length == 0 ? "<empty>" : string.Join(" ", cells.Select(c => $"0x{c:X}"));
}

/// <summary>
/// Provides extension methods for parsing and resolving nexus nodes
/// according to the Device Tree Specification. A nexus node is an intermediate
/// node that maps specifier values (interrupts, DMA, clocks, GPIOs, etc.)
/// from one domain to another.
/// <para>提供根据设备树规范解析和解析nexus节点的扩展方法。
/// nexus节点是将说明符值（中断、DMA、时钟、GPIO等）从一个域映射到另一个域的中间节点。</para>
/// </summary>
public static class NexusNodeParser
{
    private static readonly Dictionary<string, NexusType> CellsPropertyToNexusType = new(StringComparer.Ordinal)
    {
        ["#interrupt-cells"] = NexusType.Interrupt,
        ["#dma-cells"] = NexusType.Dma,
        ["#clock-cells"] = NexusType.Clock,
        ["#gpio-cells"] = NexusType.Gpio,
        ["#phy-cells"] = NexusType.Phy,
        ["#reset-cells"] = NexusType.Reset,
        ["#power-domain-cells"] = NexusType.PowerDomain
    };

    /// <summary>
    /// Detects the nexus type of a node based on its properties.
    /// Examines the node's #*-cells properties and mapping properties
    /// to determine what kind of nexus node it is.
    /// <para>根据节点的属性检测其nexus类型。
    /// 检查节点的#*-cells属性和映射属性以确定它是哪种nexus节点。</para>
    /// </summary>
    /// <param name="node">The node to examine.<para>要检查的节点。</para></param>
    /// <returns>The detected nexus type, or <see cref="NexusType.Custom"/> if no standard type matches.<para>检测到的nexus类型，如果没有匹配的标准类型则返回<see cref="NexusType.Custom"/>。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public static NexusType DetectNexusType(this DeviceTreeNode node)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));

        if (node.HasProperty("interrupt-map"))
            return NexusType.Interrupt;

        if (node.HasProperty("dma-ranges"))
            return NexusType.Dma;

        foreach (var kvp in CellsPropertyToNexusType)
        {
            if (node.HasProperty(kvp.Key))
                return kvp.Value;
        }

        return NexusType.Custom;
    }

    /// <summary>
    /// Gets comprehensive nexus node information for the specified node,
    /// including its type, cells property values, and validity.
    /// <para>获取指定节点的综合nexus节点信息，
    /// 包括其类型、cells属性值和有效性。</para>
    /// </summary>
    /// <param name="node">The node to examine.<para>要检查的节点。</para></param>
    /// <returns>A <see cref="NexusNodeInfo"/> instance describing the nexus characteristics of the node.<para>描述节点nexus特征的<see cref="NexusNodeInfo"/>实例。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public static NexusNodeInfo GetNexusInfo(this DeviceTreeNode node)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));

        var type = node.DetectNexusType();
        var addressCells = SemanticPropertyParser.GetAddressCells(node);
        var interruptCells = SemanticPropertyParser.GetInterruptCells(node);
        var dmaCells = SemanticPropertyParser.GetDmaCells(node);
        var clockCells = SemanticPropertyParser.GetClockCells(node);
        var gpioCells = SemanticPropertyParser.GetGpioCells(node);

        var cellsPropertyName = type switch
        {
            NexusType.Interrupt => "#interrupt-cells",
            NexusType.Dma => "#dma-cells",
            NexusType.Clock => "#clock-cells",
            NexusType.Gpio => "#gpio-cells",
            NexusType.Phy => "#phy-cells",
            NexusType.Reset => "#reset-cells",
            NexusType.PowerDomain => "#power-domain-cells",
            _ => null
        };

        bool isNexus = type switch
        {
            NexusType.Interrupt => node.HasProperty("interrupt-map") && node.HasProperty("#interrupt-cells"),
            NexusType.Dma => node.HasProperty("dma-ranges") && node.HasProperty("#dma-cells"),
            NexusType.Clock => node.HasProperty("#clock-cells"),
            NexusType.Gpio => node.HasProperty("#gpio-cells"),
            NexusType.Phy => node.HasProperty("#phy-cells"),
            NexusType.Reset => node.HasProperty("#reset-cells"),
            NexusType.PowerDomain => node.HasProperty("#power-domain-cells"),
            _ => false
        };

        return new NexusNodeInfo(
            node, type, addressCells, interruptCells, dmaCells, clockCells, gpioCells, isNexus, cellsPropertyName);
    }

    /// <summary>
    /// Determines whether the specified node is an interrupt nexus node.
    /// An interrupt nexus node has an interrupt-map property and #interrupt-cells property,
    /// but is not an actual interrupt controller (i.e., it does not have the
    /// "interrupt-controller" property without an interrupt-map).
    /// <para>确定指定节点是否为中断nexus节点。
    /// 中断nexus节点具有interrupt-map属性和#interrupt-cells属性，
    /// 但不是实际的中断控制器（即不具有不带interrupt-map的"interrupt-controller"属性）。</para>
    /// </summary>
    /// <param name="node">The node to check.<para>要检查的节点。</para></param>
    /// <returns>true if the node is an interrupt nexus; otherwise, false.<para>如果节点是中断nexus则返回true；否则返回false。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public static bool IsInterruptNexus(this DeviceTreeNode node)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));

        if (!node.HasProperty("interrupt-map"))
            return false;

        if (!node.HasProperty("#interrupt-cells"))
            return false;

        return true;
    }

    /// <summary>
    /// Determines whether the specified node is a DMA nexus node.
    /// A DMA nexus node has a dma-ranges property and #dma-cells property.
    /// <para>确定指定节点是否为DMA nexus节点。
    /// DMA nexus节点具有dma-ranges属性和#dma-cells属性。</para>
    /// </summary>
    /// <param name="node">The node to check.<para>要检查的节点。</para></param>
    /// <returns>true if the node is a DMA nexus; otherwise, false.<para>如果节点是DMA nexus则返回true；否则返回false。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public static bool IsDmaNexus(this DeviceTreeNode node)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));

        return node.HasProperty("dma-ranges") && node.HasProperty("#dma-cells");
    }

    /// <summary>
    /// Maps an input specifier through a nexus node, resolving the target node
    /// and producing the output specifier according to the nexus type.
    /// For interrupt nexus nodes, this uses the interrupt-map and interrupt-map-mask
    /// properties to perform the mapping.
    /// <para>通过nexus节点映射输入说明符，根据nexus类型解析目标节点并生成输出说明符。
    /// 对于中断nexus节点，使用interrupt-map和interrupt-map-mask属性执行映射。</para>
    /// </summary>
    /// <param name="node">The nexus node to map through.<para>要映射通过的nexus节点。</para></param>
    /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
    /// <param name="inputSpecifier">The input specifier cells to map.<para>要映射的输入说明符单元格。</para></param>
    /// <returns>A <see cref="NexusMappingResult"/> containing the mapped output specifier and target node.<para>包含映射输出说明符和目标节点的<see cref="NexusMappingResult"/>。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="tree"/> or <paramref name="inputSpecifier"/> is null.<para><paramref name="node"/>或<paramref name="tree"/>或<paramref name="inputSpecifier"/>为null。</para></exception>
    /// <exception cref="InvalidOperationException">The nexus node does not support mapping or the mapping failed.<para>nexus节点不支持映射或映射失败。</para></exception>
    public static NexusMappingResult MapThroughNexus(this DeviceTreeNode node, DeviceTree tree, uint[] inputSpecifier)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));
        if (tree is null) throw new ArgumentNullException(nameof(tree));
        if (inputSpecifier is null) throw new ArgumentNullException(nameof(inputSpecifier));

        var type = node.DetectNexusType();

        return type switch
        {
            NexusType.Interrupt => MapInterruptNexus(node, tree, inputSpecifier),
            _ => throw new InvalidOperationException(
                $"Nexus type '{type}' does not support mapping through MapThroughNexus")
        };
    }

    /// <summary>
    /// Gets the effective #interrupt-cells value for the specified node,
    /// traversing up the tree hierarchy if the property is not found on the node itself.
    /// <para>获取指定节点的有效#interrupt-cells值，
    /// 如果节点本身未找到该属性，则向上遍历树层次结构。</para>
    /// </summary>
    /// <param name="node">The node to query.<para>要查询的节点。</para></param>
    /// <returns>The effective #interrupt-cells value, defaulting to 1 if not found anywhere.<para>有效的#interrupt-cells值，如果未找到则默认为1。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
    public static int ParseInterruptCells(this DeviceTreeNode node)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));

        return (int)GetCellsProperty(node, "#interrupt-cells");
    }

    /// <summary>
    /// Gets a #*-cells property value from the specified node, traversing up the tree
    /// hierarchy if the property is not found on the node itself.
    /// Returns the effective value or 0 if the property is not found anywhere in the hierarchy.
    /// <para>从指定节点获取#*-cells属性值，如果节点本身未找到该属性，
    /// 则向上遍历树层次结构。返回有效值，如果在层次结构中均未找到则返回0。</para>
    /// </summary>
    /// <param name="node">The node to start searching from.<para>开始搜索的节点。</para></param>
    /// <param name="cellsPropertyName">The name of the #*-cells property (e.g., "#interrupt-cells", "#clock-cells").<para>#*-cells属性的名称（例如"#interrupt-cells"、"#clock-cells"）。</para></param>
    /// <returns>The effective #*-cells value, or 0 if not found.<para>有效的#*-cells值，如果未找到则为0。</para></returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="cellsPropertyName"/> is null.<para><paramref name="node"/>或<paramref name="cellsPropertyName"/>为null。</para></exception>
    public static uint GetCellsProperty(this DeviceTreeNode node, string cellsPropertyName)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));
        if (cellsPropertyName is null) throw new ArgumentNullException(nameof(cellsPropertyName));

        var current = node;
        while (current is not null)
        {
            var prop = current.Property(cellsPropertyName);
            if (prop != null && prop.Length >= 4)
                return prop.AsUInt32();
            current = current.Parent;
        }

        return 0;
    }

    private static NexusMappingResult MapInterruptNexus(DeviceTreeNode node, DeviceTree tree, uint[] inputSpecifier)
    {
        var addressCells = SemanticPropertyParser.GetAddressCells(node);
        var interruptCells = SemanticPropertyParser.GetInterruptCells(node);

        if (inputSpecifier.Length < interruptCells)
            throw new InvalidOperationException(
                $"Input specifier has {inputSpecifier.Length} cells but #interrupt-cells={interruptCells}");

        var childAddress = inputSpecifier.Take(addressCells).ToArray();
        var childInterrupt = inputSpecifier.Skip(addressCells).Take(interruptCells).ToArray();

        var resolved = node.ResolveInterrupt(tree, childAddress, childInterrupt);
        if (resolved == null)
            throw new InvalidOperationException(
                $"No matching interrupt-map entry found in nexus node '{node.Path}'");

        var targetNode = tree.FindNodeByPhandle(resolved.Value.InterruptParent);
        if (targetNode == null)
            throw new InvalidOperationException(
                $"Cannot resolve interrupt parent phandle 0x{resolved.Value.InterruptParent:X}");

        return new NexusMappingResult(
            inputSpecifier,
            resolved.Value.InterruptParent,
            resolved.Value.ParentInterrupt,
            targetNode);
    }
}
