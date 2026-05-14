using FirmwareKit.DT.Models;
using System.Text;

namespace FirmwareKit.DT.Parsing;

/// <summary>
/// Provides FDT binary offset-based path resolution, equivalent to libfdt's
/// fdt_get_path(), fdt_path_offset(), fdt_node_offset_by_phandle(),
/// fdt_node_depth(), fdt_parent_offset(), fdt_first_subnode(),
/// fdt_next_subnode() and related functions.
/// <para>提供基于FDT二进制偏移量的路径解析，等效于libfdt的
/// fdt_get_path()、fdt_path_offset()、fdt_node_offset_by_phandle()、
/// fdt_node_depth()、fdt_parent_offset()、fdt_first_subnode()、
/// fdt_next_subnode()及相关函数。</para>
/// </summary>
public sealed class FdtPathResolver
{
    private readonly byte[] _fdtData;
    private readonly int _structOffset;
    private readonly int _structSize;
    private readonly int _stringsOffset;
    private readonly int _rootNodeOffset;

    /// <summary>
    /// Initializes a new instance of the <see cref="FdtPathResolver"/> class
    /// from raw DTB binary data.
    /// <para>从原始DTB二进制数据初始化<see cref="FdtPathResolver"/>类的新实例。</para>
    /// </summary>
    /// <param name="fdtData">The raw FDT binary data.<para>原始FDT二进制数据。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="fdtData"/> is null.<para><paramref name="fdtData"/>为null。</para></exception>
    /// <exception cref="InvalidFormatException">The FDT data is invalid or has an unsupported version.<para>FDT数据无效或版本不受支持。</para></exception>
    public FdtPathResolver(ReadOnlySpan<byte> fdtData)
    {
        if (fdtData.Length < FdtConstants.V1HeaderSize)
            throw new InvalidFormatException($"Data too small for FDT header: {fdtData.Length} bytes");

        var header = FdtHeader.ReadFrom(fdtData);

        if (!header.IsValidMagic)
            throw new InvalidFormatException($"Invalid FDT magic: 0x{header.Magic:X8}");

        FdtVersionCompatibility.ValidateHeader(header);

        _fdtData = fdtData.ToArray();
        _structOffset = (int)header.OffsetDtStruct;
        _structSize = header.Version >= 17 ? (int)header.SizeDtStruct : 0;
        _stringsOffset = (int)header.OffsetDtStrings;

        var rootOffset = FindRootNodeOffset();
        if (rootOffset < 0)
            throw new InvalidFormatException("FDT structure block does not contain a root node");

        _rootNodeOffset = rootOffset;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FdtPathResolver"/> class
    /// from a byte array containing raw DTB binary data.
    /// <para>从包含原始DTB二进制数据的字节数组初始化<see cref="FdtPathResolver"/>类的新实例。</para>
    /// </summary>
    /// <param name="fdtData">The raw FDT binary data.<para>原始FDT二进制数据。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="fdtData"/> is null.<para><paramref name="fdtData"/>为null。</para></exception>
    /// <exception cref="InvalidFormatException">The FDT data is invalid or has an unsupported version.<para>FDT数据无效或版本不受支持。</para></exception>
    public FdtPathResolver(byte[] fdtData) : this(fdtData.AsSpan())
    {
    }

    /// <summary>
    /// Gets the structure block offset of the root node.
    /// <para>获取根节点的结构块偏移量。</para>
    /// </summary>
    public int RootNodeOffset => _rootNodeOffset;

    /// <summary>
    /// Gets the full path of a node at the given structure block offset.
    /// Equivalent to libfdt's fdt_get_path().
    /// <para>获取给定结构块偏移量处节点的完整路径。等效于libfdt的fdt_get_path()。</para>
    /// </summary>
    /// <param name="nodeOffset">The structure block offset of the node.<para>节点的结构块偏移量。</para></param>
    /// <returns>The full path string (e.g. "/soc/serial@10000"), or null if the offset is invalid.<para>完整路径字符串（例如"/soc/serial@10000"），如果偏移量无效则返回null。</para></returns>
    public string? GetPath(int nodeOffset)
    {
        if (!IsValidOffset(nodeOffset))
            return null;

        if (nodeOffset == _rootNodeOffset)
            return "/";

        var data = _fdtData.AsSpan();
        var structEnd = GetStructEnd();
        var nameStack = new List<string>();
        int offset = _structOffset;
        int depth = 0;
        int targetDepth = -1;

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
            offset += FdtConstants.TokenSize;

            if (token == FdtConstants.FdtNop)
                continue;

            if (token == FdtConstants.FdtBeginNode)
            {
                if (offset - FdtConstants.TokenSize == nodeOffset)
                    targetDepth = depth;

                var name = ReadNodeName(data, ref offset);
                if (depth < nameStack.Count)
                    nameStack[depth] = name;
                else
                    nameStack.Add(name);

                depth++;
            }
            else if (token == FdtConstants.FdtEndNode)
            {
                depth--;
                if (targetDepth >= 0 && depth == targetDepth)
                    break;
            }
            else if (token == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    break;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.PropertyHeaderSize;
                offset += len;
                offset = Align4(offset);
            }
            else if (token == FdtConstants.FdtEnd)
            {
                break;
            }
        }

        if (targetDepth < 0 || targetDepth >= nameStack.Count)
            return null;

        var sb = new StringBuilder();
        for (int i = 0; i <= targetDepth; i++)
        {
            if (i == 0)
            {
                if (nameStack[0].Length > 0)
                    sb.Append('/');
            }
            else
            {
                sb.Append('/');
            }

            sb.Append(nameStack[i]);
        }

        var result = sb.ToString();
        return result.Length == 0 ? "/" : result;
    }

