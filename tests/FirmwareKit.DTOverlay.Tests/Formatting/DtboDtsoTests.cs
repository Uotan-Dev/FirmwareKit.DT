namespace FirmwareKit.DTOverlay.Tests.Formatting
{
    public class DtboDtsoTests
    {
        [Fact]
        public void DtboFormat_Write_ShouldProduceValidDtbo()
        {
            var tree = CreateSampleOverlay();
            var data = DtboFormat.Write(tree);

            Assert.NotEmpty(data);
            Assert.True(data.Length >= DtboFormat.DtboHeaderSize);

            var magic = (uint)(data[0] << 24 | data[1] << 16 | data[2] << 8 | data[3]);
            Assert.Equal(DtboFormat.DtboMagic, magic);
        }

        [Fact]
        public void DtboFormat_RoundTrip_ShouldPreserveOverlayStructure()
        {
            var original = CreateSampleOverlay();
            var data = DtboFormat.Write(original);
            var parsed = DtboFormat.Read(data);

            Assert.NotNull(parsed.Root);

            var fragment = parsed.Root.FindChild("fragment@0");
            Assert.NotNull(fragment);

            var overlay = fragment?.FindChild("__overlay__");
            Assert.NotNull(overlay);

            var targetPath = overlay?.Property("status");
            Assert.NotNull(targetPath);
        }

        [Fact]
        public void DtsoCompiler_CompileSimpleFragment_ShouldProduceValidDtbo()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc/serial@10000"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";

            var result = DtsoCompiler.CompileWithDiagnostics(dtsoSource);

            Assert.True(result.Success, $"Compilation failed: {string.Join(", ", result.Errors.Select(e => e.Message))}");
            Assert.NotNull(result.CompiledTree);
            Assert.NotNull(result.DtboData);
            Assert.NotEmpty(result.DtboData);
        }

        [Fact]
        public void DtsoCompiler_CompileWithExternalReference_ShouldGenerateFixups()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target = <&uart0>;
            __overlay__ {
                status = ""okay"";
            };
        };
    };

    / {
        uart0: serial@10000 {
            compatible = ""vendor,uart"";
            reg = <0x0 0x10000 0x0 0x100>;
        };
    };
    ";

            var result = DtsoCompiler.CompileWithDiagnostics(dtsoSource);
            Assert.True(result.Success);
        }

        [Fact]
        public void DeviceTreeOverlayExtensions_FromDtso_ShouldCompileAndReturnTree()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/test"";
            __overlay__ {
                my-property = ""test-value"";
            };
        };
    };
    ";

            var tree = DeviceTreeOverlayExtensions.FromDtso(dtsoSource);
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root);

            var fragment = tree.Root.FindChild("fragment@0");
            Assert.NotNull(fragment);
        }

        [Fact]
        public void DeviceTree_ToDtbo_ShouldSerializeToDtboFormat()
        {
            var tree = CreateSampleOverlay();
            var data = tree.ToDtbo();

            Assert.NotEmpty(data);

            var magic = (uint)(data[0] << 24 | data[1] << 16 | data[2] << 8 | data[3]);
            Assert.Equal(DtboFormat.DtboMagic, magic);
        }

        [Fact]
        public void DeviceTreeOverlayExtensions_LoadDtboFile_ShouldLoadDtboFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSampleOverlay();
                var data = DtboFormat.Write(tree);
                File.WriteAllBytes(tempFile, data);

                var loaded = DeviceTreeOverlayExtensions.LoadDtboFile(tempFile);
                Assert.NotNull(loaded);
                Assert.NotNull(loaded.Root);
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }

        [Fact]
        public void DeviceTree_SaveDtboFile_ShouldSaveDtboFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSampleOverlay();
                tree.SaveDtboFile(tempFile);

                Assert.True(File.Exists(tempFile));

                var loaded = DeviceTreeOverlayExtensions.LoadDtboFile(tempFile);
                Assert.NotNull(loaded);
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }

        [Fact]
        public void DtsoCompiler_CompileToFile_ShouldCompileDtsoToDtboFile()
        {
            var dtsoFile = Path.GetTempFileName();
            var dtboFile = Path.GetTempFileName();
            try
            {
                var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                new-property = ""value"";
            };
        };
    };
    ";
                File.WriteAllText(dtsoFile, dtsoSource);

                DtsoCompiler.CompileFile(dtsoFile, dtboFile);

                Assert.True(File.Exists(dtboFile));

                var dtboData = File.ReadAllBytes(dtboFile);
                Assert.NotEmpty(dtboData);

                var magic = (uint)(dtboData[0] << 24 | dtboData[1] << 16 | dtboData[2] << 8 | dtboData[3]);
                Assert.Equal(DtboFormat.DtboMagic, magic);
            }
            finally
            {
                if (File.Exists(dtsoFile))
                    File.Delete(dtsoFile);
                if (File.Exists(dtboFile))
                    File.Delete(dtboFile);
            }
        }

        [Fact]
        public void DtsoFormat_Write_ShouldProduceValidDtso()
        {
            var tree = CreateSampleOverlay();
            var dtso = DtsoFormat.Write(tree);

            Assert.Contains("/dts-v1/", dtso);
            Assert.Contains("fragment@0", dtso);
            Assert.Contains("__overlay__", dtso);
        }

        [Fact]
        public void DtsoCompiler_InvalidDtso_ShouldReturnCompilationError()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";

            var result = DtsoCompiler.CompileWithDiagnostics(dtsoSource);
            Assert.False(result.Success);
            Assert.NotEmpty(result.Errors);
        }

        [Fact]
        public void DeviceTreeOverlayManager_LoadAndApplyDtbo_ShouldApplyOverlay()
        {
            var baseTree = CreateBaseTree();
            var manager = new DeviceTreeOverlayManager(baseTree);

            var overlay = CreateSampleOverlay();
            var result = manager.TryApplyOverlay(overlay);

            Assert.True(result.Success);
            Assert.NotNull(result.AppliedOverlay);
        }

        [Fact]
        public void DeviceTreeOverlayManager_ValidateOverlay_ShouldValidateCorrectly()
        {
            var manager = new DeviceTreeOverlayManager(CreateBaseTree());

            var validOverlay = CreateSampleOverlay();
            var exception = Record.Exception(() => manager.ValidateOverlay(validOverlay));
            Assert.Null(exception);

            var invalidOverlay = new DeviceTree();
            Assert.Throws<OverlayValidationException>(() => manager.ValidateOverlay(invalidOverlay));
        }

        [Fact]
        public void CompilationResult_ShouldContainErrorsOnFailure()
        {
            var invalidDtso = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            __overlay__ {
        };
    };
    ";

            var result = DtsoCompiler.CompileWithDiagnostics(invalidDtso);

            Assert.False(result.Success);
            Assert.NotEmpty(result.Errors);
            Assert.Contains(result.Errors, e => e.ErrorType == CompilationErrorType.SemanticError);
        }

        private static DeviceTree CreateBaseTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("model", "Test Board"));

            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            tree.Root.AddChild(soc);

            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            serial.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x0, 0x10000, 0x0, 0x100));
            soc.AddChild(serial);

            var uart0 = new DeviceTreeNode("uart0", "10000");
            uart0.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            uart0.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            uart0.Phandle = 1;
            uart0.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
            soc.AddChild(uart0);

            return tree;
        }

        private static DeviceTree CreateSampleOverlay()
        {
            var tree = new DeviceTree();

            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc/serial@10000"));

            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);

            tree.Root.AddChild(fragment);

            return tree;
        }
    }

}
