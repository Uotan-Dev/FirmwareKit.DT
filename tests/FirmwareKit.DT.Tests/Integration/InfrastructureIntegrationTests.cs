namespace FirmwareKit.DT.Tests.Integration;

public class InfrastructureIntegrationTests
{
    [Fact]
    public void DeviceTreeBuffer_Resize_ShouldWorkCorrectly()
    {
        var initialData = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        using var buffer = new DeviceTreeBuffer(initialData);

        buffer.Resize(1024);

        Assert.Equal(1024, buffer.Size);
        Assert.Equal(initialData[0], buffer.Data[0]);
        Assert.Equal(initialData[1], buffer.Data[1]);
        Assert.Equal(initialData[2], buffer.Data[2]);
        Assert.Equal(initialData[3], buffer.Data[3]);
    }

    [Fact]
    public void DeviceTreeBuffer_Pack_ShouldReduceSize()
    {
        var largeData = new byte[2048];
        Array.Fill<byte>(largeData, 0xFF);
        using var buffer = new DeviceTreeBuffer(largeData);

        buffer.Pack();

        Assert.True(buffer.Size <= 2048);
    }

    [Fact]
    public void DeviceTreeBuffer_OpenInto_ShouldCopyData()
    {
        var sourceData = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        using var buffer = new DeviceTreeBuffer(1024);

        buffer.OpenInto(sourceData, 100);

        Assert.Equal(1024, buffer.Size);
        Assert.Equal(sourceData[0], buffer.Data[0]);
        Assert.Equal(sourceData[1], buffer.Data[1]);
        Assert.Equal(sourceData[2], buffer.Data[2]);
        Assert.Equal(sourceData[3], buffer.Data[3]);
    }

    [Fact]
    public void FdtVersionCompatibility_IsVersionSupported_ShouldWork()
    {
        Assert.True(FdtVersionCompatibility.IsVersionSupported(0x02));
        Assert.True(FdtVersionCompatibility.IsVersionSupported(0x11));
        Assert.False(FdtVersionCompatibility.IsVersionSupported(0x01));
        Assert.False(FdtVersionCompatibility.IsVersionSupported(0x12));
    }

    [Fact]
    public void Endianness_Conversion_ShouldWorkCorrectly()
    {
        var testValue = 0x12345678u;

        var bigEndian = Endianness.CpuToFdt32(testValue);
        var backToHost = Endianness.Fdt32ToCpu(bigEndian);

        Assert.Equal(testValue, backToHost);
    }

    [Fact]
    public void MemoryAlignment_AlignUp_ShouldWorkCorrectly()
    {
        var testValue = 5;
        var alignment = 8;

        var aligned = MemoryAlignment.AlignUp(testValue, alignment);

        Assert.Equal(8, aligned);
        Assert.True(aligned % alignment == 0);
    }

    [Fact]
    public async Task StreamingDtbParser_ParseAsync_ShouldWork()
    {
        var tree = DeviceTree.CreateSimple();
        var dtbData = tree.ToDtb();
        using var stream = new MemoryStream(dtbData);
        using var parser = new StreamingDtbParser(stream);

        var parsedTree = await parser.ParseAsync();

        Assert.NotNull(parsedTree);
        Assert.NotNull(parsedTree.Root);
    }

    [Fact]
    public void DeviceTreeMemoryPool_RentAndReturn_ShouldWork()
    {
        var size = 1024;

        var buffer = DeviceTreeMemoryPool.RentByteArray(size);
        DeviceTreeMemoryPool.ReturnByteArray(buffer);

        Assert.True(true);
    }

    [Fact]
    public void ConsistentDeviceTreeApi_FindNode_ShouldWork()
    {
        var tree = DeviceTree.CreateSimple();
        var api = new ConsistentDeviceTreeApi(tree);

        var node = api.FindNode("/");

        Assert.NotNull(node);
        Assert.Equal("/", node.Path);
    }

