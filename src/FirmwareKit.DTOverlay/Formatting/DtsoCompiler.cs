using FirmwareKit.DT.Models;

namespace FirmwareKit.DTOverlay.Formatting
{
    /// <summary>
    /// Compiles Device Tree Source Overlay (DTSO) into Device Tree Blob Overlay (DTBO) format.
    /// <para>将设备树源叠加层（DTSO）编译为设备树二进制叠加层（DTBO）格式。</para>
    /// </summary>
    public static class DtsoCompiler
    {
        /// <summary>
        /// Compiles a DTSO source string into DTBO binary data.
        /// <para>将 DTSO 源字符串编译为 DTBO 二进制数据。</para>
        /// </summary>
        /// <param name="dtsoSource">The DTSO source text.<para>DTSO 源文本。</para></param>
        /// <returns>The compiled DTBO binary data.<para>编译后的 DTBO 二进制数据。</para></returns>
        public static byte[] Compile(string dtsoSource)
        {
            var tree = DtsoFormat.Parse(dtsoSource);
            return Compile(tree);
        }

        /// <summary>
        /// Compiles an overlay Device Tree into DTBO binary data.
        /// <para>将叠加层设备树编译为 DTBO 二进制数据。</para>
        /// </summary>
        /// <param name="overlayTree">The overlay Device Tree.<para>叠加层设备树。</para></param>
        /// <returns>The compiled DTBO binary data.<para>编译后的 DTBO 二进制数据。</para></returns>
        public static byte[] Compile(DeviceTree overlayTree)
        {
            ValidateOverlayForCompilation(overlayTree);

            ProcessFragmentReferences(overlayTree);

            GenerateFixupsAndLocalFixups(overlayTree);

            AssignPhandles(overlayTree);

            return DtboFormat.Write(overlayTree);
        }

        /// <summary>
        /// Compiles a DTSO source string into an overlay Device Tree.
        /// <para>将 DTSO 源字符串编译为叠加层设备树。</para>
        /// </summary>
        /// <param name="dtsoSource">The DTSO source text.<para>DTSO 源文本。</para></param>
        /// <returns>The compiled overlay Device Tree.<para>编译后的叠加层设备树。</para></returns>
        public static DeviceTree CompileToTree(string dtsoSource)
        {
            var tree = DtsoFormat.Parse(dtsoSource);
            return CompileToTree(tree);
        }

        /// <summary>
        /// Processes an overlay Device Tree for compilation without generating binary output.
        /// <para>处理叠加层设备树以进行编译，不生成二进制输出。</para>
        /// </summary>
        /// <param name="overlayTree">The overlay Device Tree.<para>叠加层设备树。</para></param>
        /// <returns>The processed overlay Device Tree.<para>处理后的叠加层设备树。</para></returns>
        public static DeviceTree CompileToTree(DeviceTree overlayTree)
        {
            ValidateOverlayForCompilation(overlayTree);

            ProcessFragmentReferences(overlayTree);

            GenerateFixupsAndLocalFixups(overlayTree);

            AssignPhandles(overlayTree);

            return overlayTree;
        }

        /// <summary>
        /// Compiles a DTSO file to a DTBO file.
        /// <para>将 DTSO 文件编译为 DTBO 文件。</para>
        /// </summary>
        /// <param name="inputPath">The path to the input DTSO file.<para>输入 DTSO 文件的路径。</para></param>
        /// <param name="outputPath">The path to the output DTBO file.<para>输出 DTBO 文件的路径。</para></param>
        public static void CompileFile(string inputPath, string outputPath)
        {
            var dtsoSource = File.ReadAllText(inputPath);
            var dtboData = Compile(dtsoSource);
            File.WriteAllBytes(outputPath, dtboData);
        }

        /// <summary>
        /// Compiles an overlay Device Tree to a DTBO file.
        /// <para>将叠加层设备树编译为 DTBO 文件。</para>
        /// </summary>
        /// <param name="overlayTree">The overlay Device Tree.<para>叠加层设备树。</para></param>
        /// <param name="outputPath">The path to the output DTBO file.<para>输出 DTBO 文件的路径。</para></param>
        public static void CompileToFile(DeviceTree overlayTree, string outputPath)
        {
            var dtboData = Compile(overlayTree);
            File.WriteAllBytes(outputPath, dtboData);
        }

