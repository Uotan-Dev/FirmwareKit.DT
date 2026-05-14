using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Building
{
    /// <summary>
    /// Provides transaction support for batch modifications to a Device Tree.
    /// Supports rollback on failure and nested transactions.
    /// <para>提供设备树批量修改的事务支持。支持失败时回滚和嵌套事务。</para>
    /// </summary>
    public sealed class DeviceTreeTransaction : IDisposable
    {
        private readonly DeviceTree _tree;
        private readonly List<TransactionAction> _actions = new();
        private bool _disposed;
        private bool _committed;
        private readonly DeviceTreeTransaction? _parent;

        private DeviceTreeTransaction(DeviceTree tree)
        {
            _tree = tree ?? throw new ArgumentNullException(nameof(tree));
            _parent = null;
        }

        private DeviceTreeTransaction(DeviceTree tree, DeviceTreeTransaction parent)
        {
            _tree = tree;
            _parent = parent;
        }

        /// <summary>
        /// Begins a new transaction on the specified Device Tree.
        /// <para>在指定的设备树上开始新事务。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to operate on.<para>要操作的设备树。</para></param>
        /// <returns>A new transaction instance.<para>新的事务实例。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.<para><paramref name="tree"/>为null。</para></exception>
        public static DeviceTreeTransaction Begin(DeviceTree tree)
        {
            if (tree is null) throw new ArgumentNullException(nameof(tree));
            return new DeviceTreeTransaction(tree);
        }

        /// <summary>
        /// Begins a nested transaction within an existing transaction.
        /// <para>在现有事务中开始嵌套事务。</para>
        /// </summary>
        /// <returns>A new nested transaction instance.<para>新的嵌套事务实例。</para></returns>
        public DeviceTreeTransaction BeginNested()
        {
            ThrowIfDisposed();
            return new DeviceTreeTransaction(_tree, this);
        }

        /// <summary>
        /// Records a property modification for rollback support.
        /// <para>记录属性修改以支持回滚。</para>
        /// </summary>
        /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
        /// <param name="propertyName">The property name.<para>属性名称。</para></param>
        /// <param name="previousValue">The previous property value (null if property didn't exist).<para>之前的属性值（如果属性不存在则为null）。</para></param>
        public void RecordPropertyModification(DeviceTreeNode node, string propertyName, byte[]? previousValue)
        {
            ThrowIfDisposed();
            var prop = node.Property(propertyName);
            _actions.Add(new TransactionAction
            {
                Target = node,
                ActionType = TransactionActionType.PropertyModification,
                BeforeState = previousValue,
                ApplyAction = _ => { },
                UndoAction = _ =>
                {
                    if (previousValue == null)
                    {
                        node.RemoveProperty(propertyName);
                    }
                    else
                    {
                        node.SetProperty(propertyName, previousValue);
                    }
                }
            });
        }

        /// <summary>
        /// Records a property addition for rollback support.
        /// <para>记录属性添加以支持回滚。</para>
        /// </summary>
        /// <param name="node">The node to add the property to.<para>要添加属性的节点。</para></param>
        /// <param name="property">The property being added.<para>正在添加的属性。</para></param>
        public void RecordPropertyAddition(DeviceTreeNode node, DeviceTreeProperty property)
        {
            ThrowIfDisposed();
            _actions.Add(new TransactionAction
            {
                Target = node,
                ActionType = TransactionActionType.PropertyAddition,
                BeforeState = property,
                ApplyAction = _ => { },
                UndoAction = _ => node.RemoveProperty(property.Name)
            });
        }

        /// <summary>
        /// Records a property removal for rollback support.
        /// <para>记录属性移除以支持回滚。</para>
        /// </summary>
        /// <param name="node">The node containing the property.<para>包含属性的节点。</para></param>
        /// <param name="propertyName">The property name.<para>属性名称。</para></param>
        public void RecordPropertyRemoval(DeviceTreeNode node, string propertyName)
        {
            ThrowIfDisposed();
            var prop = node.Property(propertyName);
            var propCopy = prop != null ? new DeviceTreeProperty(prop.Name, prop.AsBytes()) : null;
            _actions.Add(new TransactionAction
            {
                Target = node,
                ActionType = TransactionActionType.PropertyRemoval,
                BeforeState = propCopy,
                ApplyAction = _ => { },
                UndoAction = _ =>
                {
                    if (propCopy != null)
                    {
                        node.AddProperty(new DeviceTreeProperty(propCopy.Name, propCopy.AsBytes()));
                    }
                }
            });
        }

        /// <summary>
        /// Records a node addition for rollback support.
        /// <para>记录节点添加以支持回滚。</para>
        /// </summary>
        /// <param name="parent">The parent node.<para>父节点。</para></param>
        /// <param name="child">The child node being added.<para>正在添加的子节点。</para></param>
        public void RecordNodeAddition(DeviceTreeNode parent, DeviceTreeNode child)
        {
            ThrowIfDisposed();
            _actions.Add(new TransactionAction
            {
                Target = parent,
                ActionType = TransactionActionType.NodeAddition,
                BeforeState = child,
                ApplyAction = _ => { },
                UndoAction = _ => parent.RemoveChild(child)
            });
        }

        /// <summary>
        /// Records a node removal for rollback support.
        /// <para>记录节点移除以支持回滚。</para>
        /// </summary>
        /// <param name="parent">The parent node.<para>父节点。</para></param>
        /// <param name="child">The child node being removed.<para>正在移除的子节点。</para></param>
        public void RecordNodeRemoval(DeviceTreeNode parent, DeviceTreeNode child)
        {
            ThrowIfDisposed();
            _actions.Add(new TransactionAction
            {
                Target = parent,
                ActionType = TransactionActionType.NodeRemoval,
                BeforeState = new NodeRemovalInfo { Node = child, Parent = parent },
                ApplyAction = _ => { },
                UndoAction = _ => parent.AddChild(child)
            });
        }

        /// <summary>
        /// Commits the transaction, applying all recorded changes.
        /// <para>提交事务，应用所有记录的更改。</para>
        /// </summary>
        /// <exception cref="InvalidOperationException">The transaction has already been committed or rolled back.<para>事务已提交或回滚。</para></exception>
        public void Commit()
        {
            ThrowIfDisposed();
            if (_committed) throw new InvalidOperationException("Transaction has already been committed.");

            foreach (var action in _actions)
            {
                action.ApplyAction(action.BeforeState);
            }

            _committed = true;

            if (_parent != null)
            {
                foreach (var action in _actions)
                {
                    _parent._actions.Add(action);
                }
            }
        }

        /// <summary>
        /// Rolls back all changes recorded in this transaction.
        /// <para>回滚此事务中记录的所有更改。</para>
        /// </summary>
        /// <exception cref="InvalidOperationException">The transaction has already been committed or rolled back.<para>事务已提交或回滚。</para></exception>
        public void Rollback()
        {
            ThrowIfDisposed();
            if (_committed) throw new InvalidOperationException("Transaction cannot be rolled back after commit.");

            for (int i = _actions.Count - 1; i >= 0; i--)
            {
                var action = _actions[i];
                action.UndoAction(action.BeforeState);
            }

            _disposed = true;
        }

        /// <summary>
        /// Gets the number of recorded actions in this transaction.
        /// <para>获取此事务中记录的操作数。</para>
        /// </summary>
        public int ActionCount => _actions.Count;

        /// <summary>
        /// Gets whether this transaction has been committed.
        /// <para>获取此事务是否已提交。</para>
        /// </summary>
        public bool IsCommitted => _committed;

        /// <summary>
        /// Gets whether this is a nested transaction.
        /// <para>获取此事务是否为嵌套事务。</para>
        /// </summary>
        public bool IsNested => _parent != null;

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DeviceTreeTransaction));
        }

        /// <summary>
        /// Releases the transaction resources, rolling back if not committed.
        /// <para>释放事务资源，如果未提交则回滚。</para>
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;

            if (!_committed)
            {
                Rollback();
            }

            _disposed = true;
        }

        private sealed class TransactionAction
        {
            public object? Target { get; set; }
            public TransactionActionType ActionType { get; set; }
            public object? BeforeState { get; set; }
            public Action<object?> ApplyAction { get; set; } = null!;
            public Action<object?> UndoAction { get; set; } = null!;
        }

        private sealed class NodeRemovalInfo
        {
            public DeviceTreeNode? Node { get; set; }
            public DeviceTreeNode? Parent { get; set; }
        }
    }

    /// <summary>
    /// Specifies the type of transaction action.
    /// <para>指定事务操作的类型。</para>
    /// </summary>
    public enum TransactionActionType
    {
        /// <summary>
        /// A property value was modified.
        /// <para>属性值被修改。</para>
        /// </summary>
        PropertyModification,

        /// <summary>
        /// A property was added.
        /// <para>属性被添加。</para>
        /// </summary>
        PropertyAddition,

        /// <summary>
        /// A property was removed.
        /// <para>属性被移除。</para>
        /// </summary>
        PropertyRemoval,

        /// <summary>
        /// A node was added.
        /// <para>节点被添加。</para>
        /// </summary>
        NodeAddition,

        /// <summary>
        /// A node was removed.
        /// <para>节点被移除。</para>
        /// </summary>
        NodeRemoval
    }

    /// <summary>
    /// Provides extension methods for transactional operations on Device Trees.
    /// <para>提供设备树事务操作的扩展方法。</para>
    /// </summary>
    public static class DeviceTreeTransactionExtensions
    {
        /// <summary>
        /// Executes an action within a transaction, committing on success and rolling back on failure.
        /// <para>在事务中执行操作，成功时提交，失败时回滚。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to operate on.<para>要操作的设备树。</para></param>
        /// <param name="action">The action to execute.<para>要执行的操作。</para></param>
        /// <exception cref="Exception">Any exception thrown by the action will cause rollback.<para>操作抛出的任何异常将导致回滚。</para></exception>
        public static void WithTransaction(this DeviceTree tree, Action<DeviceTreeTransaction> action)
        {
            using var transaction = DeviceTreeTransaction.Begin(tree);
            action(transaction);
            transaction.Commit();
        }

        /// <summary>
        /// Executes an action within a transaction and returns a result.
        /// <para>在事务中执行操作并返回结果。</para>
        /// </summary>
        /// <typeparam name="T">The return type.<para>返回类型。</para></typeparam>
        /// <param name="tree">The Device Tree to operate on.<para>要操作的设备树。</para></param>
        /// <param name="func">The function to execute.<para>要执行的函数。</para></param>
        /// <returns>The result of the function.<para>函数的结果。</para></returns>
        /// <exception cref="Exception">Any exception thrown by the function will cause rollback.<para>函数抛出的任何异常将导致回滚。</para></exception>
        public static T WithTransaction<T>(this DeviceTree tree, Func<DeviceTreeTransaction, T> func)
        {
            using var transaction = DeviceTreeTransaction.Begin(tree);
            var result = func(transaction);
            transaction.Commit();
            return result;
        }

        /// <summary>
        /// Executes a read-only action within a transaction (no changes recorded).
        /// <para>在事务中执行只读操作（不记录更改）。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to operate on.<para>要操作的设备树。</para></param>
        /// <param name="action">The action to execute.<para>要执行的操作。</para></param>
        public static void WithReadOnlyTransaction(this DeviceTree tree, Action action)
        {
            using var transaction = DeviceTreeTransaction.Begin(tree);
            action();
            transaction.Commit();
        }

        /// <summary>
        /// Validates multiple nodes within a single transaction context.
        /// <para>在单个事务上下文中验证多个节点。</para>
        /// </summary>
        /// <param name="transaction">The transaction context.<para>事务上下文。</para></param>
        /// <param name="nodes">The nodes to validate.<para>要验证的节点。</para></param>
        /// <param name="validator">The validation function.<para>验证函数。</para></param>
        /// <returns>True if all validations pass.<para>如果所有验证通过则为true。</para></returns>
        public static bool ValidateAll(this DeviceTreeTransaction transaction, IEnumerable<DeviceTreeNode> nodes, Func<DeviceTreeNode, bool> validator)
        {
            foreach (var node in nodes)
            {
                if (!validator(node))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Records a batch of property modifications.
        /// <para>记录一批属性修改。</para>
        /// </summary>
        /// <param name="transaction">The transaction context.<para>事务上下文。</para></param>
        /// <param name="modifications">The modifications to record.<para>要记录的修改。</para></param>
        public static void RecordBatch(this DeviceTreeTransaction transaction, IEnumerable<(DeviceTreeNode Node, string PropertyName, byte[]? PreviousValue)> modifications)
        {
            foreach (var (node, propertyName, previousValue) in modifications)
            {
                transaction.RecordPropertyModification(node, propertyName, previousValue);
            }
        }
    }

}
