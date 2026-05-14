using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Semantics
{
    /// <summary>
    /// Represents a GPIO specifier as defined by a gpio-controller node.
    /// <para>表示由gpio-controller节点定义的GPIO说明符。</para>
    /// </summary>
    public readonly struct GpioSpecifier : IEquatable<GpioSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the GPIO controller.
        /// <para>获取GPIO控制器的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the GPIO specifier (excluding the phandle).
        /// <para>获取GPIO说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the GPIO number (first cell after phandle, per #gpio-cells).
        /// <para>获取GPIO编号（phandle后的第一个单元格，根据#gpio-cells）。</para>
        /// </summary>
        public uint GpioNumber => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Gets the GPIO flags (second cell after phandle, if #gpio-cells >= 2).
        /// <para>获取GPIO标志（phandle后的第二个单元格，如果#gpio-cells >= 2）。</para>
        /// </summary>
        public uint Flags => Cells.Count > 1 ? Cells[1] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="GpioSpecifier"/> struct.
        /// <para>初始化<see cref="GpioSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The GPIO controller phandle.<para>GPIO控制器phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public GpioSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(GpioSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is GpioSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the GPIO specifier.<para>返回GPIO说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two GpioSpecifier instances are equal.<para>确定两个GpioSpecifier实例是否相等。</para></summary>
        public static bool operator ==(GpioSpecifier left, GpioSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two GpioSpecifier instances are not equal.<para>确定两个GpioSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(GpioSpecifier left, GpioSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a DMA specifier as defined by a dma-controller node.
    /// <para>表示由dma-controller节点定义的DMA说明符。</para>
    /// </summary>
    public readonly struct DmaSpecifier : IEquatable<DmaSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the DMA controller.
        /// <para>获取DMA控制器的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the DMA specifier (excluding the phandle).
        /// <para>获取DMA说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DmaSpecifier"/> struct.
        /// <para>初始化<see cref="DmaSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The DMA controller phandle.<para>DMA控制器phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public DmaSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(DmaSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is DmaSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the DMA specifier.<para>返回DMA说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two DmaSpecifier instances are equal.<para>确定两个DmaSpecifier实例是否相等。</para></summary>
        public static bool operator ==(DmaSpecifier left, DmaSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two DmaSpecifier instances are not equal.<para>确定两个DmaSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(DmaSpecifier left, DmaSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a clock specifier as defined by a clock-controller node.
    /// <para>表示由clock-controller节点定义的时钟说明符。</para>
    /// </summary>
    public readonly struct ClockSpecifier : IEquatable<ClockSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the clock provider.
        /// <para>获取时钟提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the clock specifier (excluding the phandle).
        /// <para>获取时钟说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the clock index (first cell after phandle, per #clock-cells).
        /// <para>获取时钟索引（phandle后的第一个单元格，根据#clock-cells）。</para>
        /// </summary>
        public uint ClockIndex => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="ClockSpecifier"/> struct.
        /// <para>初始化<see cref="ClockSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The clock provider phandle.<para>时钟提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public ClockSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(ClockSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is ClockSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the clock specifier.<para>返回时钟说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two ClockSpecifier instances are equal.<para>确定两个ClockSpecifier实例是否相等。</para></summary>
        public static bool operator ==(ClockSpecifier left, ClockSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two ClockSpecifier instances are not equal.<para>确定两个ClockSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(ClockSpecifier left, ClockSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a power domain specifier as defined by a power-domain-controller node.
    /// <para>表示由power-domain-controller节点定义的电源域说明符。</para>
    /// </summary>
    public readonly struct PowerDomainSpecifier : IEquatable<PowerDomainSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the power domain provider.
        /// <para>获取电源域提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the power domain specifier (excluding the phandle).
        /// <para>获取电源域说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the power domain identifier (first cell after phandle, per #power-domain-cells).
        /// <para>获取电源域标识符（phandle后的第一个单元格，根据#power-domain-cells）。</para>
        /// </summary>
        public uint PowerDomainId => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerDomainSpecifier"/> struct.
        /// <para>初始化<see cref="PowerDomainSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The power domain provider phandle.<para>电源域提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public PowerDomainSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(PowerDomainSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is PowerDomainSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the power domain specifier.<para>返回电源域说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two PowerDomainSpecifier instances are equal.<para>确定两个PowerDomainSpecifier实例是否相等。</para></summary>
        public static bool operator ==(PowerDomainSpecifier left, PowerDomainSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two PowerDomainSpecifier instances are not equal.<para>确定两个PowerDomainSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(PowerDomainSpecifier left, PowerDomainSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents an IOMMU specifier as defined by an iommu node.
    /// <para>表示由iommu节点定义的IOMMU说明符。</para>
    /// </summary>
    public readonly struct IommuSpecifier : IEquatable<IommuSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the IOMMU provider.
        /// <para>获取IOMMU提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the IOMMU specifier (excluding the phandle).
        /// <para>获取IOMMU说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="IommuSpecifier"/> struct.
        /// <para>初始化<see cref="IommuSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The IOMMU provider phandle.<para>IOMMU提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public IommuSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(IommuSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is IommuSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the IOMMU specifier.<para>返回IOMMU说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two IommuSpecifier instances are equal.<para>确定两个IommuSpecifier实例是否相等。</para></summary>
        public static bool operator ==(IommuSpecifier left, IommuSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two IommuSpecifier instances are not equal.<para>确定两个IommuSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(IommuSpecifier left, IommuSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a PHY specifier as defined by a phy node.
    /// <para>表示由phy节点定义的PHY说明符。</para>
    /// </summary>
    public readonly struct PhySpecifier : IEquatable<PhySpecifier>
    {
        /// <summary>
        /// Gets the phandle of the PHY provider.
        /// <para>获取PHY提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the PHY specifier (excluding the phandle).
        /// <para>获取PHY说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the PHY identifier (first cell after phandle, per #phy-cells).
        /// <para>获取PHY标识符（phandle后的第一个单元格，根据#phy-cells）。</para>
        /// </summary>
        public uint PhyId => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="PhySpecifier"/> struct.
        /// <para>初始化<see cref="PhySpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The PHY provider phandle.<para>PHY提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public PhySpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(PhySpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is PhySpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the PHY specifier.<para>返回PHY说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two PhySpecifier instances are equal.<para>确定两个PhySpecifier实例是否相等。</para></summary>
        public static bool operator ==(PhySpecifier left, PhySpecifier right) => left.Equals(right);

        /// <summary>Determines whether two PhySpecifier instances are not equal.<para>确定两个PhySpecifier实例是否不相等。</para></summary>
        public static bool operator !=(PhySpecifier left, PhySpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a reset specifier as defined by a reset-controller node.
    /// <para>表示由reset-controller节点定义的复位说明符。</para>
    /// </summary>
    public readonly struct ResetSpecifier : IEquatable<ResetSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the reset provider.
        /// <para>获取复位提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the reset specifier (excluding the phandle).
        /// <para>获取复位说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the reset identifier (first cell after phandle, per #reset-cells).
        /// <para>获取复位标识符（phandle后的第一个单元格，根据#reset-cells）。</para>
        /// </summary>
        public uint ResetId => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="ResetSpecifier"/> struct.
        /// <para>初始化<see cref="ResetSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The reset provider phandle.<para>复位提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public ResetSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(ResetSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is ResetSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the reset specifier.<para>返回复位说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two ResetSpecifier instances are equal.<para>确定两个ResetSpecifier实例是否相等。</para></summary>
        public static bool operator ==(ResetSpecifier left, ResetSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two ResetSpecifier instances are not equal.<para>确定两个ResetSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(ResetSpecifier left, ResetSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a mailbox specifier as defined by a mailbox-controller node.
    /// <para>表示由mailbox-controller节点定义的邮箱说明符。</para>
    /// </summary>
    public readonly struct MboxSpecifier : IEquatable<MboxSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the mailbox provider.
        /// <para>获取邮箱提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the mailbox specifier (excluding the phandle).
        /// <para>获取邮箱说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the mailbox channel (first cell after phandle, per #mbox-cells).
        /// <para>获取邮箱通道（phandle后的第一个单元格，根据#mbox-cells）。</para>
        /// </summary>
        public uint MboxChannel => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="MboxSpecifier"/> struct.
        /// <para>初始化<see cref="MboxSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The mailbox provider phandle.<para>邮箱提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public MboxSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(MboxSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is MboxSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the mailbox specifier.<para>返回邮箱说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two MboxSpecifier instances are equal.<para>确定两个MboxSpecifier实例是否相等。</para></summary>
        public static bool operator ==(MboxSpecifier left, MboxSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two MboxSpecifier instances are not equal.<para>确定两个MboxSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(MboxSpecifier left, MboxSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a thermal sensor specifier as defined by a thermal-sensor node.
    /// <para>表示由thermal-sensor节点定义的热传感器说明符。</para>
    /// </summary>
    public readonly struct ThermalSensorSpecifier : IEquatable<ThermalSensorSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the thermal sensor provider.
        /// <para>获取热传感器提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the thermal sensor specifier (excluding the phandle).
        /// <para>获取热传感器说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the sensor identifier (first cell after phandle, per #thermal-sensor-cells).
        /// <para>获取传感器标识符（phandle后的第一个单元格，根据#thermal-sensor-cells）。</para>
        /// </summary>
        public uint SensorId => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="ThermalSensorSpecifier"/> struct.
        /// <para>初始化<see cref="ThermalSensorSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The thermal sensor provider phandle.<para>热传感器提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public ThermalSensorSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(ThermalSensorSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is ThermalSensorSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the thermal sensor specifier.<para>返回热传感器说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two ThermalSensorSpecifier instances are equal.<para>确定两个ThermalSensorSpecifier实例是否相等。</para></summary>
        public static bool operator ==(ThermalSensorSpecifier left, ThermalSensorSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two ThermalSensorSpecifier instances are not equal.<para>确定两个ThermalSensorSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(ThermalSensorSpecifier left, ThermalSensorSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a sound DAI specifier as defined by a sound-dai node.
    /// <para>表示由sound-dai节点定义的声音DAI说明符。</para>
    /// </summary>
    public readonly struct SoundDaiSpecifier : IEquatable<SoundDaiSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the sound DAI provider.
        /// <para>获取声音DAI提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the sound DAI specifier (excluding the phandle).
        /// <para>获取声音DAI说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="SoundDaiSpecifier"/> struct.
        /// <para>初始化<see cref="SoundDaiSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The sound DAI provider phandle.<para>声音DAI提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public SoundDaiSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(SoundDaiSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is SoundDaiSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the sound DAI specifier.<para>返回声音DAI说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two SoundDaiSpecifier instances are equal.<para>确定两个SoundDaiSpecifier实例是否相等。</para></summary>
        public static bool operator ==(SoundDaiSpecifier left, SoundDaiSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two SoundDaiSpecifier instances are not equal.<para>确定两个SoundDaiSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(SoundDaiSpecifier left, SoundDaiSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents an I/O channel specifier as defined by an io-channel node.
    /// <para>表示由io-channel节点定义的I/O通道说明符。</para>
    /// </summary>
    public readonly struct IoChannelSpecifier : IEquatable<IoChannelSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the I/O channel provider.
        /// <para>获取I/O通道提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the I/O channel specifier (excluding the phandle).
        /// <para>获取I/O通道说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the channel identifier (first cell after phandle, per #io-channel-cells).
        /// <para>获取通道标识符（phandle后的第一个单元格，根据#io-channel-cells）。</para>
        /// </summary>
        public uint ChannelId => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="IoChannelSpecifier"/> struct.
        /// <para>初始化<see cref="IoChannelSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The I/O channel provider phandle.<para>I/O通道提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public IoChannelSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(IoChannelSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is IoChannelSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the I/O channel specifier.<para>返回I/O通道说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two IoChannelSpecifier instances are equal.<para>确定两个IoChannelSpecifier实例是否相等。</para></summary>
        public static bool operator ==(IoChannelSpecifier left, IoChannelSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two IoChannelSpecifier instances are not equal.<para>确定两个IoChannelSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(IoChannelSpecifier left, IoChannelSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a PWM specifier as defined by a PWM controller node.
    /// <para>表示由PWM控制器节点定义的PWM说明符。</para>
    /// </summary>
    public readonly struct PwmSpecifier : IEquatable<PwmSpecifier>
    {
        /// <summary>
        /// Gets the phandle of the PWM provider.
        /// <para>获取PWM提供者的phandle。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the raw cell values of the PWM specifier (excluding the phandle).
        /// <para>获取PWM说明符的原始单元格值（不含phandle）。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Gets the PWM number (first cell after phandle, per #pwm-cells).
        /// <para>获取PWM编号（phandle后的第一个单元格，根据#pwm-cells）。</para>
        /// </summary>
        public uint PwmNumber => Cells.Count > 0 ? Cells[0] : 0;

        /// <summary>
        /// Gets the PWM flags (second cell after phandle, if #pwm-cells >= 2).
        /// <para>获取PWM标志（phandle后的第二个单元格，如果#pwm-cells >= 2）。</para>
        /// </summary>
        public uint Flags => Cells.Count > 1 ? Cells[1] : 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="PwmSpecifier"/> struct.
        /// <para>初始化<see cref="PwmSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The PWM provider phandle.<para>PWM提供者phandle。</para></param>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public PwmSpecifier(uint phandle, uint[] cells)
        {
            Phandle = phandle;
            Cells = cells;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(PwmSpecifier other) => Phandle == other.Phandle && Cells.SequenceEqual(other.Cells);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is PwmSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation of the PWM specifier.<para>返回PWM说明符的字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Cells.Select(c => $"0x{c:X}"))}>";

        /// <summary>Determines whether two PwmSpecifier instances are equal.<para>确定两个PwmSpecifier实例是否相等。</para></summary>
        public static bool operator ==(PwmSpecifier left, PwmSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two PwmSpecifier instances are not equal.<para>确定两个PwmSpecifier实例是否不相等。</para></summary>
        public static bool operator !=(PwmSpecifier left, PwmSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents an entry in the assigned-clocks property, combining information from
    /// assigned-clocks, assigned-clock-parents, and assigned-clock-rates properties.
    /// <para>表示assigned-clocks属性中的条目，结合了assigned-clocks、assigned-clock-parents和assigned-clock-rates属性的信息。</para>
    /// </summary>
    public readonly struct AssignedClockEntry : IEquatable<AssignedClockEntry>
    {
        /// <summary>
        /// Gets the phandle of the clock provider.
        /// <para>获取时钟提供者的phandle。</para>
        /// </summary>
        public uint ClockPhandle { get; }

        /// <summary>
        /// Gets the clock identifier within the provider (from assigned-clocks specifier cells after phandle).
        /// Returns null if #clock-cells is 0 for the provider.
        /// <para>获取提供者内的时钟标识符（来自assigned-clocks说明符中phandle后的单元格）。
        /// 如果提供者的#clock-cells为0则返回null。</para>
        /// </summary>
        public uint? ClockId { get; }

        /// <summary>
        /// Gets the phandle of the parent clock provider (from assigned-clock-parents).
        /// Returns null if no parent is assigned for this clock entry.
        /// <para>获取父时钟提供者的phandle（来自assigned-clock-parents）。
        /// 如果此时钟条目未分配父时钟则返回null。</para>
        /// </summary>
        public uint? ClockParentPhandle { get; }

        /// <summary>
        /// Gets the assigned clock rate in Hz (from assigned-clock-rates).
        /// Returns null if no rate is assigned for this clock entry.
        /// <para>获取分配的时钟频率（Hz）（来自assigned-clock-rates）。
        /// 如果此时钟条目未分配频率则返回null。</para>
        /// </summary>
        public ulong? ClockRate { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AssignedClockEntry"/> struct.
        /// <para>初始化<see cref="AssignedClockEntry"/>结构的新实例。</para>
        /// </summary>
        /// <param name="clockPhandle">The clock provider phandle.<para>时钟提供者phandle。</para></param>
        /// <param name="clockId">The clock identifier, or null if not applicable.<para>时钟标识符，如果不适用则为null。</para></param>
        /// <param name="clockParentPhandle">The parent clock phandle, or null if not assigned.<para>父时钟phandle，如果未分配则为null。</para></param>
        /// <param name="clockRate">The assigned clock rate in Hz, or null if not assigned.<para>分配的时钟频率（Hz），如果未分配则为null。</para></param>
        public AssignedClockEntry(uint clockPhandle, uint? clockId, uint? clockParentPhandle, ulong? clockRate)
        {
            ClockPhandle = clockPhandle;
            ClockId = clockId;
            ClockParentPhandle = clockParentPhandle;
            ClockRate = clockRate;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(AssignedClockEntry other) =>
            ClockPhandle == other.ClockPhandle &&
            ClockId == other.ClockId &&
            ClockParentPhandle == other.ClockParentPhandle &&
            ClockRate == other.ClockRate;

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is AssignedClockEntry other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode() => (ClockPhandle, ClockId, ClockParentPhandle, ClockRate).GetHashCode();

        /// <summary>Returns a string representation of the assigned clock entry.<para>返回分配时钟条目的字符串表示。</para></summary>
        public override string ToString()
        {
            var parts = new List<string> { $"clock=<&{ClockPhandle}" };
            if (ClockId.HasValue)
                parts[0] += $" 0x{ClockId.Value:X}";
            parts[0] += ">";
            if (ClockParentPhandle.HasValue)
                parts.Add($"parent=<&{ClockParentPhandle.Value}>");
            if (ClockRate.HasValue)
                parts.Add($"rate={ClockRate.Value}");
            return string.Join(" ", parts);
        }

        /// <summary>Determines whether two AssignedClockEntry instances are equal.<para>确定两个AssignedClockEntry实例是否相等。</para></summary>
        public static bool operator ==(AssignedClockEntry left, AssignedClockEntry right) => left.Equals(right);

        /// <summary>Determines whether two AssignedClockEntry instances are not equal.<para>确定两个AssignedClockEntry实例是否不相等。</para></summary>
        public static bool operator !=(AssignedClockEntry left, AssignedClockEntry right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a phandle-with-args specifier, used for generic phandle reference properties
    /// like clocks, dmas, phys, etc.
    /// <para>表示phandle-with-args说明符，用于通用phandle引用属性，如clocks、dmas、phys等。</para>
    /// </summary>
    public readonly struct PhandleSpecifier : IEquatable<PhandleSpecifier>
    {
        /// <summary>
        /// Gets the phandle value referencing the provider node.
        /// <para>获取引用提供者节点的phandle值。</para>
        /// </summary>
        public uint Phandle { get; }

        /// <summary>
        /// Gets the argument cells following the phandle.
        /// <para>获取phandle后面的参数单元格。</para>
        /// </summary>
        public IReadOnlyList<uint> Args { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="PhandleSpecifier"/> struct.
        /// <para>初始化<see cref="PhandleSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="phandle">The phandle value.<para>phandle值。</para></param>
        /// <param name="args">The argument cells.<para>参数单元格。</para></param>
        public PhandleSpecifier(uint phandle, uint[] args)
        {
            Phandle = phandle;
            Args = args;
        }

        /// <summary>Determines whether this instance equals another.<para>确定此实例是否等于另一个实例。</para></summary>
        public bool Equals(PhandleSpecifier other) => Phandle == other.Phandle && Args.SequenceEqual(other.Args);

        /// <summary>Determines whether this instance equals the specified object.<para>确定此实例是否等于指定的对象。</para></summary>
        public override bool Equals(object? obj) => obj is PhandleSpecifier other && Equals(other);

        /// <summary>Gets the hash code for this instance.<para>获取此实例的哈希代码。</para></summary>
        public override int GetHashCode()
        {
            int hash = (int)Phandle;
            foreach (var arg in Args)
                hash = hash * 31 + arg.GetHashCode();
            return hash;
        }

        /// <summary>Returns a string representation.<para>返回字符串表示。</para></summary>
        public override string ToString() => $"<&{Phandle} {string.Join(" ", Args.Select(a => $"0x{a:X}"))}>";

        /// <summary>Determines whether two instances are equal.<para>确定两个实例是否相等。</para></summary>
        public static bool operator ==(PhandleSpecifier left, PhandleSpecifier right) => left.Equals(right);

        /// <summary>Determines whether two instances are not equal.<para>确定两个实例是否不相等。</para></summary>
        public static bool operator !=(PhandleSpecifier left, PhandleSpecifier right) => !left.Equals(right);
    }
    /// <summary>
    /// Represents a single entry in the "reg" property, containing an address and size.
    /// <para>表示"reg"属性中的单个条目，包含地址和大小。</para>
    /// </summary>
    public readonly struct RegEntry : IEquatable<RegEntry>
    {
        /// <summary>
        /// Gets the address component of the register entry.
        /// <para>获取寄存器条目的地址部分。</para>
        /// </summary>
        public ulong Address { get; }

        /// <summary>
        /// Gets the size component of the register entry.
        /// <para>获取寄存器条目的大小部分。</para>
        /// </summary>
        public ulong Size { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="RegEntry"/> struct.
        /// <para>初始化<see cref="RegEntry"/>结构的新实例。</para>
        /// </summary>
        /// <param name="address">The address.<para>地址。</para></param>
        /// <param name="size">The size.<para>大小。</para></param>
        public RegEntry(ulong address, ulong size)
        {
            Address = address;
            Size = size;
        }

        /// <summary>
        /// Determines whether this instance equals another.
        /// <para>确定此实例是否等于另一个实例。</para>
        /// </summary>
        public bool Equals(RegEntry other) => Address == other.Address && Size == other.Size;

        /// <summary>
        /// Determines whether this instance equals the specified object.
        /// <para>确定此实例是否等于指定的对象。</para>
        /// </summary>
        public override bool Equals(object? obj) => obj is RegEntry other && Equals(other);

        /// <summary>
        /// Gets the hash code for this instance.
        /// <para>获取此实例的哈希代码。</para>
        /// </summary>
        public override int GetHashCode() => (Address, Size).GetHashCode();

        /// <summary>
        /// Returns a string representation of the register entry.
        /// <para>返回寄存器条目的字符串表示。</para>
        /// </summary>
        public override string ToString() => $"reg@0x{Address:X} size=0x{Size:X}";

        /// <summary>
        /// Determines whether two RegEntry instances are equal.
        /// <para>确定两个RegEntry实例是否相等。</para>
        /// </summary>
        public static bool operator ==(RegEntry left, RegEntry right) => left.Equals(right);

        /// <summary>
        /// Determines whether two RegEntry instances are not equal.
        /// <para>确定两个RegEntry实例是否不相等。</para>
        /// </summary>
        public static bool operator !=(RegEntry left, RegEntry right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents a single entry in the "ranges" property, describing address translation.
    /// <para>表示"ranges"属性中的单个条目，描述地址转换。</para>
    /// </summary>
    public readonly struct RangeEntry : IEquatable<RangeEntry>
    {
        /// <summary>
        /// Gets the child bus address.
        /// <para>获取子总线地址。</para>
        /// </summary>
        public ulong ChildAddress { get; }

        /// <summary>
        /// Gets the parent bus address.
        /// <para>获取父总线地址。</para>
        /// </summary>
        public ulong ParentAddress { get; }

        /// <summary>
        /// Gets the size of the address range.
        /// <para>获取地址范围的大小。</para>
        /// </summary>
        public ulong Size { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="RangeEntry"/> struct.
        /// <para>初始化<see cref="RangeEntry"/>结构的新实例。</para>
        /// </summary>
        /// <param name="childAddress">The child bus address.<para>子总线地址。</para></param>
        /// <param name="parentAddress">The parent bus address.<para>父总线地址。</para></param>
        /// <param name="size">The size of the range.<para>范围大小。</para></param>
        public RangeEntry(ulong childAddress, ulong parentAddress, ulong size)
        {
            ChildAddress = childAddress;
            ParentAddress = parentAddress;
            Size = size;
        }

        /// <summary>
        /// Determines whether this instance equals another.
        /// <para>确定此实例是否等于另一个实例。</para>
        /// </summary>
        public bool Equals(RangeEntry other) =>
            ChildAddress == other.ChildAddress && ParentAddress == other.ParentAddress && Size == other.Size;

        /// <summary>
        /// Determines whether this instance equals the specified object.
        /// <para>确定此实例是否等于指定的对象。</para>
        /// </summary>
        public override bool Equals(object? obj) => obj is RangeEntry other && Equals(other);

        /// <summary>
        /// Gets the hash code for this instance.
        /// <para>获取此实例的哈希代码。</para>
        /// </summary>
        public override int GetHashCode() => (ChildAddress, ParentAddress, Size).GetHashCode();

        /// <summary>
        /// Returns a string representation of the range entry.
        /// <para>返回范围条目的字符串表示。</para>
        /// </summary>
        public override string ToString() =>
            $"child=0x{ChildAddress:X} parent=0x{ParentAddress:X} size=0x{Size:X}";

        /// <summary>
        /// Determines whether two RangeEntry instances are equal.
        /// <para>确定两个RangeEntry实例是否相等。</para>
        /// </summary>
        public static bool operator ==(RangeEntry left, RangeEntry right) => left.Equals(right);

        /// <summary>
        /// Determines whether two RangeEntry instances are not equal.
        /// <para>确定两个RangeEntry实例是否不相等。</para>
        /// </summary>
        public static bool operator !=(RangeEntry left, RangeEntry right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents an interrupt specifier as defined by the #interrupt-cells property.
    /// <para>表示由#interrupt-cells属性定义的中断说明符。</para>
    /// </summary>
    public readonly struct InterruptSpecifier : IEquatable<InterruptSpecifier>
    {
        /// <summary>
        /// Gets the raw cell values of the interrupt specifier.
        /// <para>获取中断说明符的原始单元格值。</para>
        /// </summary>
        public IReadOnlyList<uint> Cells { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="InterruptSpecifier"/> struct.
        /// <para>初始化<see cref="InterruptSpecifier"/>结构的新实例。</para>
        /// </summary>
        /// <param name="cells">The raw cell values.<para>原始单元格值。</para></param>
        public InterruptSpecifier(uint[] cells)
        {
            Cells = cells;
        }

        /// <summary>
        /// Gets the number of cells in this interrupt specifier.
        /// <para>获取此中断说明符中的单元格数量。</para>
        /// </summary>
        public int CellCount => Cells.Count;

        /// <summary>
        /// Gets the cell value at the specified index.
        /// <para>获取指定索引处的单元格值。</para>
        /// </summary>
        /// <param name="index">The zero-based index.<para>从零开始的索引。</para></param>
        /// <returns>The cell value.<para>单元格值。</para></returns>
        public uint this[int index] => Cells[index];

        /// <summary>
        /// Determines whether this instance equals another.
        /// <para>确定此实例是否等于另一个实例。</para>
        /// </summary>
        public bool Equals(InterruptSpecifier other)
        {
            if (Cells.Count != other.Cells.Count) return false;
            for (int i = 0; i < Cells.Count; i++)
            {
                if (Cells[i] != other.Cells[i]) return false;
            }
            return true;
        }

        /// <summary>
        /// Determines whether this instance equals the specified object.
        /// <para>确定此实例是否等于指定的对象。</para>
        /// </summary>
        public override bool Equals(object? obj) => obj is InterruptSpecifier other && Equals(other);

        /// <summary>
        /// Gets the hash code for this instance.
        /// <para>获取此实例的哈希代码。</para>
        /// </summary>
        public override int GetHashCode()
        {
            int hash = 17;
            foreach (var cell in Cells)
                hash = hash * 31 + cell.GetHashCode();
            return hash;
        }

        /// <summary>
        /// Returns a string representation of the interrupt specifier.
        /// <para>返回中断说明符的字符串表示。</para>
        /// </summary>
        public override string ToString() =>
            string.Join(" ", System.Linq.Enumerable.Select(Cells, c => $"0x{c:X}"));

        /// <summary>
        /// Determines whether two InterruptSpecifier instances are equal.
        /// <para>确定两个InterruptSpecifier实例是否相等。</para>
        /// </summary>
        public static bool operator ==(InterruptSpecifier left, InterruptSpecifier right) => left.Equals(right);

        /// <summary>
        /// Determines whether two InterruptSpecifier instances are not equal.
        /// <para>确定两个InterruptSpecifier实例是否不相等。</para>
        /// </summary>
        public static bool operator !=(InterruptSpecifier left, InterruptSpecifier right) => !left.Equals(right);
    }

    /// <summary>
    /// Provides semantic property parsing extension methods for device tree nodes.
    /// These methods interpret raw property bytes according to the Device Tree Specification,
    /// using parent node properties like #address-cells and #size-cells for proper decoding.
    /// <para>为设备树节点提供语义化属性解析扩展方法。这些方法根据设备树规范解释原始属性字节，
    /// 使用父节点属性如#address-cells和#size-cells进行正确的解码。</para>
    /// </summary>
    public static class SemanticPropertyParser
    {
        /// <summary>
        /// Parses the "reg" property of a node into structured register entries.
        /// Uses #address-cells and #size-cells from the parent node for proper decoding.
        /// <para>将节点的"reg"属性解析为结构化的寄存器条目。使用父节点的#address-cells和#size-cells进行正确的解码。</para>
        /// </summary>
        /// <param name="node">The node whose "reg" property to parse.<para>要解析"reg"属性的节点。</para></param>
        /// <returns>A list of register entries.<para>寄存器条目列表。</para></returns>
        /// <exception cref="InvalidOperationException">The reg property format is invalid or parent cells properties are missing.</exception>
        public static List<RegEntry> ParseReg(this DeviceTreeNode node)
        {
            var regProp = node.Property("reg");
            if (regProp == null)
                return new List<RegEntry>();

            var addressCells = GetAddressCells(node.Parent);
            var sizeCells = GetSizeCells(node.Parent);
            var data = regProp.AsBytes();
            var entrySize = (addressCells + sizeCells) * 4;

            if (entrySize == 0 || data.Length % entrySize != 0)
                throw new InvalidOperationException(
                    $"Invalid reg property length ({data.Length} bytes) for #address-cells={addressCells}, #size-cells={sizeCells}");

            var entries = new List<RegEntry>();
            for (int i = 0; i < data.Length; i += entrySize)
            {
                var address = ReadCells(data, i, addressCells);
                var size = ReadCells(data, i + addressCells * 4, sizeCells);
                entries.Add(new RegEntry(address, size));
            }

            return entries;
        }

        /// <summary>
        /// Parses the "ranges" property of a node into structured range entries.
        /// Uses #address-cells from the node and its parent, and #size-cells from the node.
        /// <para>将节点的"ranges"属性解析为结构化的范围条目。使用节点及其父节点的#address-cells，以及节点的#size-cells。</para>
        /// </summary>
        /// <param name="node">The node whose "ranges" property to parse.<para>要解析"ranges"属性的节点。</para></param>
        /// <returns>A list of range entries. Returns empty list if the property is empty (identity mapping).<para>范围条目列表。如果属性为空（恒等映射）则返回空列表。</para></returns>
        /// <exception cref="InvalidOperationException">The ranges property format is invalid.</exception>
        public static List<RangeEntry> ParseRanges(this DeviceTreeNode node)
        {
            var rangesProp = node.Property("ranges");
            if (rangesProp == null)
                return new List<RangeEntry>();

            if (rangesProp.Length == 0)
                return new List<RangeEntry>();

            var childAddressCells = GetAddressCells(node);
            var parentAddressCells = GetAddressCells(node.Parent);
            var sizeCells = GetSizeCells(node);
            var data = rangesProp.AsBytes();
            var entrySize = (childAddressCells + parentAddressCells + sizeCells) * 4;

            if (entrySize == 0 || data.Length % entrySize != 0)
                throw new InvalidOperationException(
                    $"Invalid ranges property length ({data.Length} bytes) for child-addr-cells={childAddressCells}, parent-addr-cells={parentAddressCells}, size-cells={sizeCells}");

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

        /// <summary>
        /// Parses the "interrupts" property of a node into structured interrupt specifiers.
        /// Uses #interrupt-cells from the interrupt parent node.
        /// <para>将节点的"interrupts"属性解析为结构化的中断说明符。使用中断父节点的#interrupt-cells。</para>
        /// </summary>
        /// <param name="node">The node whose "interrupts" property to parse.<para>要解析"interrupts"属性的节点。</para></param>
        /// <param name="interruptCells">The number of cells per interrupt specifier (from #interrupt-cells).<para>每个中断说明符的单元格数（来自#interrupt-cells）。</para></param>
        /// <returns>A list of interrupt specifiers.<para>中断说明符列表。</para></returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="interruptCells"/> is zero.</exception>
        /// <exception cref="InvalidOperationException">The interrupts property format is invalid.</exception>
        public static List<InterruptSpecifier> ParseInterrupts(this DeviceTreeNode node, int interruptCells)
        {
            if (interruptCells <= 0)
                throw new ArgumentOutOfRangeException(nameof(interruptCells), "interruptCells must be positive");

            var intProp = node.Property("interrupts");
            if (intProp == null)
                return new List<InterruptSpecifier>();

            var data = intProp.AsBytes();
            var entrySize = interruptCells * 4;

            if (data.Length % entrySize != 0)
                throw new InvalidOperationException(
                    $"Invalid interrupts property length ({data.Length} bytes) for #interrupt-cells={interruptCells}");

            var entries = new List<InterruptSpecifier>();
            for (int i = 0; i < data.Length; i += entrySize)
            {
                var cells = new uint[interruptCells];
                for (int j = 0; j < interruptCells; j++)
                {
                    cells[j] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i + j * 4));
                }
                entries.Add(new InterruptSpecifier(cells));
            }

            return entries;
        }

        /// <summary>
        /// Parses the "interrupts-extended" property of a node into structured interrupt specifiers
        /// with their associated interrupt parent phandles.
        /// <para>将节点的"interrupts-extended"属性解析为带有关联中断父phandle的结构化中断说明符。</para>
        /// </summary>
        /// <param name="node">The node whose "interrupts-extended" property to parse.<para>要解析"interrupts-extended"属性的节点。</para></param>
        /// <param name="tree">The device tree for resolving phandles.<para>用于解析phandle的设备树。</para></param>
        /// <returns>A list of tuples containing the interrupt parent node and the interrupt specifier.<para>包含中断父节点和中断说明符的元组列表。</para></returns>
        /// <exception cref="InvalidOperationException">The interrupts-extended property format is invalid.</exception>
        public static List<(DeviceTreeNode InterruptParent, InterruptSpecifier Specifier)> ParseInterruptsExtended(
            this DeviceTreeNode node, DeviceTree tree)
        {
            var extProp = node.Property("interrupts-extended");
            if (extProp == null)
                return new List<(DeviceTreeNode, InterruptSpecifier)>();

            var data = extProp.AsBytes();
            var entries = new List<(DeviceTreeNode, InterruptSpecifier)>();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    break;

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var intParent = tree.FindNodeByPhandle(phandle);
                if (intParent == null)
                    throw new InvalidOperationException($"Cannot resolve interrupt-parent phandle 0x{phandle:X}");

                var intCells = GetInterruptCells(intParent);
                if (offset + intCells * 4 > data.Length)
                    break;

                var cells = new uint[intCells];
                for (int j = 0; j < intCells; j++)
                {
                    cells[j] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset + j * 4));
                }
                offset += intCells * 4;

                entries.Add((intParent, new InterruptSpecifier(cells)));
            }

            return entries;
        }

        /// <summary>
        /// Gets the #address-cells value from the specified node, defaulting to 2.
        /// <para>从指定节点获取#address-cells值，默认为2。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of address cells.<para>地址单元格数。</para></returns>
        public static int GetAddressCells(DeviceTreeNode? node)
        {
            if (node == null) return 2;
            var prop = node.Property("#address-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 2;
        }

        /// <summary>
        /// Gets the #size-cells value from the specified node, defaulting to 1.
        /// <para>从指定节点获取#size-cells值，默认为1。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of size cells.<para>大小单元格数。</para></returns>
        public static int GetSizeCells(DeviceTreeNode? node)
        {
            if (node == null) return 1;
            var prop = node.Property("#size-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 1;
        }

        /// <summary>
        /// Gets the #interrupt-cells value from the specified node, defaulting to 1.
        /// <para>从指定节点获取#interrupt-cells值，默认为1。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of interrupt cells.<para>中断单元格数。</para></returns>
        public static int GetInterruptCells(DeviceTreeNode? node)
        {
            if (node == null) return 1;
            var prop = node.Property("#interrupt-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 1;
        }

        /// <summary>
        /// Parses a GPIO property (e.g., "gpios", "foo-gpios") into a list of GPIO specifiers.
        /// Each specifier starts with a phandle followed by #gpio-cells cells.
        /// <para>将GPIO属性（例如"gpios"、"foo-gpios"）解析为GPIO说明符列表。
        /// 每个说明符以phandle开头，后跟#gpio-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The GPIO property to parse.<para>要解析的GPIO属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <param name="gpioCellsPropertyName">The property name for #gpio-cells on the controller (default: "#gpio-cells").<para>控制器上#gpio-cells的属性名（默认为"#gpio-cells"）。</para></param>
        /// <returns>A list of GPIO specifiers.<para>GPIO说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<GpioSpecifier> ParseGpios(this DeviceTreeProperty property, DeviceTree tree, string gpioCellsPropertyName = "#gpio-cells")
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<GpioSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"GPIO property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var controllerNode = tree.FindNodeByPhandle(phandle);
                if (controllerNode == null)
                    throw new InvalidFormatException($"GPIO property '{property.Name}' references unknown phandle {phandle}");

                var gpioCellsProp = controllerNode.Property(gpioCellsPropertyName);
                var gpioCells = gpioCellsProp != null && gpioCellsProp.Length >= 4
                    ? (int)gpioCellsProp.AsUInt32()
                    : 2;

                if (offset + gpioCells * 4 > data.Length)
                    throw new InvalidFormatException($"GPIO property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[gpioCells];
                for (int i = 0; i < gpioCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new GpioSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a DMA property (e.g., "dmas") into a list of DMA specifiers.
        /// Each specifier starts with a phandle followed by #dma-cells cells.
        /// <para>将DMA属性（例如"dmas"）解析为DMA说明符列表。
        /// 每个说明符以phandle开头，后跟#dma-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The DMA property to parse.<para>要解析的DMA属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of DMA specifiers.<para>DMA说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<DmaSpecifier> ParseDmas(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<DmaSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"DMA property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var controllerNode = tree.FindNodeByPhandle(phandle);
                if (controllerNode == null)
                    throw new InvalidFormatException($"DMA property '{property.Name}' references unknown phandle {phandle}");

                var dmaCellsProp = controllerNode.Property("#dma-cells");
                var dmaCells = dmaCellsProp != null && dmaCellsProp.Length >= 4
                    ? (int)dmaCellsProp.AsUInt32()
                    : 1;

                if (offset + dmaCells * 4 > data.Length)
                    throw new InvalidFormatException($"DMA property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[dmaCells];
                for (int i = 0; i < dmaCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new DmaSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a clocks property into a list of clock specifiers.
        /// Each specifier starts with a phandle followed by #clock-cells cells.
        /// <para>将clocks属性解析为时钟说明符列表。
        /// 每个说明符以phandle开头，后跟#clock-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The clocks property to parse.<para>要解析的clocks属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of clock specifiers.<para>时钟说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<ClockSpecifier> ParseClocks(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<ClockSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"Clocks property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"Clocks property '{property.Name}' references unknown phandle {phandle}");

                var clockCellsProp = providerNode.Property("#clock-cells");
                var clockCells = clockCellsProp != null && clockCellsProp.Length >= 4
                    ? (int)clockCellsProp.AsUInt32()
                    : 0;

                if (offset + clockCells * 4 > data.Length)
                    throw new InvalidFormatException($"Clocks property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[clockCells];
                for (int i = 0; i < clockCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new ClockSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a power-domains property into a list of power domain specifiers.
        /// Each specifier starts with a phandle followed by #power-domain-cells cells.
        /// <para>将power-domains属性解析为电源域说明符列表。
        /// 每个说明符以phandle开头，后跟#power-domain-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The power-domains property to parse.<para>要解析的power-domains属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of power domain specifiers.<para>电源域说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<PowerDomainSpecifier> ParsePowerDomains(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<PowerDomainSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"Power-domains property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"Power-domains property '{property.Name}' references unknown phandle {phandle}");

                var pdCells = GetPowerDomainCells(providerNode);

                if (offset + pdCells * 4 > data.Length)
                    throw new InvalidFormatException($"Power-domains property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[pdCells];
                for (int i = 0; i < pdCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new PowerDomainSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses an iommus property into a list of IOMMU specifiers.
        /// Each specifier starts with a phandle followed by #iommu-cells cells.
        /// <para>将iommus属性解析为IOMMU说明符列表。
        /// 每个说明符以phandle开头，后跟#iommu-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The iommus property to parse.<para>要解析的iommus属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of IOMMU specifiers.<para>IOMMU说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<IommuSpecifier> ParseIommus(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<IommuSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"IOMMUs property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"IOMMUs property '{property.Name}' references unknown phandle {phandle}");

                var iommuCells = GetIommuCells(providerNode);

                if (offset + iommuCells * 4 > data.Length)
                    throw new InvalidFormatException($"IOMMUs property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[iommuCells];
                for (int i = 0; i < iommuCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new IommuSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a phys property into a list of PHY specifiers.
        /// Each specifier starts with a phandle followed by #phy-cells cells.
        /// <para>将phys属性解析为PHY说明符列表。
        /// 每个说明符以phandle开头，后跟#phy-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The phys property to parse.<para>要解析的phys属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of PHY specifiers.<para>PHY说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<PhySpecifier> ParsePhys(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<PhySpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"PHYs property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"PHYs property '{property.Name}' references unknown phandle {phandle}");

                var phyCells = GetPhyCells(providerNode);

                if (offset + phyCells * 4 > data.Length)
                    throw new InvalidFormatException($"PHYs property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[phyCells];
                for (int i = 0; i < phyCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new PhySpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a resets property into a list of reset specifiers.
        /// Each specifier starts with a phandle followed by #reset-cells cells.
        /// <para>将resets属性解析为复位说明符列表。
        /// 每个说明符以phandle开头，后跟#reset-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The resets property to parse.<para>要解析的resets属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of reset specifiers.<para>复位说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<ResetSpecifier> ParseResets(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<ResetSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"Resets property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"Resets property '{property.Name}' references unknown phandle {phandle}");

                var resetCells = GetResetCells(providerNode);

                if (offset + resetCells * 4 > data.Length)
                    throw new InvalidFormatException($"Resets property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[resetCells];
                for (int i = 0; i < resetCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new ResetSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a mboxes property into a list of mailbox specifiers.
        /// Each specifier starts with a phandle followed by #mbox-cells cells.
        /// <para>将mboxes属性解析为邮箱说明符列表。
        /// 每个说明符以phandle开头，后跟#mbox-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The mboxes property to parse.<para>要解析的mboxes属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of mailbox specifiers.<para>邮箱说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<MboxSpecifier> ParseMboxes(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<MboxSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"Mboxes property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"Mboxes property '{property.Name}' references unknown phandle {phandle}");

                var mboxCells = GetMboxCells(providerNode);

                if (offset + mboxCells * 4 > data.Length)
                    throw new InvalidFormatException($"Mboxes property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[mboxCells];
                for (int i = 0; i < mboxCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new MboxSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a thermal-sensors property into a list of thermal sensor specifiers.
        /// Each specifier starts with a phandle followed by #thermal-sensor-cells cells.
        /// <para>将thermal-sensors属性解析为热传感器说明符列表。
        /// 每个说明符以phandle开头，后跟#thermal-sensor-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The thermal-sensors property to parse.<para>要解析的thermal-sensors属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of thermal sensor specifiers.<para>热传感器说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<ThermalSensorSpecifier> ParseThermalSensors(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<ThermalSensorSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"Thermal-sensors property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"Thermal-sensors property '{property.Name}' references unknown phandle {phandle}");

                var thermalSensorCells = GetThermalSensorCells(providerNode);

                if (offset + thermalSensorCells * 4 > data.Length)
                    throw new InvalidFormatException($"Thermal-sensors property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[thermalSensorCells];
                for (int i = 0; i < thermalSensorCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new ThermalSensorSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a sound-dai property into a list of sound DAI specifiers.
        /// Each specifier starts with a phandle followed by #sound-dai-cells cells.
        /// <para>将sound-dai属性解析为声音DAI说明符列表。
        /// 每个说明符以phandle开头，后跟#sound-dai-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The sound-dai property to parse.<para>要解析的sound-dai属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of sound DAI specifiers.<para>声音DAI说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<SoundDaiSpecifier> ParseSoundDais(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<SoundDaiSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"Sound-DAI property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"Sound-DAI property '{property.Name}' references unknown phandle {phandle}");

                var soundDaiCells = GetSoundDaiCells(providerNode);

                if (offset + soundDaiCells * 4 > data.Length)
                    throw new InvalidFormatException($"Sound-DAI property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[soundDaiCells];
                for (int i = 0; i < soundDaiCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new SoundDaiSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses an io-channels property into a list of I/O channel specifiers.
        /// Each specifier starts with a phandle followed by #io-channel-cells cells.
        /// <para>将io-channels属性解析为I/O通道说明符列表。
        /// 每个说明符以phandle开头，后跟#io-channel-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The io-channels property to parse.<para>要解析的io-channels属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of I/O channel specifiers.<para>I/O通道说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<IoChannelSpecifier> ParseIoChannels(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<IoChannelSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"IO-channels property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"IO-channels property '{property.Name}' references unknown phandle {phandle}");

                var ioChannelCells = GetIoChannelCells(providerNode);

                if (offset + ioChannelCells * 4 > data.Length)
                    throw new InvalidFormatException($"IO-channels property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[ioChannelCells];
                for (int i = 0; i < ioChannelCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new IoChannelSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses a pwms property into a list of PWM specifiers.
        /// Each specifier starts with a phandle followed by #pwm-cells cells.
        /// <para>将pwms属性解析为PWM说明符列表。
        /// 每个说明符以phandle开头，后跟#pwm-cells个单元格。</para>
        /// </summary>
        /// <param name="property">The pwms property to parse.<para>要解析的pwms属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <returns>A list of PWM specifiers.<para>PWM说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<PwmSpecifier> ParsePwms(this DeviceTreeProperty property, DeviceTree tree)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var result = new List<PwmSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"PWMs property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                if (providerNode == null)
                    throw new InvalidFormatException($"PWMs property '{property.Name}' references unknown phandle {phandle}");

                var pwmCells = GetPwmCells(providerNode);

                if (offset + pwmCells * 4 > data.Length)
                    throw new InvalidFormatException($"PWMs property '{property.Name}' has incomplete specifier at offset {offset}");

                var cells = new uint[pwmCells];
                for (int i = 0; i < pwmCells; i++)
                {
                    cells[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new PwmSpecifier(phandle, cells));
            }

            return result;
        }

        /// <summary>
        /// Parses the assigned-clocks, assigned-clock-parents, and assigned-clock-rates properties
        /// of a node into a combined list of assigned clock entries.
        /// <para>将节点的assigned-clocks、assigned-clock-parents和assigned-clock-rates属性
        /// 解析为合并的分配时钟条目列表。</para>
        /// </summary>
        /// <param name="node">The node whose assigned-clock properties to parse.<para>要解析assigned-clock属性的节点。</para></param>
        /// <param name="tree">The device tree for resolving phandle references and #clock-cells.<para>用于解析phandle引用和#clock-cells的设备树。</para></param>
        /// <returns>A list of assigned clock entries combining clock, parent, and rate information.<para>结合时钟、父时钟和频率信息的分配时钟条目列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="tree"/> is null.<para><paramref name="node"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed or property lengths are inconsistent.<para>属性数据格式错误或属性长度不一致。</para></exception>
        public static List<AssignedClockEntry> ParseAssignedClocks(this DeviceTreeNode node, DeviceTree tree)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            var clocksProp = node.Property("assigned-clocks");
            if (clocksProp == null)
                return new List<AssignedClockEntry>();

            var parentsProp = node.Property("assigned-clock-parents");
            var ratesProp = node.Property("assigned-clock-rates");

            var clocksData = clocksProp.AsBytes();
            var result = new List<AssignedClockEntry>();

            var parentPhandles = new List<uint?>();
            if (parentsProp != null)
            {
                var parentsData = parentsProp.AsBytes();
                if (parentsData.Length % 4 != 0)
                    throw new InvalidFormatException($"assigned-clock-parents property length ({parentsData.Length}) is not a multiple of 4");
                for (int i = 0; i < parentsData.Length; i += 4)
                {
                    parentPhandles.Add(BinaryPrimitives.ReadUInt32BigEndian(parentsData.AsSpan(i)));
                }
            }

            var rates = new List<ulong?>();
            if (ratesProp != null)
            {
                var ratesData = ratesProp.AsBytes();
                if (ratesData.Length % 8 != 0)
                    throw new InvalidFormatException($"assigned-clock-rates property length ({ratesData.Length}) is not a multiple of 8");
                for (int i = 0; i < ratesData.Length; i += 8)
                {
                    rates.Add(BinaryPrimitives.ReadUInt64BigEndian(ratesData.AsSpan(i)));
                }
            }

            int offset = 0;
            int entryIndex = 0;

            while (offset < clocksData.Length)
            {
                if (offset + 4 > clocksData.Length)
                    throw new InvalidFormatException($"assigned-clocks property has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(clocksData.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                var clockCells = providerNode != null ? GetClockCells(providerNode) : 0;

                uint? clockId = null;
                if (clockCells > 0)
                {
                    if (offset + clockCells * 4 > clocksData.Length)
                        throw new InvalidFormatException($"assigned-clocks property has incomplete specifier at offset {offset}");

                    clockId = BinaryPrimitives.ReadUInt32BigEndian(clocksData.AsSpan(offset));
                    offset += (int)clockCells * 4;
                }

                uint? parentPhandle = entryIndex < parentPhandles.Count ? parentPhandles[entryIndex] : null;
                ulong? clockRate = entryIndex < rates.Count ? rates[entryIndex] : null;

                result.Add(new AssignedClockEntry(phandle, clockId, parentPhandle, clockRate));
                entryIndex++;
            }

            return result;
        }

        /// <summary>
        /// Parses a generic phandle-with-args property (e.g., "phys", "resets", "power-domains")
        /// into a list of phandle-with-args specifiers.
        /// <para>将通用phandle-with-args属性（例如"phys"、"resets"、"power-domains"）
        /// 解析为phandle-with-args说明符列表。</para>
        /// </summary>
        /// <param name="property">The property to parse.<para>要解析的属性。</para></param>
        /// <param name="tree">The device tree for resolving phandle references.<para>用于解析phandle引用的设备树。</para></param>
        /// <param name="cellsPropertyName">The name of the #*-cells property on the provider node (e.g., "#phy-cells", "#reset-cells").<para>提供者节点上#*-cells属性的名称（例如"#phy-cells"、"#reset-cells"）。</para></param>
        /// <param name="defaultCellCount">The default number of argument cells if the cells property is not found.<para>如果未找到cells属性时的默认参数单元格数。</para></param>
        /// <returns>A list of phandle-with-args specifiers.<para>phandle-with-args说明符列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> or <paramref name="tree"/> is null.<para><paramref name="property"/>或<paramref name="tree"/>为null。</para></exception>
        /// <exception cref="InvalidFormatException">The property data is malformed.<para>属性数据格式错误。</para></exception>
        public static List<PhandleSpecifier> ParsePhandleWithArgs(
            this DeviceTreeProperty property,
            DeviceTree tree,
            string cellsPropertyName,
            int defaultCellCount = 0)
        {
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (tree == null) throw new ArgumentNullException(nameof(tree));
            if (cellsPropertyName == null) throw new ArgumentNullException(nameof(cellsPropertyName));

            var result = new List<PhandleSpecifier>();
            var data = property.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                    throw new InvalidFormatException($"Property '{property.Name}' has incomplete phandle at offset {offset}");

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var providerNode = tree.FindNodeByPhandle(phandle);
                int cellCount = defaultCellCount;

                if (providerNode != null)
                {
                    var cellsProp = providerNode.Property(cellsPropertyName);
                    if (cellsProp != null && cellsProp.Length >= 4)
                        cellCount = (int)cellsProp.AsUInt32();
                }

                if (offset + cellCount * 4 > data.Length)
                    throw new InvalidFormatException($"Property '{property.Name}' has incomplete specifier at offset {offset}");

                var args = new uint[cellCount];
                for (int i = 0; i < cellCount; i++)
                {
                    args[i] = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                    offset += 4;
                }

                result.Add(new PhandleSpecifier(phandle, args));
            }

            return result;
        }

        /// <summary>
        /// Parses the "status" property of a device tree node.
        /// Returns the normalized status value: "okay", "disabled", "reserved", or "fail" / "fail-sss".
        /// <para>解析设备树节点的"status"属性。返回规范化的状态值："okay"、"disabled"、"reserved"或"fail"/"fail-sss"。</para>
        /// </summary>
        /// <param name="node">The node to read the status from.<para>要读取状态的节点。</para></param>
        /// <returns>The status string, or "okay" if no status property exists (per DT spec default).<para>状态字符串，如果不存在status属性则返回"okay"（根据DT规范默认值）。</para></returns>
        public static string ParseStatus(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));

            var prop = node.Property("status");
            if (prop == null || prop.Length == 0)
                return "okay";

            var status = prop.AsString().Trim();
            if (string.IsNullOrEmpty(status))
                return "okay";

            return status;
        }

        /// <summary>
        /// Determines whether the device tree node is enabled (status is "okay" or absent).
        /// Per the Device Tree Specification, a node without a status property is considered enabled.
        /// <para>确定设备树节点是否已启用（状态为"okay"或不存在）。
        /// 根据设备树规范，没有status属性的节点被视为已启用。</para>
        /// </summary>
        /// <param name="node">The node to check.<para>要检查的节点。</para></param>
        /// <returns>true if the node is enabled; otherwise, false.<para>如果节点已启用则返回true，否则返回false。</para></returns>
        public static bool IsEnabled(this DeviceTreeNode node)
        {
            var status = ParseStatus(node);
            return string.Equals(status, "okay", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(status, "ok", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Parses the "compatible" property into a list of compatible strings.
        /// The compatible strings are ordered from most specific to most general.
        /// <para>将"compatible"属性解析为兼容字符串列表。
        /// 兼容字符串从最具体到最一般排序。</para>
        /// </summary>
        /// <param name="node">The node to read the compatible property from.<para>要读取compatible属性的节点。</para></param>
        /// <returns>A list of compatible strings, ordered from most specific to most general.<para>兼容字符串列表，从最具体到最一般排序。</para></returns>
        public static List<string> ParseCompatible(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));

            var prop = node.Property("compatible");
            if (prop == null)
                return new List<string>();

            return prop.AsStringList().ToList();
        }

        /// <summary>
        /// Determines whether the node is compatible with the specified compatible string.
        /// <para>确定节点是否与指定的兼容字符串兼容。</para>
        /// </summary>
        /// <param name="node">The node to check.<para>要检查的节点。</para></param>
        /// <param name="compatible">The compatible string to search for.<para>要搜索的兼容字符串。</para></param>
        /// <returns>true if the node's compatible property contains the specified string; otherwise, false.<para>如果节点的compatible属性包含指定字符串则返回true，否则返回false。</para></returns>
        public static bool IsCompatibleWith(this DeviceTreeNode node, string compatible)
        {
            if (compatible == null) throw new ArgumentNullException(nameof(compatible));
            return ParseCompatible(node).Contains(compatible, StringComparer.Ordinal);
        }

        /// <summary>
        /// Parses the "reg-names" property into a list of region names.
        /// <para>将"reg-names"属性解析为区域名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of region names, or an empty list if the property does not exist.<para>区域名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParseRegNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("reg-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Parses the "clock-names" property into a list of clock names.
        /// <para>将"clock-names"属性解析为时钟名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of clock names, or an empty list if the property does not exist.<para>时钟名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParseClockNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("clock-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Parses the "interrupt-names" property into a list of interrupt names.
        /// <para>将"interrupt-names"属性解析为中断名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of interrupt names, or an empty list if the property does not exist.<para>中断名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParseInterruptNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("interrupt-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Parses the "dma-names" property into a list of DMA channel names.
        /// <para>将"dma-names"属性解析为DMA通道名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of DMA channel names, or an empty list if the property does not exist.<para>DMA通道名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParseDmaNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("dma-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Parses the "phy-names" property into a list of PHY names.
        /// <para>将"phy-names"属性解析为PHY名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of PHY names, or an empty list if the property does not exist.<para>PHY名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParsePhyNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("phy-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Parses the "reset-names" property into a list of reset names.
        /// <para>将"reset-names"属性解析为复位名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of reset names, or an empty list if the property does not exist.<para>复位名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParseResetNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("reset-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Parses the "power-domain-names" property into a list of power domain names.
        /// <para>将"power-domain-names"属性解析为电源域名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of power domain names, or an empty list if the property does not exist.<para>电源域名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParsePowerDomainNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("power-domain-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Parses the "iommu-names" property into a list of IOMMU names.
        /// <para>将"iommu-names"属性解析为IOMMU名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of IOMMU names, or an empty list if the property does not exist.<para>IOMMU名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParseIommuNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("iommu-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Parses the "mbox-names" property into a list of mailbox names.
        /// <para>将"mbox-names"属性解析为邮箱名称列表。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>A list of mailbox names, or an empty list if the property does not exist.<para>邮箱名称列表，如果属性不存在则为空列表。</para></returns>
        public static List<string> ParseMboxNames(this DeviceTreeNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var prop = node.Property("mbox-names");
            return prop != null ? prop.AsStringList().ToList() : new List<string>();
        }

        /// <summary>
        /// Gets the #gpio-cells value from the specified node, defaulting to 2.
        /// <para>从指定节点获取#gpio-cells值，默认为2。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of GPIO cells.<para>GPIO单元格数。</para></returns>
        public static int GetGpioCells(DeviceTreeNode? node)
        {
            if (node == null) return 2;
            var prop = node.Property("#gpio-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 2;
        }

        /// <summary>
        /// Gets the #dma-cells value from the specified node, defaulting to 1.
        /// <para>从指定节点获取#dma-cells值，默认为1。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of DMA cells.<para>DMA单元格数。</para></returns>
        public static int GetDmaCells(DeviceTreeNode? node)
        {
            if (node == null) return 1;
            var prop = node.Property("#dma-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 1;
        }

        /// <summary>
        /// Gets the #clock-cells value from the specified node, defaulting to 0.
        /// <para>从指定节点获取#clock-cells值，默认为0。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of clock cells.<para>时钟单元格数。</para></returns>
        public static int GetClockCells(DeviceTreeNode? node)
        {
            if (node == null) return 0;
            var prop = node.Property("#clock-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 0;
        }

        /// <summary>
        /// Gets the #power-domain-cells value from the specified node, defaulting to 1.
        /// <para>从指定节点获取#power-domain-cells值，默认为1。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of power domain cells.<para>电源域单元格数。</para></returns>
        public static int GetPowerDomainCells(DeviceTreeNode? node)
        {
            if (node == null) return 1;
            var prop = node.Property("#power-domain-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 1;
        }

        /// <summary>
        /// Gets the #iommu-cells value from the specified node, defaulting to 0.
        /// <para>从指定节点获取#iommu-cells值，默认为0。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of IOMMU cells.<para>IOMMU单元格数。</para></returns>
        public static int GetIommuCells(DeviceTreeNode? node)
        {
            if (node == null) return 0;
            var prop = node.Property("#iommu-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 0;
        }

        /// <summary>
        /// Gets the #phy-cells value from the specified node, defaulting to 0.
        /// <para>从指定节点获取#phy-cells值，默认为0。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of PHY cells.<para>PHY单元格数。</para></returns>
        public static int GetPhyCells(DeviceTreeNode? node)
        {
            if (node == null) return 0;
            var prop = node.Property("#phy-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 0;
        }

        /// <summary>
        /// Gets the #reset-cells value from the specified node, defaulting to 0.
        /// <para>从指定节点获取#reset-cells值，默认为0。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of reset cells.<para>复位单元格数。</para></returns>
        public static int GetResetCells(DeviceTreeNode? node)
        {
            if (node == null) return 0;
            var prop = node.Property("#reset-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 0;
        }

        /// <summary>
        /// Gets the #mbox-cells value from the specified node, defaulting to 0.
        /// <para>从指定节点获取#mbox-cells值，默认为0。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of mailbox cells.<para>邮箱单元格数。</para></returns>
        public static int GetMboxCells(DeviceTreeNode? node)
        {
            if (node == null) return 0;
            var prop = node.Property("#mbox-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 0;
        }

        /// <summary>
        /// Gets the #thermal-sensor-cells value from the specified node, defaulting to 1.
        /// <para>从指定节点获取#thermal-sensor-cells值，默认为1。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of thermal sensor cells.<para>热传感器单元格数。</para></returns>
        public static int GetThermalSensorCells(DeviceTreeNode? node)
        {
            if (node == null) return 1;
            var prop = node.Property("#thermal-sensor-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 1;
        }

        /// <summary>
        /// Gets the #sound-dai-cells value from the specified node, defaulting to 0.
        /// <para>从指定节点获取#sound-dai-cells值，默认为0。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of sound DAI cells.<para>声音DAI单元格数。</para></returns>
        public static int GetSoundDaiCells(DeviceTreeNode? node)
        {
            if (node == null) return 0;
            var prop = node.Property("#sound-dai-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 0;
        }

        /// <summary>
        /// Gets the #io-channel-cells value from the specified node, defaulting to 1.
        /// <para>从指定节点获取#io-channel-cells值，默认为1。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of I/O channel cells.<para>I/O通道单元格数。</para></returns>
        public static int GetIoChannelCells(DeviceTreeNode? node)
        {
            if (node == null) return 1;
            var prop = node.Property("#io-channel-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 1;
        }

        /// <summary>
        /// Gets the #pwm-cells value from the specified node, defaulting to 2.
        /// <para>从指定节点获取#pwm-cells值，默认为2。</para>
        /// </summary>
        /// <param name="node">The node to read from.<para>要读取的节点。</para></param>
        /// <returns>The number of PWM cells.<para>PWM单元格数。</para></returns>
        public static int GetPwmCells(DeviceTreeNode? node)
        {
            if (node == null) return 2;
            var prop = node.Property("#pwm-cells");
            if (prop != null && prop.Length >= 4)
                return (int)prop.AsUInt32();
            return 2;
        }

        /// <summary>
        /// Translates a child bus address to a parent bus address using the node's ranges property.
        /// <para>使用节点的ranges属性将子总线地址转换为父总线地址。</para>
        /// </summary>
        /// <param name="node">The node with the ranges property.<para>具有ranges属性的节点。</para></param>
        /// <param name="childAddress">The child bus address to translate.<para>要转换的子总线地址。</para></param>
        /// <returns>The translated parent bus address, or null if no matching range was found.<para>转换后的父总线地址，如果未找到匹配的范围则返回null。</para></returns>
        public static ulong? TranslateAddress(this DeviceTreeNode node, ulong childAddress)
        {
            var ranges = node.ParseRanges();
            foreach (var range in ranges)
            {
                if (childAddress >= range.ChildAddress &&
                    childAddress < range.ChildAddress + range.Size)
                {
                    return range.ParentAddress + (childAddress - range.ChildAddress);
                }
            }

            if (node.Property("ranges")?.Length == 0)
                return childAddress;

            return null;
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
