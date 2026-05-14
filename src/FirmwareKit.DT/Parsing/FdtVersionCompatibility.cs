using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Parsing
{
    /// <summary>
    /// Provides version compatibility support for different FDT versions.
    /// Handles conversion between FDT format versions 2 through 17 as defined
    /// in the Device Tree Specification and the libfdt reference implementation.
    /// <para>提供不同 FDT 版本的版本兼容性支持。处理设备树规范和libfdt参考实现中
    /// 定义的FDT格式版本2到17之间的转换。</para>
    /// </summary>
    public static class FdtVersionCompatibility
    {
        /// <summary>
        /// Minimum supported FDT version.
        /// <para>最低支持的 FDT 版本。</para>
        /// </summary>
        public const uint FdtFirstSupportedVersion = FdtConstants.FdtFirstSupportedVersion;

        /// <summary>
        /// Maximum supported FDT version.
        /// <para>最高支持的 FDT 版本。</para>
        /// </summary>
        public const uint FdtLastSupportedVersion = FdtConstants.FdtLastSupportedVersion;

        /// <summary>
        /// Checks if the specified FDT version is supported.
        /// <para>检查指定的 FDT 版本是否受支持。</para>
        /// </summary>
        /// <param name="version">The FDT version to check.<para>要检查的 FDT 版本。</para></param>
        /// <returns>True if the version is supported, false otherwise.<para>如果版本受支持则为true，否则为false。</para></returns>
        public static bool IsVersionSupported(uint version)
        {
            return version >= FdtFirstSupportedVersion && version <= FdtLastSupportedVersion;
        }

        /// <summary>
        /// Validates the FDT header for version compatibility.
        /// <para>验证 FDT 头部的版本兼容性。</para>
        /// </summary>
        /// <param name="header">The FDT header to validate.<para>要验证的 FDT 头部。</para></param>
        /// <exception cref="InvalidFormatException">Thrown when the version is not supported.<para>当版本不受支持时抛出。</para></exception>
        public static void ValidateHeader(FdtHeader header)
        {
            if (!IsVersionSupported(header.Version))
            {
                throw new InvalidFormatException(
                    $"FDT version 0x{header.Version:X} is not supported. " +
                    $"Supported versions: 0x{FdtFirstSupportedVersion:X} to 0x{FdtLastSupportedVersion:X}");
            }

            if (header.LastCompVersion > FdtLastSupportedVersion)
            {
                throw new InvalidFormatException(
                    $"Last compatible version 0x{header.LastCompVersion:X} exceeds maximum supported version 0x{FdtLastSupportedVersion:X}");
            }

            if (header.Version < header.LastCompVersion)
            {
                throw new InvalidFormatException(
                    $"FDT version 0x{header.Version:X} is older than last compatible version 0x{header.LastCompVersion:X}");
            }
        }

        /// <summary>
        /// Converts an older FDT version to the latest supported version.
        /// This handles header size differences, offset adjustments, and version-specific
        /// field population. The structure and strings blocks remain unchanged across versions;
        /// only the header format differs.
        /// <para>将较旧的 FDT 版本转换为最新支持的版本。此方法处理头部大小差异、偏移量调整
        /// 和版本特定字段填充。结构和字符串块在不同版本间保持不变；仅头部格式不同。</para>
        /// </summary>
        /// <param name="data">The source FDT data.<para>源 FDT 数据。</para></param>
        /// <returns>The converted FDT data in the latest version.<para>转换后的最新版本 FDT 数据。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when the source data is not a valid FDT.<para>当源数据不是有效的FDT时抛出。</para></exception>
        /// <exception cref="VersionException">Thrown when the source version is not supported.<para>当源版本不受支持时抛出。</para></exception>
        public static byte[] ConvertToLatestVersion(ReadOnlySpan<byte> data)
        {
            var header = FdtHeader.ReadFrom(data);

            if (!IsVersionSupported(header.Version))
            {
                throw new VersionException(
                    $"FDT version {header.Version} is not supported for conversion. " +
                    $"Supported versions: {FdtFirstSupportedVersion} to {FdtLastSupportedVersion}");
            }

            if (header.Version >= FdtLastSupportedVersion)
            {
                return data.ToArray();
            }

            var oldHeaderSize = (uint)FdtConstants.GetHeaderSize(header.Version);
            var newHeaderSize = (uint)FdtConstants.GetHeaderSize(FdtLastSupportedVersion);
            var headerDiff = newHeaderSize - oldHeaderSize;

            var newTotalSize = header.TotalSize + headerDiff;
            var result = new byte[newTotalSize];

            var newHeader = new FdtHeader
            {
                Magic = FdtConstants.FdtMagic,
                TotalSize = newTotalSize,
                Version = FdtLastSupportedVersion,
                LastCompVersion = FdtFirstSupportedVersion,
                BootCpuidPhys = header.Version >= 2 ? header.BootCpuidPhys : 0,
                OffsetMemRsvmap = header.OffsetMemRsvmap + headerDiff,
                OffsetDtStruct = header.OffsetDtStruct + headerDiff,
                OffsetDtStrings = header.OffsetDtStrings + headerDiff,
                SizeDtStrings = header.Version >= 3 ? header.SizeDtStrings : ComputeStringsBlockSize(data, header),
                SizeDtStruct = header.Version >= 17 ? header.SizeDtStruct : ComputeStructureBlockSize(data, header)
            };

            newHeader.WriteTo(result);

            data.Slice((int)oldHeaderSize).CopyTo(result.AsSpan((int)newHeaderSize));

            return result;
        }

        /// <summary>
        /// Converts FDT data to a specific target version.
        /// <para>将FDT数据转换为特定的目标版本。</para>
        /// </summary>
        /// <param name="data">The source FDT data.<para>源 FDT 数据。</para></param>
        /// <param name="targetVersion">The target FDT version.<para>目标 FDT 版本。</para></param>
        /// <returns>The converted FDT data in the target version.<para>目标版本的 FDT 数据。</para></returns>
        /// <exception cref="VersionException">Thrown when the source or target version is not supported.<para>当源版本或目标版本不受支持时抛出。</para></exception>
        public static byte[] ConvertToVersion(ReadOnlySpan<byte> data, uint targetVersion)
        {
            if (!IsVersionSupported(targetVersion))
            {
                throw new VersionException(
                    $"Target FDT version {targetVersion} is not supported. " +
                    $"Supported versions: {FdtFirstSupportedVersion} to {FdtLastSupportedVersion}");
            }

            var header = FdtHeader.ReadFrom(data);

            if (!IsVersionSupported(header.Version))
            {
                throw new VersionException(
                    $"Source FDT version {header.Version} is not supported for conversion.");
            }

            if (header.Version == targetVersion)
            {
                return data.ToArray();
            }

            var sourceHeaderSize = (uint)FdtConstants.GetHeaderSize(header.Version);
            var targetHeaderSize = (uint)FdtConstants.GetHeaderSize(targetVersion);
            var headerDiff = (int)targetHeaderSize - (int)sourceHeaderSize;

            var newTotalSize = (uint)((int)header.TotalSize + headerDiff);
            var result = new byte[newTotalSize];

            var newHeader = new FdtHeader
            {
                Magic = FdtConstants.FdtMagic,
                TotalSize = newTotalSize,
                Version = targetVersion,
                LastCompVersion = Math.Min(header.LastCompVersion, targetVersion),
                BootCpuidPhys = header.Version >= 2 ? header.BootCpuidPhys : 0,
                OffsetMemRsvmap = (uint)((int)header.OffsetMemRsvmap + headerDiff),
                OffsetDtStruct = (uint)((int)header.OffsetDtStruct + headerDiff),
                OffsetDtStrings = (uint)((int)header.OffsetDtStrings + headerDiff),
                SizeDtStrings = header.Version >= 3 ? header.SizeDtStrings : ComputeStringsBlockSize(data, header),
                SizeDtStruct = header.Version >= 17 ? header.SizeDtStruct : ComputeStructureBlockSize(data, header)
            };

            if (targetVersion < 17)
                newHeader.SizeDtStruct = 0;
            if (targetVersion < 3)
                newHeader.SizeDtStrings = 0;
            if (targetVersion < 2)
                newHeader.BootCpuidPhys = 0;

            newHeader.WriteTo(result);

            data.Slice((int)sourceHeaderSize).CopyTo(result.AsSpan((int)targetHeaderSize));

            return result;
        }

        /// <summary>
        /// Parses FDT data with version compatibility handling.
        /// If the data version is not supported, it is first converted to the latest version.
        /// <para>按版本兼容性解析FDT数据。如果数据版本不受支持，则首先将其转换为最新版本。</para>
        /// </summary>
        /// <param name="data">The FDT data to parse.<para>要解析的 FDT 数据。</para></param>
        /// <returns>The parsed DeviceTree.<para>解析后的设备树。</para></returns>
        /// <exception cref="InvalidFormatException">Thrown when the data is not a valid FDT.<para>当数据不是有效的FDT时抛出。</para></exception>
        public static DeviceTree ParseWithCompatibility(ReadOnlySpan<byte> data)
        {
            var header = FdtHeader.ReadFrom(data);

            if (!IsVersionSupported(header.Version))
            {
                var convertedData = ConvertToLatestVersion(data);
                return DeviceTree.FromDtb(convertedData);
            }

            return DeviceTree.FromDtb(data);
        }

        /// <summary>
        /// Gets the header size for a specific FDT version.
        /// <para>获取特定FDT版本的头部大小。</para>
        /// </summary>
        /// <param name="version">The FDT version.<para>FDT版本。</para></param>
        /// <returns>The header size in bytes.<para>头部大小（字节）。</para></returns>
        public static uint GetHeaderSize(uint version)
        {
            return (uint)FdtConstants.GetHeaderSize(version);
        }

        /// <summary>
        /// Creates a version-compatible FDT header.
        /// <para>创建版本兼容的FDT头部。</para>
        /// </summary>
        /// <param name="version">The target FDT version.<para>目标 FDT 版本。</para></param>
        /// <param name="lastCompVersion">The last compatible version.<para>最后兼容版本。</para></param>
        /// <returns>A new FDT header.<para>新的FDT头部。</para></returns>
        /// <exception cref="ArgumentException">Thrown when version parameters are invalid.<para>当版本参数无效时抛出。</para></exception>
        public static FdtHeader CreateCompatibleHeader(uint version = FdtLastSupportedVersion, uint lastCompVersion = FdtFirstSupportedVersion)
        {
            if (version < lastCompVersion)
            {
                throw new ArgumentException("Version cannot be older than last compatible version");
            }

            if (!IsVersionSupported(version))
            {
                throw new ArgumentException($"Version 0x{version:X} is not supported");
            }

            var header = FdtHeader.CreateDefault();
            header.Version = version;
            header.LastCompVersion = lastCompVersion;

            return header;
        }

        private static uint ComputeStringsBlockSize(ReadOnlySpan<byte> data, FdtHeader header)
        {
            if (header.OffsetDtStrings == 0 || header.TotalSize == 0)
                return 0;

            var stringBlockEnd = header.TotalSize;
            return stringBlockEnd - header.OffsetDtStrings;
        }

        private static uint ComputeStructureBlockSize(ReadOnlySpan<byte> data, FdtHeader header)
        {
            if (header.OffsetDtStruct == 0)
                return 0;

            if (header.Version >= 3 && header.OffsetDtStrings > header.OffsetDtStruct)
            {
                return header.OffsetDtStrings - header.OffsetDtStruct;
            }

            if (header.OffsetMemRsvmap > header.OffsetDtStruct)
            {
                return header.OffsetMemRsvmap - header.OffsetDtStruct;
            }

            var structOffset = (int)header.OffsetDtStruct;
            var dataLen = data.Length;
            int offset = structOffset;

            while (offset + 4 <= dataLen)
            {
                var token = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                offset += 4;

                if (token == FdtConstants.FdtEnd)
                    break;

                if (token == FdtConstants.FdtBeginNode)
                {
                    while (offset < dataLen && data[offset] != 0)
                        offset++;
                    offset++;
                    offset = Align4(offset);
                }
                else if (token == FdtConstants.FdtProp)
                {
                    if (offset + 8 > dataLen) break;
                    var len = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                    offset += 8;
                    offset += len;
                    offset = Align4(offset);
                }
            }

            return (uint)(offset - structOffset);
        }

        private static int Align4(int offset)
        {
            return (offset + 3) & ~3;
        }
    }
}