    /// <summary>
    /// Finds the structure block offset of a node by its full path.
    /// Equivalent to libfdt's fdt_path_offset().
    /// <para>通过完整路径查找节点的结构块偏移量。等效于libfdt的fdt_path_offset()。</para>
    /// </summary>
    /// <param name="path">The full path of the node (e.g. "/soc/serial@10000").<para>节点的完整路径（例如"/soc/serial@10000"）。</para></param>
    /// <returns>The structure block offset, or -1 if the node is not found.<para>结构块偏移量，如果未找到节点则返回-1。</para></returns>
    public int FindNodeOffset(string path)
    {
        if (string.IsNullOrEmpty(path) || path[0] != '/')
            return -1;

        if (path == "/")
            return _rootNodeOffset;

        var segments = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
            return _rootNodeOffset;

        var data = _fdtData.AsSpan();
        var structEnd = GetStructEnd();
        int offset = _rootNodeOffset;

        offset += FdtConstants.TokenSize;
        ReadNodeName(data, ref offset);

        int depth = 1;
        int matchDepth = 0;
        int resultOffset = -1;

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
            offset += FdtConstants.TokenSize;

            if (token == FdtConstants.FdtNop)
                continue;

            if (token == FdtConstants.FdtBeginNode)
            {
                var nodeStartOffset = offset - FdtConstants.TokenSize;
                var name = ReadNodeName(data, ref offset);

                if (depth - 1 == matchDepth && matchDepth < segments.Length)
                {
                    if (name == segments[matchDepth])
                    {
                        matchDepth++;
                        resultOffset = nodeStartOffset;

                        if (matchDepth == segments.Length)
                            return resultOffset;
                    }
                }

                depth++;
            }
            else if (token == FdtConstants.FdtEndNode)
            {
                depth--;

                if (depth == 0)
                    break;

                if (depth - 1 < matchDepth)
                {
                    matchDepth = depth - 1;
                    resultOffset = -1;
                }
            }
            else if (token == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    break;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.PropertyHeaderSize;
                offset += len;
                offset = Align4(offset);
            }
            else if (token == FdtConstants.FdtEnd)
            {
                break;
            }
        }

