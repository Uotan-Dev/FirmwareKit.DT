using System.Text;

namespace FirmwareKit.DT.Models;

/// <summary>
/// Represents a property within a Device Tree node, containing a name and a binary value.
/// <para>表示设备树节点中的属性，包含名称和二进制值。</para>
/// </summary>
public sealed class DeviceTreeProperty : IEquatable<DeviceTreeProperty>
{
    private byte[] _value;
    private readonly List<string> _labels = new();

    /// <summary>
    /// Gets the property name.
    /// <para>获取属性名称。</para>
    /// </summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the raw binary value of the property.
    /// <para>获取属性的原始二进制值。</para>
    /// </summary>
    public ReadOnlySpan<byte> Value => _value;

    /// <summary>
    /// Gets the length of the property value in bytes.
    /// <para>获取属性值的字节长度。</para>
    /// </summary>
    public int Length => _value.Length;

    /// <summary>
    /// Gets or sets a value indicating whether this property is marked as NOP in the DTB binary format.
    /// When set to true, the property will be written as an FDT_NOP token instead of FDT_PROP.
    /// This is equivalent to libfdt's fdt_nop_property() function.
    /// <para>获取或设置一个值，指示此属性在DTB二进制格式中是否被标记为NOP。设置为true时，
    /// 属性将被写为FDT_NOP令牌而不是FDT_PROP。这等效于libfdt的fdt_nop_property()函数。</para>
    /// </summary>
    public bool IsNop { get; set; }

    /// <summary>
    /// Gets a value indicating whether the property has no value (zero-length).
    /// <para>获取一个值，指示属性是否没有值（零长度）。</para>
    /// </summary>
    public bool IsEmpty => _value.Length == 0;

    /// <summary>
    /// Gets or sets the comment text that precedes this property in DTS source.
    /// <para>获取或设置在DTS源中位于此属性之前的注释文本。</para>
    /// </summary>
    public string? PrecedingComment { get; set; }

    /// <summary>
    /// Gets the list of labels attached to this property.
    /// Labels are defined in DTS with the syntax "label: property = value;".
    /// <para>获取附加到此属性的标签列表。标签在DTS中使用"label: property = value;"语法定义。</para>
    /// </summary>
    public IReadOnlyList<string> Labels => _labels;

    /// <summary>
    /// Adds a label to this property.
    /// <para>向此属性添加标签。</para>
    /// </summary>
    /// <param name="label">The label to add.<para>要添加的标签。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is null.</exception>
    public void AddLabel(string label)
    {
        if (label == null) throw new ArgumentNullException(nameof(label));
        if (!_labels.Contains(label))
            _labels.Add(label);
    }

    /// <summary>
    /// Removes a label from this property.
    /// <para>从此属性移除标签。</para>
    /// </summary>
    /// <param name="label">The label to remove.<para>要移除的标签。</para></param>
    /// <returns>true if the label was removed; false if it was not found.<para>如果标签被移除则返回true，否则返回false。</para></returns>
    public bool RemoveLabel(string label)
    {
        return _labels.Remove(label);
    }

    /// <summary>
    /// Determines whether this property has the specified label.
    /// <para>确定此属性是否具有指定的标签。</para>
    /// </summary>
    /// <param name="label">The label to check.<para>要检查的标签。</para></param>
    /// <returns>true if the property has the label; otherwise, false.<para>如果属性具有该标签则返回true，否则返回false。</para></returns>
    public bool HasLabel(string label)
    {
        return _labels.Contains(label);
    }