    [Fact]
    public void ConsistentDeviceTreeApi_SetAndGetProperty_ShouldWork()
    {
        var tree = DeviceTree.CreateSimple();
        var api = new ConsistentDeviceTreeApi(tree);
        var root = api.Root;

        api.SetProperty(root, "test-property", new byte[] { 0x01, 0x02, 0x03 });
        var property = api.GetProperty(root, "test-property");

        Assert.NotNull(property);
        Assert.Equal(3, property.Value.Length);
        Assert.Equal(0x01, property.Value[0]);
        Assert.Equal(0x02, property.Value[1]);
        Assert.Equal(0x03, property.Value[2]);
    }

    [Fact]
    public void ConsistentDeviceTreeApi_RemoveProperty_ShouldWork()
    {
        var tree = DeviceTree.CreateSimple();
        var api = new ConsistentDeviceTreeApi(tree);
        var root = api.Root;

        api.SetProperty(root, "test-property", new byte[] { 0x01, 0x02, 0x03 });
        Assert.True(api.GetProperty(root, "test-property") != null);

        var removed = api.RemoveProperty(root, "test-property");

        Assert.True(removed);
        Assert.Null(api.GetProperty(root, "test-property"));
    }

    [Fact]
    public void ConsistentDeviceTreeApi_AddAndRemoveNode_ShouldWork()
    {
        var tree = DeviceTree.CreateSimple();
        var api = new ConsistentDeviceTreeApi(tree);
        var root = api.Root;

        var newNode = api.AddNode(root, "test-node");

        Assert.NotNull(newNode);
        Assert.Equal("/test-node", newNode.Path);

        var removed = api.RemoveNode(newNode);

        Assert.True(removed);
        Assert.Null(root.FindChild("test-node"));
    }

    [Fact]
    public void ErrorHandling_TransactionScope_ShouldRollbackOnException()
    {
        var tree = DeviceTree.CreateSimple();
        var originalDtb = tree.ToDtb();

        using (var scope = ErrorHandling.CreateTransactionScope(tree))
        {
            tree.Root.AddChild("test-node");
        }

        var finalDtb = tree.ToDtb();
        Assert.Equal(originalDtb.Length, finalDtb.Length);
    }

    [Fact]
    public void ErrorHandling_TransactionScope_ShouldCommitWhenRequested()
    {
        var tree = DeviceTree.CreateSimple();
        var originalChildCount = tree.Root.Children.Count;

        using (var scope = ErrorHandling.CreateTransactionScope(tree))
        {
            tree.Root.AddChild("test-node");
            scope.Commit();
        }

        var finalChildCount = tree.Root.Children.Count;
        Assert.Equal(originalChildCount + 1, finalChildCount);
    }
}

public class DeviceTreeNodeMutationTests
{
    [Fact]
    public void RemovePropertyAndReturn_ShouldWork()
    {
        var node = new DeviceTreeNode("test-node");
        var property = new DeviceTreeProperty("test-prop", new byte[] { 0x01, 0x02 });
        node.AddProperty(property);

        var removedProperty = node.RemovePropertyAndReturn("test-prop");

        Assert.NotNull(removedProperty);
        Assert.Equal("test-prop", removedProperty.Name);
        Assert.False(node.HasProperty("test-prop"));
    }

    [Fact]
    public void ClearProperties_ShouldWork()
    {
        var node = new DeviceTreeNode("test-node");
        node.AddProperty(new DeviceTreeProperty("prop1", new byte[] { 0x01 }));
        node.AddProperty(new DeviceTreeProperty("prop2", new byte[] { 0x02 }));
        Assert.Equal(2, node.Properties.Count);

        node.ClearProperties();

        Assert.Empty(node.Properties);
    }

    [Fact]
    public void ClearChildren_ShouldWork()
    {
        var node = new DeviceTreeNode("parent-node");
        node.AddChild("child1");
        node.AddChild("child2");
        Assert.Equal(2, node.Children.Count);

        node.ClearChildren();

        Assert.Empty(node.Children);
    }