        private static void ValidateOverlayForCompilation(DeviceTree tree)
        {
            bool hasOverlayContent = tree.Root.Children.Any(c =>
                c.Name == "__overlay__" ||
                c.Name.StartsWith("fragment@") ||
                c.Name == "fragment" ||
                c.Name.StartsWith("fragment_") ||
                c.Name == "__fixups__" ||
                c.Name == "__local_fixups__");

            if (!hasOverlayContent)
            {
                throw new OverlayCompilationException(
                    "DTSO overlay must contain at least one fragment, __overlay__, __fixups__, or __local_fixups__ node");
            }

            foreach (var fragment in tree.Root.Children.Where(c =>
                c.Name == "fragment" || c.Name.StartsWith("fragment@") || c.Name.StartsWith("fragment_")))
            {
                ValidateFragment(fragment);
            }
        }

        private static void ValidateFragment(DeviceTreeNode fragment)
        {
            var targetProp = fragment.Property("target");
            var targetPathProp = fragment.Property("target-path");

            if (targetProp is null && targetPathProp is null)
            {
                throw new OverlayCompilationException(
                    $"Fragment '{fragment.Name}' must have either 'target' or 'target-path' property");
            }

            if (targetProp is not null && targetPathProp is not null)
            {
                throw new OverlayCompilationException(
                    $"Fragment '{fragment.Name}' cannot have both 'target' and 'target-path' properties");
            }

            var overlayNode = fragment.FindChild("__overlay__");
            if (overlayNode is null)
            {
                throw new OverlayCompilationException(
                    $"Fragment '{fragment.Name}' must contain an '__overlay__' child node");
            }
        }

        private static void ProcessFragmentReferences(DeviceTree tree)
        {
            var fragments = tree.Root.Children.Where(c =>
                c.Name == "fragment" || c.Name.StartsWith("fragment@") || c.Name.StartsWith("fragment_")).ToList();

            foreach (var fragment in fragments)
            {
                ProcessFragmentLocalFixups(fragment, tree);
            }
        }

        private static void ProcessFragmentLocalFixups(DeviceTreeNode fragment, DeviceTree tree)
        {
            var overlayNode = fragment.FindChild("__overlay__");
            if (overlayNode is null)
                return;

            var localFixupsNode = tree.Root.FindChild("__local_fixups__");
            if (localFixupsNode is null)
            {
                localFixupsNode = new DeviceTreeNode("__local_fixups__");
                tree.Root.AddChild(localFixupsNode);
            }

            CollectLocalFixups(overlayNode, overlayNode.Path, localFixupsNode);
        }

        private static void CollectLocalFixups(DeviceTreeNode node, string basePath, DeviceTreeNode localFixupsNode)
        {
            foreach (var prop in node.Properties)
            {
                if (NeedsLocalFixup(prop))
                {
                    var fixupNode = new DeviceTreeNode(Path.GetFileName(basePath.TrimStart('/')));
                    var offsetProp = DeviceTreeProperty.CreateCells(prop.Name, 0);
                    fixupNode.AddProperty(offsetProp);
                    localFixupsNode.AddChild(fixupNode);
                }
            }

            foreach (var child in node.Children)
            {
                CollectLocalFixups(child, $"{basePath}/{child.FullName}", localFixupsNode);
            }
        }

        private static bool NeedsLocalFixup(DeviceTreeProperty prop)
        {
            var data = prop.AsBytes();
            if (data.Length < 4)
                return false;

            for (int i = 0; i < data.Length; i += 4)
            {
                if (i + 4 <= data.Length)
                {
                    var value = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan().Slice(i));
                    if (value >= 0x80000000)
                        return true;
                }
            }

            return false;
        }