    /// <summary>
    /// Initializes a new empty instance of the <see cref="DeviceTreeProperty"/> class.
    /// <para>初始化<see cref="DeviceTreeProperty"/>类的新空实例。</para>
    /// </summary>
    public DeviceTreeProperty()
    {
        _value = Array.Empty<byte>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DeviceTreeProperty"/> class with the specified name and value.
    /// <para>使用指定的名称和值初始化<see cref="DeviceTreeProperty"/>类的新实例。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="value">The raw binary value.<para>原始二进制值。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="value"/> is null.</exception>
    public DeviceTreeProperty(string name, byte[] value)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        if (name.Length == 0)
            throw new ArgumentException("Property name cannot be empty", nameof(name));
        _value = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DeviceTreeProperty"/> class with a slice of the specified value.
    /// </summary>
    /// <param name="name">The property name.</param>
    /// <param name="value">The source byte array.</param>
    /// <param name="offset">The zero-based offset in <paramref name="value"/> at which to begin copying.</param>
    /// <param name="count">The number of bytes to copy.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="value"/> is null.</exception>
    public DeviceTreeProperty(string name, byte[] value, int offset, int count)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        if (name.Length == 0)
            throw new ArgumentException("Property name cannot be empty", nameof(name));
        _value = new byte[count];
        Array.Copy(value ?? throw new ArgumentNullException(nameof(value)), offset, _value, 0, count);
    }

    /// <summary>
    /// Creates a property with a null-terminated UTF-8 string value.
    /// <para>创建具有以null结尾的UTF-8字符串值的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="value">The string value.<para>字符串值。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with the string value.<para>具有字符串值的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateString(string name, string value)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));

