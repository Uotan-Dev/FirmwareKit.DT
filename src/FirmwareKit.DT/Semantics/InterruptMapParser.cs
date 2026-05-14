using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Semantics
{
    /// <summary>
    /// Represents a single entry in the "interrupt-map" property, describing the mapping
    /// from a child unit address and interrupt specifier to an interrupt parent and its
    /// interrupt specifier.
    /// <para>表示"interrupt-map"属性中的单个条目，描述从子单元地址和中断说明符
    /// 到中断父节点及其中断说明符的映射。</para>
    /// </summary>
    public readonly struct InterruptMapEntry : IEquatable<InterruptMapEntry>
    {
        /// <summary>
        /// Gets the child unit address cells (from #address-cells of the interrupt nexus node).
        /// <para>获取子单元地址单元格（来自中断nexus节点的#address-cells）。</para>
        /// </summary>
        public uint[] ChildAddress { get; }

        /// <summary>
        /// Gets the child interrupt specifier cells (from #interrupt-cells of the interrupt nexus node).
        /// <para>获取子中断说明符单元格（来自中断nexus节点的#interrupt-cells）。</para>
        /// </summary>
        public uint[] ChildInterrupt { get; }

        /// <summary>
        /// Gets the phandle of the interrupt parent node.
        /// <para>获取中断父节点的phandle。</para>
        /// </summary>
        public uint InterruptParent { get; }

        /// <summary>
        /// Gets the parent interrupt specifier cells (from #interrupt-cells of the interrupt parent node).
        /// <para>获取父中断说明符单元格（来自中断父节点的#interrupt-cells）。</para>
        /// </summary>
        public uint[] ParentInterrupt { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="InterruptMapEntry"/> struct.
        /// <para>初始化<see cref="InterruptMapEntry"/>结构的新实例。</para>
        /// </summary>
        /// <param name="childAddress">The child unit address cells.<para>子单元地址单元格。</para></param>
        /// <param name="childInterrupt">The child interrupt specifier cells.<para>子中断说明符单元格。</para></param>
        /// <param name="interruptParent">The phandle of the interrupt parent.<para>中断父节点的phandle。</para></param>
        /// <param name="parentInterrupt">The parent interrupt specifier cells.<para>父中断说明符单元格。</para></param>
        public InterruptMapEntry(uint[] childAddress, uint[] childInterrupt, uint interruptParent, uint[] parentInterrupt)
        {
            ChildAddress = childAddress;
            ChildInterrupt = childInterrupt;
            InterruptParent = interruptParent;
            ParentInterrupt = parentInterrupt;
        }

        /// <summary>
        /// Determines whether this instance equals another.
        /// <para>确定此实例是否等于另一个实例。</para>
        /// </summary>
        /// <param name="other">The other instance to compare.<para>要比较的另一个实例。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
        public bool Equals(InterruptMapEntry other) =>
            InterruptParent == other.InterruptParent &&
            ChildAddress.SequenceEqual(other.ChildAddress) &&
            ChildInterrupt.SequenceEqual(other.ChildInterrupt) &&
            ParentInterrupt.SequenceEqual(other.ParentInterrupt);

        /// <summary>
        /// Determines whether this instance equals the specified object.
        /// <para>确定此实例是否等于指定的对象。</para>
        /// </summary>
        /// <param name="obj">The object to compare.<para>要比较的对象。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
        public override bool Equals(object? obj) => obj is InterruptMapEntry other && Equals(other);

        /// <summary>
        /// Gets the hash code for this instance.
        /// <para>获取此实例的哈希代码。</para>
        /// </summary>
        /// <returns>The hash code.<para>哈希代码。</para></returns>
        public override int GetHashCode()
        {
            int hash = (int)InterruptParent;
            foreach (var cell in ChildAddress)
                hash = hash * 31 + cell.GetHashCode();
            foreach (var cell in ChildInterrupt)
                hash = hash * 31 + cell.GetHashCode();
            foreach (var cell in ParentInterrupt)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>
        /// Returns a string representation of the interrupt map entry.
        /// <para>返回中断映射条目的字符串表示。</para>
        /// </summary>
        /// <returns>A string representation.<para>字符串表示。</para></returns>
        public override string ToString() =>
            $"[child_addr={FormatCells(ChildAddress)} child_int={FormatCells(ChildInterrupt)} -> parent=0x{InterruptParent:X} parent_int={FormatCells(ParentInterrupt)}]";

        /// <summary>
        /// Determines whether two InterruptMapEntry instances are equal.
        /// <para>确定两个InterruptMapEntry实例是否相等。</para>
        /// </summary>
        /// <param name="left">The left instance.<para>左侧实例。</para></param>
        /// <param name="right">The right instance.<para>右侧实例。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
        public static bool operator ==(InterruptMapEntry left, InterruptMapEntry right) => left.Equals(right);

        /// <summary>
        /// Determines whether two InterruptMapEntry instances are not equal.
        /// <para>确定两个InterruptMapEntry实例是否不相等。</para>
        /// </summary>
        /// <param name="left">The left instance.<para>左侧实例。</para></param>
        /// <param name="right">The right instance.<para>右侧实例。</para></param>
        /// <returns>true if not equal; otherwise, false.<para>如果不相等则为true；否则为false。</para></returns>
        public static bool operator !=(InterruptMapEntry left, InterruptMapEntry right) => !left.Equals(right);

        private static string FormatCells(uint[] cells) =>
            cells.Length == 0 ? "<empty>" : string.Join(" ", cells.Select(c => $"0x{c:X}"));
    }

    /// <summary>
    /// Represents the mask values from the "interrupt-map-mask" property, used to mask
    /// the child unit address and interrupt specifier before matching against the interrupt-map.
    /// <para>表示"interrupt-map-mask"属性中的掩码值，用于在与interrupt-map匹配之前
    /// 对子单元地址和中断说明符进行掩码处理。</para>
    /// </summary>
    public readonly struct InterruptMapMask : IEquatable<InterruptMapMask>
    {
        /// <summary>
        /// Gets the child address mask cells (from #address-cells of the interrupt nexus node).
        /// <para>获取子地址掩码单元格（来自中断nexus节点的#address-cells）。</para>
        /// </summary>
        public uint[] AddressMask { get; }

        /// <summary>
        /// Gets the child interrupt mask cells (from #interrupt-cells of the interrupt nexus node).
        /// <para>获取子中断掩码单元格（来自中断nexus节点的#interrupt-cells）。</para>
        /// </summary>
        public uint[] InterruptMask { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="InterruptMapMask"/> struct.
        /// <para>初始化<see cref="InterruptMapMask"/>结构的新实例。</para>
        /// </summary>
        /// <param name="addressMask">The child address mask cells.<para>子地址掩码单元格。</para></param>
        /// <param name="interruptMask">The child interrupt mask cells.<para>子中断掩码单元格。</para></param>
        public InterruptMapMask(uint[] addressMask, uint[] interruptMask)
        {
            AddressMask = addressMask;
            InterruptMask = interruptMask;
        }

        /// <summary>
        /// Determines whether this instance equals another.
        /// <para>确定此实例是否等于另一个实例。</para>
        /// </summary>
        /// <param name="other">The other instance to compare.<para>要比较的另一个实例。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
        public bool Equals(InterruptMapMask other) =>
            AddressMask.SequenceEqual(other.AddressMask) &&
            InterruptMask.SequenceEqual(other.InterruptMask);

        /// <summary>
        /// Determines whether this instance equals the specified object.
        /// <para>确定此实例是否等于指定的对象。</para>
        /// </summary>
        /// <param name="obj">The object to compare.<para>要比较的对象。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
        public override bool Equals(object? obj) => obj is InterruptMapMask other && Equals(other);

        /// <summary>
        /// Gets the hash code for this instance.
        /// <para>获取此实例的哈希代码。</para>
        /// </summary>
        /// <returns>The hash code.<para>哈希代码。</para></returns>
        public override int GetHashCode()
        {
            int hash = 17;
            foreach (var cell in AddressMask)
                hash = hash * 31 + cell.GetHashCode();
            foreach (var cell in InterruptMask)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>
        /// Returns a string representation of the interrupt map mask.
        /// <para>返回中断映射掩码的字符串表示。</para>
        /// </summary>
        /// <returns>A string representation.<para>字符串表示。</para></returns>
        public override string ToString() =>
            $"[addr_mask={FormatCells(AddressMask)} int_mask={FormatCells(InterruptMask)}]";

        /// <summary>
        /// Determines whether two InterruptMapMask instances are equal.
        /// <para>确定两个InterruptMapMask实例是否相等。</para>
        /// </summary>
        /// <param name="left">The left instance.<para>左侧实例。</para></param>
        /// <param name="right">The right instance.<para>右侧实例。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则为true；否则为false。</para></returns>
        public static bool operator ==(InterruptMapMask left, InterruptMapMask right) => left.Equals(right);

        /// <summary>
        /// Determines whether two InterruptMapMask instances are not equal.
        /// <para>确定两个InterruptMapMask实例是否不相等。</para>
        /// </summary>
        /// <param name="left">The left instance.<para>左侧实例。</para></param>
        /// <param name="right">The right instance.<para>右侧实例。</para></param>
        /// <returns>true if not equal; otherwise, false.<para>如果不相等则为true；否则为false。</para></returns>
        public static bool operator !=(InterruptMapMask left, InterruptMapMask right) => !left.Equals(right);

        private static string FormatCells(uint[] cells) =>
            cells.Length == 0 ? "<empty>" : string.Join(" ", cells.Select(c => $"0x{c:X}"));
    }

    /// <summary>
    /// Provides extension methods for parsing and resolving interrupt-map properties
    /// according to the Device Tree Specification.
    /// <para>提供根据设备树规范解析和解析interrupt-map属性的扩展方法。</para>
    /// </summary>
    public static class InterruptMapParser
    {
        /// <summary>
        /// Parses the "interrupt-map" property of a node into structured interrupt map entries.
        /// Each entry consists of: child unit address (#address-cells cells) +
        /// child interrupt specifier (#interrupt-cells cells) + interrupt-parent phandle (1 cell) +
        /// parent interrupt specifier (#interrupt-cells cells of the parent node).
        /// <para>将节点的"interrupt-map"属性解析为结构化的中断映射条目。
        /// 每个条目由以下部分组成：子单元地址（#address-cells个单元格）+
        /// 子中断说明符（#interrupt-cells个单元格）+ 中断父phandle（1个单元格）+
        /// 父中断说明符（父节点的#interrupt-cells个单元格）。</para>
        /// </summary>
        /// <param name="node">The interrupt nexus node whose "interrupt-map" property to parse.<para>要解析"interrupt-map"属性的中断nexus节点。</para></param>
        /// <param name="tree">The device tree for resolving phandle references to determine parent #interrupt-cells.<para>用于解析phandle引用以确定父节点#interrupt-cells的设备树。</para></param>
        /// <returns>A list of interrupt map entries.<para>中断映射条目列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="tree"/> is null.<para><paramref name="node"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidOperationException">The interrupt-map property format is invalid.<para>interrupt-map属性格式无效。</para></exception>
        public static List<InterruptMapEntry> ParseInterruptMap(this DeviceTreeNode node, DeviceTree tree)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var mapProp = node.Property("interrupt-map");
            if (mapProp == null)
                return new List<InterruptMapEntry>();

            var addressCells = SemanticPropertyParser.GetAddressCells(node);
            var interruptCells = SemanticPropertyParser.GetInterruptCells(node);
            var data = mapProp.AsBytes();
            var entries = new List<InterruptMapEntry>();
            int offset = 0;

            while (offset < data.Length)
            {
                var childUnitSize = addressCells * 4;
                var childIntSize = interruptCells * 4;

                if (offset + childUnitSize + childIntSize + 4 > data.Length)
                    throw new InvalidOperationException(
                        $"Interrupt-map property is truncated at offset {offset} (need {childUnitSize + childIntSize + 4} bytes, have {data.Length - offset})");

                var childAddress = ReadCellArray(data, offset, addressCells);
                offset += childUnitSize;

                var childInterrupt = ReadCellArray(data, offset, interruptCells);
                offset += childIntSize;

                var interruptParent = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var parentNode = tree.FindNodeByPhandle(interruptParent);
                var parentInterruptCells = parentNode != null
                    ? SemanticPropertyParser.GetInterruptCells(parentNode)
                    : 1;

                var parentIntSize = parentInterruptCells * 4;
                if (offset + parentIntSize > data.Length)
                    throw new InvalidOperationException(
                        $"Interrupt-map property is truncated at offset {offset} (need {parentIntSize} bytes for parent specifier, have {data.Length - offset})");

                var parentInterrupt = ReadCellArray(data, offset, parentInterruptCells);
                offset += parentIntSize;

                entries.Add(new InterruptMapEntry(childAddress, childInterrupt, interruptParent, parentInterrupt));
            }

            return entries;
        }

        /// <summary>
        /// Parses the "interrupt-map-mask" property of a node into structured mask values.
        /// The mask consists of: child address mask (#address-cells cells) +
        /// child interrupt mask (#interrupt-cells cells).
        /// <para>将节点的"interrupt-map-mask"属性解析为结构化的掩码值。
        /// 掩码由以下部分组成：子地址掩码（#address-cells个单元格）+
        /// 子中断掩码（#interrupt-cells个单元格）。</para>
        /// </summary>
        /// <param name="node">The interrupt nexus node whose "interrupt-map-mask" property to parse.<para>要解析"interrupt-map-mask"属性的中断nexus节点。</para></param>
        /// <returns>The interrupt map mask.<para>中断映射掩码。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        /// <exception cref="InvalidOperationException">The interrupt-map-mask property format is invalid.<para>interrupt-map-mask属性格式无效。</para></exception>
        public static InterruptMapMask ParseInterruptMapMask(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));

            var maskProp = node.Property("interrupt-map-mask");
            if (maskProp == null)
            {
                var addressCells = SemanticPropertyParser.GetAddressCells(node);
                var interruptCells = SemanticPropertyParser.GetInterruptCells(node);
                return new InterruptMapMask(
                    Enumerable.Repeat(0xFFFFFFFFu, addressCells).ToArray(),
                    Enumerable.Repeat(0xFFFFFFFFu, interruptCells).ToArray());
            }

            var addressCells2 = SemanticPropertyParser.GetAddressCells(node);
            var interruptCells2 = SemanticPropertyParser.GetInterruptCells(node);
            var data = maskProp.AsBytes();
            var expectedSize = (addressCells2 + interruptCells2) * 4;

            if (data.Length < expectedSize)
                throw new InvalidOperationException(
                    $"Interrupt-map-mask property is too short ({data.Length} bytes, expected {expectedSize} bytes for #address-cells={addressCells2}, #interrupt-cells={interruptCells2})");

            var addressMask = ReadCellArray(data, 0, addressCells2);
            var interruptMask = ReadCellArray(data, addressCells2 * 4, interruptCells2);

            return new InterruptMapMask(addressMask, interruptMask);
        }

        /// <summary>
        /// Resolves an interrupt through the interrupt-map of the specified nexus node.
        /// Applies the interrupt-map-mask first, then finds the matching entry.
        /// <para>通过指定nexus节点的interrupt-map解析中断。首先应用interrupt-map-mask，
        /// 然后查找匹配的条目。</para>
        /// </summary>
        /// <param name="node">The interrupt nexus node.<para>中断nexus节点。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <param name="childAddress">The child unit address to resolve.<para>要解析的子单元地址。</para></param>
        /// <param name="childInterrupt">The child interrupt specifier to resolve.<para>要解析的子中断说明符。</para></param>
        /// <returns>The matching interrupt map entry, or null if no match is found.<para>匹配的中断映射条目，如果未找到匹配则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="tree"/> is null.<para><paramref name="node"/>或<paramref name="tree"/>为null。</para></exception>
        public static InterruptMapEntry? ResolveInterrupt(
            this DeviceTreeNode node,
            DeviceTree tree,
            uint[] childAddress,
            uint[] childInterrupt)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var mapProp = node.Property("interrupt-map");
            if (mapProp == null)
                return null;

            var mask = node.ParseInterruptMapMask();
            var maskedAddress = ApplyMask(childAddress, mask.AddressMask);
            var maskedInterrupt = ApplyMask(childInterrupt, mask.InterruptMask);

            var entries = node.ParseInterruptMap(tree);
            foreach (var entry in entries)
            {
                if (CellArraysEqual(entry.ChildAddress, maskedAddress) &&
                    CellArraysEqual(entry.ChildInterrupt, maskedInterrupt))
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>
        /// Resolves an interrupt through potentially multiple levels of interrupt-map,
        /// following the chain until a final interrupt controller is reached.
        /// A node is considered a final interrupt controller if it has the "interrupt-controller"
        /// property or does not have an "interrupt-map" property.
        /// <para>通过可能多级的interrupt-map解析中断，沿着链直到到达最终的中断控制器。
        /// 如果节点具有"interrupt-controller"属性或不具有"interrupt-map"属性，
        /// 则被视为最终的中断控制器。</para>
        /// </summary>
        /// <param name="node">The starting interrupt nexus node.<para>起始中断nexus节点。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <param name="childAddress">The initial child unit address.<para>初始子单元地址。</para></param>
        /// <param name="childInterrupt">The initial child interrupt specifier.<para>初始子中断说明符。</para></param>
        /// <returns>A list of interrupt map entries representing the full resolution path, from the first nexus to the final interrupt controller.<para>表示完整解析路径的中断映射条目列表，从第一个nexus到最终的中断控制器。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="tree"/> is null.<para><paramref name="node"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidOperationException">A circular reference is detected in the interrupt resolution chain.<para>在中断解析链中检测到循环引用。</para></exception>
        public static List<InterruptMapEntry> ResolveInterruptRecursive(
            this DeviceTreeNode node,
            DeviceTree tree,
            uint[] childAddress,
            uint[] childInterrupt)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var path = new List<InterruptMapEntry>();
            var visitedPhandles = new HashSet<uint>();
            var currentAddress = childAddress;
            var currentInterrupt = childInterrupt;
            var currentNexus = node;

            while (true)
            {
                var mapProp = currentNexus.Property("interrupt-map");
                if (mapProp == null)
                    break;

                var resolved = currentNexus.ResolveInterrupt(tree, currentAddress, currentInterrupt);
                if (resolved == null)
                    break;

                path.Add(resolved.Value);

                if (!visitedPhandles.Add(resolved.Value.InterruptParent))
                    throw new InvalidOperationException(
                        $"Circular reference detected in interrupt resolution chain at phandle 0x{resolved.Value.InterruptParent:X}");

                var parentNexus = tree.FindNodeByPhandle(resolved.Value.InterruptParent);
                if (parentNexus == null)
                    break;

                if (parentNexus.Property("interrupt-controller") != null &&
                    parentNexus.Property("interrupt-map") == null)
                    break;

                var parentAddressCells = SemanticPropertyParser.GetAddressCells(parentNexus);
                currentAddress = parentAddressCells > 0
                    ? resolved.Value.ParentInterrupt.Take(parentAddressCells).ToArray()
                    : Array.Empty<uint>();
                currentInterrupt = parentAddressCells > 0
                    ? resolved.Value.ParentInterrupt.Skip(parentAddressCells).ToArray()
                    : resolved.Value.ParentInterrupt;
                currentNexus = parentNexus;
            }

            return path;
        }

        private static uint[] ReadCellArray(byte[] data, int offset, int cells)
        {
            var result = new uint[cells];
            for (int i = 0; i < cells; i++)
            {
                result[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset + i * 4));
            }
            return result;
        }

        private static uint[] ApplyMask(uint[] values, uint[] mask)
        {
            var result = new uint[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                result[i] = i < mask.Length ? values[i] & mask[i] : values[i];
            }
            return result;
        }

        private static bool CellArraysEqual(uint[] left, uint[] right)
        {
            if (left.Length != right.Length)
                return false;
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i] != right[i])
                    return false;
            }
            return true;
        }
    }
}
