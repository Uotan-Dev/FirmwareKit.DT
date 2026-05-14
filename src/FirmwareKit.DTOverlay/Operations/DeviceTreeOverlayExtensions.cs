using FirmwareKit.DT.Formatting;
using FirmwareKit.DT.Models;
using FirmwareKit.DTOverlay.Formatting;
using FirmwareKit.DTOverlay.Models;

namespace FirmwareKit.DTOverlay.Operations
{
    /// <summary>
    /// Provides extension methods for Device Tree overlay operations.
    /// <para>提供设备树叠加层操作的扩展方法。</para>
    /// </summary>
    public static class DeviceTreeOverlayExtensions
    {
        /// <summary>
        /// Applies a Device Tree Overlay to this tree.
        /// <para>将设备树叠加层应用到此树。</para>
        /// </summary>
        /// <param name="baseTree">The base Device Tree to modify.<para>要修改的基础设备树。</para></param>
        /// <param name="overlay">The overlay to apply.<para>要应用的叠加层。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="baseTree"/> or <paramref name="overlay"/> is null.</exception>
        /// <exception cref="DeviceTreeException">The overlay cannot be applied.</exception>
        public static void ApplyOverlay(this DeviceTree baseTree, DeviceTree overlay)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            DeviceTreeOverlay.Apply(baseTree, overlay);
        }

        /// <summary>
        /// Applies a Device Tree Overlay to this tree with modification tracking for potential rollback.
        /// <para>将设备树叠加层应用到此树，跟踪修改以便可能的回滚。</para>
        /// </summary>
        /// <param name="baseTree">The base Device Tree to modify.<para>要修改的基础设备树。</para></param>
        /// <param name="overlay">The overlay to apply.<para>要应用的叠加层。</para></param>
        /// <returns>A list of modifications made during the overlay application.<para>叠加层应用期间所做的修改列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="baseTree"/> or <paramref name="overlay"/> is null.</exception>
        /// <exception cref="DeviceTreeException">The overlay cannot be applied.</exception>
        public static List<OverlayModification> ApplyOverlayWithTracking(this DeviceTree baseTree, DeviceTree overlay)
        {
            if (baseTree is null) throw new ArgumentNullException(nameof(baseTree));
            if (overlay is null) throw new ArgumentNullException(nameof(overlay));

            var modifications = new List<OverlayModification>();
            DeviceTreeOverlay.Apply(baseTree, overlay, modifications);
            return modifications;
        }

        /// <summary>
        /// Parses a Device Tree Overlay from binary DTBO data.
        /// <para>从二进制DTBO数据解析设备树叠加层。</para>
        /// </summary>
        /// <param name="data">The binary DTBO data.<para>二进制DTBO数据。</para></param>
        /// <returns>The parsed Device Tree Overlay.<para>解析后的设备树叠加层。</para></returns>
        /// <exception cref="InvalidFormatException">The data is not a valid DTBO.</exception>
        public static DeviceTree FromDtbo(byte[] data)
        {
            return DtboFormat.Read(data);
        }

        /// <summary>
        /// Parses a Device Tree Overlay from binary DTBO data.
        /// <para>从二进制DTBO数据解析设备树叠加层。</para>
        /// </summary>
        /// <param name="data">The binary DTBO data.<para>二进制DTBO数据。</para></param>
        /// <returns>The parsed Device Tree Overlay.<para>解析后的设备树叠加层。</para></returns>
        /// <exception cref="InvalidFormatException">The data is not a valid DTBO.</exception>
        public static DeviceTree FromDtbo(ReadOnlySpan<byte> data)
        {
            return DtboFormat.Read(data);
        }

        /// <summary>
        /// Parses a Device Tree Overlay from DTSO source text and compiles it to a Device Tree Overlay.
        /// <para>从DTSO源文本解析设备树叠加层并将其编译为设备树叠加层。</para>
        /// </summary>
        /// <param name="text">The DTSO source text.<para>DTSO源文本。</para></param>
        /// <returns>The compiled Device Tree Overlay.<para>编译后的设备树叠加层。</para></returns>
        /// <exception cref="InvalidFormatException">The text is not valid DTSO.</exception>
        /// <exception cref="OverlayCompilationException">The DTSO cannot be compiled.</exception>
        public static DeviceTree FromDtso(string text)
        {
            return DtsoCompiler.CompileToTree(text);
        }

