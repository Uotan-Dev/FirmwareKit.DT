namespace FirmwareKit.DT.Tests.Models
{
    public class MemoryAlignmentTests
    {
        [Fact]
        public void AlignUp_Int_ShouldAlignTo4()
        {
            Assert.Equal(4, MemoryAlignment.AlignUp(1, 4));
            Assert.Equal(4, MemoryAlignment.AlignUp(2, 4));
            Assert.Equal(4, MemoryAlignment.AlignUp(3, 4));
            Assert.Equal(4, MemoryAlignment.AlignUp(4, 4));
            Assert.Equal(8, MemoryAlignment.AlignUp(5, 4));
            Assert.Equal(8, MemoryAlignment.AlignUp(8, 4));
        }

        [Fact]
        public void AlignUp_Int_ShouldAlignTo8()
        {
            Assert.Equal(8, MemoryAlignment.AlignUp(1, 8));
            Assert.Equal(8, MemoryAlignment.AlignUp(7, 8));
            Assert.Equal(8, MemoryAlignment.AlignUp(8, 8));
            Assert.Equal(16, MemoryAlignment.AlignUp(9, 8));
        }

        [Fact]
        public void AlignUp_Int_ZeroAlignment_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => MemoryAlignment.AlignUp(1, 0));
        }

        [Fact]
        public void AlignUp_Int_NegativeAlignment_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => MemoryAlignment.AlignUp(1, -1));
        }

        [Fact]
        public void AlignUp_Uint_ShouldAlignTo4()
        {
            Assert.Equal(4u, MemoryAlignment.AlignUp(1u, 4u));
            Assert.Equal(4u, MemoryAlignment.AlignUp(4u, 4u));
            Assert.Equal(8u, MemoryAlignment.AlignUp(5u, 4u));
        }

        [Fact]
        public void AlignUp_Uint_ZeroAlignment_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => MemoryAlignment.AlignUp(1u, 0u));
        }

        [Fact]
        public void AllocateAligned_ShouldReturnCorrectSize()
        {
            var buffer = MemoryAlignment.AllocateAligned(100, 4);
            Assert.Equal(100, buffer.Length);
        }

        [Fact]
        public void AllocateAligned_ZeroSize_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => MemoryAlignment.AllocateAligned(0, 4));
        }

        [Fact]
        public void AllocateAligned_NegativeSize_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => MemoryAlignment.AllocateAligned(-1, 4));
        }

        [Fact]
        public void AllocateAligned_ZeroAlignment_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => MemoryAlignment.AllocateAligned(100, 0));
        }

        [Fact]
        public void CalculateAlignmentOffset_ShouldReturnNonNegative()
        {
            var buffer = new byte[256];
            var offset = MemoryAlignment.CalculateAlignmentOffset(buffer, 4);
            Assert.True(offset >= 0);
            Assert.True(offset < 4);
        }

        [Fact]
        public void CalculateAlignmentOffset_NullBuffer_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => MemoryAlignment.CalculateAlignmentOffset(null!, 4));
        }

        [Fact]
        public void IsAligned_ShouldCheckAlignment()
        {
            Assert.True(MemoryAlignment.IsAligned(IntPtr.Zero, 4));
        }

        [Fact]
        public void EnsureFdtAlignment_HeaderBlock_ShouldAlignToOverallAlignment()
        {
            var offset = MemoryAlignment.EnsureFdtAlignment(1, FdtBlockType.Header);
            Assert.Equal(FdtConstants.OverallAlignment, offset);
        }

        [Fact]
        public void EnsureFdtAlignment_MemoryReservationBlock_ShouldAlign()
        {
            var offset = MemoryAlignment.EnsureFdtAlignment(1, FdtBlockType.MemoryReservation);
            Assert.Equal(FdtConstants.MemoryReservationAlignment, offset);
        }

        [Fact]
        public void EnsureFdtAlignment_StructureBlock_ShouldAlign()
        {
            var offset = MemoryAlignment.EnsureFdtAlignment(1, FdtBlockType.Structure);
            Assert.Equal(FdtConstants.StructureBlockAlignment, offset);
        }

        [Fact]
        public void EnsureFdtAlignment_StringsBlock_ShouldAlign()
        {
            var offset = MemoryAlignment.EnsureFdtAlignment(1, FdtBlockType.Strings);
            Assert.Equal(FdtConstants.StringsBlockAlignment, offset);
        }

        [Fact]
        public void EnsureFdtAlignment_AlreadyAligned_ShouldReturnSameValue()
        {
            var offset = MemoryAlignment.EnsureFdtAlignment(FdtConstants.OverallAlignment, FdtBlockType.Header);
            Assert.Equal(FdtConstants.OverallAlignment, offset);
        }

        [Fact]
        public void ValidateFdtAlignment_ValidDtb_ShouldReturnTrue()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            var dtbData = tree.ToDtb();

            Assert.True(MemoryAlignment.ValidateFdtAlignment(dtbData));
        }

        [Fact]
        public void ValidateFdtAlignment_TooSmallData_ShouldReturnFalse()
        {
            var data = new byte[10];
            Assert.False(MemoryAlignment.ValidateFdtAlignment(data));
        }

        [Fact]
        public void CreateAlignedFdtLayout_ShouldReturnValidOffsets()
        {
            var (memRsvOffset, structOffset, stringsOffset, totalSize) =
                MemoryAlignment.CreateAlignedFdtLayout(16, 100, 50);

            Assert.True(memRsvOffset > 0);
            Assert.True(structOffset > memRsvOffset);
            Assert.True(stringsOffset > structOffset);
            Assert.True(totalSize > stringsOffset);
        }

        [Fact]
        public void CopyToAlignedBuffer_ShouldCopyData()
        {
            var source = new byte[] { 0x01, 0x02, 0x03, 0x04 };
            var result = MemoryAlignment.CopyToAlignedBuffer(source, 4);
            Assert.Equal(source, result);
        }
    }

}