        private static void GenerateFixupsAndLocalFixups(DeviceTree tree)
        {
            var symbolsNode = tree.Root.FindChild("__symbols__");
            if (symbolsNode is null)
            {
                symbolsNode = new DeviceTreeNode("__symbols__");
                tree.Root.AddChild(symbolsNode);
            }

            var fixupsNode = tree.Root.FindChild("__fixups__");
            if (fixupsNode is null)
            {
                fixupsNode = new DeviceTreeNode("__fixups__");
                tree.Root.AddChild(fixupsNode);
            }

            var fragments = tree.Root.Children.Where(c =>
                c.Name == "fragment" || c.Name.StartsWith("fragment@") || c.Name.StartsWith("fragment_")).ToList();

            int fixupIndex = 0;
            foreach (var fragment in fragments)
            {
                var overlayNode = fragment.FindChild("__overlay__");
                if (overlayNode is null)
                    continue;

                var targetPathProp = fragment.Property("target-path");
                if (targetPathProp is not null)
                {
                    var targetPath = targetPathProp.AsString();
                    GenerateExternalFixups(overlayNode, targetPath, symbolsNode, fixupsNode, ref fixupIndex);
                }
            }
        }

        private static void GenerateExternalFixups(DeviceTreeNode overlayNode, string targetPath,
            DeviceTreeNode symbolsNode, DeviceTreeNode fixupsNode, ref int fixupIndex)
        {
            foreach (var prop in overlayNode.Properties)
            {
                var data = prop.AsBytes();
                if (data.Length >= 4)
                {
                    for (int i = 0; i + 4 <= data.Length; i += 4)
                    {
                        var value = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan().Slice(i));
                        if (value >= 0x80000000)
                        {
                            var fixupLabel = $"fixup_{fixupIndex++}";
                            var offset = i;

                            var fixupValue = $"{targetPath}:{prop.Name}:{offset}";
                            fixupsNode.AddProperty(DeviceTreeProperty.CreateString(fixupLabel, fixupValue));

                            var symbolPath = ResolveOverlayNodePath(overlayNode);
                            symbolsNode.AddProperty(DeviceTreeProperty.CreateString(fixupLabel, symbolPath));
                        }
                    }
                }
            }

