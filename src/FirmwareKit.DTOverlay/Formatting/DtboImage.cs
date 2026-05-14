using FirmwareKit.DT.Models;
using System.Text;
using BinaryPrimitives = System.Buffers.Binary.BinaryPrimitives;

namespace FirmwareKit.DTOverlay.Formatting
{
    /// <summary>
    /// Specifies the type of entry in a DTBO Image.
    /// <para>指定 DTBO 镜像中条目的类型。</para>
    /// </summary>
    public enum DtboImageEntryType : uint
    {
        /// <summary>
        /// A base device tree that overlays can be applied to.
        /// <para>可以应用叠加层的基础设备树。</para>
        /// </summary>
        BaseTree = 0,

        /// <summary>
        /// A device tree overlay to be applied to a base tree.
        /// <para>要应用于基础设备树的设备树叠加层。</para>
        /// </summary>
        Overlay = 1,

        /// <summary>
        /// A configuration entry that describes how overlays are applied.
        /// <para>描述叠加层如何应用的配置条目。</para>
        /// </summary>
        Config = 2
    }

    /// <summary>
    /// Represents a single entry in a DTBO Image, containing a Device Tree
    /// along with metadata such as name, description, and entry type.
    /// <para>表示 DTBO 镜像中的单个条目，包含设备树以及名称、描述和条目类型等元数据。</para>
    /// </summary>
    public sealed class DtboImageEntry
    {
        /// <summary>
        /// Gets or sets the name of this entry.
        /// <para>获取或设置此条目的名称。</para>
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the optional description of this entry.
        /// <para>获取或设置此条目的可选描述。</para>
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the Device Tree associated with this entry.
        /// <para>获取或设置与此条目关联的设备树。</para>
        /// </summary>
        public DeviceTree Tree { get; set; }

        /// <summary>
        /// Gets or sets the type of this entry.
        /// <para>获取或设置此条目的类型。</para>
        /// </summary>
        public DtboImageEntryType Type { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DtboImageEntry"/> class.
        /// <para>初始化 <see cref="DtboImageEntry"/> 类的新实例。</para>
        /// </summary>
        /// <param name="name">The name of the entry.<para>条目的名称。</para></param>
        /// <param name="tree">The Device Tree.<para>设备树。</para></param>
        /// <param name="type">The entry type.<para>条目类型。</para></param>
        /// <param name="description">The optional description.<para>可选描述。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para>当 <paramref name="name"/> 为 null 时抛出。</para></exception>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.<para>当 <paramref name="tree"/> 为 null 时抛出。</para></exception>
        public DtboImageEntry(string name, DeviceTree tree, DtboImageEntryType type, string? description = null)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Tree = tree ?? throw new ArgumentNullException(nameof(tree));
            Type = type;
            Description = description;
        }

        /// <summary>
        /// Returns a string representation of this entry.
        /// <para>返回此条目的字符串表示。</para>
        /// </summary>
        /// <returns>A string describing the entry.<para>描述条目的字符串。</para></returns>
        public override string ToString()
        {
            var desc = Description != null ? $" ({Description})" : "";
            return $"[{Type}] {Name}{desc}";
        }
    }

    /// <summary>
    /// Represents a multi-DTB overlay image that packages multiple Device Trees
    /// and overlays together, similar to the FIT (Flattened Image Tree) format
    /// used in U-Boot.
    /// <para>表示多 DTB 叠加层镜像，将多个设备树和叠加层打包在一起，
    /// 类似于 U-Boot 中使用的 FIT（扁平化镜像树）格式。</para>
    /// </summary>
    /// <remarks>
    /// The binary format uses magic number 0xD00DFEED and contains a header
    /// followed by entries, each with metadata and raw DTB data.
    /// <para>二进制格式使用魔数 0xD00DFEED，包含一个头部和多个条目，
    /// 每个条目包含元数据和原始 DTB 数据。</para>
    /// </remarks>
    public sealed class DtboImage
    {
        private const uint Magic = 0xD00DFEED;
        private const uint CurrentVersion = 1;
        private readonly List<DtboImageEntry> _entries = new();

        /// <summary>
        /// Gets or sets the optional description of this DTBO Image.
        /// <para>获取或设置此 DTBO 镜像的可选描述。</para>
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets the list of entries in this DTBO Image.
        /// <para>获取此 DTBO 镜像中的条目列表。</para>
        /// </summary>
        public List<DtboImageEntry> Entries => _entries;