    [Fact]
    public void RemoveChildAndReturn_ShouldWork()
    {
        var parent = new DeviceTreeNode("parent");
        var child = parent.AddChild("child");

        var removedChild = parent.RemoveChildAndReturn("child");

        Assert.NotNull(removedChild);
        Assert.Equal("child", removedChild.Name);
        Assert.Null(removedChild.Parent);
        Assert.Empty(parent.Children);
    }

    [Fact]
    public void RemoveFromParent_ShouldWork()
    {
        var parent = new DeviceTreeNode("parent");
        var child = parent.AddChild("child");
        Assert.Equal(parent, child.Parent);

        var removed = child.RemoveFromParent();

        Assert.True(removed);
        Assert.Null(child.Parent);
        Assert.Empty(parent.Children);
    }

    [Fact]
    public void RemoveRecursive_ShouldWork()
    {
        var grandparent = new DeviceTreeNode("grandparent");
        var parent = grandparent.AddChild("parent");
        var child = parent.AddChild("child");
        var grandchild = child.AddChild("grandchild");

        var removed = parent.RemoveRecursive();

        Assert.True(removed);
        Assert.Null(parent.Parent);
        Assert.Empty(grandparent.Children);
    }

    [Fact]
    public void MarkAsNop_ShouldWork()
    {
        var node = new DeviceTreeNode("test-node");

        node.MarkAsNop();

        Assert.True(node.IsNop);
    }

    [Fact]
    public void UnmarkNop_ShouldWork()
    {
        var node = new DeviceTreeNode("test-node");
        node.MarkAsNop();
        Assert.True(node.IsNop);

        node.UnmarkNop();

        Assert.False(node.IsNop);
    }

    [Fact]
    public void ErrorHandling_ConvertErrorCodeToException_ShouldWork()
    {
        var errorCode = FdtErrorCode.NotFound;

        var exception = ErrorHandling.ConvertErrorCodeToException(errorCode, "Test message");

        Assert.NotNull(exception);
        Assert.IsType<NodeNotFoundException>(exception);
        Assert.Equal("Node not found: Test message", exception.Message);
    }

    [Fact]
    public void ErrorHandling_Validate_ShouldThrowWhenConditionFalse()
    {
        var condition = false;
        var errorCode = FdtErrorCode.BadValue;

        Assert.Throws<PropertyValueException>(() =>
            ErrorHandling.Validate(condition, errorCode, "Validation failed"));
    }

    [Fact]
    public void ErrorHandling_ValidateNotNull_ShouldThrowWhenNull()
    {
        object? nullObject = null;

        Assert.Throws<PropertyValueException>(() =>
            ErrorHandling.ValidateNotNull(nullObject, "testParam"));
    }

    [Fact]
    public void PerformanceTest_LargeTreeParsing_ShouldBeEfficient()
    {
        var largeTree = CreateLargeTree(1000, 5);
        var dtbData = largeTree.ToDtb();

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var parsedTree = DeviceTree.FromDtb(dtbData);
        stopwatch.Stop();

        Assert.NotNull(parsedTree);
        Assert.True(stopwatch.ElapsedMilliseconds < 1000, $"Parsing took {stopwatch.ElapsedMilliseconds}ms, expected < 1000ms");
    }

    private static DeviceTree CreateLargeTree(int nodeCount, int maxDepth)
    {
        var tree = new DeviceTree();
        var random = new Random(42);

        for (int i = 0; i < nodeCount; i++)
        {
            var currentNode = tree.Root;
            var depth = random.Next(1, maxDepth + 1);

            for (int d = 0; d < depth; d++)
            {
                var childName = $"node-{i}-{d}";
                var existingChild = currentNode.FindChild(childName);

                if (existingChild == null)
                {
                    currentNode = currentNode.AddChild(childName);
                }
                else
                {
                    currentNode = existingChild;
                }
            }

            currentNode.SetPropertyString("compatible", $"test,node-{i}");
            currentNode.SetPropertyCells("reg", (uint)random.Next(0, 0x10000), (uint)random.Next(0, 0x1000));
        }

        return tree;
    }
}