            foreach (var child in overlayNode.Children)
            {
                GenerateExternalFixups(child, targetPath, symbolsNode, fixupsNode, ref fixupIndex);
            }
        }

        private static string ResolveOverlayNodePath(DeviceTreeNode overlayNode)
        {
            var parts = new List<string>();
            var node = overlayNode;

            while (node.Parent is not null && node.Parent.Name != "__overlay__")
            {
                parts.Insert(0, node.FullName);
                node = node.Parent;
            }

            while (node.Parent is not null && node.Parent.Name == "__overlay__")
            {
                var fragment = node.Parent.Parent;
                if (fragment is not null)
                {
                    parts.Insert(0, fragment.FullName);
                }
                break;
            }

            return "/" + string.Join("/", parts);
        }

        private static void AssignPhandles(DeviceTree tree)
        {
            uint nextPhandle = 1;

            var symbolsNode = tree.Root.FindChild("__symbols__");
            if (symbolsNode is not null)
            {
                symbolsNode.Children.ToList().ForEach(c => c.Properties.ToList().ForEach(p =>
                {
                    var path = p.AsString();
                    var node = tree.FindNode(path);
                    if (node is not null)
                    {
                        node.Phandle = nextPhandle;
                        node.SetPropertyCells("phandle", nextPhandle);
                        nextPhandle++;
                    }
                }));
            }

            foreach (var fragment in tree.Root.Children.Where(c =>
                c.Name == "fragment" || c.Name.StartsWith("fragment@") || c.Name.StartsWith("fragment_")))
            {
                var overlayNode = fragment.FindChild("__overlay__");
                if (overlayNode is not null)
                {
                    AssignPhandlesRecursive(overlayNode, ref nextPhandle);
                }
            }
        }

        private static void AssignPhandlesRecursive(DeviceTreeNode node, ref uint nextPhandle)
        {
            if (!node.Phandle.HasValue)
            {
                node.Phandle = nextPhandle;
                node.SetPropertyCells("phandle", nextPhandle);
                nextPhandle++;
            }

            foreach (var child in node.Children)
            {
                AssignPhandlesRecursive(child, ref nextPhandle);
            }
        }

        /// <summary>
        /// Compiles DTSO source with detailed diagnostic information.
        /// <para>编译 DTSO 源并返回详细的诊断信息。</para>
        /// </summary>
        /// <param name="dtsoSource">The DTSO source text.<para>DTSO 源文本。</para></param>
        /// <returns>A <see cref="CompilationResult"/> containing the compilation output and any errors.<para>包含编译输出和任何错误的<see cref="CompilationResult"/>。</para></returns>
        public static CompilationResult CompileWithDiagnostics(string dtsoSource)
        {
            var result = new CompilationResult();

            try
            {
                result.Success = true;
                result.CompiledTree = CompileToTree(dtsoSource);
                result.DtboData = DtboFormat.Write(result.CompiledTree);
            }
            catch (InvalidFormatException ex)
            {
                result.Success = false;
                result.Errors.Add(new CompilationError
                {
                    Message = ex.Message,
                    ErrorType = CompilationErrorType.SyntaxError
                });
            }
            catch (OverlayCompilationException ex)
            {
                result.Success = false;
                result.Errors.Add(new CompilationError
                {
                    Message = ex.Message,
                    ErrorType = CompilationErrorType.SemanticError
                });
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Errors.Add(new CompilationError
                {
                    Message = ex.Message,
                    ErrorType = CompilationErrorType.UnknownError
                });
            }

            return result;
        }

        /// <summary>
        /// Attempts to compile DTSO source, returning null on failure.
        /// <para>尝试编译 DTSO 源，失败时返回 null。</para>
        /// </summary>
        /// <param name="dtsoSource">The DTSO source text.<para>DTSO 源文本。</para></param>
        /// <returns>The compiled Device Tree, or null if compilation failed.<para>编译后的设备树，如果编译失败则为null。</para></returns>
        public static DeviceTree? TryCompile(string dtsoSource)
        {
            try
            {
                return CompileToTree(dtsoSource);
            }
            catch
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Represents errors that occur during overlay compilation.
    /// <para>表示叠加层编译过程中发生的错误。</para>
    /// </summary>
    public class OverlayCompilationException : DeviceTreeException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="OverlayCompilationException"/> class.
        /// <para>初始化 <see cref="OverlayCompilationException"/> 类的新实例。</para>
        /// </summary>
        public OverlayCompilationException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="OverlayCompilationException"/> class with an inner exception.
        /// <para>使用内部异常初始化 <see cref="OverlayCompilationException"/> 类的新实例。</para>
        /// </summary>
        public OverlayCompilationException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    /// <summary>
    /// Represents the result of a DTSO compilation operation.
    /// <para>表示 DTSO 编译操作的结果。</para>
    /// </summary>
    public class CompilationResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the compilation succeeded.
        /// <para>获取或设置一个值，指示编译是否成功。</para>
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the compiled Device Tree.
        /// <para>获取或设置编译后的设备树。</para>
        /// </summary>
        public DeviceTree? CompiledTree { get; set; }

        /// <summary>
        /// Gets or sets the compiled DTBO binary data.
        /// <para>获取或设置编译后的 DTBO 二进制数据。</para>
        /// </summary>
        public byte[]? DtboData { get; set; }

        /// <summary>
        /// Gets the list of compilation errors.
        /// <para>获取编译错误列表。</para>
        /// </summary>
        public List<CompilationError> Errors { get; set; } = new();
    }

    /// <summary>
    /// Represents a compilation error with type information.
    /// <para>表示带有类型信息的编译错误。</para>
    /// </summary>
    public class CompilationError
    {
        /// <summary>
        /// Gets or sets the error message.
        /// <para>获取或设置错误消息。</para>
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the type of compilation error.
        /// <para>获取或设置编译错误的类型。</para>
        /// </summary>
        public CompilationErrorType ErrorType { get; set; }
    }

    /// <summary>
    /// Specifies the type of compilation error.
    /// <para>指定编译错误的类型。</para>
    /// </summary>
    public enum CompilationErrorType
    {
        /// <summary>A syntax error in the source.<para>源代码中的语法错误。</para></summary>
        SyntaxError,
        /// <summary>A semantic error in the source.<para>源代码中的语义错误。</para></summary>
        SemanticError,
        /// <summary>A validation error.<para>验证错误。</para></summary>
        ValidationError,
        /// <summary>An unknown error type.<para>未知错误类型。</para></summary>
        UnknownError
    }
}
