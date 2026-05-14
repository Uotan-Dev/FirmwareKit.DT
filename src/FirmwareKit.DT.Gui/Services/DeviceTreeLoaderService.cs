using System;
using System.IO;
using System.Threading.Tasks;
namespace FirmwareKit.DT.Gui.Services;

public class DeviceTreeLoaderService
{
    private const string SampleDts = @"/dts-v1/;

/ {
    #address-cells = <2>;
    #size-cells = <1>;
    model = ""example-board"";

    chosen {
        bootargs = ""console=ttyS0,115200"";
        stdout-path = ""&uart0"";
    };

    memory@80000000 {
        device_type = ""memory"";
        reg = <0x0 0x80000000 0x10000000>;
    };

    cpus {
        #address-cells = <1>;
        #size-cells = <0>;

        cpu@0 {
            device_type = ""cpu"";
            compatible = ""arm,cortex-a72"";
            reg = <0>;
            clock-frequency = <1500000000>;
        };

        cpu@1 {
            device_type = ""cpu"";
            compatible = ""arm,cortex-a72"";
            reg = <1>;
            clock-frequency = <1500000000>;
        };
    };

    soc@0 {
        compatible = ""simple-bus"";
        #address-cells = <2>;
        #size-cells = <1>;
        ranges;

        uart0: uart@10000 {
            compatible = ""ns16550"";
            reg = <0x0 0x10000 0x100>;
            clock-frequency = <0x16E3600>;
            interrupts = <0 1 4>;
            status = ""okay"";
        };

        i2c@20000 {
            compatible = ""snps,designware-i2c"";
            reg = <0x0 0x20000 0x100>;
            #address-cells = <1>;
            #size-cells = <0>;

            temperature-sensor@48 {
                compatible = ""nxp,lm75"";
                reg = <0x48>;
            };
        };

        spi@30000 {
            compatible = ""arm,pl022"";
            reg = <0x0 0x30000 0x100>;
            #address-cells = <1>;
            #size-cells = <0>;
        };

        gpio@40000 {
            compatible = ""arm,pl061"";
            reg = <0x0 0x40000 0x100>;
            gpio-controller;
            #gpio-cells = <2>;
            interrupts = <0 2 4>;
        };
    };

    timer {
        compatible = ""arm,armv8-timer"";
        interrupts = <1 13 0xf08>,
                     <1 14 0xf08>,
                     <1 11 0xf08>,
                     <1 10 0xf08>;
    };
};
";

    public async Task LoadFromFileAsync(string filePath, ViewModels.EditorViewModel editor)
    {
        DeviceTree deviceTree;

        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext is ".dts" or ".dtsi")
        {
            var content = await File.ReadAllTextAsync(filePath);
            deviceTree = DeviceTree.FromDts(content);
        }
        else if (ext == ".dtb")
        {
            var bytes = await File.ReadAllBytesAsync(filePath);
            deviceTree = DeviceTree.FromDtb(bytes);
        }
        else if (ext == ".dtbo")
        {
            var bytes = await File.ReadAllBytesAsync(filePath);
            deviceTree = DtbFormat.Read(bytes);
        }
        else
        {
            throw new NotSupportedException($"Unsupported file format: {ext}");
        }

        editor.LoadDeviceTree(deviceTree);
    }

    public async Task SaveToFileAsync(string filePath, ViewModels.EditorViewModel editor)
    {
        if (editor.DeviceTree is null)
            throw new InvalidOperationException("No device tree loaded.");

        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext is ".dts" or ".dtsi")
        {
            var text = editor.DeviceTree.ToDts();
            await File.WriteAllTextAsync(filePath, text);
        }
        else if (ext == ".dtb")
        {
            var bytes = editor.DeviceTree.ToDtb();
            await File.WriteAllBytesAsync(filePath, bytes);
        }
        else if (ext == ".dtbo")
        {
            var bytes = editor.DeviceTree.ToDtbo();
            await File.WriteAllBytesAsync(filePath, bytes);
        }
        else
        {
            var text = editor.DeviceTree.ToDts();
            await File.WriteAllTextAsync(filePath, text);
        }
    }

    public static void LoadSample(ViewModels.EditorViewModel editor)
    {
        var deviceTree = DeviceTree.FromDts(SampleDts);
        editor.LoadDeviceTree(deviceTree);
    }
}