        var bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
        var withNull = new byte[bytes.Length + 1];
        Array.Copy(bytes, withNull, bytes.Length);
        return new DeviceTreeProperty(name, withNull);
    }

    /// <summary>
    /// Creates a property with a null-separated list of UTF-8 strings.
    /// <para>创建具有以null分隔的UTF-8字符串列表的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="values">The string values.<para>字符串值。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with the string list value.<para>具有字符串列表值的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateStringList(string name, params string[] values)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (values is null)
            throw new ArgumentNullException(nameof(values));

        var parts = values.Select(v =>
        {
            var bytes = Encoding.UTF8.GetBytes(v ?? string.Empty);
            var withNull = new byte[bytes.Length + 1];
            Array.Copy(bytes, withNull, bytes.Length);
            return withNull;
        }).ToArray();

        var totalLength = parts.Sum(p => p.Length);
        var result = new byte[totalLength];
        var offset = 0;
        foreach (var part in parts)
        {
            Array.Copy(part, 0, result, offset, part.Length);
            offset += part.Length;
        }

        return new DeviceTreeProperty(name, result);
    }

    /// <summary>
    /// Creates a property with big-endian 32-bit unsigned integer cells.
    /// <para>创建具有大端32位无符号整数单元格的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="cells">The cell values.<para>单元格值。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with the cell values.<para>具有单元格值的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateCells(string name, params uint[] cells)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (cells is null)
            throw new ArgumentNullException(nameof(cells));

        var bytes = new byte[cells.Length * 4];
        for (int i = 0; i < cells.Length; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(i * 4), cells[i]);
        }
        return new DeviceTreeProperty(name, bytes);
    }

    /// <summary>
    /// Creates a property with a big-endian 64-bit unsigned integer value.
    /// <para>创建具有大端64位无符号整数值的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="value">The 64-bit value.<para>64位值。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with the 64-bit value.<para>具有64位值的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateU64(string name, ulong value)
    {
        var bytes = new byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
        return new DeviceTreeProperty(name, bytes);
    }

    /// <summary>
    /// Creates a boolean property with no value (empty).
    /// <para>创建无值（空）的布尔属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with an empty value.<para>具有空值的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateEmpty(string name)
    {
        return new DeviceTreeProperty(name, Array.Empty<byte>());
    }

    /// <summary>
    /// Creates a property with raw byte data.
    /// <para>创建具有原始字节数据的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="data">The byte data (will be cloned).<para>字节数据（将被克隆）。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with the byte data.<para>具有字节数据的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateBytes(string name, byte[] data)
    {
        if (name is null)
            throw new ArgumentNullException(nameof(name));
        if (data is null)
            throw new ArgumentNullException(nameof(data));

        return new DeviceTreeProperty(name, (byte[])data.Clone());
    }

    /// <summary>
    /// Interprets the value as a null-terminated UTF-8 string.
    /// <para>将值解释为以null结尾的UTF-8字符串。</para>
    /// </summary>
    /// <returns>The string value, or <see cref="string.Empty"/> if the value is empty.<para>字符串值，如果值为空则返回<see cref="string.Empty"/>。</para></returns>
    public string AsString()
    {
        if (_value.Length == 0)
            return string.Empty;

        int nullIndex = Array.IndexOf(_value, (byte)0);
        var length = nullIndex >= 0 ? nullIndex : _value.Length;
        return Encoding.UTF8.GetString(_value, 0, length);
    }

    /// <summary>
    /// Interprets the value as a null-separated list of UTF-8 strings.
    /// <para>将值解释为以null分隔的UTF-8字符串列表。</para>
    /// </summary>
    /// <returns>An enumerable of strings.<para>字符串的枚举。</para></returns>
    public IEnumerable<string> AsStringList()
    {
        int start = 0;
        while (start < _value.Length)
        {
            int nullIndex = -1;
            for (int i = start; i < _value.Length; i++)
            {
                if (_value[i] == 0)
                {
                    nullIndex = i;
                    break;
                }
            }

            if (nullIndex < 0)
            {
                if (start < _value.Length)
                    yield return Encoding.UTF8.GetString(_value, start, _value.Length - start);
                break;
            }

            if (nullIndex > start)
                yield return Encoding.UTF8.GetString(_value, start, nullIndex - start);

            start = nullIndex + 1;
        }
    }

    /// <summary>
    /// Determines whether the string list contains the specified value.
    /// <para>确定字符串列表是否包含指定的值。</para>
    /// </summary>
    /// <param name="value">The value to search for.<para>要搜索的值。</para></param>
    /// <returns>true if the string list contains the value; otherwise, false.<para>如果字符串列表包含该值则返回true，否则返回false。</para></returns>
    public bool ContainsInStringList(string value)
    {
        return AsStringList().Contains(value, StringComparer.Ordinal);
    }

    /// <summary>
    /// Adds a string value to the string list property.
    /// <para>向字符串列表属性添加字符串值。</para>
    /// </summary>
    /// <param name="value">The string value to add.<para>要添加的字符串值。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
    public void AddToStringList(string value)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));
        var existing = AsStringList().ToList();
        existing.Add(value);
        SetValue(BuildStringListBytes(existing));
    }

    /// <summary>
    /// Removes the first occurrence of a string value from the string list property.
    /// <para>从字符串列表属性中移除字符串值的第一个匹配项。</para>
    /// </summary>
    /// <param name="value">The string value to remove.<para>要移除的字符串值。</para></param>
    /// <returns>true if the value was removed; false if it was not found.<para>如果值被移除则返回true，否则返回false。</para></returns>
    public bool RemoveFromStringList(string value)
    {
        var existing = AsStringList().ToList();
        var removed = existing.Remove(value);
        if (removed)
            SetValue(BuildStringListBytes(existing));
        return removed;
    }

    /// <summary>
    /// Finds the index of the specified value in the string list.
    /// <para>在字符串列表中查找指定值的索引。</para>
    /// </summary>
    /// <param name="value">The value to find.<para>要查找的值。</para></param>
    /// <returns>The zero-based index of the value, or -1 if not found.<para>值的从零开始的索引，如果未找到则为-1。</para></returns>
    public int IndexInStringList(string value)
    {
        var list = AsStringList().ToList();
        return list.IndexOf(value);
    }

    private static byte[] BuildStringListBytes(List<string> values)
    {
        var parts = values.Select(v =>
        {
            var bytes = Encoding.UTF8.GetBytes(v);
            var withNull = new byte[bytes.Length + 1];
            Array.Copy(bytes, withNull, bytes.Length);
            return withNull;
        }).ToArray();

        var totalLength = parts.Sum(p => p.Length);
        var result = new byte[totalLength];
        var offset = 0;
        foreach (var part in parts)
        {
            Array.Copy(part, 0, result, offset, part.Length);
            offset += part.Length;
        }
        return result;
    }

    /// <summary>
    /// Interprets the value as a big-endian 32-bit unsigned integer.
    /// <para>将值解释为大端32位无符号整数。</para>
    /// </summary>
    /// <returns>The 32-bit value.<para>32位值。</para></returns>
    /// <exception cref="InvalidFormatException">The value is less than 4 bytes.</exception>
    public uint AsUInt32()
    {
        if (_value.Length < 4)
            throw new InvalidFormatException($"Property '{Name}' is too short to read as uint32 ({_value.Length} bytes)");
        return BinaryPrimitives.ReadUInt32BigEndian(_value);
    }

    /// <summary>
    /// Interprets the value as a big-endian 64-bit unsigned integer.
    /// <para>将值解释为大端64位无符号整数。</para>
    /// </summary>
    /// <returns>The 64-bit value.<para>64位值。</para></returns>
    /// <exception cref="InvalidFormatException">The value is less than 8 bytes.</exception>
    public ulong AsUInt64()
    {
        if (_value.Length < 8)
            throw new InvalidFormatException($"Property '{Name}' is too short to read as uint64 ({_value.Length} bytes)");
        return BinaryPrimitives.ReadUInt64BigEndian(_value);
    }

    /// <summary>
    /// Interprets the value as a list of big-endian 32-bit unsigned integer cells.
    /// <para>将值解释为大端32位无符号整数单元格列表。</para>
    /// </summary>
    /// <returns>An array of 32-bit cell values.<para>32位单元格值的数组。</para></returns>
    /// <exception cref="InvalidFormatException">The value length is not a multiple of 4 bytes.</exception>
    public uint[] AsCellList()
    {
        if (_value.Length % 4 != 0)
            throw new InvalidFormatException($"Property '{Name}' length ({_value.Length}) is not a multiple of 4 bytes");

        var cells = new uint[_value.Length / 4];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = BinaryPrimitives.ReadUInt32BigEndian(_value.AsSpan(i * 4));
        }
        return cells;
    }

    /// <summary>
    /// Returns a clone of the raw binary value.
    /// <para>返回原始二进制值的克隆。</para>
    /// </summary>
    /// <returns>A copy of the value bytes.<para>值字节的副本。</para></returns>
    public byte[] AsBytes()
    {
        return (byte[])_value.Clone();
    }

    /// <summary>
    /// Sets the raw binary value.
    /// <para>设置原始二进制值。</para>
    /// </summary>
    /// <param name="value">The new value.<para>新值。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
    public void SetValue(byte[] value)
    {
        _value = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Appends raw binary data to the property value.
    /// <para>将原始二进制数据追加到属性值。</para>
    /// Similar to libfdt's fdt_appendprop() function.
    /// </summary>
    /// <param name="data">The data to append.<para>要追加的数据。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="data"/> is null.</exception>
    public void AppendValue(byte[] data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        if (data.Length == 0)
            return;

        var newValue = new byte[_value.Length + data.Length];
        Array.Copy(_value, 0, newValue, 0, _value.Length);
        Array.Copy(data, 0, newValue, _value.Length, data.Length);
        _value = newValue;
    }

    /// <summary>
    /// Appends a 32-bit unsigned integer cell to the property value.
    /// <para>将32位无符号整数单元格追加到属性值。</para>
    /// </summary>
    /// <param name="cell">The cell value to append.<para>要追加的单元格值。</para></param>
    public void AppendUInt32(uint cell)
    {
        var cellBytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(cellBytes, cell);
        AppendValue(cellBytes);
    }

    /// <summary>
    /// Appends a 64-bit unsigned integer value to the property value.
    /// <para>将64位无符号整数值追加到属性值。</para>
    /// </summary>
    /// <param name="value">The value to append.<para>要追加的值。</para></param>
    public void AppendUInt64(ulong value)
    {
        var valueBytes = new byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(valueBytes, value);
        AppendValue(valueBytes);
    }

    /// <summary>
    /// Appends a null-terminated string to the property value.
    /// <para>将以null结尾的字符串追加到属性值。</para>
    /// </summary>
    /// <param name="s">The string to append.<para>要追加的字符串。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is null.</exception>
    public void AppendString(string s)
    {
        if (s == null)
            throw new ArgumentNullException(nameof(s));

        var bytes = Encoding.UTF8.GetBytes(s);
        var withNull = new byte[bytes.Length + 1];
        Array.Copy(bytes, withNull, bytes.Length);
        AppendValue(withNull);
    }

    /// <summary>
    /// Sets the value to a null-terminated UTF-8 string.
    /// <para>将值设置为以null结尾的UTF-8字符串。</para>
    /// </summary>
    /// <param name="value">The string value.<para>字符串值。</para></param>
    public void SetString(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
        _value = new byte[bytes.Length + 1];
        Array.Copy(bytes, _value, bytes.Length);
    }

    /// <summary>
    /// Sets the value to big-endian 32-bit unsigned integer cells.
    /// <para>将值设置为大端32位无符号整数单元格。</para>
    /// </summary>
    /// <param name="cells">The cell values.<para>单元格值。</para></param>
    /// <exception cref="ArgumentNullException"><paramref name="cells"/> is null.<para><paramref name="cells"/>为null。</para></exception>
    public void SetCells(params uint[] cells)
    {
        if (cells is null)
            throw new ArgumentNullException(nameof(cells));

        _value = new byte[cells.Length * 4];
        for (int i = 0; i < cells.Length; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(_value.AsSpan(i * 4), cells[i]);
        }
    }

    /// <summary>
    /// Interprets the value as a boolean property.
    /// In Device Tree, a boolean property is represented by the presence (true) or absence (false) of the property.
    /// A property with no value bytes (empty) is considered true (the property exists).
    /// A property with value bytes is also considered true.
    /// This method always returns true because it is called on an existing property instance.
    /// To check if a boolean property is effectively false, check for its absence using
    /// <see cref="DeviceTreeNode.HasProperty(string)"/> or <see cref="DeviceTreeNode.Property(string)"/> returning null.
    /// <para>将值解释为布尔属性。在设备树中，布尔属性通过属性的存在（true）或不存在（false）来表示。
    /// 没有值字节（空）的属性被视为true（属性存在）。具有值字节的属性也被视为true。
    /// 此方法始终返回true，因为它在现有属性实例上调用。
    /// 要检查布尔属性是否实际为false，请使用<see cref="DeviceTreeNode.HasProperty(string)"/>
    /// 或<see cref="DeviceTreeNode.Property(string)"/>返回null来检查其不存在。</para>
    /// </summary>
    /// <returns>Always returns true since this method is called on an existing property.<para>
    /// 始终返回true，因为此方法在现有属性上调用。</para></returns>
    /// <example>
    /// <code>
    /// // Correct way to check boolean properties:
    /// if (node.HasProperty("my-bool-flag"))
    /// {
    ///     // Property exists → boolean is true
    /// }
    /// else
    /// {
    ///     // Property absent → boolean is false
    /// }
    /// </code>
    /// </example>
    public bool AsBool()
    {
        return true;
    }

    /// <summary>
    /// Interprets the value as a single byte.
    /// <para>将值解释为单个字节。</para>
    /// </summary>
    /// <returns>The byte value.<para>字节值。</para></returns>
    /// <exception cref="InvalidFormatException">The value is empty.<para>值为空。</para></exception>
    public byte AsByte()
    {
        if (_value.Length < 1)
            throw new InvalidFormatException($"Property '{Name}' is too short to read as byte ({_value.Length} bytes)");
        return _value[0];
    }

    /// <summary>
    /// Interprets the value as a big-endian 16-bit unsigned integer.
    /// <para>将值解释为大端16位无符号整数。</para>
    /// </summary>
    /// <returns>The 16-bit value.<para>16位值。</para></returns>
    /// <exception cref="InvalidFormatException">The value is less than 2 bytes.<para>值少于2个字节。</para></exception>
    public ushort AsUInt16()
    {
        if (_value.Length < 2)
            throw new InvalidFormatException($"Property '{Name}' is too short to read as uint16 ({_value.Length} bytes)");
        return (ushort)((_value[0] << 8) | _value[1]);
    }

    /// <summary>
    /// Interprets the value as a reg property, parsing address and size pairs based on
    /// the specified #address-cells and #size-cells values.
    /// <para>将值解释为reg属性，根据指定的#address-cells和#size-cells值解析地址和大小对。</para>
    /// </summary>
    /// <param name="addressCells">The #address-cells value of the parent node.<para>父节点的#address-cells值。</para></param>
    /// <param name="sizeCells">The #size-cells value of the parent node.<para>父节点的#size-cells值。</para></param>
    /// <returns>An array of address-size pairs.<para>地址-大小对的数组。</para></returns>
    /// <exception cref="InvalidFormatException">The value length is inconsistent with the specified cell counts.<para>
    /// 值长度与指定的单元格计数不一致。</para></exception>
    public (ulong Address, ulong Size)[] AsReg(uint addressCells, uint sizeCells)
    {
        if (addressCells == 0 && sizeCells == 0)
            return Array.Empty<(ulong, ulong)>();

        var entrySize = (int)((addressCells + sizeCells) * 4);
        if (_value.Length % entrySize != 0)
            throw new InvalidFormatException($"Property '{Name}' length ({_value.Length}) is not a multiple of entry size ({entrySize} = {addressCells}+{sizeCells} cells)");

        var count = _value.Length / entrySize;
        var result = new (ulong Address, ulong Size)[count];

        for (int i = 0; i < count; i++)
        {
            var offset = i * entrySize;
            result[i].Address = ReadCells(offset, addressCells);
            result[i].Size = ReadCells(offset + (int)(addressCells * 4), sizeCells);
        }

        return result;
    }

    /// <summary>
    /// Interprets the value as a ranges property, parsing child-address/parent-address/length triplets
    /// based on the specified cell counts.
    /// <para>将值解释为ranges属性，根据指定的单元格计数解析子地址/父地址/长度三元组。</para>
    /// </summary>
    /// <param name="childAddressCells">The #address-cells of the child bus.<para>子总线的#address-cells。</para></param>
    /// <param name="parentAddressCells">The #address-cells of the parent bus.<para>父总线的#address-cells。</para></param>
    /// <param name="sizeCells">The #size-cells value.<para>#size-cells值。</para></param>
    /// <returns>An array of range triplets.<para>范围三元组的数组。</para></returns>
    /// <exception cref="InvalidFormatException">The value length is inconsistent with the specified cell counts.<para>
    /// 值长度与指定的单元格计数不一致。</para></exception>
    public (ulong ChildAddress, ulong ParentAddress, ulong Length)[] AsRanges(
        uint childAddressCells, uint parentAddressCells, uint sizeCells)
    {
        var entrySize = (int)((childAddressCells + parentAddressCells + sizeCells) * 4);
        if (entrySize == 0)
            return Array.Empty<(ulong, ulong, ulong)>();

        if (_value.Length % entrySize != 0)
            throw new InvalidFormatException($"Property '{Name}' length ({_value.Length}) is not a multiple of range entry size ({entrySize})");

        var count = _value.Length / entrySize;
        var result = new (ulong ChildAddress, ulong ParentAddress, ulong Length)[count];

        for (int i = 0; i < count; i++)
        {
            var offset = i * entrySize;
            result[i].ChildAddress = ReadCells(offset, childAddressCells);
            result[i].ParentAddress = ReadCells(offset + (int)(childAddressCells * 4), parentAddressCells);
            result[i].Length = ReadCells(offset + (int)((childAddressCells + parentAddressCells) * 4), sizeCells);
        }

        return result;
    }

    /// <summary>
    /// Reads a multi-cell value from the property data at the specified offset.
    /// Supports 1-cell (32-bit) through 8-cell (256-bit) values.
    /// <para>从属性数据中的指定偏移量读取多单元格值。支持1单元格（32位）到8单元格（256位）值。</para>
    /// </summary>
    /// <param name="offset">The byte offset to start reading.<para>开始读取的字节偏移量。</para></param>
    /// <param name="cells">The number of cells (each 32 bits).<para>单元格数（每个32位）。</para></param>
    /// <returns>The value as a 64-bit unsigned integer.<para>作为64位无符号整数的值。</para></returns>
    /// <exception cref="InvalidFormatException">The cells count is 0 or exceeds 8, or the data is too short.<para>
    /// 单元格计数为0或超过8，或数据太短。</para></exception>
    public ulong ReadCells(int offset, uint cells)
    {
        if (cells == 0)
            return 0;

        if (cells > 8)
            throw new InvalidFormatException($"Property '{Name}' supports at most 8 cells for address/size values, got {cells}");

        if (offset + (int)(cells * 4) > _value.Length)
            throw new InvalidFormatException($"Property '{Name}' is too short to read {cells} cells at offset {offset}");

        if (cells == 1)
            return BinaryPrimitives.ReadUInt32BigEndian(_value.AsSpan(offset));
        if (cells == 2)
            return BinaryPrimitives.ReadUInt64BigEndian(_value.AsSpan(offset));

        ulong value = 0;
        for (int i = 0; i < cells; i++)
        {
            value = (value << 32) | BinaryPrimitives.ReadUInt32BigEndian(_value.AsSpan(offset + i * 4));
        }
        return value;
    }

    /// <summary>
    /// Creates a property with a big-endian 16-bit unsigned integer value.
    /// <para>创建具有大端16位无符号整数值的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="value">The 16-bit value.<para>16位值。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with the 16-bit value.<para>具有16位值的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateUInt16(string name, ushort value)
    {
        var bytes = new byte[2];
        bytes[0] = (byte)(value >> 8);
        bytes[1] = (byte)(value & 0xFF);
        return new DeviceTreeProperty(name, bytes);
    }

    /// <summary>
    /// Creates a property with a single byte value.
    /// <para>创建具有单字节值的属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="value">The byte value.<para>字节值。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with the byte value.<para>具有字节值的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateByte(string name, byte value)
    {
        return new DeviceTreeProperty(name, new[] { value });
    }

    /// <summary>
    /// Creates a reg property from address-size pairs.
    /// <para>从地址-大小对创建reg属性。</para>
    /// </summary>
    /// <param name="name">The property name.<para>属性名称。</para></param>
    /// <param name="addressCells">The #address-cells value.<para>#address-cells值。</para></param>
    /// <param name="sizeCells">The #size-cells value.<para>#size-cells值。</para></param>
    /// <param name="entries">The address-size pairs.<para>地址-大小对。</para></param>
    /// <returns>A new <see cref="DeviceTreeProperty"/> with the reg value.<para>具有reg值的新<see cref="DeviceTreeProperty"/>。</para></returns>
    public static DeviceTreeProperty CreateReg(string name, uint addressCells, uint sizeCells, params (ulong Address, ulong Size)[] entries)
    {
        var entrySize = (int)((addressCells + sizeCells) * 4);
        var data = new byte[entries.Length * entrySize];

        for (int i = 0; i < entries.Length; i++)
        {
            var offset = i * entrySize;
            WriteCells(data, offset, addressCells, entries[i].Address);
            WriteCells(data, offset + (int)(addressCells * 4), sizeCells, entries[i].Size);
        }

        return new DeviceTreeProperty(name, data);
    }

    /// <summary>
    /// Writes a multi-cell value to the destination byte array at the specified offset.
    /// Supports 1-cell through 8-cell values.
    /// <para>将多单元格值写入目标字节数组的指定偏移量。支持1到8单元格值。</para>
    /// </summary>
    /// <param name="destination">The destination byte array.<para>目标字节数组。</para></param>
    /// <param name="offset">The byte offset to start writing.<para>开始写入的字节偏移量。</para></param>
    /// <param name="cells">The number of cells (1 to 8).<para>单元格数（1到8）。</para></param>
    /// <param name="value">The value to write.<para>要写入的值。</para></param>
    /// <exception cref="ArgumentException">The cells count is 0 or exceeds 8.<para>单元格计数为0或超过8。</para></exception>
    public static void WriteCells(byte[] destination, int offset, uint cells, ulong value)
    {
        if (cells == 0)
            return;

        if (cells > 8)
            throw new ArgumentException($"Support at most 8 cells for address/size values, got {cells}", nameof(cells));

        if (cells == 1)
        {
            BinaryPrimitives.WriteUInt32BigEndian(destination.AsSpan(offset), (uint)value);
            return;
        }

        if (cells == 2)
        {
            BinaryPrimitives.WriteUInt64BigEndian(destination.AsSpan(offset), value);
            return;
        }

        for (int i = (int)cells - 1; i >= 0; i--)
        {
            BinaryPrimitives.WriteUInt32BigEndian(destination.AsSpan(offset + i * 4), (uint)(value & 0xFFFFFFFF));
            value >>= 32;
        }
    }

    /// <summary>
    /// Determines whether this property equals another.
    /// <para>确定此属性是否等于另一个属性。</para>
    /// </summary>
    /// <param name="other">The other property to compare.<para>要比较的另一个属性。</para></param>
    /// <returns>true if the properties are equal; otherwise, false.<para>如果属性相等则返回true，否则返回false。</para></returns>
    public bool Equals(DeviceTreeProperty? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (Name != other.Name) return false;
        if (_value.Length != other._value.Length) return false;
        return _value.SequenceEqual(other._value);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as DeviceTreeProperty);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        int hash = 17;
        hash = hash * 31 + (Name?.GetHashCode() ?? 0);
        for (int i = 0; i < _value.Length && i < 32; i++)
            hash = hash * 31 + _value[i];
        return hash;
    }

    /// <summary>
    /// Returns a string representation of this property.
    /// <para>返回此属性的字符串表示形式。</para>
    /// </summary>
    /// <returns>A string containing the property name and a preview of its value.<para>包含属性名称及其值预览的字符串。</para></returns>
    public override string ToString()
    {
        if (_value.Length == 0)
            return $"{Name} (empty)";

        var preview = _value.Length <= 32 ? FormatValue() : $"[{_value.Length} bytes]";
        return $"{Name} = {preview}";
    }

    /// <summary>Formats the property value as a human-readable string.<para>将属性值格式化为人类可读的字符串。</para></summary>
    /// <returns>A formatted string representation of the value.<para>值的格式化字符串表示。</para></returns>
    public string FormatValue()
    {
        if (_value.Length == 0)
            return "(empty)";

        if (IsPrintableString())
        {
            var str = AsString();
            return $"\"{str}\"";
        }

        if (_value.Length % 4 == 0 && _value.Length <= 32)
        {
            var cells = AsCellList();
            return "<" + string.Join(" ", cells.Select(c => $"0x{c:X}")) + ">";
        }

        return "[" + string.Join(" ", _value.Take(16).Select(b => $"{b:X2}")) + "]";
    }

    private bool IsPrintableString()
    {
        if (_value.Length == 0)
            return false;

        if (_value[_value.Length - 1] != 0)
            return false;

        if (_value.Length == 1)
            return true;

        for (int i = 0; i < _value.Length - 1; i++)
        {
            byte b = _value[i];
            if (b == 0)
            {
                if (i + 1 < _value.Length - 1 && _value[i + 1] == 0)
                    return true;
                continue;
            }

            if (b < 0x20 || b > 0x7E)
                return false;
        }

        return true;
    }
}
