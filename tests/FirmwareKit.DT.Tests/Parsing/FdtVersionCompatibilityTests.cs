namespace FirmwareKit.DT.Tests.Parsing
{
    public class FdtVersionCompatibilityTests
    {
        [Fact]
        public void IsVersionSupported_SupportedVersions_ShouldReturnTrue()
        {
            Assert.True(FdtVersionCompatibility.IsVersionSupported(0x02));
            Assert.True(FdtVersionCompatibility.IsVersionSupported(0x10));
            Assert.True(FdtVersionCompatibility.IsVersionSupported(0x11));
        }

        [Fact]
        public void IsVersionSupported_UnsupportedVersions_ShouldReturnFalse()
        {
            Assert.False(FdtVersionCompatibility.IsVersionSupported(0x00));
            Assert.False(FdtVersionCompatibility.IsVersionSupported(0x01));
            Assert.False(FdtVersionCompatibility.IsVersionSupported(0x12));
            Assert.False(FdtVersionCompatibility.IsVersionSupported(0xFF));
        }

        [Fact]
        public void ValidateHeader_ValidVersion_ShouldNotThrow()
        {
            var header = FdtHeader.CreateDefault();
            FdtVersionCompatibility.ValidateHeader(header);
        }

        [Fact]
        public void ValidateHeader_UnsupportedVersion_ShouldThrow()
        {
            var header = FdtHeader.CreateDefault();
            header.Version = 0xFF;
            Assert.Throws<InvalidFormatException>(() => FdtVersionCompatibility.ValidateHeader(header));
        }

        [Fact]
        public void ValidateHeader_LastCompVersionTooHigh_ShouldThrow()
        {
            var header = FdtHeader.CreateDefault();
            header.Version = 0x11;
            header.LastCompVersion = 0xFF;
            Assert.Throws<InvalidFormatException>(() => FdtVersionCompatibility.ValidateHeader(header));
        }

        [Fact]
        public void ValidateHeader_VersionLessThanLastComp_ShouldThrow()
        {
            var header = FdtHeader.CreateDefault();
            header.Version = 0x02;
            header.LastCompVersion = 0x11;
            Assert.Throws<InvalidFormatException>(() => FdtVersionCompatibility.ValidateHeader(header));
        }

        [Fact]
        public void ConvertToLatestVersion_AlreadyLatest_ShouldReturnCopy()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtbData = tree.ToDtb();

            var result = FdtVersionCompatibility.ConvertToLatestVersion(dtbData);
            Assert.Equal(dtbData.Length, result.Length);
        }

        [Fact]
        public void ParseWithCompatibility_ValidDtb_ShouldParse()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
            var dtbData = tree.ToDtb();

            var result = FdtVersionCompatibility.ParseWithCompatibility(dtbData);
            Assert.NotNull(result);
            Assert.Equal("test,board", result.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void GetHeaderSize_V1_ShouldReturnV1Size()
        {
            Assert.Equal((uint)FdtConstants.V1HeaderSize, FdtVersionCompatibility.GetHeaderSize(1u));
        }

        [Fact]
        public void GetHeaderSize_V2_ShouldReturnV2Size()
        {
            Assert.Equal((uint)FdtConstants.V2HeaderSize, FdtVersionCompatibility.GetHeaderSize(2u));
        }

        [Fact]
        public void GetHeaderSize_V3_ShouldReturnV3Size()
        {
            Assert.Equal((uint)FdtConstants.V3HeaderSize, FdtVersionCompatibility.GetHeaderSize(3u));
        }

        [Fact]
        public void GetHeaderSize_V16_ShouldReturnV16Size()
        {
            Assert.Equal((uint)FdtConstants.V16HeaderSize, FdtVersionCompatibility.GetHeaderSize(16u));
        }

        [Fact]
        public void GetHeaderSize_V17_ShouldReturnV17Size()
        {
            Assert.Equal((uint)FdtConstants.V17HeaderSize, FdtVersionCompatibility.GetHeaderSize(17u));
        }

        [Fact]
        public void GetHeaderSize_UnknownVersion_ShouldReturnV17Size()
        {
            Assert.Equal((uint)FdtConstants.V17HeaderSize, FdtVersionCompatibility.GetHeaderSize(100u));
        }

        [Fact]
        public void CreateCompatibleHeader_Default_ShouldCreateValidHeader()
        {
            var header = FdtVersionCompatibility.CreateCompatibleHeader();
            Assert.Equal(FdtVersionCompatibility.FdtLastSupportedVersion, header.Version);
            Assert.Equal(FdtVersionCompatibility.FdtFirstSupportedVersion, header.LastCompVersion);
        }

        [Fact]
        public void CreateCompatibleHeader_CustomVersion_ShouldSetVersion()
        {
            var header = FdtVersionCompatibility.CreateCompatibleHeader(0x10, 0x02);
            Assert.Equal(0x10u, header.Version);
            Assert.Equal(0x02u, header.LastCompVersion);
        }

        [Fact]
        public void CreateCompatibleHeader_VersionLessThanLastComp_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() =>
                FdtVersionCompatibility.CreateCompatibleHeader(0x02, 0x10));
        }

        [Fact]
        public void CreateCompatibleHeader_UnsupportedVersion_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() =>
                FdtVersionCompatibility.CreateCompatibleHeader(0xFF, 0x02));
        }
    }

}
