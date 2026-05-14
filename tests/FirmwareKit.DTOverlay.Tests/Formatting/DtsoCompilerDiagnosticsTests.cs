namespace FirmwareKit.DTOverlay.Tests.Formatting
{
    public class DtsoCompilerExtendedTests
    {
        [Fact]
        public void Compile_SimpleOverlay_ShouldProduceDtbo()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var dtboData = DtsoCompiler.Compile(dtsoSource);
            Assert.NotEmpty(dtboData);
        }

        [Fact]
        public void Compile_OverlayTree_ShouldProduceDtbo()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var dtboData = DtsoCompiler.Compile(tree);
            Assert.NotEmpty(dtboData);
        }

        [Fact]
        public void CompileToTree_ShouldReturnProcessedTree()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoCompiler.CompileToTree(dtsoSource);
            Assert.NotNull(tree);
            Assert.True(tree.Root.Children.Count > 0);
        }

        [Fact]
        public void CompileToTree_OverlayTree_ShouldProcess()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var result = DtsoCompiler.CompileToTree(tree);
            Assert.NotNull(result);
        }

        [Fact]
        public void Compile_InvalidOverlay_NoFragments_ShouldThrow()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "no-fragments"));

            Assert.Throws<OverlayCompilationException>(() => DtsoCompiler.Compile(tree));
        }

        [Fact]
        public void Compile_FragmentWithBothTargetAndTargetPath_ShouldThrow()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 1));
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            Assert.Throws<OverlayCompilationException>(() => DtsoCompiler.Compile(tree));
        }

        [Fact]
        public void Compile_FragmentWithoutTarget_ShouldThrow()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            var overlay = new DeviceTreeNode("__overlay__");
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            Assert.Throws<OverlayCompilationException>(() => DtsoCompiler.Compile(tree));
        }

        [Fact]
        public void Compile_FragmentWithoutOverlayNode_ShouldThrow()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            tree.Root.AddChild(fragment);

            Assert.Throws<OverlayCompilationException>(() => DtsoCompiler.Compile(tree));
        }

        [Fact]
        public void CompileWithDiagnostics_ValidOverlay_ShouldSucceed()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var result = DtsoCompiler.CompileWithDiagnostics(dtsoSource);
            Assert.True(result.Success);
            Assert.NotNull(result.CompiledTree);
            Assert.NotNull(result.DtboData);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void CompileWithDiagnostics_InvalidSyntax_ShouldReturnSyntaxError()
        {
            var dtsoSource = "this is not valid DTSO";
            var result = DtsoCompiler.CompileWithDiagnostics(dtsoSource);
            Assert.False(result.Success);
            Assert.NotEmpty(result.Errors);
        }

        [Fact]
        public void CompileWithDiagnostics_InvalidOverlay_ShouldReturnSemanticError()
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
            Assert.Contains(result.Errors, e => e.ErrorType == CompilationErrorType.SemanticError);
        }

        [Fact]
        public void TryCompile_ValidOverlay_ShouldReturnTree()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                status = ""okay"";
            };
        };
    };
    ";
            var tree = DtsoCompiler.TryCompile(dtsoSource);
            Assert.NotNull(tree);
        }

        [Fact]
        public void TryCompile_InvalidOverlay_ShouldReturnNull()
        {
            var dtsoSource = "this is not valid DTSO";
            var tree = DtsoCompiler.TryCompile(dtsoSource);
            Assert.Null(tree);
        }

        [Fact]
        public void CompileFile_ShouldCompileDtsoToDtboFile()
        {
            var dtsoFile = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.dtso");
            var dtboFile = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.dtbo");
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
                Assert.True(new FileInfo(dtboFile).Length > 0);
            }
            finally
            {
                if (File.Exists(dtsoFile)) File.Delete(dtsoFile);
                if (File.Exists(dtboFile)) File.Delete(dtboFile);
            }
        }

        [Fact]
        public void CompileToFile_ShouldCompileTreeToDtboFile()
        {
            var dtboFile = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.dtbo");
            try
            {
                var tree = new DeviceTree();
                var fragment = new DeviceTreeNode("fragment", "0");
                fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
                var overlay = new DeviceTreeNode("__overlay__");
                overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
                fragment.AddChild(overlay);
                tree.Root.AddChild(fragment);

                DtsoCompiler.CompileToFile(tree, dtboFile);
                Assert.True(File.Exists(dtboFile));
            }
            finally
            {
                if (File.Exists(dtboFile)) File.Delete(dtboFile);
            }
        }

        [Fact]
        public void Compile_OverlayWithPhandle_ShouldAssignPhandles()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                provider {
                    compatible = ""vendor,provider"";
                };
            };
        };
    };
    ";
            var tree = DtsoCompiler.CompileToTree(dtsoSource);
            Assert.NotNull(tree);
        }

        [Fact]
        public void Compile_OverlayWithCellReferences_ShouldProcess()
        {
            var dtsoSource = @"
    /dts-v1/;
    /plugin/;

    / {
        fragment@0 {
            target-path = ""/soc"";
            __overlay__ {
                reg = <0x1000 0x100>;
                interrupts = <0 1>;
            };
        };
    };
    ";
            var dtboData = DtsoCompiler.Compile(dtsoSource);
            Assert.NotEmpty(dtboData);
        }

        [Fact]
        public void Compile_OverlayWithLocalFixupsNode_ShouldProcess()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            var provider = new DeviceTreeNode("provider");
            provider.Phandle = 1;
            provider.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
            overlay.AddChild(provider);
            var consumer = new DeviceTreeNode("consumer");
            consumer.AddProperty(DeviceTreeProperty.CreateCells("clocks", 1, 0));
            overlay.AddChild(consumer);
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var localFixups = new DeviceTreeNode("__local_fixups__");
            tree.Root.AddChild(localFixups);

            var result = DtsoCompiler.CompileToTree(tree);
            Assert.NotNull(result);
        }

        [Fact]
        public void CompilationResult_Properties_ShouldWork()
        {
            var result = new CompilationResult();
            Assert.False(result.Success);
            Assert.Null(result.CompiledTree);
            Assert.Null(result.DtboData);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void CompilationError_Properties_ShouldWork()
        {
            var error = new CompilationError
            {
                Message = "test error",
                ErrorType = CompilationErrorType.SyntaxError
            };
            Assert.Equal("test error", error.Message);
            Assert.Equal(CompilationErrorType.SyntaxError, error.ErrorType);
        }

        [Fact]
        public void Compile_OverlayWithFixupsNode_ShouldProcess()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var fixups = new DeviceTreeNode("__fixups__");
            tree.Root.AddChild(fixups);

            var result = DtsoCompiler.CompileToTree(tree);
            Assert.NotNull(result);
        }

        [Fact]
        public void Compile_OverlayWithSymbolsNode_ShouldProcess()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var symbols = new DeviceTreeNode("__symbols__");
            tree.Root.AddChild(symbols);

            var result = DtsoCompiler.CompileToTree(tree);
            Assert.NotNull(result);
        }

        [Fact]
        public void Compile_OverlayWithTargetByPhandle_ShouldProcess()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment", "0");
            fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 1));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);

            var result = DtsoCompiler.CompileToTree(tree);
            Assert.NotNull(result);
        }
    }

}
