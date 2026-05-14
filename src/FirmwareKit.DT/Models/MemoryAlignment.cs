using System.Buffers;

namespace FirmwareKit.DT.Models;

/// <summary>
/// Provides memory alignment utilities for FDT operations.
/// FDT specification requires specific alignment for different components.
/// <para>提供FDT操作的内存对齐工具。</para>
/// <para>FDT规范要求不同组件具有特定的对齐方式。</para>
/// </summary>
public static class MemoryAlignment
{
    /// <summary>
    /// Aligns a value up to the specified alignment boundary.
    /// <para>将值向上对齐到指定的对齐边界。</para>
    /// </summary>
    /// <param name="value">The value to align.<para>要对齐的值。</para></param>
    /// <param name="alignment">The alignment boundary.<para>对齐边界。</para></param>
    /// <returns>The aligned value.<para>对齐后的值。</para></returns>
    /// <exception cref="ArgumentException">Alignment must be positive.<para>对齐值必须为正数。</para></exception>
    public static int AlignUp(int value, int alignment)
    {
        if (alignment <= 0)
            throw new ArgumentException("Alignment must be positive", nameof(alignment));

        return (value + alignment - 1) & ~(alignment - 1);
    }

    /// <summary>
    /// Aligns a value up to the specified alignment boundary.
    /// <para>将值向上对齐到指定的对齐边界。</para>
    /// </summary>
    /// <param name="value">The value to align.<para>要对齐的值。</para></param>
    /// <param name="alignment">The alignment boundary.<para>对齐边界。</para></param>
    /// <returns>The aligned value.<para>对齐后的值。</para></returns>
    /// <exception cref="ArgumentException">Alignment must be positive.<para>对齐值必须为正数。</para></exception>
    public static uint AlignUp(uint value, uint alignment)
    {
        if (alignment == 0)
            throw new ArgumentException("Alignment must be positive", nameof(alignment));

        return (value + alignment - 1) & ~(alignment - 1);
    }

