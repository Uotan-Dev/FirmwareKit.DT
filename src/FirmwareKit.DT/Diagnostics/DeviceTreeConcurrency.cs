using FirmwareKit.DT.Models;
using FirmwareKit.DT.Validation;

namespace FirmwareKit.DT.Diagnostics
{
    /// <summary>
    /// Provides parallel operations for Device Trees.
    /// <para>提供设备树的并行操作。</para>
    /// </summary>
    public static class DeviceTreeParallel
    {
        /// <summary>
        /// Merges multiple Device Trees in parallel.
        /// <para>并行合并多个设备树。</para>
        /// </summary>
        /// <param name="trees">The Device Trees to merge.<para>要合并的设备树。</para></param>
        /// <returns>The merged Device Tree.<para>合并后的设备树。</para></returns>
        /// <exception cref="ArgumentNullException">Thrown when trees is null or empty.<para>当trees为null或空时抛出。</para></exception>
        public static DeviceTree MergeParallel(params DeviceTree[] trees)
        {
            if (trees == null || trees.Length == 0)
                throw new ArgumentNullException(nameof(trees));

            if (trees.Length == 1)
                return trees[0].Clone();

            var result = trees[0].Clone();

            for (int i = 1; i < trees.Length; i++)
            {
                MergeTreeContents(result, trees[i]);
            }

            return result;
        }

        /// <summary>
        /// Validates multiple Device Trees in parallel.
        /// <para>并行验证多个设备树。</para>
        /// </summary>
        /// <param name="trees">The Device Trees to validate.<para>要验证的设备树。</para></param>
        /// <exception cref="ArgumentNullException">Thrown when trees is null.<para>当trees为null时抛出。</para></exception>
        public static void ValidateParallel(params DeviceTree[] trees)
        {
            if (trees == null)
                throw new ArgumentNullException(nameof(trees));

            Parallel.ForEach(trees, tree =>
            {
                DeviceTreeValidator.Validate(tree);
            });
        }

        private static void MergeTreeContents(DeviceTree target, DeviceTree source)
        {
            foreach (var prop in source.Root.Properties)
            {
                var existing = target.Root.Property(prop.Name);
                if (existing is null)
                    target.Root.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
                else
                    existing.SetValue(prop.AsBytes());
            }

            foreach (var child in source.Root.Children)
            {
                var existing = target.Root.FindChild(child.Name);
                if (existing is not null)
                    MergeNodeContents(existing, child);
                else
                    target.Root.AddChild(CloneNodeRecursive(child, target.Root));
            }
        }

        private static void MergeNodeContents(DeviceTreeNode target, DeviceTreeNode source)
        {
            foreach (var prop in source.Properties)
            {
                var existing = target.Property(prop.Name);
                if (existing is null)
                    target.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
                else
                    existing.SetValue(prop.AsBytes());
            }

            foreach (var child in source.Children)
            {
                var existing = target.FindChild(child.Name);
                if (existing is not null)
                    MergeNodeContents(existing, child);
                else
                    target.AddChild(CloneNodeRecursive(child, target));
            }
        }

        private static DeviceTreeNode CloneNodeRecursive(DeviceTreeNode source, DeviceTreeNode? parent)
        {
            var clone = new DeviceTreeNode(source.Name, source.UnitAddress) { Parent = parent };
            foreach (var prop in source.Properties)
                clone.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
            foreach (var child in source.Children)
                clone.AddChild(CloneNodeRecursive(child, clone));
            return clone;
        }
    }

    /// <summary>
    /// A thread-safe wrapper for Device Tree operations.
    /// <para>设备树操作的线程安全包装器。</para>
    /// </summary>
    public sealed class ThreadSafeDeviceTree
    {
        private readonly DeviceTree _tree;
        private readonly ReaderWriterLockSlim _lock = new(LockRecursionPolicy.NoRecursion);