        /// <summary>
        /// Gets the number of entries in this DTBO Image.
        /// <para>获取此 DTBO 镜像中的条目数量。</para>
        /// </summary>
        public int Count => _entries.Count;

        /// <summary>
        /// Initializes a new instance of the <see cref="DtboImage"/> class.
        /// <para>初始化 <see cref="DtboImage"/> 类的新实例。</para>
        /// </summary>
        public DtboImage() { }

        /// <summary>
        /// Adds a base tree entry to this DTBO Image.
        /// <para>向此 DTBO 镜像添加基础设备树条目。</para>
        /// </summary>
        /// <param name="name">The name of the base tree.<para>基础设备树的名称。</para></param>
        /// <param name="tree">The base Device Tree.<para>基础设备树。</para></param>
        /// <param name="description">The optional description.<para>可选描述。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para>当 <paramref name="name"/> 为 null 时抛出。</para></exception>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.<para>当 <paramref name="tree"/> 为 null 时抛出。</para></exception>
        public void AddBaseTree(string name, DeviceTree tree, string? description = null)
        {
            if (name is null) throw new ArgumentNullException(nameof(name));
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            _entries.Add(new DtboImageEntry(name, tree, DtboImageEntryType.BaseTree, description));
        }

        /// <summary>
        /// Adds an overlay entry to this DTBO Image.
        /// <para>向此 DTBO 镜像添加叠加层条目。</para>
        /// </summary>
        /// <param name="name">The name of the overlay.<para>叠加层的名称。</para></param>
        /// <param name="overlay">The overlay Device Tree.<para>叠加层设备树。</para></param>
        /// <param name="description">The optional description.<para>可选描述。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para>当 <paramref name="name"/> 为 null 时抛出。</para></exception>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.<para>当 <paramref name="overlay"/> 为 null 时抛出。</para></exception>
        public void AddOverlay(string name, DeviceTree overlay, string? description = null)
        {
            if (name is null) throw new ArgumentNullException(nameof(name));
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));
            _entries.Add(new DtboImageEntry(name, overlay, DtboImageEntryType.Overlay, description));
        }

        /// <summary>
        /// Adds a configuration entry to this DTBO Image.
        /// <para>向此 DTBO 镜像添加配置条目。</para>
        /// </summary>
        /// <param name="name">The name of the configuration.<para>配置的名称。</para></param>
        /// <param name="config">The configuration Device Tree.<para>配置设备树。</para></param>
        /// <param name="description">The optional description.<para>可选描述。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para>当 <paramref name="name"/> 为 null 时抛出。</para></exception>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> is null.<para>当 <paramref name="config"/> 为 null 时抛出。</para></exception>
        public void AddConfig(string name, DeviceTree config, string? description = null)
        {
            if (name is null) throw new ArgumentNullException(nameof(name));
            if (config is null) throw new ArgumentNullException(nameof(config));
            _entries.Add(new DtboImageEntry(name, config, DtboImageEntryType.Config, description));
        }

        /// <summary>
        /// Gets all base tree entries in this DTBO Image.
        /// <para>获取此 DTBO 镜像中的所有基础设备树条目。</para>
        /// </summary>
        /// <returns>A read-only list of base tree entries.<para>基础设备树条目的只读列表。</para></returns>
        public IReadOnlyList<DtboImageEntry> GetBaseTrees()
        {
            return _entries.FindAll(e => e.Type == DtboImageEntryType.BaseTree);
        }

        /// <summary>
        /// Gets all overlay entries in this DTBO Image.
        /// <para>获取此 DTBO 镜像中的所有叠加层条目。</para>
        /// </summary>
        /// <returns>A read-only list of overlay entries.<para>叠加层条目的只读列表。</para></returns>
        public IReadOnlyList<DtboImageEntry> GetOverlays()
        {
            return _entries.FindAll(e => e.Type == DtboImageEntryType.Overlay);
        }

        /// <summary>
        /// Gets all configuration entries in this DTBO Image.
        /// <para>获取此 DTBO 镜像中的所有配置条目。</para>
        /// </summary>
        /// <returns>A read-only list of configuration entries.<para>配置条目的只读列表。</para></returns>
        public IReadOnlyList<DtboImageEntry> GetConfigs()
        {
            return _entries.FindAll(e => e.Type == DtboImageEntryType.Config);
        }

        /// <summary>
        /// Gets an entry by name.
        /// <para>按名称获取条目。</para>
        /// </summary>
        /// <param name="name">The name of the entry to find.<para>要查找的条目名称。</para></param>
        /// <returns>The entry with the specified name, or null if not found.<para>具有指定名称的条目，如果未找到则为 null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para>当 <paramref name="name"/> 为 null 时抛出。</para></exception>
        public DtboImageEntry? GetEntry(string name)
        {
            if (name is null) throw new ArgumentNullException(nameof(name));
            return _entries.Find(e => e.Name == name);
        }

        /// <summary>
        /// Removes the entry with the specified name from this DTBO Image.
        /// <para>从此 DTBO 镜像中移除具有指定名称的条目。</para>
        /// </summary>
        /// <param name="name">The name of the entry to remove.<para>要移除的条目名称。</para></param>
        /// <returns><c>true</c> if the entry was removed; <c>false</c> if not found.<para>如果条目被移除则为 <c>true</c>；如果未找到则为 <c>false</c>。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para>当 <paramref name="name"/> 为 null 时抛出。</para></exception>
        public bool RemoveEntry(string name)
        {
            if (name is null) throw new ArgumentNullException(nameof(name));
            var index = _entries.FindIndex(e => e.Name == name);
            if (index < 0) return false;
            _entries.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// Removes all entries from this DTBO Image.
        /// <para>移除此 DTBO 镜像中的所有条目。</para>
        /// </summary>
        public void Clear()
        {
            _entries.Clear();
        }

        /// <summary>
        /// Serializes this DTBO Image to a binary format.
        /// <para>将此 DTBO 镜像序列化为二进制格式。</para>
        /// </summary>
        /// <returns>The binary representation of this DTBO Image.<para>此 DTBO 镜像的二进制表示。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when serialization fails.<para>当序列化失败时抛出。</para></exception>
        public byte[] ToBytes()
        {
            var builder = new DtboImageBuilder();

            builder.WriteUInt32(Magic);
            builder.WriteUInt32(CurrentVersion);
            builder.WriteUInt32((uint)_entries.Count);

            foreach (var entry in _entries)
            {
                builder.WriteString(entry.Name);
                builder.WriteOptionalString(entry.Description);
                builder.WriteUInt32((uint)entry.Type);

                var dtbData = DtboFormat.Write(entry.Tree);
                builder.WriteUInt32((uint)dtbData.Length);
                builder.WriteBytes(dtbData);
            }

            return builder.ToByteArray();
        }

        /// <summary>
        /// Deserializes a DTBO Image from binary data.
        /// <para>从二进制数据反序列化 DTBO 镜像。</para>
        /// </summary>
        /// <param name="data">The binary data to deserialize.<para>要反序列化的二进制数据。</para></param>
        /// <returns>The deserialized DTBO Image.<para>反序列化后的 DTBO 镜像。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="data"/> is null.<para>当 <paramref name="data"/> 为 null 时抛出。</para></exception>
        /// <exception cref="InvalidFormatException">Thrown when the data format is invalid.<para>当数据格式无效时抛出。</para></exception>
        public static DtboImage FromBytes(byte[] data)
        {
            if (data is null) throw new ArgumentNullException(nameof(data));

            var cursor = new DtboImageCursor(data);

            var magic = cursor.ReadUInt32();
            if (magic != Magic)
                throw new InvalidFormatException($"Invalid DTBO Image magic: 0x{magic:X8} (expected 0x{Magic:X8})");

            var version = cursor.ReadUInt32();
            if (version != CurrentVersion)
                throw new InvalidFormatException($"Unsupported DTBO Image version: {version} (expected {CurrentVersion})");

            var entryCount = cursor.ReadUInt32();

            var image = new DtboImage();

            for (int i = 0; i < entryCount; i++)
            {
                var name = cursor.ReadString();
                var description = cursor.ReadOptionalString();
                var entryTypeValue = cursor.ReadUInt32();

                if (!Enum.IsDefined(typeof(DtboImageEntryType), entryTypeValue))
                    throw new InvalidFormatException($"Invalid entry type {entryTypeValue} for entry {i}");

                var entryType = (DtboImageEntryType)entryTypeValue;
                var dtbLength = cursor.ReadUInt32();
                var dtbData = cursor.ReadBytes((int)dtbLength);
                var tree = DeviceTree.FromDtb(dtbData);

                image._entries.Add(new DtboImageEntry(name, tree, entryType, description));
            }

            return image;
        }

        /// <summary>
        /// Saves this DTBO Image to a file.
        /// <para>将此 DTBO 镜像保存到文件。</para>
        /// </summary>
        /// <param name="path">The file path to save to.<para>要保存到的文件路径。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.<para>当 <paramref name="path"/> 为 null 时抛出。</para></exception>
        public void Save(string path)
        {
            if (path is null) throw new ArgumentNullException(nameof(path));
            var data = ToBytes();
            File.WriteAllBytes(path, data);
        }

        /// <summary>
        /// Loads a DTBO Image from a file.
        /// <para>从文件加载 DTBO 镜像。</para>
        /// </summary>
        /// <param name="path">The file path to load from.<para>要加载的文件路径。</para></param>
        /// <returns>The loaded DTBO Image.<para>加载的 DTBO 镜像。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.<para>当 <paramref name="path"/> 为 null 时抛出。</para></exception>
        /// <exception cref="InvalidFormatException">Thrown when the file format is invalid.<para>当文件格式无效时抛出。</para></exception>
        public static DtboImage Load(string path)
        {
            if (path is null) throw new ArgumentNullException(nameof(path));
            var data = File.ReadAllBytes(path);
            return FromBytes(data);
        }

        /// <summary>
        /// Returns a string representation of this DTBO Image.
        /// <para>返回此 DTBO 镜像的字符串表示。</para>
        /// </summary>
        /// <returns>A string describing the image and its entries.<para>描述镜像及其条目的字符串。</para></returns>
        public override string ToString()
        {
            var desc = Description != null ? $": {Description}" : "";
            return $"DtboImage{desc} ({_entries.Count} entries)";
        }

        private sealed class DtboImageBuilder
        {
            private readonly List<byte> _data = new();

            public void WriteUInt32(uint value)
            {
                _data.Add((byte)(value >> 24));
                _data.Add((byte)(value >> 16));
                _data.Add((byte)(value >> 8));
                _data.Add((byte)value);
            }

            public void WriteString(string s)
            {
                var bytes = Encoding.UTF8.GetBytes(s);
                WriteUInt32((uint)bytes.Length);
                _data.AddRange(bytes);
            }

            public void WriteOptionalString(string? s)
            {
                if (s != null)
                {
                    var bytes = Encoding.UTF8.GetBytes(s);
                    WriteUInt32((uint)bytes.Length);
                    _data.AddRange(bytes);
                }
                else
                {
                    WriteUInt32(0);
                }
            }

            public void WriteBytes(byte[] bytes)
            {
                _data.AddRange(bytes);
            }

            public byte[] ToByteArray()
            {
                return _data.ToArray();
            }
        }

        private sealed class DtboImageCursor
        {
            private readonly byte[] _data;
            private int _offset;

            public DtboImageCursor(byte[] data)
            {
                _data = data;
                _offset = 0;
            }

            public uint ReadUInt32()
            {
                if (_offset + 4 > _data.Length)
                    throw new InvalidFormatException("Unexpected end of data while reading uint32");

                var value = BinaryPrimitives.ReadUInt32BigEndian(_data.AsSpan(_offset));
                _offset += 4;
                return value;
            }

            public string ReadString()
            {
                var length = (int)ReadUInt32();
                if (length < 0 || _offset + length > _data.Length)
                    throw new InvalidFormatException($"Invalid string length {length} at offset {_offset - 4}");

                var value = Encoding.UTF8.GetString(_data, _offset, length);
                _offset += length;
                return value;
            }

            public string? ReadOptionalString()
            {
                var length = (int)ReadUInt32();
                if (length == 0)
                    return null;

                if (_offset + length > _data.Length)
                    throw new InvalidFormatException($"Invalid optional string length {length} at offset {_offset - 4}");

                var value = Encoding.UTF8.GetString(_data, _offset, length);
                _offset += length;
                return value;
            }

            public byte[] ReadBytes(int count)
            {
                if (count < 0 || _offset + count > _data.Length)
                    throw new InvalidFormatException($"Invalid byte array length {count} at offset {_offset}");

                var result = new byte[count];
                Array.Copy(_data, _offset, result, 0, count);
                _offset += count;
                return result;
            }
        }
    }
}