        /// <summary>
        /// Serializes this Device Tree Overlay to binary DTBO format.
        /// <para>将此设备树叠加层序列化为二进制DTBO格式。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to serialize.<para>要序列化的设备树。</para></param>
        /// <returns>The binary DTBO data.<para>二进制DTBO数据。</para></returns>
        public static byte[] ToDtbo(this DeviceTree tree)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            return DtboFormat.Write(tree);
        }

        /// <summary>
        /// Serializes this Device Tree to DTSO source text.
        /// <para>将此设备树序列化为DTSO源文本。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to serialize.<para>要序列化的设备树。</para></param>
        /// <returns>The DTSO source text.<para>DTSO源文本。</para></returns>
        public static string ToDtso(this DeviceTree tree)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            return DtsoFormat.Write(tree);
        }

        /// <summary>
        /// Loads a Device Tree Overlay from a DTBO file.
        /// <para>从DTBO文件加载设备树叠加层。</para>
        /// </summary>
        /// <param name="path">The file path.<para>文件路径。</para></param>
        /// <returns>The loaded Device Tree Overlay.<para>加载的设备树叠加层。</para></returns>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        /// <exception cref="InvalidFormatException">The file is not a valid DTBO.</exception>
        public static DeviceTree LoadDtboFile(string path)
        {
            var data = System.IO.File.ReadAllBytes(path);
            return FromDtbo(data);
        }

        /// <summary>
        /// Loads a Device Tree Overlay from a DTSO file (compiles DTSO to DTBO format).
        /// <para>从DTSO文件加载设备树叠加层（将DTSO编译为DTBO格式）。</para>
        /// </summary>
        /// <param name="path">The file path.<para>文件路径。</para></param>
        /// <returns>The compiled Device Tree Overlay.<para>编译后的设备树叠加层。</para></returns>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        /// <exception cref="InvalidFormatException">The file is not a valid DTSO.</exception>
        /// <exception cref="OverlayCompilationException">The DTSO cannot be compiled.</exception>
        public static DeviceTree LoadDtsoFile(string path)
        {
            var text = System.IO.File.ReadAllText(path);
            return FromDtso(text);
        }

        /// <summary>
        /// Saves this Device Tree Overlay to a DTBO file.
        /// <para>将此设备树叠加层保存到DTBO文件。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to save.<para>要保存的设备树。</para></param>
        /// <param name="path">The file path.<para>文件路径。</para></param>
        public static void SaveDtboFile(this DeviceTree tree, string path)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            var data = ToDtbo(tree);
            System.IO.File.WriteAllBytes(path, data);
        }

        /// <summary>
        /// Saves this Device Tree to a DTSO file.
        /// <para>将此设备树保存到DTSO文件。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to save.<para>要保存的设备树。</para></param>
        /// <param name="path">The file path.<para>文件路径。</para></param>
        public static void SaveDtsoFile(this DeviceTree tree, string path)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            var text = ToDtso(tree);
            System.IO.File.WriteAllText(path, text);
        }

        /// <summary>
        /// Loads a Device Tree Overlay from a DTBO file asynchronously.
        /// <para>异步从DTBO文件加载设备树叠加层。</para>
        /// </summary>
        /// <param name="path">The file path.<para>文件路径。</para></param>
        /// <param name="cancellationToken">The cancellation token.<para>取消令牌。</para></param>
        /// <returns>The loaded Device Tree Overlay.<para>加载的设备树叠加层。</para></returns>
        public static async Task<DeviceTree> LoadDtboFileAsync(string path, System.Threading.CancellationToken cancellationToken = default)
        {
            var data = await AsyncFileHelper.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            return FromDtbo(data);
        }

        /// <summary>
        /// Loads a Device Tree Overlay from a DTSO file asynchronously.
        /// <para>异步从DTSO文件加载设备树叠加层。</para>
        /// </summary>
        /// <param name="path">The file path.<para>文件路径。</para></param>
        /// <param name="cancellationToken">The cancellation token.<para>取消令牌。</para></param>
        /// <returns>The compiled Device Tree Overlay.<para>编译后的设备树叠加层。</para></returns>
        public static async Task<DeviceTree> LoadDtsoFileAsync(string path, System.Threading.CancellationToken cancellationToken = default)
        {
            var text = await AsyncFileHelper.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            return FromDtso(text);
        }

        /// <summary>
        /// Saves this Device Tree Overlay to a DTBO file asynchronously.
        /// <para>异步将此设备树叠加层保存到DTBO文件。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to save.<para>要保存的设备树。</para></param>
        /// <param name="path">The file path.<para>文件路径。</para></param>
        /// <param name="cancellationToken">The cancellation token.<para>取消令牌。</para></param>
        /// <returns>A task representing the asynchronous operation.<para>表示异步操作的任务。</para></returns>
        public static async Task SaveDtboFileAsync(this DeviceTree tree, string path, System.Threading.CancellationToken cancellationToken = default)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            var data = ToDtbo(tree);
            await AsyncFileHelper.WriteAllBytesAsync(path, data, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Saves this Device Tree to a DTSO file asynchronously.
        /// <para>异步将此设备树保存到DTSO文件。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to save.<para>要保存的设备树。</para></param>
        /// <param name="path">The file path.<para>文件路径。</para></param>
        /// <param name="cancellationToken">The cancellation token.<para>取消令牌。</para></param>
        /// <returns>A task representing the asynchronous operation.<para>表示异步操作的任务。</para></returns>
        public static async Task SaveDtsoFileAsync(this DeviceTree tree, string path, System.Threading.CancellationToken cancellationToken = default)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            var text = ToDtso(tree);
            await AsyncFileHelper.WriteAllTextAsync(path, text, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Applies an overlay if it is valid, ignoring any errors.
        /// <para>如果叠加层有效则应用它，忽略任何错误。</para>
        /// </summary>
        /// <param name="tree">The Device Tree.<para>设备树。</para></param>
        /// <param name="overlay">The overlay to apply.<para>要应用的叠加层。</para></param>
        /// <returns>The Device Tree for fluent chaining.<para>用于链式调用的设备树。</para></returns>
        public static DeviceTree ApplyOverlayIfValid(this DeviceTree tree, DeviceTree overlay)
        {
            try
            {
                tree.ApplyOverlay(overlay);
            }
            catch
            {
            }
            return tree;
        }

        /// <summary>
        /// Tries to apply an overlay and returns whether it succeeded.
        /// <para>尝试应用叠加层并返回是否成功。</para>
        /// </summary>
        /// <param name="tree">The Device Tree.<para>设备树。</para></param>
        /// <param name="overlay">The overlay to apply.<para>要应用的叠加层。</para></param>
        /// <param name="error">The error message if application failed.<para>应用失败时的错误消息。</para></param>
        /// <returns>True if the overlay was applied successfully; otherwise false.<para>如果叠加层成功应用则返回true，否则返回false。</para></returns>
        public static bool TryApplyOverlay(this DeviceTree tree, DeviceTree overlay, out string? error)
        {
            try
            {
                tree.ApplyOverlay(overlay);
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Applies multiple overlays in sequence with minimal memory overhead.
        /// <para>以最小的内存开销按顺序应用多个叠加层。</para>
        /// </summary>
        /// <param name="tree">The base Device Tree.<para>基础设备树。</para></param>
        /// <param name="overlays">The overlays to apply.<para>要应用的叠加层。</para></param>
        /// <returns>The modified Device Tree.<para>修改后的设备树。</para></returns>
        public static DeviceTree ApplyOverlaysSequentially(this DeviceTree tree, params DeviceTree[] overlays)
        {
            foreach (var overlay in overlays)
            {
                tree.ApplyOverlay(overlay);
            }
            return tree;
        }
    }

}
