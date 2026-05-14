using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Semantics
{
    /// <summary>
    /// Represents a single step in the address translation process across bus hierarchies,
    /// recording the bus node, input address, and output address at that step.
    /// <para>表示跨总线层次结构的地址转换过程中的单个步骤，
    /// 记录该步骤的总线节点、输入地址和输出地址。</para>
    /// </summary>
    public readonly struct AddressTranslationStep : IEquatable<AddressTranslationStep>
    {
        /// <summary>
        /// Gets the bus node at this translation step.
        /// <para>获取此转换步骤的总线节点。</para>
        /// </summary>
        public DeviceTreeNode Node { get; }

        /// <summary>
        /// Gets the address before translation at this step (in the child bus domain).
        /// <para>获取此步骤转换前的地址（位于子总线域中）。</para>
        /// </summary>
        public ulong InputAddress { get; }

        /// <summary>
        /// Gets the address after translation at this step (in the parent bus domain).
        /// <para>获取此步骤转换后的地址（位于父总线域中）。</para>
        /// </summary>
        public ulong OutputAddress { get; }

        /// <summary>
        /// Gets the path of the bus node at this translation step.
        /// <para>获取此转换步骤的总线节点路径。</para>
        /// </summary>
        public string NodePath { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AddressTranslationStep"/> struct.
        /// <para>初始化<see cref="AddressTranslationStep"/>结构的新实例。</para>
        /// </summary>
        /// <param name="node">The bus node at this translation step.<para>此转换步骤的总线节点。</para></param>
        /// <param name="inputAddress">The address before translation.<para>转换前的地址。</para></param>
        /// <param name="outputAddress">The address after translation.<para>转换后的地址。</para></param>
        /// <param name="nodePath">The path of the bus node.<para>总线节点的路径。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public AddressTranslationStep(DeviceTreeNode node, ulong inputAddress, ulong outputAddress, string nodePath)
        {
            Node = node ?? throw new ArgumentNullException(nameof(node));
            InputAddress = inputAddress;
            OutputAddress = outputAddress;
            NodePath = nodePath ?? throw new ArgumentNullException(nameof(nodePath));
        }

        /// <summary>
        /// Determines whether this instance equals another.
        /// <para>确定此实例是否等于另一个实例。</para>
        /// </summary>
        /// <param name="other">The other instance to compare.<para>要比较的另一个实例。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则返回true；否则返回false。</para></returns>
        public bool Equals(AddressTranslationStep other) =>
            ReferenceEquals(Node, other.Node) &&
            InputAddress == other.InputAddress &&
            OutputAddress == other.OutputAddress &&
            NodePath == other.NodePath;

        /// <summary>
        /// Determines whether this instance equals the specified object.
        /// <para>确定此实例是否等于指定的对象。</para>
        /// </summary>
        /// <param name="obj">The object to compare.<para>要比较的对象。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则返回true；否则返回false。</para></returns>
        public override bool Equals(object? obj) => obj is AddressTranslationStep other && Equals(other);

        /// <summary>
        /// Gets the hash code for this instance.
        /// <para>获取此实例的哈希代码。</para>
        /// </summary>
        /// <returns>The hash code.<para>哈希代码。</para></returns>
        public override int GetHashCode()
        {
            int hash = 17;
            hash = hash * 31 + (Node?.GetHashCode() ?? 0);
            hash = hash * 31 + InputAddress.GetHashCode();
            hash = hash * 31 + OutputAddress.GetHashCode();
            hash = hash * 31 + (NodePath?.GetHashCode() ?? 0);
            return hash;
        }

        /// <summary>
        /// Returns a string representation of this translation step.
        /// <para>返回此转换步骤的字符串表示。</para>
        /// </summary>
        /// <returns>A string describing the translation step.<para>描述转换步骤的字符串。</para></returns>
        public override string ToString() =>
            $"[{NodePath}] 0x{InputAddress:X} -> 0x{OutputAddress:X}";

        /// <summary>
        /// Determines whether two <see cref="AddressTranslationStep"/> instances are equal.
        /// <para>确定两个<see cref="AddressTranslationStep"/>实例是否相等。</para>
        /// </summary>
        /// <param name="left">The left instance.<para>左侧实例。</para></param>
        /// <param name="right">The right instance.<para>右侧实例。</para></param>
        /// <returns>true if equal; otherwise, false.<para>如果相等则返回true；否则返回false。</para></returns>
        public static bool operator ==(AddressTranslationStep left, AddressTranslationStep right) => left.Equals(right);

        /// <summary>
        /// Determines whether two <see cref="AddressTranslationStep"/> instances are not equal.
        /// <para>确定两个<see cref="AddressTranslationStep"/>实例是否不相等。</para>
        /// </summary>
        /// <param name="left">The left instance.<para>左侧实例。</para></param>
        /// <param name="right">The right instance.<para>右侧实例。</para></param>
        /// <returns>true if not equal; otherwise, false.<para>如果不相等则返回true；否则返回false。</para></returns>
        public static bool operator !=(AddressTranslationStep left, AddressTranslationStep right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents the result of a multi-level address translation across bus hierarchies,
    /// containing the final translated address, intermediate steps, and failure information.
    /// <para>表示跨总线层次结构的多级地址转换结果，
    /// 包含最终转换后的地址、中间步骤和失败信息。</para>
    /// </summary>
    public sealed class AddressTranslationResult
    {
        /// <summary>
        /// Gets the final translated address. Valid only when <see cref="IsTranslated"/> is true.
        /// <para>获取最终转换后的地址。仅在<see cref="IsTranslated"/>为true时有效。</para>
        /// </summary>
        public ulong FinalAddress { get; }

        /// <summary>
        /// Gets a value indicating whether the address translation was successful.
        /// <para>获取一个值，指示地址转换是否成功。</para>
        /// </summary>
        public bool IsTranslated { get; }

        /// <summary>
        /// Gets the list of intermediate translation steps from the starting node to the destination.
        /// <para>获取从起始节点到目标的中间转换步骤列表。</para>
        /// </summary>
        public List<AddressTranslationStep> Steps { get; }

        /// <summary>
        /// Gets the reason why translation failed, or null if translation was successful.
        /// <para>获取转换失败的原因，如果转换成功则为null。</para>
        /// </summary>
        public string? FailureReason { get; }

        /// <summary>
        /// Gets the number of translation steps (bus hierarchy levels traversed).
        /// <para>获取转换步骤数（遍历的总线层次级别数）。</para>
        /// </summary>
        public int HopCount => Steps.Count;

        private AddressTranslationResult(ulong finalAddress, bool isTranslated, List<AddressTranslationStep> steps, string? failureReason)
        {
            FinalAddress = finalAddress;
            IsTranslated = isTranslated;
            Steps = steps;
            FailureReason = failureReason;
        }

        internal static AddressTranslationResult Success(ulong finalAddress, List<AddressTranslationStep> steps)
        {
            return new AddressTranslationResult(finalAddress, true, steps, null);
        }

        internal static AddressTranslationResult Failure(string failureReason, List<AddressTranslationStep> steps)
        {
            return new AddressTranslationResult(0, false, steps, failureReason);
        }

        /// <summary>
        /// Returns a string representation of the translation result.
        /// <para>返回转换结果的字符串表示。</para>
        /// </summary>
        /// <returns>A string describing the translation result.<para>描述转换结果的字符串。</para></returns>
        public override string ToString()
        {
            if (IsTranslated)
                return $"Translated: 0x{FinalAddress:X} ({HopCount} hop(s))";
            return $"Failed: {FailureReason} ({HopCount} hop(s))";
        }
    }

    /// <summary>
    /// Provides extension methods for multi-level address translation across bus hierarchies
    /// in a Device Tree, following the ranges and dma-ranges properties at each level.
    /// <para>提供跨总线层次结构的多级地址转换扩展方法，
    /// 遵循每级的ranges和dma-ranges属性。</para>
    /// </summary>
    public static class AddressTranslator
    {
        /// <summary>
        /// Translates an address from the given node's bus domain all the way up to the root
        /// bus domain, following the ranges property at each level.
        /// <para>从给定节点的总线域将地址一直向上转换到根总线域，
        /// 遵循每级的ranges属性。</para>
        /// </summary>
        /// <param name="node">The starting node whose bus domain contains the local address.<para>其总线域包含本地地址的起始节点。</para></param>
        /// <param name="tree">The device tree for context.<para>提供上下文的设备树。</para></param>
        /// <param name="localAddress">The address in the node's bus domain to translate.<para>要转换的节点总线域中的地址。</para></param>
        /// <returns>An <see cref="AddressTranslationResult"/> containing the final address and translation steps.<para>包含最终地址和转换步骤的<see cref="AddressTranslationResult"/>。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="tree"/> is null.<para><paramref name="node"/>或<paramref name="tree"/>为null。</para></exception>
        public static AddressTranslationResult TranslateAddressToRoot(this DeviceTreeNode node, DeviceTree tree, ulong localAddress)
        {
            if (node is null) throw new ArgumentNullException(nameof(node));
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            var steps = new List<AddressTranslationStep>();
            var currentAddress = localAddress;
            var currentNode = node;

            while (currentNode.Parent is not null)
            {
                var parent = currentNode.Parent;
                var rangesProp = parent.Property("ranges");

                if (rangesProp is null)
                {
                    if (parent.Parent is null)
                        break;

                    return AddressTranslationResult.Failure(
                        $"Node '{parent.Path}' is not a bus node (missing ranges property)",
                        steps);
                }

                if (rangesProp.Length == 0)
                {
                    steps.Add(new AddressTranslationStep(parent, currentAddress, currentAddress, parent.Path));
                    currentNode = parent;
                    continue;
                }

                var ranges = parent.ParseRanges();
                var translated = ApplyRanges(ranges, currentAddress);
                if (translated is null)
                {
                    return AddressTranslationResult.Failure(
                        $"No matching range entry in '{parent.Path}' for address 0x{currentAddress:X}",
                        steps);
                }

                steps.Add(new AddressTranslationStep(parent, currentAddress, translated.Value, parent.Path));
                currentAddress = translated.Value;
                currentNode = parent;
            }

            return AddressTranslationResult.Success(currentAddress, steps);
        }

        /// <summary>
        /// Translates an address one level up using the parent's ranges property.
        /// An empty ranges property (length 0) means identity mapping.
        /// A missing ranges property on the parent means the address is not translatable.
        /// <para>使用父节点的ranges属性将地址向上转换一级。
        /// 空的ranges属性（长度为0）表示恒等映射。
        /// 父节点缺少ranges属性表示地址不可转换。</para>
        /// </summary>
        /// <param name="node">The node whose address to translate.<para>要转换地址的节点。</para></param>
        /// <param name="localAddress">The address in the node's bus domain.<para>节点总线域中的地址。</para></param>
        /// <returns>The translated address in the parent bus domain, or null if no matching range or parent lacks ranges.<para>父总线域中转换后的地址，如果没有匹配的范围或父节点缺少ranges则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static ulong? TranslateAddressToParent(this DeviceTreeNode node, ulong localAddress)
        {
            if (node is null) throw new ArgumentNullException(nameof(node));

            var parent = node.Parent;
            if (parent is null)
                return null;

            var rangesProp = parent.Property("ranges");
            if (rangesProp is null)
                return null;

            if (rangesProp.Length == 0)
                return localAddress;

            var ranges = parent.ParseRanges();
            return ApplyRanges(ranges, localAddress);
        }

        /// <summary>
        /// Translates an address from the source node's bus domain to the target node's bus domain.
        /// The target node must be an ancestor of the source node; otherwise, translation is not possible.
        /// <para>将地址从源节点的总线域转换到目标节点的总线域。
        /// 目标节点必须是源节点的祖先；否则无法转换。</para>
        /// </summary>
        /// <param name="sourceNode">The source node whose bus domain contains the local address.<para>其总线域包含本地地址的源节点。</para></param>
        /// <param name="tree">The device tree for context.<para>提供上下文的设备树。</para></param>
        /// <param name="targetNode">The target ancestor node whose bus domain is the destination.<para>作为目标总线域的目标祖先节点。</para></param>
        /// <param name="localAddress">The address in the source node's bus domain to translate.<para>要转换的源节点总线域中的地址。</para></param>
        /// <returns>An <see cref="AddressTranslationResult"/> containing the final address and translation steps, or null if the target is not an ancestor.<para>包含最终地址和转换步骤的<see cref="AddressTranslationResult"/>，如果目标不是祖先则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="sourceNode"/> or <paramref name="tree"/> or <paramref name="targetNode"/> is null.<para><paramref name="sourceNode"/>或<paramref name="tree"/>或<paramref name="targetNode"/>为null。</para></exception>
        public static AddressTranslationResult? TranslateAddressToNode(this DeviceTreeNode sourceNode, DeviceTree tree, DeviceTreeNode targetNode, ulong localAddress)
        {
            if (sourceNode is null) throw new ArgumentNullException(nameof(sourceNode));
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            if (targetNode is null) throw new ArgumentNullException(nameof(targetNode));

            if (!targetNode.IsAncestorOf(sourceNode) && !ReferenceEquals(sourceNode, targetNode))
                return null;

            if (ReferenceEquals(sourceNode, targetNode))
                return AddressTranslationResult.Success(localAddress, new List<AddressTranslationStep>());

            var steps = new List<AddressTranslationStep>();
            var currentAddress = localAddress;
            var currentNode = sourceNode;

            while (currentNode.Parent is not null && !ReferenceEquals(currentNode.Parent, targetNode))
            {
                var parent = currentNode.Parent;
                var rangesProp = parent.Property("ranges");

                if (rangesProp is null)
                {
                    return AddressTranslationResult.Failure(
                        $"Node '{parent.Path}' is not a bus node (missing ranges property)",
                        steps);
                }

                if (rangesProp.Length == 0)
                {
                    steps.Add(new AddressTranslationStep(parent, currentAddress, currentAddress, parent.Path));
                    currentNode = parent;
                    continue;
                }

                var ranges = parent.ParseRanges();
                var translated = ApplyRanges(ranges, currentAddress);
                if (translated is null)
                {
                    return AddressTranslationResult.Failure(
                        $"No matching range entry in '{parent.Path}' for address 0x{currentAddress:X}",
                        steps);
                }

                steps.Add(new AddressTranslationStep(parent, currentAddress, translated.Value, parent.Path));
                currentAddress = translated.Value;
                currentNode = parent;
            }

            if (currentNode.Parent is not null && ReferenceEquals(currentNode.Parent, targetNode))
            {
                var parent = currentNode.Parent;
                var rangesProp = parent.Property("ranges");

                if (rangesProp is null)
                {
                    return AddressTranslationResult.Failure(
                        $"Target node '{parent.Path}' is not a bus node (missing ranges property)",
                        steps);
                }

                if (rangesProp.Length == 0)
                {
                    steps.Add(new AddressTranslationStep(parent, currentAddress, currentAddress, parent.Path));
                    return AddressTranslationResult.Success(currentAddress, steps);
                }

                var ranges = parent.ParseRanges();
                var finalTranslated = ApplyRanges(ranges, currentAddress);
                if (finalTranslated is null)
                {
                    return AddressTranslationResult.Failure(
                        $"No matching range entry in '{parent.Path}' for address 0x{currentAddress:X}",
                        steps);
                }

                steps.Add(new AddressTranslationStep(parent, currentAddress, finalTranslated.Value, parent.Path));
                return AddressTranslationResult.Success(finalTranslated.Value, steps);
            }

            return AddressTranslationResult.Failure(
                $"Target node '{targetNode.Path}' was not reached during translation",
                steps);
        }

        /// <summary>
        /// Returns the list of bus nodes from the root to the given node.
        /// A bus node is a node that has a ranges property (even if empty) or is the root node.
        /// The list is ordered from root to the given node.
        /// <para>返回从根节点到给定节点的总线节点列表。
        /// 总线节点是具有ranges属性（即使为空）或为根节点的节点。
        /// 列表按从根到给定节点的顺序排列。</para>
        /// </summary>
        /// <param name="node">The node to get the bus path for.<para>要获取总线路径的节点。</para></param>
        /// <returns>A list of bus nodes from root to the given node.<para>从根到给定节点的总线节点列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static List<DeviceTreeNode> GetBusPath(this DeviceTreeNode node)
        {
            if (node is null) throw new ArgumentNullException(nameof(node));

            var path = new List<DeviceTreeNode>();
            var current = node;

            while (current is not null)
            {
                if (current.Parent is null || current.IsBusNode())
                    path.Add(current);

                current = current.Parent;
            }

            path.Reverse();
            return path;
        }

        /// <summary>
        /// Determines whether the specified node is a bus node.
        /// A bus node has a ranges property (even if empty, which means identity mapping).
        /// A node without a ranges property is not a bus node and its address space
        /// is not translatable to the parent domain.
        /// <para>确定指定节点是否为总线节点。
        /// 总线节点具有ranges属性（即使为空，空表示恒等映射）。
        /// 没有ranges属性的节点不是总线节点，其地址空间不可转换到父域。</para>
        /// </summary>
        /// <param name="node">The node to check.<para>要检查的节点。</para></param>
        /// <returns>true if the node has a ranges property; otherwise, false.<para>如果节点具有ranges属性则返回true；否则返回false。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is null.<para><paramref name="node"/>为null。</para></exception>
        public static bool IsBusNode(this DeviceTreeNode node)
        {
            if (node is null) throw new ArgumentNullException(nameof(node));
            return node.Property("ranges") is not null;
        }

        /// <summary>
        /// Translates a DMA address from the given node's bus domain all the way up to the root
        /// bus domain, following the dma-ranges property at each level.
        /// The dma-ranges property describes how DMA addresses in a child bus domain map to
        /// the parent bus domain, and has the same format as the ranges property.
        /// <para>从给定节点的总线域将DMA地址一直向上转换到根总线域，
        /// 遵循每级的dma-ranges属性。
        /// dma-ranges属性描述子总线域中的DMA地址如何映射到父总线域，
        /// 其格式与ranges属性相同。</para>
        /// </summary>
        /// <param name="node">The starting node whose bus domain contains the DMA address.<para>其总线域包含DMA地址的起始节点。</para></param>
        /// <param name="tree">The device tree for context.<para>提供上下文的设备树。</para></param>
        /// <param name="localAddress">The DMA address in the node's bus domain to translate.<para>要转换的节点总线域中的DMA地址。</para></param>
        /// <returns>An <see cref="AddressTranslationResult"/> containing the final DMA address and translation steps.<para>包含最终DMA地址和转换步骤的<see cref="AddressTranslationResult"/>。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="tree"/> is null.<para><paramref name="node"/>或<paramref name="tree"/>为null。</para></exception>
        public static AddressTranslationResult TranslateDmaAddress(this DeviceTreeNode node, DeviceTree tree, ulong localAddress)
        {
            if (node is null) throw new ArgumentNullException(nameof(node));
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            var steps = new List<AddressTranslationStep>();
            var currentAddress = localAddress;
            var currentNode = node;

            while (currentNode.Parent is not null)
            {
                var parent = currentNode.Parent;
                var dmaRangesProp = parent.Property("dma-ranges");

                if (dmaRangesProp is null)
                {
                    if (parent.Parent is null)
                        break;

                    return AddressTranslationResult.Failure(
                        $"Node '{parent.Path}' does not have dma-ranges property",
                        steps);
                }

                if (dmaRangesProp.Length == 0)
                {
                    steps.Add(new AddressTranslationStep(parent, currentAddress, currentAddress, parent.Path));
                    currentNode = parent;
                    continue;
                }

                var dmaRanges = ParseDmaRanges(parent);
                var translated = ApplyRanges(dmaRanges, currentAddress);
                if (translated is null)
                {
                    return AddressTranslationResult.Failure(
                        $"No matching dma-ranges entry in '{parent.Path}' for address 0x{currentAddress:X}",
                        steps);
                }

                steps.Add(new AddressTranslationStep(parent, currentAddress, translated.Value, parent.Path));
                currentAddress = translated.Value;
                currentNode = parent;
            }

            return AddressTranslationResult.Success(currentAddress, steps);
        }

        private static ulong? ApplyRanges(List<RangeEntry> ranges, ulong address)
        {
            foreach (var range in ranges)
            {
                if (address >= range.ChildAddress &&
                    address < range.ChildAddress + range.Size)
                {
                    return range.ParentAddress + (address - range.ChildAddress);
                }
            }

            return null;
        }

        private static List<RangeEntry> ParseDmaRanges(DeviceTreeNode node)
        {
            var prop = node.Property("dma-ranges");
            if (prop is null || prop.Length == 0)
                return new List<RangeEntry>();

            var childAddressCells = SemanticPropertyParser.GetAddressCells(node);
            var parentAddressCells = SemanticPropertyParser.GetAddressCells(node.Parent);
            var sizeCells = SemanticPropertyParser.GetSizeCells(node);
            var data = prop.AsBytes();
            var entrySize = (childAddressCells + parentAddressCells + sizeCells) * 4;

            if (entrySize == 0 || data.Length % entrySize != 0)
                throw new InvalidOperationException(
                    $"Invalid dma-ranges property length ({data.Length} bytes) for child-addr-cells={childAddressCells}, parent-addr-cells={parentAddressCells}, size-cells={sizeCells}");

            var entries = new List<RangeEntry>();
            for (int i = 0; i < data.Length; i += entrySize)
            {
                var childAddr = ReadCells(data, i, childAddressCells);
                var parentAddr = ReadCells(data, i + childAddressCells * 4, parentAddressCells);
                var size = ReadCells(data, i + (childAddressCells + parentAddressCells) * 4, sizeCells);
                entries.Add(new RangeEntry(childAddr, parentAddr, size));
            }

            return entries;
        }

        private static ulong ReadCells(byte[] data, int offset, int cells)
        {
            if (cells == 0) return 0;
            if (cells == 1)
                return BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
            if (cells == 2)
                return BinaryPrimitives.ReadUInt64BigEndian(data.AsSpan(offset));

            ulong value = 0;
            for (int i = 0; i < cells; i++)
            {
                value = (value << 32) | BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset + i * 4));
            }
            return value;
        }
    }
}
