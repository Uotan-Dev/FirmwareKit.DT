using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Building
{
    /// <summary>
    /// Provides efficient in-place modification capabilities for Device Trees,
    /// minimizing memory allocations during modifications. Similar to libfdt's fdt_open_into().
    /// </summary>
    public sealed class DeviceTreeInPlaceModifier : IDisposable
    {
        private readonly DeviceTree _tree;
        private readonly byte[] _originalData;
        private readonly Memory<byte> _workingBuffer;
        private readonly bool _ownsBuffer;
        private bool _modified;

        private DeviceTreeInPlaceModifier(DeviceTree tree, byte[] originalData, bool ownsBuffer)
        {
            _tree = tree ?? throw new ArgumentNullException(nameof(tree));
            _originalData = originalData;
            _workingBuffer = originalData;
            _ownsBuffer = ownsBuffer;
        }

        /// <summary>
        /// Creates an in-place modifier for an existing Device Tree.
        /// </summary>
        /// <param name="tree">The Device Tree to modify in place.</param>
        /// <param name="buffer">Optional pre-allocated buffer. If null, the existing DTB data will be used.</param>
        /// <returns>A new in-place modifier instance.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.</exception>
        public static DeviceTreeInPlaceModifier Create(DeviceTree tree, byte[]? buffer = null)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));

            byte[] workingData;
            bool ownsBuffer;

            if (buffer != null)
            {
                workingData = buffer;
                ownsBuffer = false;
            }
            else
            {
                workingData = tree.ToDtb();
                ownsBuffer = true;
            }

            return new DeviceTreeInPlaceModifier(tree, workingData, ownsBuffer);
        }

        /// <summary>
        /// Creates an in-place modifier from raw DTB data.
        /// </summary>
        /// <param name="dtbData">The raw DTB data.</param>
        /// <returns>A new in-place modifier instance.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="dtbData"/> is null.</exception>
        public static DeviceTreeInPlaceModifier FromDtb(byte[] dtbData)
        {
            if (dtbData is null) throw new ArgumentNullException(nameof(dtbData));

            var tree = DeviceTree.FromDtb(dtbData);
            return new DeviceTreeInPlaceModifier(tree, dtbData, true);
        }

        /// <summary>
        /// Gets the underlying Device Tree.
        /// </summary>
        public DeviceTree Tree => _tree;

        /// <summary>
        /// Gets the current working buffer.
        /// </summary>
        public ReadOnlyMemory<byte> WorkingBuffer => _workingBuffer;

        /// <summary>
        /// Gets whether any modifications have been made.
        /// </summary>
        public bool IsModified => _modified;

        /// <summary>
        /// Sets a property value in-place, updating the strings block if necessary.
        /// </summary>
        /// <param name="nodePath">The node path.</param>
        /// <param name="propertyName">The property name.</param>
        /// <param name="value">The new property value.</param>
        /// <returns>True if the property was updated successfully.</returns>
        public bool SetPropertyInPlace(string nodePath, string propertyName, byte[] value)
        {
            var node = _tree.FindNode(nodePath);
            if (node == null) return false;

            node.SetProperty(propertyName, value);
            _modified = true;
            return true;
        }

        /// <summary>
        /// Sets a string property value in-place.
        /// </summary>
        /// <param name="nodePath">The node path.</param>
        /// <param name="propertyName">The property name.</param>
        /// <param name="value">The new string value.</param>
        /// <returns>True if the property was updated successfully.</returns>
        public bool SetStringPropertyInPlace(string nodePath, string propertyName, string value)
        {
            var node = _tree.FindNode(nodePath);
            if (node == null) return false;

            node.SetPropertyString(propertyName, value);
            _modified = true;
            return true;
        }

        /// <summary>
        /// Adds a new property in-place.
        /// </summary>
        /// <param name="nodePath">The node path.</param>
        /// <param name="propertyName">The property name.</param>
        /// <param name="value">The property value.</param>
        /// <returns>True if the property was added successfully.</returns>
        public bool AddPropertyInPlace(string nodePath, string propertyName, byte[] value)
        {
            var node = _tree.FindNode(nodePath);
            if (node == null) return false;

            if (node.Property(propertyName) != null) return false;

            node.AddProperty(new DeviceTreeProperty(propertyName, value));
            _modified = true;
            return true;
        }

        /// <summary>
        /// Removes a property in-place.
        /// </summary>
        /// <param name="nodePath">The node path.</param>
        /// <param name="propertyName">The property name.</param>
        /// <returns>True if the property was removed successfully.</returns>
        public bool RemovePropertyInPlace(string nodePath, string propertyName)
        {
            var node = _tree.FindNode(nodePath);
            if (node == null) return false;

            if (!node.RemoveProperty(propertyName)) return false;

            _modified = true;
            return true;
        }

        /// <summary>
        /// Adds a new child node in-place.
        /// </summary>
        /// <param name="parentPath">The parent node path.</param>
        /// <param name="childName">The child node name.</param>
        /// <param name="unitAddress">Optional unit address.</param>
        /// <returns>The created node, or null if the parent was not found.</returns>
        public DeviceTreeNode? AddNodeInPlace(string parentPath, string childName, string? unitAddress = null)
        {
            var parent = _tree.FindNode(parentPath);
            if (parent == null) return null;

            var child = parent.AddChild(childName, unitAddress);
            _modified = true;
            return child;
        }

        /// <summary>
        /// Removes a child node in-place.
        /// </summary>
        /// <param name="nodePath">The node path to remove.</param>
        /// <returns>True if the node was removed successfully.</returns>
        public bool RemoveNodeInPlace(string nodePath)
        {
            var node = _tree.FindNode(nodePath);
            if (node == null) return false;
            if (node.Parent == null) return false;

            var parent = node.Parent;
            if (!parent.RemoveChild(node)) return false;

            _modified = true;
            return true;
        }

        /// <summary>
        /// Marks a property as NOP (no operation), effectively removing it in-place.
        /// Equivalent to libfdt's fdt_nop_property() function.
        /// <para>将属性标记为NOP（无操作），有效地在原地移除它。等效于libfdt的fdt_nop_property()函数。</para>
        /// </summary>
        /// <param name="nodePath">The path of the node containing the property.<para>包含属性的节点路径。</para></param>
        /// <param name="propertyName">The name of the property to NOP.<para>要标记为NOP的属性名称。</para></param>
        /// <returns>True if the property was NOP'd successfully; false if the node or property was not found.</returns>
        public bool NopProperty(string nodePath, string propertyName)
        {
            var node = _tree.FindNode(nodePath);
            if (node == null) return false;

            var prop = node.Property(propertyName);
            if (prop == null) return false;

            prop.SetValue(Array.Empty<byte>());
            _modified = true;
            return true;
        }

        /// <summary>
        /// Marks a node as NOP (no operation), effectively removing it in-place.
        /// Equivalent to libfdt's fdt_nop_node() function.
        /// <para>将节点标记为NOP（无操作），有效地在原地移除它。等效于libfdt的fdt_nop_node()函数。</para>
        /// </summary>
        /// <param name="nodePath">The path of the node to NOP.<para>要标记为NOP的节点路径。</para></param>
        /// <returns>True if the node was NOP'd successfully; false if the node was not found or is the root node.</returns>
        public bool NopNode(string nodePath)
        {
            var node = _tree.FindNode(nodePath);
            if (node == null) return false;
            if (node.Parent == null) return false;

            node.MarkAsNop();
            _modified = true;
            return true;
        }

        /// <summary>
        /// Reverts all modifications and restores the original state.
        /// </summary>
        public void Revert()
        {
            if (!_modified) return;

            var originalTree = DeviceTree.FromDtb(_originalData);
            CopyTreeContents(originalTree, _tree);
            _modified = false;
        }

        /// <summary>
        /// Commits the modifications and produces the final DTB data.
        /// </summary>
        /// <returns>The modified DTB data.</returns>
        public byte[] Commit()
        {
            _modified = false;
            return _tree.ToDtb();
        }

        /// <summary>
        /// Saves the modified DTB to a file.
        /// </summary>
        /// <param name="path">The file path.</param>
        public void Save(string path)
        {
            var data = Commit();
            File.WriteAllBytes(path, data);
        }

        /// <summary>
        /// Gets the modification statistics.
        /// </summary>
        /// <returns>Modification statistics.</returns>
        public ModificationStats GetStats()
        {
            return new ModificationStats
            {
                NodeCount = CountNodes(_tree.Root),
                PropertyCount = CountProperties(_tree.Root),
                WorkingBufferSize = _workingBuffer.Length,
                OriginalBufferSize = _originalData.Length,
                IsModified = _modified
            };
        }

        private static int CountNodes(DeviceTreeNode node)
        {
            int count = 1;
            foreach (var child in node.Children)
            {
                count += CountNodes(child);
            }
            return count;
        }

        private static int CountProperties(DeviceTreeNode node)
        {
            int count = node.Properties.Count;
            foreach (var child in node.Children)
            {
                count += CountProperties(child);
            }
            return count;
        }

        private static void CopyTreeContents(DeviceTree source, DeviceTree target)
        {
            CopyNode(source.Root, target.Root);
            target.BootCpuId = source.BootCpuId;
            target.Version = source.Version;
            target.MemoryReservations.Clear();
            foreach (var reservation in source.MemoryReservations)
            {
                target.MemoryReservations.Add(reservation);
            }
        }

        private static void CopyNode(DeviceTreeNode source, DeviceTreeNode target)
        {
            target.Name = source.Name;
            target.UnitAddress = source.UnitAddress;
            target.Phandle = source.Phandle;

            foreach (var prop in source.Properties)
            {
                target.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
            }

            var targetChildren = target.Children.ToList();
            foreach (var targetChild in targetChildren)
            {
                target.RemoveChild(targetChild);
            }

            foreach (var sourceChild in source.Children)
            {
                var newChild = target.AddChild(sourceChild.Name, sourceChild.UnitAddress);
                CopyNode(sourceChild, newChild);
            }
        }

        /// <summary>
        /// Releases the resources used by the in-place modifier.
        /// </summary>
        public void Dispose()
        {
        }
    }

    /// <summary>
    /// Provides statistics about modifications made by an in-place modifier.
    /// </summary>
    public sealed class ModificationStats
    {
        /// <summary>
        /// Gets or sets the number of nodes modified.
        /// </summary>
        public int NodeCount { get; set; }

        /// <summary>
        /// Gets or sets the number of properties modified.
        /// </summary>
        public int PropertyCount { get; set; }

        /// <summary>
        /// Gets or sets the size of the working buffer in bytes.
        /// </summary>
        public int WorkingBufferSize { get; set; }

        /// <summary>
        /// Gets or sets the size of the original buffer in bytes.
        /// </summary>
        public int OriginalBufferSize { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether any modifications were made.
        /// </summary>
        public bool IsModified { get; set; }

        /// <summary>
        /// Gets the ratio of working buffer size to original buffer size.
        /// </summary>
        public double BufferExpansionRatio => OriginalBufferSize > 0 ? (double)WorkingBufferSize / OriginalBufferSize : 1.0;
    }

    /// <summary>
    /// Provides extension methods for efficient in-place modifications.
    /// </summary>
    public static class DeviceTreeInPlaceExtensions
    {
        /// <summary>
        /// Creates a modifier for efficient in-place modifications.
        /// </summary>
        /// <param name="tree">The Device Tree to modify.</param>
        /// <returns>A new in-place modifier.</returns>
        public static DeviceTreeInPlaceModifier CreateModifier(this DeviceTree tree)
        {
            return DeviceTreeInPlaceModifier.Create(tree);
        }

        /// <summary>
        /// Performs a batch modification with a single serialization.
        /// </summary>
        /// <param name="tree">The Device Tree to modify.</param>
        /// <param name="action">The modification action.</param>
        /// <returns>The modified DTB data.</returns>
        public static byte[] ModifyInPlace(this DeviceTree tree, Action<DeviceTree> action)
        {
            using var modifier = DeviceTreeInPlaceModifier.Create(tree);
            action(modifier.Tree);
            return modifier.Commit();
        }
    }

}