        return -1;
    }

    /// <summary>
    /// Finds the structure block offset of a node by its phandle property value.
    /// Equivalent to libfdt's fdt_node_offset_by_phandle().
    /// <para>通过phandle属性值查找节点的结构块偏移量。等效于libfdt的fdt_node_offset_by_phandle()。</para>
    /// </summary>
    /// <param name="phandle">The phandle value to search for.<para>要搜索的phandle值。</para></param>
    /// <returns>The structure block offset, or -1 if no node has the specified phandle.<para>结构块偏移量，如果没有节点具有指定的phandle则返回-1。</para></returns>
    public int FindNodeOffsetByPhandle(uint phandle)
    {
        if (phandle == FdtConstants.InvalidPhandle || phandle > FdtConstants.MaxPhandle)
            return -1;

        var data = _fdtData.AsSpan();
        var structEnd = GetStructEnd();
        int offset = _structOffset;
        int currentNodeOffset = -1;

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
            offset += FdtConstants.TokenSize;

            if (token == FdtConstants.FdtNop)
                continue;

            if (token == FdtConstants.FdtBeginNode)
            {
                currentNodeOffset = offset - FdtConstants.TokenSize;
                ReadNodeName(data, ref offset);
            }
            else if (token == FdtConstants.FdtEndNode)
            {
                currentNodeOffset = -1;
            }
            else if (token == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    break;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                var nameOff = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset + 4));
                offset += FdtConstants.PropertyHeaderSize;

                var propName = ReadString(data, nameOff);
                if (propName == "phandle" || propName == "linux,phandle")
                {
                    if (len == 4 && offset + 4 <= structEnd)
                    {
                        var value = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                        if (value == phandle)
                            return currentNodeOffset;
                    }
                }

                offset += len;
                offset = Align4(offset);
            }
            else if (token == FdtConstants.FdtEnd)
            {
                break;
            }
        }

        return -1;
    }

    /// <summary>
    /// Gets the depth of a node at the given structure block offset.
    /// Equivalent to libfdt's fdt_node_depth().
    /// <para>获取给定结构块偏移量处节点的深度。等效于libfdt的fdt_node_depth()。</para>
    /// </summary>
    /// <param name="nodeOffset">The structure block offset of the node.<para>节点的结构块偏移量。</para></param>
    /// <returns>The depth of the node (0 for root), or -1 if the offset is invalid.<para>节点的深度（根节点为0），如果偏移量无效则返回-1。</para></returns>
    public int GetNodeDepth(int nodeOffset)
    {
        if (!IsValidOffset(nodeOffset))
            return -1;

        if (nodeOffset == _rootNodeOffset)
            return 0;

        var data = _fdtData.AsSpan();
        var structEnd = GetStructEnd();
        int offset = _structOffset;
        int depth = 0;

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            if (offset == nodeOffset)
                return depth;

            var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
            offset += FdtConstants.TokenSize;

            if (token == FdtConstants.FdtNop)
                continue;

            if (token == FdtConstants.FdtBeginNode)
            {
                ReadNodeName(data, ref offset);
                depth++;
            }
            else if (token == FdtConstants.FdtEndNode)
            {
                depth--;
            }
            else if (token == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    break;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.PropertyHeaderSize;
                offset += len;
                offset = Align4(offset);
            }
            else if (token == FdtConstants.FdtEnd)
            {
                break;
            }
        }

        return -1;
    }

    /// <summary>
    /// Gets the structure block offset of the parent node.
    /// Equivalent to libfdt's fdt_parent_offset().
    /// <para>获取父节点的结构块偏移量。等效于libfdt的fdt_parent_offset()。</para>
    /// </summary>
    /// <param name="nodeOffset">The structure block offset of the node.<para>节点的结构块偏移量。</para></param>
    /// <returns>The offset of the parent node, or -1 if the node is root or the offset is invalid.<para>父节点的偏移量，如果节点是根节点或偏移量无效则返回-1。</para></returns>
    public int GetParentOffset(int nodeOffset)
    {
        if (!IsValidOffset(nodeOffset) || nodeOffset == _rootNodeOffset)
            return -1;

        var data = _fdtData.AsSpan();
        var structEnd = GetStructEnd();
        int offset = _structOffset;
        int depth = 0;
        int targetDepth = -1;

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            if (offset == nodeOffset)
            {
                targetDepth = depth;
                break;
            }

            var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
            offset += FdtConstants.TokenSize;

            if (token == FdtConstants.FdtNop)
                continue;

            if (token == FdtConstants.FdtBeginNode)
            {
                ReadNodeName(data, ref offset);
                depth++;
            }
            else if (token == FdtConstants.FdtEndNode)
            {
                depth--;
            }
            else if (token == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    break;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.PropertyHeaderSize;
                offset += len;
                offset = Align4(offset);
            }
            else if (token == FdtConstants.FdtEnd)
            {
                break;
            }
        }

        if (targetDepth < 0)
            return -1;

        offset = _structOffset;
        depth = 0;
        int parentOffset = -1;

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            var currentOffset = offset;

            if (depth == targetDepth - 1)
            {
                var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                if (token == FdtConstants.FdtBeginNode)
                    parentOffset = currentOffset;
            }

            if (offset == nodeOffset)
                return parentOffset;

            var tok = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
            offset += FdtConstants.TokenSize;

            if (tok == FdtConstants.FdtNop)
                continue;

            if (tok == FdtConstants.FdtBeginNode)
            {
                ReadNodeName(data, ref offset);
                depth++;
            }
            else if (tok == FdtConstants.FdtEndNode)
            {
                depth--;
                if (depth < targetDepth - 1)
                    parentOffset = -1;
            }
            else if (tok == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    break;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.PropertyHeaderSize;
                offset += len;
                offset = Align4(offset);
            }
            else if (tok == FdtConstants.FdtEnd)
            {
                break;
            }
        }

        return -1;
    }

    /// <summary>
    /// Gets the name of the node at the given structure block offset.
    /// <para>获取给定结构块偏移量处节点的名称。</para>
    /// </summary>
    /// <param name="nodeOffset">The structure block offset of the node.<para>节点的结构块偏移量。</para></param>
    /// <returns>The node name string, or null if the offset is invalid.<para>节点名称字符串，如果偏移量无效则返回null。</para></returns>
    public string? GetNodeName(int nodeOffset)
    {
        if (!IsValidOffset(nodeOffset))
            return null;

        var data = _fdtData.AsSpan();

        if (nodeOffset + FdtConstants.TokenSize > data.Length)
            return null;

        var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(nodeOffset));
        if (token != FdtConstants.FdtBeginNode)
            return null;

        var nameOffset = nodeOffset + FdtConstants.TokenSize;
        if (nameOffset >= data.Length)
            return null;

        int start = nameOffset;
        int end = start;
        while (end < data.Length && data[end] != 0)
            end++;

        if (end >= data.Length)
            return null;

        return Encoding.UTF8.GetString(data.Slice(start, end - start).ToArray());
    }

    /// <summary>
    /// Gets the structure block offset of the first subnode of the given node.
    /// Equivalent to libfdt's fdt_first_subnode().
    /// <para>获取给定节点的第一个子节点的结构块偏移量。等效于libfdt的fdt_first_subnode()。</para>
    /// </summary>
    /// <param name="nodeOffset">The structure block offset of the parent node.<para>父节点的结构块偏移量。</para></param>
    /// <returns>The offset of the first subnode, or -1 if the node has no children or the offset is invalid.<para>第一个子节点的偏移量，如果节点没有子节点或偏移量无效则返回-1。</para></returns>
    public int FirstSubnodeOffset(int nodeOffset)
    {
        if (!IsValidOffset(nodeOffset))
            return -1;

        var data = _fdtData.AsSpan();
        var structEnd = GetStructEnd();
        int offset = nodeOffset;

        var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
        if (token != FdtConstants.FdtBeginNode)
            return -1;

        offset += FdtConstants.TokenSize;
        ReadNodeName(data, ref offset);

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));

            if (token == FdtConstants.FdtBeginNode)
                return offset;

            if (token == FdtConstants.FdtEndNode || token == FdtConstants.FdtEnd)
                return -1;

            offset += FdtConstants.TokenSize;

            if (token == FdtConstants.FdtNop)
                continue;

            if (token == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    return -1;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.PropertyHeaderSize;
                offset += len;
                offset = Align4(offset);
            }
        }

        return -1;
    }

    /// <summary>
    /// Gets the structure block offset of the next subnode at the same level.
    /// Equivalent to libfdt's fdt_next_subnode().
    /// <para>获取同级别下一个子节点的结构块偏移量。等效于libfdt的fdt_next_subnode()。</para>
    /// </summary>
    /// <param name="nodeOffset">The structure block offset of the current subnode.<para>当前子节点的结构块偏移量。</para></param>
    /// <returns>The offset of the next subnode, or -1 if there is no next sibling or the offset is invalid.<para>下一个子节点的偏移量，如果没有下一个兄弟节点或偏移量无效则返回-1。</para></returns>
    public int NextSubnodeOffset(int nodeOffset)
    {
        if (!IsValidOffset(nodeOffset))
            return -1;

        var data = _fdtData.AsSpan();
        var structEnd = GetStructEnd();

        var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(nodeOffset));
        if (token != FdtConstants.FdtBeginNode)
            return -1;

        int offset = nodeOffset + FdtConstants.TokenSize;
        ReadNodeName(data, ref offset);

        int depth = 1;

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
            offset += FdtConstants.TokenSize;

            if (token == FdtConstants.FdtNop)
                continue;

            if (token == FdtConstants.FdtBeginNode)
            {
                ReadNodeName(data, ref offset);
                depth++;
            }
            else if (token == FdtConstants.FdtEndNode)
            {
                depth--;
                if (depth == 0)
                    break;
            }
            else if (token == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    return -1;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.PropertyHeaderSize;
                offset += len;
                offset = Align4(offset);
            }
            else if (token == FdtConstants.FdtEnd)
            {
                return -1;
            }
        }

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));

            if (token == FdtConstants.FdtBeginNode)
                return offset;

            if (token == FdtConstants.FdtEndNode || token == FdtConstants.FdtEnd)
                return -1;

            offset += FdtConstants.TokenSize;

            if (token == FdtConstants.FdtNop)
                continue;

            if (token == FdtConstants.FdtProp)
            {
                if (offset + FdtConstants.PropertyHeaderSize > structEnd)
                    return -1;

                var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += FdtConstants.PropertyHeaderSize;
                offset += len;
                offset = Align4(offset);
            }
        }

        return -1;
    }

    /// <summary>
    /// Checks if an offset points to a valid FDT_BEGIN_NODE token in the structure block.
    /// <para>检查偏移量是否指向结构块中有效的FDT_BEGIN_NODE标记。</para>
    /// </summary>
    /// <param name="offset">The structure block offset to check.<para>要检查的结构块偏移量。</para></param>
    /// <returns>True if the offset is valid and points to an FDT_BEGIN_NODE token; otherwise, false.<para>如果偏移量有效且指向FDT_BEGIN_NODE标记则为true；否则为false。</para></returns>
    public bool IsValidOffset(int offset)
    {
        if (offset < _structOffset || offset > _fdtData.Length - FdtConstants.TokenSize)
            return false;

        var token = BinaryPrimitives.ReadUInt32BigEndian(_fdtData.AsSpan(offset));
        return token == FdtConstants.FdtBeginNode;
    }

    private int FindRootNodeOffset()
    {
        var data = _fdtData.AsSpan();
        var structEnd = GetStructEnd();
        int offset = _structOffset;

        while (offset + FdtConstants.TokenSize <= structEnd)
        {
            var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));

            if (token == FdtConstants.FdtBeginNode)
                return offset;

            if (token == FdtConstants.FdtEnd)
                break;

            offset += FdtConstants.TokenSize;
        }

        return -1;
    }

    private int GetStructEnd()
    {
        return _structSize > 0 ? _structOffset + _structSize : _fdtData.Length;
    }

    private static string ReadNodeName(ReadOnlySpan<byte> data, ref int offset)
    {
        int start = offset;
        while (offset < data.Length && data[offset] != 0)
            offset++;

        var name = Encoding.UTF8.GetString(data.Slice(start, offset - start).ToArray());
        offset++;
        offset = Align4(offset);
        return name;
    }

    private string ReadString(ReadOnlySpan<byte> data, int nameOff)
    {
        var absOffset = _stringsOffset + nameOff;
        if (absOffset >= data.Length)
            return string.Empty;

        int start = absOffset;
        int end = start;
        while (end < data.Length && data[end] != 0)
            end++;

        return Encoding.UTF8.GetString(data.Slice(start, end - start).ToArray());
    }

    private static int Align4(int offset)
    {
        return (offset + 3) & ~3;
    }
}