        /// <summary>
        /// Gets the root node of the Device Tree.
        /// <para>获取设备树的根节点。</para>
        /// </summary>
        public DeviceTreeNode Root
        {
            get
            {
                _lock.EnterReadLock();
                try
                {
                    return _tree.Root;
                }
                finally
                {
                    _lock.ExitReadLock();
                }
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ThreadSafeDeviceTree"/> class.
        /// <para>初始化 <see cref="ThreadSafeDeviceTree"/> 类的新实例。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to wrap.<para>要包装的设备树。</para></param>
        /// <exception cref="ArgumentNullException">Thrown when tree is null.<para>当tree为null时抛出。</para></exception>
        public ThreadSafeDeviceTree(DeviceTree tree)
        {
            _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        }

        /// <summary>
        /// Finds a node by path.
        /// <para>按路径查找节点。</para>
        /// </summary>
        /// <param name="path">The node path.<para>节点路径。</para></param>
        /// <returns>The node if found; otherwise null.<para>如果找到则为节点，否则为null。</para></returns>
        public DeviceTreeNode? FindNode(string path)
        {
            _lock.EnterReadLock();
            try
            {
                return _tree.FindNode(path);
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        /// <summary>
        /// Finds a node by path or throws if not found.
        /// <para>按路径查找节点，如果未找到则抛出异常。</para>
        /// </summary>
        /// <param name="path">The node path.<para>节点路径。</para></param>
        /// <returns>The node.<para>节点。</para></returns>
        /// <exception cref="NodeNotFoundException">Thrown when the node is not found.<para>当节点未找到时抛出。</para></exception>
        public DeviceTreeNode RequiredNode(string path)
        {
            _lock.EnterReadLock();
            try
            {
                return _tree.RequiredNode(path);
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds a property to a node.
        /// <para>向节点添加属性。</para>
        /// </summary>
        /// <param name="nodePath">The path to the node.<para>节点的路径。</para></param>
        /// <param name="property">The property to add.<para>要添加的属性。</para></param>
        public void AddProperty(string nodePath, DeviceTreeProperty property)
        {
            _lock.EnterWriteLock();
            try
            {
                var node = _tree.FindNode(nodePath);
                if (node != null)
                {
                    node.AddProperty(property);
                }
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Adds a child node to a parent node.
        /// <para>向父节点添加子节点。</para>
        /// </summary>
        /// <param name="parentPath">The path to the parent node.<para>父节点的路径。</para></param>
        /// <param name="name">The child node name.<para>子节点名称。</para></param>
        /// <param name="unitAddress">The unit address (optional).<para>单元地址（可选）。</para></param>
        public void AddChildNode(string parentPath, string name, string? unitAddress = null)
        {
            _lock.EnterWriteLock();
            try
            {
                var parent = _tree.FindNode(parentPath);
                if (parent != null)
                {
                    parent.AddChild(name, unitAddress);
                }
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Converts the Device Tree to DTB format.
        /// <para>将设备树转换为 DTB 格式。</para>
        /// </summary>
        /// <returns>The DTB binary data.<para>DTB二进制数据。</para></returns>
        public byte[] ToDtb()
        {
            _lock.EnterReadLock();
            try
            {
                return _tree.ToDtb();
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        /// <summary>
        /// Converts the Device Tree to DTS format.
        /// <para>将设备树转换为 DTS 格式。</para>
        /// </summary>
        /// <returns>The DTS text string.<para>DTS文本字符串。</para></returns>
        public string ToDts()
        {
            _lock.EnterReadLock();
            try
            {
                return _tree.ToDts();
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        /// <summary>
        /// Validates the Device Tree.
        /// <para>验证设备树。</para>
        /// </summary>
        /// <returns>The validation result.<para>验证结果。</para></returns>
        public ValidationResult Validate()
        {
            _lock.EnterReadLock();
            try
            {
                return DeviceTreeValidator.Validate(_tree);
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        /// <summary>
        /// Creates a clone of the Device Tree.
        /// <para>创建设备树的克隆。</para>
        /// </summary>
        /// <returns>A cloned Device Tree.<para>克隆的设备树。</para></returns>
        public DeviceTree Clone()
        {
            _lock.EnterReadLock();
            try
            {
                return _tree.Clone();
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }
    }

    /// <summary>
    /// Provides extension methods for cloning Device Trees.
    /// <para>提供用于克隆设备树的扩展方法。</para>
    /// </summary>
    public static class DeviceTreeCloneExtensions
    {
        /// <summary>
        /// Creates a deep clone of a Device Tree.
        /// <para>创建设备树的深度克隆。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to clone.<para>要克隆的设备树。</para></param>
        /// <returns>A cloned Device Tree.<para>克隆的设备树。</para></returns>
        /// <exception cref="ArgumentNullException">Thrown when tree is null.<para>当tree为null时抛出。</para></exception>
        public static DeviceTree Clone(this DeviceTree tree)
        {
            if (tree == null)
                throw new ArgumentNullException(nameof(tree));

            var clonedRoot = CloneNode(tree.Root, null);
            var cloned = new DeviceTree(clonedRoot);
            cloned.BootCpuId = tree.BootCpuId;
            cloned.Version = tree.Version;

            foreach (var reservation in tree.MemoryReservations)
            {
                cloned.MemoryReservations.Add(new MemoryReservation(reservation.Address, reservation.Size));
            }

            return cloned;
        }

        private static DeviceTreeNode CloneNode(DeviceTreeNode source, DeviceTreeNode? parent)
        {
            var cloned = new DeviceTreeNode(source.Name, source.UnitAddress)
            {
                Parent = parent,
                Phandle = source.Phandle
            };

            foreach (var prop in source.Properties)
            {
                cloned.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));
            }

            foreach (var child in source.Children)
            {
                cloned.AddChild(CloneNode(child, cloned));
            }

            return cloned;
        }
    }
}
