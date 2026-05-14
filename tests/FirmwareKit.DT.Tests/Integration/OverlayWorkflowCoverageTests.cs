namespace FirmwareKit.DT.Tests.Integration
{
    public class OverlayCoverageTests
    {
        #region DtsoCompiler Tests

        [Fact]
        public void DtsoCompiler_Compile_ValidOverlayTree_ProducesDtbo()
        {
            var overlay = CreateSimpleOverlay();
            var data = DtsoCompiler.Compile(overlay);
            Assert.NotEmpty(data);
        }

        [Fact]
        public void DtsoCompiler_Compile_NullSource_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DtsoCompiler.Compile((string)null!));
        }

        [Fact]
        public void DtsoCompiler_CompileToTree_ValidOverlayTree_ReturnsTree()
        {
            var overlay = CreateSimpleOverlay();
            var result = DtsoCompiler.CompileToTree(overlay);
            Assert.NotNull(result);
        }

        [Fact]
        public void DtsoCompiler_CompileToTree_FromString_ReturnsTree()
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
            var result = DtsoCompiler.CompileToTree(dtsoSource);
            Assert.NotNull(result);
        }

        [Fact]
        public void DtsoCompiler_CompileWithDiagnostics_ValidSource_Succeeds()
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
        public void DtsoCompiler_CompileWithDiagnostics_InvalidSource_Fails()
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
        public void DtsoCompiler_CompileWithDiagnostics_SyntaxError_Fails()
        {
            var result = DtsoCompiler.CompileWithDiagnostics("not valid dtso at all {{{{");
            Assert.False(result.Success);
            Assert.NotEmpty(result.Errors);
        }

        [Fact]
        public void DtsoCompiler_TryCompile_ValidSource_ReturnsTree()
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
            var result = DtsoCompiler.TryCompile(dtsoSource);
            Assert.NotNull(result);
        }

        [Fact]
        public void DtsoCompiler_TryCompile_InvalidSource_ReturnsNull()
        {
            var result = DtsoCompiler.TryCompile("invalid");
            Assert.Null(result);
        }

        [Fact]
        public void DtsoCompiler_CompileFile_WritesDtboFile()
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
            status = ""okay"";
        };
    };
};
";
                File.WriteAllText(dtsoFile, dtsoSource);
                DtsoCompiler.CompileFile(dtsoFile, dtboFile);
                Assert.True(File.Exists(dtboFile));
                var data = File.ReadAllBytes(dtboFile);
                Assert.NotEmpty(data);
            }
            finally
            {
                if (File.Exists(dtsoFile)) File.Delete(dtsoFile);
                if (File.Exists(dtboFile)) File.Delete(dtboFile);
            }
        }

        [Fact]
        public void DtsoCompiler_CompileToFile_WritesDtboFile()
        {
            var dtboFile = Path.GetTempFileName();
            try
            {
                var overlay = CreateSimpleOverlay();
                DtsoCompiler.CompileToFile(overlay, dtboFile);
                Assert.True(File.Exists(dtboFile));
                var data = File.ReadAllBytes(dtboFile);
                Assert.NotEmpty(data);
            }
            finally
            {
                if (File.Exists(dtboFile)) File.Delete(dtboFile);
            }
        }

        [Fact]
        public void DtsoCompiler_Compile_NoOverlayContent_Throws()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            Assert.Throws<OverlayCompilationException>(() => DtsoCompiler.Compile(tree));
        }

        [Fact]
        public void DtsoCompiler_Compile_FragmentWithoutTarget_Throws()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            tree.Root.AddChild(fragment);

            Assert.Throws<OverlayCompilationException>(() => DtsoCompiler.Compile(tree));
        }

        [Fact]
        public void DtsoCompiler_Compile_FragmentWithBothTargetAndPath_Throws()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            fragment.AddProperty(DeviceTreeProperty.CreateCells("target", 1));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            tree.Root.AddChild(fragment);

            Assert.Throws<OverlayCompilationException>(() => DtsoCompiler.Compile(tree));
        }

        [Fact]
        public void DtsoCompiler_Compile_FragmentWithoutOverlayNode_Throws()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            tree.Root.AddChild(fragment);

            Assert.Throws<OverlayCompilationException>(() => DtsoCompiler.Compile(tree));
        }

        [Fact]
        public void DtsoCompiler_Compile_WithDirectOverlayNode_Succeeds()
        {
            var tree = new DeviceTree();
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            tree.Root.AddChild(overlayNode);

            var data = DtsoCompiler.Compile(tree);
            Assert.NotEmpty(data);
        }

        [Fact]
        public void DtsoCompiler_Compile_WithFixupsNode_Succeeds()
        {
            var tree = new DeviceTree();
            var fixups = new DeviceTreeNode("__fixups__");
            fixups.AddProperty(DeviceTreeProperty.CreateString("fixup1", "/soc:status:0"));
            tree.Root.AddChild(fixups);

            var data = DtsoCompiler.Compile(tree);
            Assert.NotEmpty(data);
        }

        [Fact]
        public void DtsoCompiler_Compile_WithLocalFixupsNode_Succeeds()
        {
            var tree = new DeviceTree();
            var localFixups = new DeviceTreeNode("__local_fixups__");
            tree.Root.AddChild(localFixups);

            var data = DtsoCompiler.Compile(tree);
            Assert.NotEmpty(data);
        }

        [Fact]
        public void DtsoCompiler_Compile_FragmentUnderscoreName_Succeeds()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment_0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            tree.Root.AddChild(fragment);

            var data = DtsoCompiler.Compile(tree);
            Assert.NotEmpty(data);
        }

        [Fact]
        public void DtsoCompiler_Compile_PlainFragmentName_Succeeds()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            tree.Root.AddChild(fragment);

            var data = DtsoCompiler.Compile(tree);
            Assert.NotEmpty(data);
        }

        [Fact]
        public void OverlayCompilationException_Message_IsPreserved()
        {
            var ex = new OverlayCompilationException("test message");
            Assert.Equal("test message", ex.Message);
        }

        [Fact]
        public void OverlayCompilationException_WithInner_PreservesInner()
        {
            var inner = new InvalidOperationException("inner");
            var ex = new OverlayCompilationException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Same(inner, ex.InnerException);
        }

        [Fact]
        public void CompilationResult_Defaults_AreCorrect()
        {
            var result = new CompilationResult();
            Assert.False(result.Success);
            Assert.Null(result.CompiledTree);
            Assert.Null(result.DtboData);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void CompilationError_Properties_AreSet()
        {
            var error = new CompilationError
            {
                Message = "test error",
                ErrorType = CompilationErrorType.SemanticError
            };
            Assert.Equal("test error", error.Message);
            Assert.Equal(CompilationErrorType.SemanticError, error.ErrorType);
        }

        [Fact]
        public void CompilationErrorType_Values_Exist()
        {
            Assert.True(Enum.IsDefined(typeof(CompilationErrorType), CompilationErrorType.SyntaxError));
            Assert.True(Enum.IsDefined(typeof(CompilationErrorType), CompilationErrorType.SemanticError));
            Assert.True(Enum.IsDefined(typeof(CompilationErrorType), CompilationErrorType.ValidationError));
            Assert.True(Enum.IsDefined(typeof(CompilationErrorType), CompilationErrorType.UnknownError));
        }

        #endregion

        #region MergeConflictDetector Tests

        [Fact]
        public void MergeConflictDetector_DetectConflicts_LabelCollision_Detects()
        {
            var source = new DeviceTree();
            var sourceNode = new DeviceTreeNode("node1");
            sourceNode.AddLabel("mylabel");
            source.Root.AddChild(sourceNode);

            var target = new DeviceTree();
            var targetNode = new DeviceTreeNode("node2");
            targetNode.AddLabel("mylabel");
            target.Root.AddChild(targetNode);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.LabelCollision);
        }

        [Fact]
        public void MergeConflictDetector_DetectConflicts_NoLabelCollision_NoDetects()
        {
            var source = new DeviceTree();
            var sourceNode = new DeviceTreeNode("node1");
            sourceNode.AddLabel("label1");
            source.Root.AddChild(sourceNode);

            var target = new DeviceTree();
            var targetNode = new DeviceTreeNode("node2");
            targetNode.AddLabel("label2");
            target.Root.AddChild(targetNode);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.LabelCollision);
        }

        [Fact]
        public void MergeConflictDetector_DetectOverlayConflicts_LabelCollision_WithSymbolsNode()
        {
            var baseTree = new DeviceTree();
            var baseSymbols = new DeviceTreeNode("__symbols__");
            baseSymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/soc/serial@10000"));
            baseTree.Root.AddChild(baseSymbols);

            var overlay = new DeviceTree();
            var overlaySymbols = new DeviceTreeNode("__symbols__");
            overlaySymbols.AddProperty(DeviceTreeProperty.CreateString("uart0", "/soc/serial@20000"));
            overlay.Root.AddChild(overlaySymbols);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.LabelCollision);
        }

        [Fact]
        public void MergeConflictDetector_DetectOverlayConflicts_PropertyOverwrite_FragmentStructure()
        {
            var baseTree = new DeviceTree();
            var baseNode = new DeviceTreeNode("base-node");
            baseNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "old"));
            baseTree.Root.AddChild(baseNode);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/base-node"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "new"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.PropertyOverwrite);
        }

        [Fact]
        public void MergeConflictDetector_DetectOverlayConflicts_NoOverwrite_NoConflict()
        {
            var baseTree = new DeviceTree();
            var baseNode = new DeviceTreeNode("base-node");
            baseNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "same"));
            baseTree.Root.AddChild(baseNode);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/base-node"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "same"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.PropertyOverwrite);
        }

        [Fact]
        public void MergeConflictDetector_DetectOverlayConflicts_NewProperty_NoConflict()
        {
            var baseTree = new DeviceTree();
            var baseNode = new DeviceTreeNode("base-node");
            baseTree.Root.AddChild(baseNode);

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/base-node"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("new-prop", "value"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.PropertyOverwrite);
        }

        [Fact]
        public void MergeConflictDetector_DetectOverlayConflicts_PhandleCollision_Detects()
        {
            var baseTree = new DeviceTree();
            var baseNode = new DeviceTreeNode("base-node");
            baseNode.Phandle = 5;
            baseTree.Root.AddChild(baseNode);

            var overlay = new DeviceTree();
            var overlayNode = new DeviceTreeNode("overlay-node");
            overlayNode.Phandle = 5;
            overlay.Root.AddChild(overlayNode);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.PhandleCollision);
        }

        [Fact]
        public void MergeConflictDetector_DetectOverlayConflicts_NoSymbolsNode_NoLabelConflicts()
        {
            var baseTree = new DeviceTree();
            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectOverlayConflicts(overlay, baseTree);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.LabelCollision);
        }

        [Fact]
        public void MergeConflictDetector_DetectConflicts_MemoryReservationOverlap_Detects()
        {
            var source = new DeviceTree();
            source.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));

            var target = new DeviceTree();
            target.MemoryReservations.Add(new MemoryReservation(0x1050, 0x100));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.MemoryReservationOverlap);
        }

        [Fact]
        public void MergeConflictDetector_DetectConflicts_NoOverlap_NoConflict()
        {
            var source = new DeviceTree();
            source.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));

            var target = new DeviceTree();
            target.MemoryReservations.Add(new MemoryReservation(0x2000, 0x100));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.MemoryReservationOverlap);
        }

        [Fact]
        public void MergeConflictDetector_DetectConflicts_PropertyConflict_Detects()
        {
            var source = new DeviceTree();
            source.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "source"));

            var target = new DeviceTree();
            target.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "target"));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.IncompatiblePropertyValue);
        }

        [Fact]
        public void MergeConflictDetector_DetectConflicts_SamePropertyValue_NoConflict()
        {
            var source = new DeviceTree();
            source.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "same"));

            var target = new DeviceTree();
            target.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "same"));

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.DoesNotContain(conflicts, c => c.Type == MergeConflictType.IncompatiblePropertyValue && c.PropertyName == "compatible");
        }

        [Fact]
        public void MergeConflictDetector_DetectConflicts_NestedPropertyConflict_Detects()
        {
            var source = new DeviceTree();
            var sourceChild = new DeviceTreeNode("child");
            sourceChild.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            source.Root.AddChild(sourceChild);

            var target = new DeviceTree();
            var targetChild = new DeviceTreeNode("child");
            targetChild.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            target.Root.AddChild(targetChild);

            var detector = new MergeConflictDetector();
            var conflicts = detector.DetectConflicts(source, target);
            Assert.Contains(conflicts, c => c.Type == MergeConflictType.IncompatiblePropertyValue && c.PropertyName == "status");
        }

        [Fact]
        public void MergeConflict_ToString_AllTypes_ProduceOutput()
        {
            var propertyOverwrite = new MergeConflict(MergeConflictType.PropertyOverwrite, "/node", "prop");
            Assert.Contains("Property overwrite", propertyOverwrite.ToString());

            var nodeOverwrite = new MergeConflict(MergeConflictType.NodeOverwrite, "/node");
            Assert.Contains("Node overwrite", nodeOverwrite.ToString());

            var phandleCollision = new MergeConflict(MergeConflictType.PhandleCollision, "/node",
                sourceDescription: "src", targetDescription: "tgt");
            Assert.Contains("Phandle collision", phandleCollision.ToString());

            var labelCollision = new MergeConflict(MergeConflictType.LabelCollision, "/node",
                sourceValue: "label1");
            Assert.Contains("Label collision", labelCollision.ToString());

            var memOverlap = new MergeConflict(MergeConflictType.MemoryReservationOverlap, "/",
                sourceValue: 0x1000UL);
            Assert.Contains("Memory reservation overlap", memOverlap.ToString());

            var incompatible = new MergeConflict(MergeConflictType.IncompatiblePropertyValue, "/node",
                "prop", sourceValue: "a", targetValue: "b");
            Assert.Contains("Incompatible property value", incompatible.ToString());
        }

        [Fact]
        public void MergeConflict_Properties_AllSet()
        {
            var conflict = new MergeConflict(
                MergeConflictType.PropertyOverwrite,
                "/test/path",
                "compatible",
                "source desc",
                "target desc",
                "source val",
                "target val");

            Assert.Equal(MergeConflictType.PropertyOverwrite, conflict.Type);
            Assert.Equal("/test/path", conflict.Path);
            Assert.Equal("compatible", conflict.PropertyName);
            Assert.Equal("source desc", conflict.SourceDescription);
            Assert.Equal("target desc", conflict.TargetDescription);
            Assert.Equal("source val", conflict.SourceValue);
            Assert.Equal("target val", conflict.TargetValue);
        }

        [Fact]
        public void MergeConflictType_AllValues_AreDefined()
        {
            Assert.True(Enum.IsDefined(typeof(MergeConflictType), MergeConflictType.PropertyOverwrite));
            Assert.True(Enum.IsDefined(typeof(MergeConflictType), MergeConflictType.NodeOverwrite));
            Assert.True(Enum.IsDefined(typeof(MergeConflictType), MergeConflictType.PhandleCollision));
            Assert.True(Enum.IsDefined(typeof(MergeConflictType), MergeConflictType.LabelCollision));
            Assert.True(Enum.IsDefined(typeof(MergeConflictType), MergeConflictType.MemoryReservationOverlap));
            Assert.True(Enum.IsDefined(typeof(MergeConflictType), MergeConflictType.IncompatiblePropertyValue));
        }

        #endregion

        #region DeviceTreeOverlayManager Tests

        private DeviceTree CreateManagerBaseTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var soc = new DeviceTreeNode("soc", "0");
            soc.AddProperty(DeviceTreeProperty.CreateString("compatible", "simple-bus"));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            soc.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var serial = new DeviceTreeNode("serial", "10000");
            serial.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,uart"));
            serial.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            soc.AddChild(serial);

            tree.Root.AddChild(soc);
            return tree;
        }

        private DeviceTree CreateManagerOverlayTree()
        {
            var tree = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));
            var overlay = new DeviceTreeNode("__overlay__");
            overlay.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlay);
            tree.Root.AddChild(fragment);
            return tree;
        }

        [Fact]
        public void OverlayManager_Constructor_NullBaseTree_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DeviceTreeOverlayManager(null!));
        }

        [Fact]
        public void OverlayManager_Constructor_ValidBaseTree_Succeeds()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            Assert.Same(tree, manager.BaseTree);
        }

        [Fact]
        public void OverlayManager_LoadDtbo_ValidData_ReturnsAppliedOverlay()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);

            var applied = manager.LoadDtbo(dtboData, "test-overlay");
            Assert.NotNull(applied);
            Assert.Equal("test-overlay", applied.Name);
            Assert.False(applied.IsApplied);
        }

        [Fact]
        public void OverlayManager_LoadDtso_ValidSource_ReturnsAppliedOverlay()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var dtsText = @"/dts-v1/;
