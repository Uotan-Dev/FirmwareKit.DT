namespace FirmwareKit.DT.Tests.Parsing;

public class FdtCheckerTests
{
    [Fact]
    public void CheckFull_ValidDtb_ShouldReturnValid()
    {
        var dts = """
            /dts-v1/;

            / {
                compatible = "test";
                #address-cells = <1>;
                #size-cells = <1>;

                memory@40000000 {
                    device_type = "memory";
                    reg = <0x40000000 0x1000>;
                };
            };
            """;

        var tree = DeviceTree.FromDts(dts);
        var dtb = tree.ToDtb();
        var result = FdtChecker.CheckFull(dtb);

        Assert.True(result.IsValid, result.Errors.Count > 0 ? result.Errors[0].Message : "Expected valid FDT");
    }

    [Fact]
    public void CheckFull_InvalidMagic_ShouldReturnInvalid()
    {
        var data = new byte[4096];
        var result = FdtChecker.CheckFull(data);

        Assert.False(result.IsValid);
        Assert.True(result.Errors.Count > 0);
        Assert.Contains("magic", result.Errors[0].Message);
    }

    [Fact]
    public void CheckFull_TooSmallData_ShouldReturnInvalid()
    {
        var data = new byte[10];
        var result = FdtChecker.CheckFull(data);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CheckFull_EmptyData_ShouldReturnInvalid()
    {
        var data = Array.Empty<byte>();
        var result = FdtChecker.CheckFull(data);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CheckFull_TruncatedHeader_ShouldReturnInvalid()
    {
        var dts = """
            /dts-v1/;

            / {
                compatible = "test";
            };
            """;

        var tree = DeviceTree.FromDts(dts);
        var dtb = tree.ToDtb();
        var truncated = dtb.AsSpan(0, 20).ToArray();
        var result = FdtChecker.CheckFull(truncated);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CheckFull_ComplexValidDtb_ShouldReturnValid()
    {
        var dts = """
            /dts-v1/;

            / {
                compatible = "vendor,board";
                model = "Test Board";
                #address-cells = <2>;
                #size-cells = <1>;

                cpus {
                    #address-cells = <1>;
                    #size-cells = <0>;

                    cpu@0 {
                        device_type = "cpu";
                        compatible = "arm,cortex-a53";
                        reg = <0>;
                    };
                };

                memory@40000000 {
                    device_type = "memory";
                    reg = <0x0 0x40000000 0x10000000>;
                };

                soc {
                    compatible = "simple-bus";
                    #address-cells = <2>;
                    #size-cells = <1>;

                    serial@10000 {
                        compatible = "ns16550";
                        reg = <0x0 0x10000 0x100>;
                    };
                };
            };
            """;

        var tree = DeviceTree.FromDts(dts);
        var dtb = tree.ToDtb();
        var result = FdtChecker.CheckFull(dtb);

        Assert.True(result.IsValid, result.Errors.Count > 0 ? result.Errors[0].Message : "Expected valid FDT for complex tree");
    }

    [Fact]
    public void CheckFull_WithMemoryReservations_ShouldReturnValid()
    {
        var dts = """
            /dts-v1/;

            /memreserve/ 0x10000000 0x1000;
            /memreserve/ 0x20000000 0x2000;

            / {
                compatible = "test";
            };
            """;

        var tree = DeviceTree.FromDts(dts);
        var dtb = tree.ToDtb();
        var result = FdtChecker.CheckFull(dtb);

        Assert.True(result.IsValid, result.Errors.Count > 0 ? result.Errors[0].Message : "Expected valid FDT with memory reservations");
    }

    [Fact]
    public void CheckFull_ErrorsProperty_ShouldContainErrors()
    {
        var data = new byte[4096];
        var result = FdtChecker.CheckFull(data);

        Assert.False(result.IsValid);
        Assert.True(result.Errors.Count > 0);

        foreach (var error in result.Errors)
        {
            Assert.NotEqual(default(FdtErrorCode), error.Code);
            Assert.False(string.IsNullOrEmpty(error.Message));
        }
    }
}
