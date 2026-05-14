namespace FirmwareKit.DT.Models;

/// <summary>Represents a memory reservation entry in a Device Tree.<para>表示设备树中的内存保留条目。</para></summary>
public readonly struct MemoryReservation : IEquatable<MemoryReservation>
{
    /// <summary>Gets the physical address of the reserved memory region.<para>获取保留内存区域的物理地址。</para></summary>
    public ulong Address { get; }

    /// <summary>Gets the size of the reserved memory region in bytes.<para>获取保留内存区域的大小（字节）。</para></summary>
    public ulong Size { get; }

    /// <summary>Initializes a new instance of the <see cref="MemoryReservation"/> struct.<para>初始化 <see cref="MemoryReservation"/> 结构的新实例。</para></summary>
    /// <param name="address">The physical address.<para>物理地址。</para></param>
    /// <param name="size">The size in bytes.<para>大小（字节）。</para></param>
    public MemoryReservation(ulong address, ulong size)
    {
        Address = address;
        Size = size;
    }

    /// <summary>Gets a value indicating whether this is a terminator entry (both address and size are zero).<para>获取一个值，指示此条目是否为终止条目（地址和大小均为零）。</para></summary>
    public bool IsTerminator => Address == 0 && Size == 0;

    /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
    /// <param name="other">The other instance.<para>另一个实例。</para></param>
    /// <returns>true if equal; otherwise, false.<para>如果相等则为 true；否则为 false。</para></returns>
    public bool Equals(MemoryReservation other) => Address == other.Address && Size == other.Size;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MemoryReservation other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return (Address.GetHashCode() * 397) ^ Size.GetHashCode();
    }

    /// <summary>Equality operator.<para>相等运算符。</para></summary>
    public static bool operator ==(MemoryReservation left, MemoryReservation right) => left.Equals(right);

    /// <summary>Inequality operator.<para>不等运算符。</para></summary>
    public static bool operator !=(MemoryReservation left, MemoryReservation right) => !left.Equals(right);

    /// <summary>Returns a string representation of this memory reservation.<para>返回此内存保留的字符串表示。</para></summary>
    /// <returns>A formatted string with hex address and size.<para>包含十六进制地址和大小的格式化字符串。</para></returns>
    public override string ToString() => $"memreserve 0x{Address:X} 0x{Size:X}";
}