/ {
    compatible = ""vendor,board"";
    fragment@0 {
        target-path = ""/soc@0/serial@10000"";
        __overlay__ {
            status = ""okay"";
        };
    };
};";

            var applied = manager.LoadDtso(dtsText, "dts-overlay");
            Assert.NotNull(applied);
            Assert.Equal("dts-overlay", applied.Name);
        }

        [Fact]
        public void OverlayManager_Apply_ValidOverlay_Succeeds()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            Assert.True(applied.IsApplied);
            Assert.NotNull(applied.AppliedAt);
        }

        [Fact]
        public void OverlayManager_Apply_NullOverlay_Throws()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            Assert.Throws<ArgumentNullException>(() => manager.Apply(null!));
        }

        [Fact]
        public void OverlayManager_Apply_AlreadyApplied_Throws()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            Assert.Throws<OverlayManagementException>(() => manager.Apply(applied));
        }

        [Fact]
        public void OverlayManager_Revert_AppliedOverlay_Succeeds()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            manager.Revert(applied);
            Assert.False(applied.IsApplied);
        }

        [Fact]
        public void OverlayManager_Revert_NotApplied_Throws()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            Assert.Throws<OverlayManagementException>(() => manager.Revert(applied));
        }

        [Fact]
        public void OverlayManager_Revert_Null_Throws()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            Assert.Throws<ArgumentNullException>(() => manager.Revert(null!));
        }

        [Fact]
        public void OverlayManager_RevertAll_RevertsAllOverlays()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);

            var applied1 = manager.LoadDtbo(dtboData, "overlay1");
            var applied2 = manager.LoadDtbo(dtboData, "overlay2");

            manager.Apply(applied1);
            manager.Apply(applied2);

            manager.RevertAll();
            Assert.False(applied1.IsApplied);
            Assert.False(applied2.IsApplied);
        }

        [Fact]
        public void OverlayManager_AppliedOverlays_ReturnsOnlyApplied()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);

            var applied1 = manager.LoadDtbo(dtboData, "overlay1");
            var applied2 = manager.LoadDtbo(dtboData, "overlay2");

            manager.Apply(applied1);

            Assert.Single(manager.AppliedOverlays);
            Assert.Equal("overlay1", manager.AppliedOverlays[0].Name);
        }

        [Fact]
        public void OverlayManager_TryApply_Valid_ReturnsTrue()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            var result = manager.TryApply(applied);
            Assert.True(result);
        }

        [Fact]
        public void OverlayManager_TryApply_AlreadyApplied_ReturnsFalse()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            var result = manager.TryApply(applied);
            Assert.False(result);
        }

        [Fact]
        public void OverlayManager_TryApplyOverlay_Valid_ReturnsSuccess()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var result = manager.TryApplyOverlay(overlayTree, "test-overlay");
            Assert.True(result.Success);
            Assert.NotNull(result.AppliedOverlay);
        }

        [Fact]
        public void OverlayManager_TryApplyOverlay_Invalid_ReturnsFailure()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var invalidOverlay = new DeviceTree();
            invalidOverlay.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "no-fragments"));

            var result = manager.TryApplyOverlay(invalidOverlay, "invalid");
            Assert.False(result.Success);
            Assert.Equal(OverlayErrorType.ValidationError, result.ErrorType);
        }

        [Fact]
        public void OverlayManager_Remove_AppliedOverlay_RevertsAndRemoves()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            manager.Apply(applied);
            manager.Remove(applied);

            Assert.False(applied.IsApplied);
            Assert.Empty(manager.AppliedOverlays);
        }

        [Fact]
        public void OverlayManager_Remove_Null_Throws()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            Assert.Throws<ArgumentNullException>(() => manager.Remove(null!));
        }

        [Fact]
        public void OverlayManager_Clear_RemovesAllOverlays()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "overlay1");
            manager.Apply(applied);

            manager.Clear();
            Assert.Empty(manager.AppliedOverlays);
        }

        [Fact]
        public void OverlayManager_GetOverlay_ByName_FindsOverlay()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");
            manager.Apply(applied);

            var found = manager.GetOverlay("test-overlay");
            Assert.NotNull(found);
            Assert.Equal("test-overlay", found.Name);
        }

        [Fact]
        public void OverlayManager_GetOverlay_NotFound_ReturnsNull()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            Assert.Null(manager.GetOverlay("nonexistent"));
        }

        [Fact]
        public void OverlayManager_HasOverlay_Existing_ReturnsTrue()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");
            manager.Apply(applied);

            Assert.True(manager.HasOverlay("test-overlay"));
        }

        [Fact]
        public void OverlayManager_HasOverlay_NonExisting_ReturnsFalse()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            Assert.False(manager.HasOverlay("nonexistent"));
        }

        [Fact]
        public void OverlayManager_CreateSnapshot_CapturesState()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var snapshot = manager.CreateSnapshot();
            Assert.NotNull(snapshot);
            Assert.True(snapshot.BaseTreeData.Length > 0);
        }

        [Fact]
        public void OverlayManager_ValidateOverlay_Valid_NoThrow()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var overlayTree = CreateManagerOverlayTree();
            manager.ValidateOverlay(overlayTree);
        }

        [Fact]
        public void OverlayManager_ValidateOverlay_Invalid_Throws()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var invalidOverlay = new DeviceTree();
            Assert.Throws<OverlayValidationException>(() => manager.ValidateOverlay(invalidOverlay));
        }

        [Fact]
        public void OverlayManager_Export_WritesFile()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var tempFile = Path.GetTempFileName();
            try
            {
                manager.Export(tempFile);
                Assert.True(File.Exists(tempFile));
                Assert.True(new FileInfo(tempFile).Length > 0);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void OverlayManager_GetOverlaysByName_FindsMatching()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);

            var applied1 = manager.LoadDtbo(dtboData, "uart-overlay");
            var applied2 = manager.LoadDtbo(dtboData, "i2c-overlay");

            manager.Apply(applied1);
            manager.Apply(applied2);

            var found = manager.GetOverlaysByName("overlay").ToList();
            Assert.Equal(2, found.Count);
        }

        [Fact]
        public void OverlayManagementException_Message_IsPreserved()
        {
            var ex = new OverlayManagementException("test error");
            Assert.Equal("test error", ex.Message);
        }

        [Fact]
        public void OverlayManagementException_WithInner_PreservesInner()
        {
            var inner = new InvalidOperationException("inner");
            var ex = new OverlayManagementException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Same(inner, ex.InnerException);
        }

        [Fact]
        public void OverlayValidationException_Message_IsPreserved()
        {
            var ex = new OverlayValidationException("validation error");
            Assert.Equal("validation error", ex.Message);
        }

        [Fact]
        public void OverlayValidationException_WithInner_PreservesInner()
        {
            var inner = new InvalidOperationException("inner");
            var ex = new OverlayValidationException("outer", inner);
            Assert.Equal("outer", ex.Message);
            Assert.Same(inner, ex.InnerException);
        }

        [Fact]
        public void OverlayApplyResult_Success_PropertiesCorrect()
        {
            var result = new OverlayApplyResult
            {
                Success = true,
                ErrorType = OverlayErrorType.None
            };
            Assert.True(result.Success);
            Assert.Equal(OverlayErrorType.None, result.ErrorType);
        }

        [Fact]
        public void OverlayApplyResult_Failure_HasErrorMessage()
        {
            var result = new OverlayApplyResult
            {
                Success = false,
                ErrorMessage = "test error",
                ErrorType = OverlayErrorType.ApplyError
            };
            Assert.False(result.Success);
            Assert.Equal("test error", result.ErrorMessage);
            Assert.Equal(OverlayErrorType.ApplyError, result.ErrorType);
        }

        [Fact]
        public void DeviceTreeSnapshot_RestoreBaseTree_ReturnsValidTree()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var snapshot = manager.CreateSnapshot();

            var restored = snapshot.RestoreBaseTree();
            Assert.NotNull(restored);
        }

        [Fact]
        public void DeviceTreeSnapshot_RestoreOverlays_NoOverlays_ReturnsEmpty()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var snapshot = manager.CreateSnapshot();

            var overlays = snapshot.RestoreOverlays();
            Assert.Empty(overlays);
        }

        [Fact]
        public void DeviceTreeSnapshot_SaveAndLoad_RoundTrips()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);
            var snapshot = manager.CreateSnapshot();

            var tempFile = Path.GetTempFileName();
            try
            {
                snapshot.Save(tempFile);
                Assert.True(File.Exists(tempFile));

                var loaded = DeviceTreeSnapshot.Load(tempFile);
                Assert.Equal(snapshot.BaseTreeData.Length, loaded.BaseTreeData.Length);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void AppliedOverlay_Properties_AreSet()
        {
            var tree = CreateManagerBaseTree();
            var manager = new DeviceTreeOverlayManager(tree);

            var overlayTree = CreateManagerOverlayTree();
            var dtboData = DtboFormat.Write(overlayTree);
            var applied = manager.LoadDtbo(dtboData, "test-overlay");

            Assert.Equal("test-overlay", applied.Name);
            Assert.NotNull(applied.Tree);
            Assert.False(applied.IsApplied);
            Assert.Null(applied.AppliedAt);
        }

        [Fact]
        public void OverlayErrorType_AllValues_AreDefined()
        {
            Assert.True(Enum.IsDefined(typeof(OverlayErrorType), OverlayErrorType.None));
            Assert.True(Enum.IsDefined(typeof(OverlayErrorType), OverlayErrorType.ValidationError));
            Assert.True(Enum.IsDefined(typeof(OverlayErrorType), OverlayErrorType.ApplyError));
            Assert.True(Enum.IsDefined(typeof(OverlayErrorType), OverlayErrorType.ManagementError));
            Assert.True(Enum.IsDefined(typeof(OverlayErrorType), OverlayErrorType.ResolveError));
        }

        #endregion

        #region DtboFormat Tests

        [Fact]
        public void DtboFormat_Write_ProducesValidHeader()
        {
            var tree = CreateSimpleOverlay();
            var data = DtboFormat.Write(tree);
            Assert.NotEmpty(data);
            Assert.True(data.Length >= DtboFormat.DtboHeaderSize);

            var magic = (uint)(data[0] << 24 | data[1] << 16 | data[2] << 8 | data[3]);
            Assert.Equal(DtboFormat.DtboMagic, magic);
        }

        [Fact]
        public void DtboFormat_RoundTrip_PreservesStructure()
        {
            var original = CreateSimpleOverlay();
            var data = DtboFormat.Write(original);
            var parsed = DtboFormat.Read(data);

            Assert.NotNull(parsed.Root);
            var fragment = parsed.Root.FindChild("fragment@0");
            Assert.NotNull(fragment);
        }

        [Fact]
        public void DtboFormat_DtboMagic_IsCorrect()
        {
            Assert.Equal(0xD00DFEEDu, DtboFormat.DtboMagic);
        }

        [Fact]
        public void DtboFormat_DtboHeaderSize_IsPositive()
        {
            Assert.True(DtboFormat.DtboHeaderSize > 0);
        }

        #endregion

        #region DtsoFormat Tests

        [Fact]
        public void DtsoFormat_Write_ProducesValidDtso()
        {
            var tree = CreateSimpleOverlay();
            var dtso = DtsoFormat.Write(tree);
            Assert.Contains("/dts-v1/", dtso);
            Assert.Contains("fragment@0", dtso);
            Assert.Contains("__overlay__", dtso);
        }

        [Fact]
        public void DtsoFormat_Parse_ValidDtso_ReturnsTree()
        {
            var dtso = @"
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
            var tree = DtsoFormat.Parse(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void DtsoFormat_Parse_NullText_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DtsoFormat.Parse(null!));
        }

        [Fact]
        public void DtsoFormat_RoundTrip_PreservesOverlay()
        {
            var original = CreateSimpleOverlay();
            var dtso = DtsoFormat.Write(original);
            var parsed = DtsoFormat.Parse(dtso);
            Assert.NotNull(parsed.Root);
        }

        #endregion

        #region DeviceTreeOverlayExtensions Tests

        [Fact]
        public void DeviceTreeOverlayExtensions_FromDtso_ReturnsTree()
        {
            var dtso = @"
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
            var tree = DeviceTreeOverlayExtensions.FromDtso(dtso);
            Assert.NotNull(tree);
        }

        [Fact]
        public void DeviceTreeOverlayExtensions_LoadDtboFile_LoadsFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSimpleOverlay();
                var data = DtboFormat.Write(tree);
                File.WriteAllBytes(tempFile, data);

                var loaded = DeviceTreeOverlayExtensions.LoadDtboFile(tempFile);
                Assert.NotNull(loaded);
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void DeviceTree_SaveDtboFile_SavesFile()
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                var tree = CreateSimpleOverlay();
                tree.SaveDtboFile(tempFile);
                Assert.True(File.Exists(tempFile));
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Fact]
        public void DeviceTree_ToDtbo_ProducesValidData()
        {
            var tree = CreateSimpleOverlay();
            var data = tree.ToDtbo();
            Assert.NotEmpty(data);

            var magic = (uint)(data[0] << 24 | data[1] << 16 | data[2] << 8 | data[3]);
            Assert.Equal(DtboFormat.DtboMagic, magic);
        }

        #endregion

        #region DeviceTreeOverlay Apply Tests

        [Fact]
        public void DeviceTreeOverlay_Apply_TargetPath_MergesProperties()
        {
            var baseTree = CreateManagerBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0/serial@10000"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            var serial = baseTree.FindNode("soc@0/serial@10000");
            Assert.NotNull(serial);
            Assert.Equal("okay", serial.Property("status")?.AsString());
        }

        [Fact]
        public void DeviceTreeOverlay_Apply_NullBase_Throws()
        {
            var overlay = new DeviceTree();
            Assert.Throws<ArgumentNullException>(() => DeviceTreeOverlay.Apply(null!, overlay));
        }

        [Fact]
        public void DeviceTreeOverlay_Apply_NullOverlay_Throws()
        {
            var baseTree = CreateManagerBaseTree();
            Assert.Throws<ArgumentNullException>(() => DeviceTreeOverlay.Apply(baseTree, null!));
        }

        [Fact]
        public void DeviceTreeOverlay_Apply_DirectOverlayNode_MergesToRoot()
        {
            var baseTree = CreateManagerBaseTree();

            var overlay = new DeviceTree();
            var overlayNode = new DeviceTreeNode("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("model", "Updated Board"));
            overlay.Root.AddChild(overlayNode);

            baseTree.ApplyOverlay(overlay);
            Assert.Equal("Updated Board", baseTree.Root.Property("model")?.AsString());
        }

        [Fact]
        public void DeviceTreeOverlay_Apply_AddsNewChildNodes()
        {
            var baseTree = CreateManagerBaseTree();

            var overlay = new DeviceTree();
            var fragment = new DeviceTreeNode("fragment@0");
            fragment.AddProperty(DeviceTreeProperty.CreateString("target-path", "/soc@0"));
            var overlayNode = new DeviceTreeNode("__overlay__");
            var newDevice = new DeviceTreeNode("new-device", "20000");
            newDevice.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,new"));
            overlayNode.AddChild(newDevice);
            fragment.AddChild(overlayNode);
            overlay.Root.AddChild(fragment);

            baseTree.ApplyOverlay(overlay);

            var soc = baseTree.FindNode("soc@0");
            Assert.NotNull(soc);
            var newDev = soc.FindChildByFullName("new-device@20000");
            Assert.NotNull(newDev);
        }

        #endregion

        #region Helper Methods

        private static DeviceTree CreateSimpleOverlay()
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

        #endregion
    }
}
