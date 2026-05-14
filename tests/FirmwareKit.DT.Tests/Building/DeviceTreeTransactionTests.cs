namespace FirmwareKit.DT.Tests.Building
{
    public class DeviceTreeTransactionTests
    {
        [Fact]
        public void Begin_ShouldCreateTransaction()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            Assert.NotNull(transaction);
            Assert.Equal(0, transaction.ActionCount);
            Assert.False(transaction.IsCommitted);
            Assert.False(transaction.IsNested);
        }

        [Fact]
        public void Begin_NullTree_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DeviceTreeTransaction.Begin(null!));
        }

        [Fact]
        public void BeginNested_ShouldCreateNestedTransaction()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            using var nested = transaction.BeginNested();
            Assert.True(nested.IsNested);
        }

        [Fact]
        public void Commit_ShouldMarkAsCommitted()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.Commit();
            Assert.True(transaction.IsCommitted);
        }

        [Fact]
        public void Commit_AlreadyCommitted_ShouldThrow()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.Commit();
            Assert.Throws<InvalidOperationException>(() => transaction.Commit());
        }

        [Fact]
        public void Rollback_ShouldUndoChanges()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("original", "value"));

            using var transaction = DeviceTreeTransaction.Begin(tree);
            var previousValue = tree.Root.Property("original")?.AsBytes();
            transaction.RecordPropertyModification(tree.Root, "original", previousValue);
            tree.Root.SetProperty("original", DeviceTreeProperty.CreateString("original", "modified").AsBytes());

            transaction.Rollback();

            Assert.Equal("value", tree.Root.Property("original")?.AsString());
        }

        [Fact]
        public void Rollback_AfterCommit_ShouldThrow()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.Commit();
            Assert.Throws<InvalidOperationException>(() => transaction.Rollback());
        }

        [Fact]
        public void RecordPropertyModification_ShouldRecordAction()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("test", "value"));

            using var transaction = DeviceTreeTransaction.Begin(tree);
            var previousValue = tree.Root.Property("test")?.AsBytes();
            transaction.RecordPropertyModification(tree.Root, "test", previousValue);
            Assert.Equal(1, transaction.ActionCount);
        }

        [Fact]
        public void RecordPropertyAddition_ShouldRecordAction()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            var prop = DeviceTreeProperty.CreateString("newprop", "value");
            transaction.RecordPropertyAddition(tree.Root, prop);
            Assert.Equal(1, transaction.ActionCount);
        }

        [Fact]
        public void RecordPropertyRemoval_ShouldRecordAction()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("test", "value"));

            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.RecordPropertyRemoval(tree.Root, "test");
            Assert.Equal(1, transaction.ActionCount);
        }

        [Fact]
        public void RecordNodeAddition_ShouldRecordAction()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            var child = new DeviceTreeNode("child");
            transaction.RecordNodeAddition(tree.Root, child);
            Assert.Equal(1, transaction.ActionCount);
        }

        [Fact]
        public void RecordNodeRemoval_ShouldRecordAction()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);

            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.RecordNodeRemoval(tree.Root, child);
            Assert.Equal(1, transaction.ActionCount);
        }

        [Fact]
        public void Dispose_NotCommitted_ShouldRollback()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("test", "original"));

            var previousValue = tree.Root.Property("test")?.AsBytes();
            using (var transaction = DeviceTreeTransaction.Begin(tree))
            {
                transaction.RecordPropertyModification(tree.Root, "test", previousValue);
                tree.Root.SetProperty("test", DeviceTreeProperty.CreateString("test", "modified").AsBytes());
            }

            Assert.Equal("original", tree.Root.Property("test")?.AsString());
        }

        [Fact]
        public void WithTransaction_ShouldCommitOnSuccess()
        {
            var tree = new DeviceTree();
            tree.WithTransaction(t =>
            {
                t.RecordPropertyAddition(tree.Root, DeviceTreeProperty.CreateString("test", "value"));
                tree.Root.AddProperty(DeviceTreeProperty.CreateString("test", "value"));
            });

            Assert.Equal("value", tree.Root.Property("test")?.AsString());
        }

        [Fact]
        public void WithTransaction_Throws_ShouldRollback()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("test", "original"));

            Assert.Throws<InvalidOperationException>(() =>
            {
                tree.WithTransaction(t =>
                {
                    var prev = tree.Root.Property("test")?.AsBytes();
                    t.RecordPropertyModification(tree.Root, "test", prev);
                    tree.Root.SetProperty("test", DeviceTreeProperty.CreateString("test", "modified").AsBytes());
                    throw new InvalidOperationException("test error");
                });
            });

            Assert.Equal("original", tree.Root.Property("test")?.AsString());
        }

        [Fact]
        public void WithTransaction_WithResult_ShouldReturnResult()
        {
            var tree = new DeviceTree();
            var result = tree.WithTransaction(t => 42);
            Assert.Equal(42, result);
        }

        [Fact]
        public void WithReadOnlyTransaction_ShouldExecuteAction()
        {
            var tree = new DeviceTree();
            var executed = false;
            tree.WithReadOnlyTransaction(() => executed = true);
            Assert.True(executed);
        }

        [Fact]
        public void ValidateAll_ShouldReturnTrueWhenAllValid()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            var nodes = new[] { tree.Root };
            var result = transaction.ValidateAll(nodes, n => n != null);
            Assert.True(result);
        }

        [Fact]
        public void ValidateAll_ShouldReturnFalseWhenAnyInvalid()
        {
            var tree = new DeviceTree();
            using var transaction = DeviceTreeTransaction.Begin(tree);
            var nodes = new[] { tree.Root };
            var result = transaction.ValidateAll(nodes, n => false);
            Assert.False(result);
        }

        [Fact]
        public void RecordBatch_ShouldRecordMultipleModifications()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("a", "1"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("b", "2"));

            using var transaction = DeviceTreeTransaction.Begin(tree);
            var modifications = new[]
            {
                (tree.Root, "a", tree.Root.Property("a")?.AsBytes()),
                (tree.Root, "b", tree.Root.Property("b")?.AsBytes())
            };
            transaction.RecordBatch(modifications);
            Assert.Equal(2, transaction.ActionCount);
        }

        [Fact]
        public void Rollback_PropertyAddition_ShouldRemoveProperty()
        {
            var tree = new DeviceTree();
            var prop = DeviceTreeProperty.CreateString("newprop", "value");

            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.RecordPropertyAddition(tree.Root, prop);
            tree.Root.AddProperty(prop);

            transaction.Rollback();
            Assert.Null(tree.Root.Property("newprop"));
        }

        [Fact]
        public void Rollback_PropertyRemoval_ShouldRestoreProperty()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("test", "value"));

            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.RecordPropertyRemoval(tree.Root, "test");
            tree.Root.RemoveProperty("test");

            transaction.Rollback();
            Assert.Equal("value", tree.Root.Property("test")?.AsString());
        }

        [Fact]
        public void Rollback_NodeAddition_ShouldRemoveNode()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");

            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.RecordNodeAddition(tree.Root, child);
            tree.Root.AddChild(child);

            transaction.Rollback();
            Assert.Empty(tree.Root.Children);
        }

        [Fact]
        public void Rollback_NodeRemoval_ShouldRestoreNode()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);

            using var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.RecordNodeRemoval(tree.Root, child);
            tree.Root.RemoveChild(child);

            transaction.Rollback();
            Assert.Single(tree.Root.Children);
        }

        [Fact]
        public void DisposedTransaction_ShouldThrowOnOperations()
        {
            var tree = new DeviceTree();
            var transaction = DeviceTreeTransaction.Begin(tree);
            transaction.Dispose();

            Assert.Throws<ObjectDisposedException>(() => transaction.RecordPropertyAddition(tree.Root, DeviceTreeProperty.CreateString("test", "value")));
        }
    }

}