    /// <summary>
    /// Allocates a byte array with the specified alignment.
    /// <para>分配具有指定对齐方式的字节数组。</para>
    /// </summary>
    /// <param name="size">The size of the array to allocate.<para>要分配的数组大小。</para></param>
    /// <param name="alignment">The required alignment.<para>所需的对齐方式。</para></param>
    /// <returns>An aligned byte array.<para>对齐的字节数组。</para></returns>
    /// <exception cref="ArgumentException">Size must be positive.<para>大小必须为正数。</para></exception>
    /// <exception cref="ArgumentException">Alignment must be positive.<para>对齐值必须为正数。</para></exception>
    public static byte[] AllocateAligned(int size, int alignment = FdtConstants.OverallAlignment)
    {
        if (size <= 0)
            throw new ArgumentException("Size must be positive", nameof(size));

        if (alignment <= 0)
            throw new ArgumentException("Alignment must be positive", nameof(alignment));

        var totalSize = size + alignment - 1;
        var buffer = ArrayPool<byte>.Shared.Rent(totalSize);

        try
        {

            var offset = CalculateAlignmentOffset(buffer, alignment);

            var alignedBuffer = new byte[size];

            if (buffer.Length > 0)
            {
                Array.Copy(buffer, offset, alignedBuffer, 0, Math.Min(size, buffer.Length - offset));
            }

            return alignedBuffer;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>
    /// Calculates the alignment offset for a given buffer and alignment requirement.
    /// <para>计算给定缓冲区和对齐要求下的对齐偏移量。</para>
    /// </summary>
    /// <param name="buffer">The buffer to calculate alignment for.<para>要计算对齐的缓冲区。</para></param>
    /// <param name="alignment">The required alignment.<para>所需的对齐方式。</para></param>
    /// <returns>The offset needed for proper alignment.<para>正确对齐所需的偏移量。</para></returns>
    /// <exception cref="ArgumentNullException">Buffer is null.<para>缓冲区为null。</para></exception>
    public static int CalculateAlignmentOffset(byte[] buffer, int alignment)
    {
        if (buffer == null)
            throw new ArgumentNullException(nameof(buffer));

        var address = (long)buffer.GetHashCode();
        var offset = (int)((alignment - (address % alignment)) % alignment);

        return offset;
    }

    /// <summary>
    /// Checks if a pointer is properly aligned for FDT operations.
    /// <para>检查指针是否已正确对齐以进行FDT操作。</para>
    /// </summary>
    /// <param name="pointer">The pointer to check.<para>要检查的指针。</para></param>
    /// <param name="alignment">The required alignment.<para>所需的对齐方式。</para></param>
    /// <returns>True if properly aligned, false otherwise.<para>如果正确对齐则为true，否则为false。</para></returns>
    public static bool IsAligned(IntPtr pointer, int alignment)
    {
        return (pointer.ToInt64() % alignment) == 0;
    }

    /// <summary>
    /// Ensures that FDT data offsets are properly aligned according to the specification.
    /// <para>确保FDT数据偏移量按照规范正确对齐。</para>
    /// </summary>
    /// <param name="currentOffset">The current offset.<para>当前偏移量。</para></param>
    /// <param name="blockType">The type of FDT block being aligned.<para>正在对齐的FDT块类型。</para></param>
    /// <returns>The properly aligned offset.<para>正确对齐后的偏移量。</para></returns>
    public static int EnsureFdtAlignment(int currentOffset, FdtBlockType blockType)
    {
        var alignment = blockType switch
        {
            FdtBlockType.Header => FdtConstants.OverallAlignment,
            FdtBlockType.MemoryReservation => FdtConstants.MemoryReservationAlignment,
            FdtBlockType.Structure => FdtConstants.StructureBlockAlignment,
            FdtBlockType.Strings => FdtConstants.StringsBlockAlignment,
            _ => FdtConstants.Alignment
        };

        return AlignUp(currentOffset, alignment);
    }

    /// <summary>
    /// Validates that all FDT components are properly aligned.
    /// <para>验证所有FDT组件是否正确对齐。</para>
    /// </summary>
    /// <param name="fdtData">The FDT data to validate.<para>要验证的FDT数据。</para></param>
    /// <returns>True if properly aligned, false otherwise.<para>如果正确对齐则为true，否则为false。</para></returns>
    public static bool ValidateFdtAlignment(ReadOnlySpan<byte> fdtData)
    {
        if (fdtData.Length < FdtConstants.HeaderSize)
            return false;

        var header = FdtHeader.ReadFrom(fdtData);

        if (!IsAligned(new IntPtr(0), FdtConstants.OverallAlignment))
            return false;

        if (header.OffsetMemRsvmap % FdtConstants.MemoryReservationAlignment != 0)
            return false;

        if (header.OffsetDtStruct % FdtConstants.StructureBlockAlignment != 0)
            return false;

        if (header.OffsetDtStrings % FdtConstants.StringsBlockAlignment != 0)
            return false;

        return true;
    }

    /// <summary>
    /// Creates a properly aligned FDT layout with the specified component sizes.
    /// <para>使用指定的组件大小创建正确对齐的FDT布局。</para>
    /// </summary>
    /// <param name="memRsvSize">Size of memory reservation block.<para>内存保留块的大小。</para></param>
    /// <param name="structSize">Size of structure block.<para>结构块的大小。</para></param>
    /// <param name="stringsSize">Size of strings block.<para>字符串块的大小。</para></param>
    /// <returns>A tuple containing the offsets and total size.<para>包含偏移量和总大小的元组。</para></returns>
    public static (int memRsvOffset, int structOffset, int stringsOffset, int totalSize)
        CreateAlignedFdtLayout(int memRsvSize, int structSize, int stringsSize)
    {
        var memRsvOffset = EnsureFdtAlignment(FdtConstants.HeaderSize, FdtBlockType.MemoryReservation);
        var structOffset = EnsureFdtAlignment(memRsvOffset + memRsvSize, FdtBlockType.Structure);
        var stringsOffset = EnsureFdtAlignment(structOffset + structSize, FdtBlockType.Strings);
        var totalSize = EnsureFdtAlignment(stringsOffset + stringsSize, FdtBlockType.Header);

        return (memRsvOffset, structOffset, stringsOffset, totalSize);
    }

    /// <summary>
    /// Copies data to an aligned buffer, ensuring proper alignment.
    /// <para>将数据复制到对齐的缓冲区，确保正确对齐。</para>
    /// </summary>
    /// <param name="source">The source data.<para>源数据。</para></param>
    /// <param name="alignment">The required alignment.<para>所需的对齐方式。</para></param>
    /// <returns>An aligned copy of the source data.<para>源数据的对齐副本。</para></returns>
    public static byte[] CopyToAlignedBuffer(ReadOnlySpan<byte> source, int alignment = FdtConstants.OverallAlignment)
    {
        var alignedBuffer = AllocateAligned(source.Length, alignment);
        source.CopyTo(alignedBuffer);
        return alignedBuffer;
    }
}

/// <summary>
/// Specifies the type of FDT block for alignment purposes.
/// <para>指定用于对齐目的的FDT块类型。</para>
/// </summary>
public enum FdtBlockType
{
    /// <summary>
    /// FDT header block.
    /// <para>FDT头部块。</para>
    /// </summary>
    Header,

    /// <summary>
    /// Memory reservation block.
    /// <para>内存保留块。</para>
    /// </summary>
    MemoryReservation,

    /// <summary>
    /// Structure block (nodes and properties).
    /// <para>结构块（节点和属性）。</para>
    /// </summary>
    Structure,

    /// <summary>
    /// Strings block.
    /// <para>字符串块。</para>
    /// </summary>
    Strings
}
