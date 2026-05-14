using FirmwareKit.DT;
using FirmwareKit.DT.Models;

namespace FirmwareKit.DTOverlay
{

    /// <summary>
    /// Defines operations for device tree overlay management.
    /// <para>定义设备树叠加层管理的操作。</para>
    /// </summary>
    public interface IDeviceTreeOverlayOperations
    {
        /// <summary>
        /// Creates a fragment for applying to a specific target.
        /// <para>创建用于应用到特定目标的片段。</para>
        /// </summary>
        /// <param name="target">The target node or path.<para>目标节点或路径。</para></param>
        /// <returns>The created fragment node.<para>创建的片段节点。</para></returns>
        DeviceTreeNode CreateFragment(string target);

        /// <summary>
        /// Creates a fragment for applying to a specific phandle.
        /// <para>创建用于应用到特定phandle的片段。</para>
        /// </summary>
        /// <param name="targetPhandle">The phandle of the target node.<para>目标节点的phandle。</para></param>
        /// <returns>The created fragment node.<para>创建的片段节点。</para></returns>
        DeviceTreeNode CreateFragment(uint targetPhandle);

        /// <summary>
        /// Applies a fragment to the base device tree.
        /// <para>将片段应用到基础设备树。</para>
        /// </summary>
        /// <param name="fragment">The fragment to apply.<para>要应用的片段。</para></param>
        /// <param name="baseTree">The base device tree.<para>基础设备树。</para></param>
        void ApplyFragment(DeviceTreeNode fragment, IDeviceTreeOperations baseTree);

        /// <summary>
        /// Creates a fixup for symbol resolution.
        /// <para>创建用于符号解析的修正。</para>
        /// </summary>
        /// <param name="symbol">The symbol name.<para>符号名称。</para></param>
        /// <param name="target">The target path or phandle.<para>目标路径或phandle。</para></param>
        void CreateFixup(string symbol, string target);
    }

}
