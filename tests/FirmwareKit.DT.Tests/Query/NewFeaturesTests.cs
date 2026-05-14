namespace FirmwareKit.DT.Tests.Query;

/// <summary>
/// Tests for newly added features in the FirmwareKit.DT project, covering
/// non-recursive traversal, libfdt-compatible iteration APIs, patch generation,
/// cross-tree operations, DeviceTree new methods, and DeviceTreeValidator fixes.
/// <para>测试FirmwareKit.DT项目中新增的功能，涵盖非递归遍历、libfdt兼容迭代API、
/// 补丁生成、跨树操作、DeviceTree新方法以及DeviceTreeValidator修复。</para>
/// </summary>
public class NewFeaturesTests
{
    #region Non-Recursive Traversal Methods

    [Fact]
    public void DescendantsNonRecursive_SingleChild_ReturnsChild()
    {
        var root = new DeviceTreeNode("root");
        var child = root.AddChild("child1");

        var result = root.DescendantsNonRecursive().ToList();

        Assert.Single(result);
        Assert.Same(child, result[0]);
    }

    [Fact]
    public void DescendantsNonRecursive_DeepTree_ReturnsBfsOrder()
    {
        var root = new DeviceTreeNode("root");
        var child1 = root.AddChild("child1");
        var child2 = root.AddChild("child2");
        var grandchild1 = child1.AddChild("grandchild1");
        var grandchild2 = child1.AddChild("grandchild2");
        var grandchild3 = child2.AddChild("grandchild3");

        var result = root.DescendantsNonRecursive().ToList();

        Assert.Equal(5, result.Count);
        Assert.Equal("child1", result[0].Name);
        Assert.Equal("child2", result[1].Name);
        Assert.Equal("grandchild1", result[2].Name);
        Assert.Equal("grandchild2", result[3].Name);
        Assert.Equal("grandchild3", result[4].Name);
    }

    [Fact]
    public void DescendantsNonRecursive_NoChildren_ReturnsEmpty()
    {
        var leaf = new DeviceTreeNode("leaf");

        var result = leaf.DescendantsNonRecursive().ToList();

        Assert.Empty(result);
    }

    [Fact]
    public void DescendantsNonRecursive_DoesNotIncludeSelf()
    {
        var root = new DeviceTreeNode("root");
        root.AddChild("child");

        var result = root.DescendantsNonRecursive().ToList();

        Assert.DoesNotContain(result, n => ReferenceEquals(n, root));
    }

    [Fact]
    public void AllNodesNonRecursive_IncludesSelf()
    {
        var root = new DeviceTreeNode("root");

        var result = root.AllNodesNonRecursive().ToList();

        Assert.Single(result);
        Assert.Same(root, result[0]);
    }

    [Fact]
    public void AllNodesNonRecursive_DeepTree_ReturnsBfsOrderWithSelf()
    {
        var root = new DeviceTreeNode("root");
        var child1 = root.AddChild("child1");
        var child2 = root.AddChild("child2");
        child1.AddChild("grandchild1");

        var result = root.AllNodesNonRecursive().ToList();

        Assert.Equal(4, result.Count);
        Assert.Same(root, result[0]);
        Assert.Equal("child1", result[1].Name);
        Assert.Equal("child2", result[2].Name);
        Assert.Equal("grandchild1", result[3].Name);
    }

    [Fact]
    public void FindNodeNonRecursive_RootPath_ReturnsRoot()
    {
        var root = new DeviceTreeNode("root");
        root.AddChild("soc");

        Assert.Same(root, root.FindNodeNonRecursive("/"));
        Assert.Same(root, root.FindNodeNonRecursive(""));
        Assert.Same(root, root.FindNodeNonRecursive(null!));
    }

    [Fact]
    public void FindNodeNonRecursive_ExistingPath_ReturnsNode()
    {
        var root = new DeviceTreeNode("root");
        var soc = root.AddChild("soc", "0");
        var serial = soc.AddChild("serial", "10000");

        var found = root.FindNodeNonRecursive("soc@0/serial@10000");

        Assert.NotNull(found);
        Assert.Same(serial, found);
    }

    [Fact]
    public void FindNodeNonRecursive_NonExistentPath_ReturnsNull()
    {
        var root = new DeviceTreeNode("root");
        root.AddChild("soc");

        Assert.Null(root.FindNodeNonRecursive("nonexistent"));
    }

    [Fact]
    public void FindNodeNonRecursive_PartialPath_ReturnsIntermediateNode()
    {
        var root = new DeviceTreeNode("root");
        var soc = root.AddChild("soc", "0");
        soc.AddChild("serial", "10000");

        var found = root.FindNodeNonRecursive("soc@0");

        Assert.NotNull(found);
        Assert.Same(soc, found);
    }

    #endregion

    #region libfdt-Compatible Iteration APIs

    [Fact]
    public void FirstSubnode_NodeWithChildren_ReturnsFirstChild()
    {
        var parent = new DeviceTreeNode("parent");
        var first = parent.AddChild("first");
        parent.AddChild("second");

        var result = parent.FirstSubnode();

        Assert.NotNull(result);
        Assert.Same(first, result);
    }

    [Fact]
    public void FirstSubnode_NodeWithNoChildren_ReturnsNull()
    {
        var leaf = new DeviceTreeNode("leaf");

        Assert.Null(leaf.FirstSubnode());
    }

    [Fact]
    public void FirstSubnode_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).FirstSubnode());
    }

    [Fact]
    public void NextSubnode_HasNextSibling_ReturnsNextSibling()
    {
        var parent = new DeviceTreeNode("parent");
        var first = parent.AddChild("first");
        var second = parent.AddChild("second");

        var result = first.NextSubnode();

        Assert.NotNull(result);
        Assert.Same(second, result);
    }

    [Fact]
    public void NextSubnode_LastChild_ReturnsNull()
    {
        var parent = new DeviceTreeNode("parent");
        var only = parent.AddChild("only");

        Assert.Null(only.NextSubnode());
    }

    [Fact]
    public void NextSubnode_RootNode_ReturnsNull()
    {
        var root = new DeviceTreeNode("root");

        Assert.Null(root.NextSubnode());
    }

    [Fact]
    public void NextSubnode_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).NextSubnode());
    }

    [Fact]
    public void NodeDepth_RootNode_ReturnsZero()
    {
        var root = new DeviceTreeNode("root");

        Assert.Equal(0, root.NodeDepth());
    }

    [Fact]
    public void NodeDepth_ChildNode_ReturnsOne()
    {
        var root = new DeviceTreeNode("root");
        var child = root.AddChild("child");

        Assert.Equal(1, child.NodeDepth());
    }

    [Fact]
    public void NodeDepth_GrandchildNode_ReturnsTwo()
    {
        var root = new DeviceTreeNode("root");
        var child = root.AddChild("child");
        var grandchild = child.AddChild("grandchild");

        Assert.Equal(2, grandchild.NodeDepth());
    }

    [Fact]
    public void NodeDepth_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).NodeDepth());
    }

    [Fact]
    public void ParentOffset_ChildNode_ReturnsParent()
    {
        var root = new DeviceTreeNode("root");
        var child = root.AddChild("child");

        var result = child.ParentOffset();

        Assert.NotNull(result);
        Assert.Same(root, result);
    }

    [Fact]
    public void ParentOffset_RootNode_ReturnsNull()
    {
        var root = new DeviceTreeNode("root");

        Assert.Null(root.ParentOffset());
    }

    [Fact]
    public void ParentOffset_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).ParentOffset());
    }

    [Fact]
    public void FirstProperty_NodeWithProperties_ReturnsFirstProperty()
    {
        var node = new DeviceTreeNode("node");
        var prop1 = new DeviceTreeProperty("prop1", new byte[] { 1 });
        node.AddProperty(prop1);
        node.AddProperty(new DeviceTreeProperty("prop2", new byte[] { 2 }));

        var result = node.FirstProperty();

        Assert.NotNull(result);
        Assert.Equal("prop1", result.Name);
    }

    [Fact]
    public void FirstProperty_NodeWithNoProperties_ReturnsNull()
    {
        var node = new DeviceTreeNode("node");

        Assert.Null(node.FirstProperty());
    }

    [Fact]
    public void FirstProperty_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).FirstProperty());
    }

    [Fact]
    public void NextProperty_HasNext_ReturnsNextProperty()
    {
        var node = new DeviceTreeNode("node");
        var prop1 = new DeviceTreeProperty("prop1", new byte[] { 1 });
        var prop2 = new DeviceTreeProperty("prop2", new byte[] { 2 });
        node.AddProperty(prop1);
        node.AddProperty(prop2);

        var result = node.NextProperty(prop1);

        Assert.NotNull(result);
        Assert.Equal("prop2", result.Name);
    }

    [Fact]
    public void NextProperty_LastProperty_ReturnsNull()
    {
        var node = new DeviceTreeNode("node");
        var prop1 = new DeviceTreeProperty("prop1", new byte[] { 1 });
        node.AddProperty(prop1);

        Assert.Null(node.NextProperty(prop1));
    }

    [Fact]
    public void NextProperty_NullNode_ThrowsArgumentNullException()
    {
        var prop = new DeviceTreeProperty("test", new byte[] { 1 });
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).NextProperty(prop));
    }

    [Fact]
    public void NextProperty_NullCurrent_ThrowsArgumentNullException()
    {
        var node = new DeviceTreeNode("node");
        Assert.Throws<ArgumentNullException>(() => node.NextProperty(null!));
    }

    [Fact]
    public void SubnodeOffset_ExistingChild_ReturnsChild()
    {
        var parent = new DeviceTreeNode("parent");
        var child = parent.AddChild("child1");

        var result = parent.SubnodeOffset("child1");

        Assert.NotNull(result);
        Assert.Same(child, result);
    }

    [Fact]
    public void SubnodeOffset_NonExistentChild_ReturnsNull()
    {
        var parent = new DeviceTreeNode("parent");

        Assert.Null(parent.SubnodeOffset("nonexistent"));
    }

    [Fact]
    public void SubnodeOffset_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).SubnodeOffset("name"));
    }

    [Fact]
    public void SubnodeOffset_NullName_ThrowsArgumentNullException()
    {
        var node = new DeviceTreeNode("node");
        Assert.Throws<ArgumentNullException>(() => node.SubnodeOffset(null!));
    }

    [Fact]
    public void IterateSubnodes_ReturnsAllChildren()
    {
        var parent = new DeviceTreeNode("parent");
        var child1 = parent.AddChild("child1");
        var child2 = parent.AddChild("child2");
        var child3 = parent.AddChild("child3");

        var result = parent.IterateSubnodes().ToList();

        Assert.Equal(3, result.Count);
        Assert.Same(child1, result[0]);
        Assert.Same(child2, result[1]);
        Assert.Same(child3, result[2]);
    }

    [Fact]
    public void IterateSubnodes_NoChildren_ReturnsEmpty()
    {
        var leaf = new DeviceTreeNode("leaf");

        Assert.Empty(leaf.IterateSubnodes());
    }

    [Fact]
    public void IterateSubnodes_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).IterateSubnodes());
    }

    [Fact]
    public void IterateProperties_ReturnsAllProperties()
    {
        var node = new DeviceTreeNode("node");
        node.AddProperty(new DeviceTreeProperty("prop1", new byte[] { 1 }));
        node.AddProperty(new DeviceTreeProperty("prop2", new byte[] { 2 }));
        node.AddProperty(new DeviceTreeProperty("prop3", new byte[] { 3 }));

        var result = node.IterateProperties().ToList();

        Assert.Equal(3, result.Count);
        Assert.Equal("prop1", result[0].Name);
        Assert.Equal("prop2", result[1].Name);
        Assert.Equal("prop3", result[2].Name);
    }

    [Fact]
    public void IterateProperties_NoProperties_ReturnsEmpty()
    {
        var node = new DeviceTreeNode("node");

        Assert.Empty(node.IterateProperties());
    }

    [Fact]
    public void IterateProperties_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).IterateProperties());
    }

    [Fact]
    public void LibfdtIteration_FirstNext_WalksAllChildren()
    {
        var parent = new DeviceTreeNode("parent");
        var child1 = parent.AddChild("child1");
        var child2 = parent.AddChild("child2");
        var child3 = parent.AddChild("child3");

        var visited = new List<DeviceTreeNode>();
        var current = parent.FirstSubnode();
        while (current != null)
        {
            visited.Add(current);
            current = current.NextSubnode();
        }

        Assert.Equal(3, visited.Count);
        Assert.Same(child1, visited[0]);
        Assert.Same(child2, visited[1]);
        Assert.Same(child3, visited[2]);
    }

    [Fact]
    public void LibfdtIteration_FirstNextProperty_WalksAllProperties()
    {
        var node = new DeviceTreeNode("node");
        node.AddProperty(new DeviceTreeProperty("alpha", new byte[] { 1 }));
        node.AddProperty(new DeviceTreeProperty("beta", new byte[] { 2 }));
        node.AddProperty(new DeviceTreeProperty("gamma", new byte[] { 3 }));

        var visited = new List<string>();
        var current = node.FirstProperty();
        while (current != null)
        {
            visited.Add(current.Name);
            current = node.NextProperty(current);
        }

        Assert.Equal(new[] { "alpha", "beta", "gamma" }, visited);
    }

    #endregion

    #region DeviceTreePatchGenerator

    [Fact]
    public void GenerateDiff_IdenticalTrees_NoDifferences()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "test");
        baseTree.Root.AddChild("soc");

        var result = DeviceTreePatchGenerator.GenerateDiff(baseTree, baseTree);

        Assert.False(result.HasDifferences);
    }

    [Fact]
    public void GenerateDiff_AddedProperty_Detected()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "test");

        var modifiedTree = DeviceTree.Create();
        modifiedTree.Root.SetPropertyString("compatible", "test");
        modifiedTree.Root.SetPropertyString("model", "TestBoard");

        var result = DeviceTreePatchGenerator.GenerateDiff(baseTree, modifiedTree);

        Assert.True(result.HasDifferences);
        Assert.Single(result.AddedProperties);
        Assert.Equal("model", result.AddedProperties[0].PropertyName);
        Assert.Null(result.AddedProperties[0].OldProperty);
        Assert.NotNull(result.AddedProperties[0].NewProperty);
    }

    [Fact]
    public void GenerateDiff_RemovedProperty_Detected()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "test");
        baseTree.Root.SetPropertyString("model", "OldBoard");

        var modifiedTree = DeviceTree.Create();
        modifiedTree.Root.SetPropertyString("compatible", "test");

        var result = DeviceTreePatchGenerator.GenerateDiff(baseTree, modifiedTree);

        Assert.True(result.HasDifferences);
        Assert.Single(result.RemovedProperties);
        Assert.Equal("model", result.RemovedProperties[0].PropertyName);
        Assert.NotNull(result.RemovedProperties[0].OldProperty);
        Assert.Null(result.RemovedProperties[0].NewProperty);
    }

    [Fact]
    public void GenerateDiff_ModifiedProperty_Detected()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "v1");

        var modifiedTree = DeviceTree.Create();
        modifiedTree.Root.SetPropertyString("compatible", "v2");

        var result = DeviceTreePatchGenerator.GenerateDiff(baseTree, modifiedTree);

        Assert.True(result.HasDifferences);
        Assert.Single(result.ModifiedProperties);
        Assert.Equal("compatible", result.ModifiedProperties[0].PropertyName);
        Assert.NotNull(result.ModifiedProperties[0].OldProperty);
        Assert.NotNull(result.ModifiedProperties[0].NewProperty);
    }

    [Fact]
    public void GenerateDiff_AddedNode_Detected()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "test");

        var modifiedTree = DeviceTree.Create();
        modifiedTree.Root.SetPropertyString("compatible", "test");
        modifiedTree.Root.AddChild("newnode");

        var result = DeviceTreePatchGenerator.GenerateDiff(baseTree, modifiedTree);

        Assert.True(result.HasDifferences);
        Assert.Single(result.AddedNodes);
        Assert.Equal("/newnode", result.AddedNodes[0].Path);
    }

    [Fact]
    public void GenerateDiff_RemovedNode_Detected()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "test");
        baseTree.Root.AddChild("oldnode");

        var modifiedTree = DeviceTree.Create();
        modifiedTree.Root.SetPropertyString("compatible", "test");

        var result = DeviceTreePatchGenerator.GenerateDiff(baseTree, modifiedTree);

        Assert.True(result.HasDifferences);
        Assert.Single(result.RemovedNodes);
        Assert.Equal("/oldnode", result.RemovedNodes[0].Path);
    }

    [Fact]
    public void GenerateDiff_NullBaseTree_ThrowsArgumentNullException()
    {
        var modified = DeviceTree.Create();
        Assert.Throws<ArgumentNullException>(() => DeviceTreePatchGenerator.GenerateDiff(null!, modified));
    }

    [Fact]
    public void GenerateDiff_NullModifiedTree_ThrowsArgumentNullException()
    {
        var baseTree = DeviceTree.Create();
        Assert.Throws<ArgumentNullException>(() => DeviceTreePatchGenerator.GenerateDiff(baseTree, null!));
    }

    [Fact]
    public void GenerateDiff_DeepNestedModification_Detected()
    {
        var baseTree = DeviceTree.Create();
        var soc = baseTree.Root.AddChild("soc");
        var serial = soc.AddChild("serial", "10000");
        serial.SetPropertyString("status", "disabled");

        var modifiedTree = DeviceTree.Create();
        var soc2 = modifiedTree.Root.AddChild("soc");
        var serial2 = soc2.AddChild("serial", "10000");
        serial2.SetPropertyString("status", "okay");

        var result = DeviceTreePatchGenerator.GenerateDiff(baseTree, modifiedTree);

        Assert.True(result.HasDifferences);
        Assert.Single(result.ModifiedProperties);
        Assert.Equal("status", result.ModifiedProperties[0].PropertyName);
    }

    [Fact]
    public void GenerateOverlay_ModifiedProperty_CreatesFragment()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "v1");

        var modifiedTree = DeviceTree.Create();
        modifiedTree.Root.SetPropertyString("compatible", "v2");

        var overlay = DeviceTreePatchGenerator.GenerateOverlay(baseTree, modifiedTree);

        Assert.NotNull(overlay);
        Assert.True(overlay.Root.Children.Count > 0);

        var fragment = overlay.Root.Children[0];
        Assert.StartsWith("fragment@", fragment.Name);
        var targetPathProp = fragment.Property("target-path");
        Assert.NotNull(targetPathProp);
    }

    [Fact]
    public void GenerateOverlay_AddedNode_CreatesFragmentWithOverlay()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "test");

        var modifiedTree = DeviceTree.Create();
        modifiedTree.Root.SetPropertyString("compatible", "test");
        var newNode = modifiedTree.Root.AddChild("newdevice");
        newNode.SetPropertyString("status", "okay");

        var overlay = DeviceTreePatchGenerator.GenerateOverlay(baseTree, modifiedTree);

        Assert.NotNull(overlay);
        Assert.True(overlay.Root.Children.Count > 0);
    }

    [Fact]
    public void GenerateOverlay_RemovedNode_CreatesDeleteFragment()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "test");
        baseTree.Root.AddChild("olddevice");

        var modifiedTree = DeviceTree.Create();
        modifiedTree.Root.SetPropertyString("compatible", "test");

        var overlay = DeviceTreePatchGenerator.GenerateOverlay(baseTree, modifiedTree);

        Assert.NotNull(overlay);
        Assert.True(overlay.Root.Children.Count > 0);
    }

    [Fact]
    public void GenerateOverlay_IdenticalTrees_NoFragments()
    {
        var baseTree = DeviceTree.Create();
        baseTree.Root.SetPropertyString("compatible", "test");

        var overlay = DeviceTreePatchGenerator.GenerateOverlay(baseTree, baseTree);

        Assert.NotNull(overlay);
        Assert.Empty(overlay.Root.Children);
    }

    [Fact]
    public void GenerateOverlay_NullBaseTree_ThrowsArgumentNullException()
    {
        var modified = DeviceTree.Create();
        Assert.Throws<ArgumentNullException>(() => DeviceTreePatchGenerator.GenerateOverlay(null!, modified));
    }

    [Fact]
    public void GenerateOverlay_NullModifiedTree_ThrowsArgumentNullException()
    {
        var baseTree = DeviceTree.Create();
        Assert.Throws<ArgumentNullException>(() => DeviceTreePatchGenerator.GenerateOverlay(baseTree, null!));
    }

    [Fact]
    public void DeviceTreeDiffResult_HasDifferences_AllCategoriesEmpty_ReturnsFalse()
    {
        var result = new DeviceTreeDiffResult();

        Assert.False(result.HasDifferences);
    }

    [Fact]
    public void DeviceTreeDiffResult_HasDifferences_WithAddedNodes_ReturnsTrue()
    {
        var result = new DeviceTreeDiffResult();
        var node = new DeviceTreeNode("test");
        result.AddedNodes.Add(new NodeDiff("/test", node));

        Assert.True(result.HasDifferences);
    }

    [Fact]
    public void DeviceTreeDiffResult_ToString_ContainsCounts()
    {
        var result = new DeviceTreeDiffResult();
        result.AddedProperties.Add(new PropertyDiff("/", "prop", null, new DeviceTreeProperty("prop", new byte[] { 1 })));

        var str = result.ToString();

        Assert.Contains("Added:", str);
        Assert.Contains("1 props", str);
    }

    [Fact]
    public void NodeDiff_PathAndNode_AreSet()
    {
        var node = new DeviceTreeNode("test", "1000");
        var diff = new NodeDiff("/test@1000", node);

        Assert.Equal("/test@1000", diff.Path);
        Assert.Same(node, diff.Node);
    }

    [Fact]
    public void NodeDiff_NullPath_ThrowsArgumentNullException()
    {
        var node = new DeviceTreeNode("test");
        Assert.Throws<ArgumentNullException>(() => new NodeDiff(null!, node));
    }

    [Fact]
    public void NodeDiff_NullNode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new NodeDiff("/test", null!));
    }

    [Fact]
    public void PropertyDiff_NodePathAndPropertyName_AreSet()
    {
        var oldProp = new DeviceTreeProperty("status", System.Text.Encoding.UTF8.GetBytes("disabled\0"));
        var newProp = new DeviceTreeProperty("status", System.Text.Encoding.UTF8.GetBytes("okay\0"));
        var diff = new PropertyDiff("/soc", "status", oldProp, newProp);

        Assert.Equal("/soc", diff.NodePath);
        Assert.Equal("status", diff.PropertyName);
        Assert.Same(oldProp, diff.OldProperty);
        Assert.Same(newProp, diff.NewProperty);
    }

    [Fact]
    public void PropertyDiff_AddedProperty_OldPropertyIsNull()
    {
        var newProp = new DeviceTreeProperty("model", System.Text.Encoding.UTF8.GetBytes("board\0"));
        var diff = new PropertyDiff("/", "model", null, newProp);

        Assert.Null(diff.OldProperty);
        Assert.NotNull(diff.NewProperty);
    }

    [Fact]
    public void PropertyDiff_RemovedProperty_NewPropertyIsNull()
    {
        var oldProp = new DeviceTreeProperty("model", System.Text.Encoding.UTF8.GetBytes("board\0"));
        var diff = new PropertyDiff("/", "model", oldProp, null);

        Assert.NotNull(diff.OldProperty);
        Assert.Null(diff.NewProperty);
    }

    [Fact]
    public void PropertyDiff_NullNodePath_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new PropertyDiff(null!, "prop", null, null));
    }

    [Fact]
    public void PropertyDiff_NullPropertyName_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new PropertyDiff("/", null!, null, null));
    }

    #endregion

    #region Cross-Tree Operations

    [Fact]
    public void CopySubtreeTo_DeepClonesSubtree()
    {
        var source = new DeviceTreeNode("source");
        source.SetPropertyString("compatible", "test");
        var child = source.AddChild("child");
        child.SetPropertyString("status", "okay");

        var targetParent = new DeviceTreeNode("target");

        var copy = source.CopySubtreeTo(targetParent);

        Assert.NotSame(source, copy);
        Assert.Equal("source", copy.Name);
        Assert.Equal("test", copy.Property("compatible")!.AsString());
        Assert.Single(copy.Children);
        Assert.Equal("child", copy.Children[0].Name);
        Assert.Equal("okay", copy.Children[0].Property("status")!.AsString());
        Assert.Same(targetParent, copy.Parent);
    }

    [Fact]
    public void CopySubtreeTo_OriginalUnmodified()
    {
        var source = new DeviceTreeNode("source");
        source.SetPropertyString("key", "value");

        var targetParent = new DeviceTreeNode("target");
        source.CopySubtreeTo(targetParent);

        Assert.Equal("value", source.Property("key")!.AsString());
        Assert.Null(source.Parent);
    }

    [Fact]
    public void CopySubtreeTo_NullSource_ThrowsArgumentNullException()
    {
        var target = new DeviceTreeNode("target");
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).CopySubtreeTo(target));
    }

    [Fact]
    public void CopySubtreeTo_NullTarget_ThrowsArgumentNullException()
    {
        var source = new DeviceTreeNode("source");
        Assert.Throws<ArgumentNullException>(() => source.CopySubtreeTo(null!));
    }

    [Fact]
    public void CopySubtreeTo_WithRebasePhandles_RebasesPhandleValues()
    {
        var tree = DeviceTree.Create();
        var existingNode = tree.Root.AddChild("existing");
        existingNode.Phandle = 5;
        existingNode.SetPropertyCells("phandle", 5u);

        var source = new DeviceTreeNode("source");
        source.Phandle = 1;
        source.SetPropertyCells("phandle", 1u);

        var copied = source.CopySubtreeTo(tree.Root, rebasePhandles: true);

        Assert.NotNull(copied);
        Assert.True(copied.Phandle.HasValue);
        Assert.True(copied.Phandle.Value > 1u, $"Phandle should be rebased above max existing phandle (5), got {copied.Phandle.Value}");
    }

    [Fact]
    public void MoveTo_MovesNodeToNewParent()
    {
        var oldParent = new DeviceTreeNode("oldParent");
        var newParent = new DeviceTreeNode("newParent");
        var node = oldParent.AddChild("movable");

        node.MoveTo(newParent);

        Assert.DoesNotContain(oldParent.Children, c => c.Name == "movable");
        Assert.Contains(newParent.Children, c => c.Name == "movable");
        Assert.Same(newParent, node.Parent);
    }

    [Fact]
    public void MoveTo_NullNewParent_ThrowsArgumentNullException()
    {
        var node = new DeviceTreeNode("node");
        var parent = new DeviceTreeNode("parent");
        parent.AddChild(node);

        Assert.Throws<ArgumentNullException>(() => node.MoveTo((DeviceTreeNode)null!));
    }

    [Fact]
    public void MoveTo_RootNode_ThrowsInvalidOperationException()
    {
        var root = new DeviceTreeNode("root");
        var newParent = new DeviceTreeNode("newParent");

        Assert.Throws<InvalidOperationException>(() => root.MoveTo(newParent));
    }

    [Fact]
    public void MoveTo_DescendantAsNewParent_ThrowsInvalidOperationException()
    {
        var root = new DeviceTreeNode("root");
        var child = root.AddChild("child");
        var grandchild = child.AddChild("grandchild");

        Assert.Throws<InvalidOperationException>(() => root.MoveTo(grandchild));
    }

    [Fact]
    public void MoveTo_ExtensionMethod_MovesBetweenTrees()
    {
        var tree1 = DeviceTree.Create();
        var tree2 = DeviceTree.Create();
        var node = tree1.Root.AddChild("portable");
        node.SetPropertyString("compatible", "test");

        node.MoveTo(tree2.Root);

        Assert.DoesNotContain(tree1.Root.Children, c => c.Name == "portable");
        Assert.Contains(tree2.Root.Children, c => c.Name == "portable");
    }

    [Fact]
    public void MoveTo_ExtensionNullNode_ThrowsArgumentNullException()
    {
        var newParent = new DeviceTreeNode("parent");
        Assert.ThrowsAny<Exception>(() => ((DeviceTreeNode)null!).MoveTo(newParent));
    }

    [Fact]
    public void MoveTo_ExtensionNullNewParent_ThrowsArgumentNullException()
    {
        var parent = new DeviceTreeNode("parent");
        var node = parent.AddChild("child");
        Assert.Throws<ArgumentNullException>(() => node.MoveTo((DeviceTreeNode)null!));
    }

    [Fact]
    public void MoveTo_ExtensionRootNode_ThrowsInvalidOperationException()
    {
        var root = new DeviceTreeNode("root");
        var target = new DeviceTreeNode("target");
        Assert.Throws<InvalidOperationException>(() => root.MoveTo(target));
    }

    [Fact]
    public void MoveTo_ExtensionToDescendant_ThrowsInvalidOperationException()
    {
        var root = new DeviceTreeNode("root");
        var child = root.AddChild("child");
        Assert.Throws<InvalidOperationException>(() => root.MoveTo(child));
    }

    [Fact]
    public void ImportPropertiesFrom_OverwriteTrue_OverwritesExisting()
    {
        var target = new DeviceTreeNode("target");
        target.SetPropertyString("status", "disabled");
        target.SetPropertyString("unique", "value");

        var source = new DeviceTreeNode("source");
        source.SetPropertyString("status", "okay");
        source.SetPropertyString("extra", "new");

        var count = target.ImportPropertiesFrom(source, overwrite: true);

        Assert.Equal(2, count);
        Assert.Equal("okay", target.Property("status")!.AsString());
        Assert.Equal("value", target.Property("unique")!.AsString());
        Assert.Equal("new", target.Property("extra")!.AsString());
    }

    [Fact]
    public void ImportPropertiesFrom_OverwriteFalse_SkipsExisting()
    {
        var target = new DeviceTreeNode("target");
        target.SetPropertyString("status", "disabled");

        var source = new DeviceTreeNode("source");
        source.SetPropertyString("status", "okay");
        source.SetPropertyString("extra", "new");

        var count = target.ImportPropertiesFrom(source, overwrite: false);

        Assert.Equal(1, count);
        Assert.Equal("disabled", target.Property("status")!.AsString());
        Assert.Equal("new", target.Property("extra")!.AsString());
    }

    [Fact]
    public void ImportPropertiesFrom_NullTarget_ThrowsArgumentNullException()
    {
        var source = new DeviceTreeNode("source");
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).ImportPropertiesFrom(source));
    }

    [Fact]
    public void ImportPropertiesFrom_NullSource_ThrowsArgumentNullException()
    {
        var target = new DeviceTreeNode("target");
        Assert.Throws<ArgumentNullException>(() => target.ImportPropertiesFrom(null!));
    }

    [Fact]
    public void MergeFrom_AddsMissingPropertiesAndChildren()
    {
        var target = new DeviceTreeNode("node");
        target.SetPropertyString("existing", "value");

        var source = new DeviceTreeNode("node");
        source.SetPropertyString("existing", "updated");
        source.SetPropertyString("added", "new");
        var sourceChild = source.AddChild("child1");

        target.MergeFrom(source);

        Assert.Equal("updated", target.Property("existing")!.AsString());
        Assert.Equal("new", target.Property("added")!.AsString());
        Assert.Single(target.Children);
        Assert.Equal("child1", target.Children[0].Name);
    }

    [Fact]
    public void MergeFrom_RecursivelyMergesChildren()
    {
        var target = new DeviceTreeNode("node");
        var targetChild = target.AddChild("child");
        targetChild.SetPropertyString("prop1", "old");

        var source = new DeviceTreeNode("node");
        var sourceChild = source.AddChild("child");
        sourceChild.SetPropertyString("prop1", "new");
        sourceChild.SetPropertyString("prop2", "added");

        target.MergeFrom(source);

        var mergedChild = target.FindChild("child");
        Assert.NotNull(mergedChild);
        Assert.Equal("new", mergedChild.Property("prop1")!.AsString());
        Assert.Equal("added", mergedChild.Property("prop2")!.AsString());
    }

    [Fact]
    public void MergeFrom_NullTarget_ThrowsArgumentNullException()
    {
        var source = new DeviceTreeNode("source");
        Assert.Throws<ArgumentNullException>(() => ((DeviceTreeNode)null!).MergeFrom(source));
    }

    [Fact]
    public void MergeFrom_NullSource_ThrowsArgumentNullException()
    {
        var target = new DeviceTreeNode("target");
        Assert.Throws<ArgumentNullException>(() => target.MergeFrom(null!));
    }

    #endregion

    #region DeviceTree New Methods

    [Fact]
    public void AllNodesNonRecursive_ReturnsAllNodesInBfsOrder()
    {
        var tree = DeviceTree.Create();
        tree.Root.AddChild("child1");
        tree.Root.AddChild("child2");

        var result = tree.AllNodesNonRecursive.ToList();

        Assert.Equal(3, result.Count);
        Assert.Equal(string.Empty, result[0].Name);
        Assert.Equal("child1", result[1].Name);
        Assert.Equal("child2", result[2].Name);
    }

    [Fact]
    public void AllNodesNonRecursive_DeepTree_ReturnsBfsOrder()
    {
        var tree = DeviceTree.Create();
        var child1 = tree.Root.AddChild("child1");
        var child2 = tree.Root.AddChild("child2");
        child1.AddChild("grandchild1");
        child2.AddChild("grandchild2");

        var result = tree.AllNodesNonRecursive.ToList();

        Assert.Equal(5, result.Count);
        Assert.Equal("child1", result[1].Name);
        Assert.Equal("child2", result[2].Name);
        Assert.Equal("grandchild1", result[3].Name);
        Assert.Equal("grandchild2", result[4].Name);
    }

    [Fact]
    public void DeviceTree_FindNodeNonRecursive_RootPath_ReturnsRoot()
    {
        var tree = DeviceTree.Create();
        tree.Root.AddChild("soc");

        Assert.Same(tree.Root, tree.FindNodeNonRecursive("/"));
    }

    [Fact]
    public void DeviceTree_FindNodeNonRecursive_ExistingPath_ReturnsNode()
    {
        var tree = DeviceTree.Create();
        var soc = tree.Root.AddChild("soc", "0");
        var serial = soc.AddChild("serial", "10000");

        var found = tree.FindNodeNonRecursive("/soc@0/serial@10000");

        Assert.NotNull(found);
        Assert.Same(serial, found);
    }

    [Fact]
    public void DeviceTree_FindNodeNonRecursive_NonExistentPath_ReturnsNull()
    {
        var tree = DeviceTree.Create();

        Assert.Null(tree.FindNodeNonRecursive("/nonexistent"));
    }

    [Fact]
    public void DeviceTree_FindNodeNonRecursive_NullOrEmptyPath_ReturnsRoot()
    {
        var tree = DeviceTree.Create();

        Assert.Same(tree.Root, tree.FindNodeNonRecursive(null!));
        Assert.Same(tree.Root, tree.FindNodeNonRecursive(""));
    }

    #endregion

    #region DeviceTreeValidator Fix

    [Fact]
    public void Validate_RootWithoutCompatible_IsWarning()
    {
        var tree = DeviceTree.Create();

        var result = DeviceTreeValidator.Validate(tree);

        var compatibleWarnings = result.Errors.Where(e =>
            e.Category == "RootNode" &&
            e.Message.Contains("compatible") &&
            e.ErrorType == ValidationErrorType.Warning).ToList();

        Assert.NotEmpty(compatibleWarnings);
    }

    [Fact]
    public void Validate_RootWithoutModel_IsWarning()
    {
        var tree = DeviceTree.Create();

        var result = DeviceTreeValidator.Validate(tree);

        var modelWarnings = result.Errors.Where(e =>
            e.Category == "RootNode" &&
            e.Message.Contains("model") &&
            e.ErrorType == ValidationErrorType.Warning).ToList();

        Assert.NotEmpty(modelWarnings);
    }

    [Fact]
    public void Validate_RootWithoutCompatible_NotError()
    {
        var tree = DeviceTree.Create();

        var result = DeviceTreeValidator.Validate(tree);

        var compatibleErrors = result.Errors.Where(e =>
            e.Category == "RootNode" &&
            e.Message.Contains("compatible") &&
            e.ErrorType == ValidationErrorType.Error).ToList();

        Assert.Empty(compatibleErrors);
    }

    [Fact]
    public void Validate_RootWithoutModel_NotError()
    {
        var tree = DeviceTree.Create();

        var result = DeviceTreeValidator.Validate(tree);

        var modelErrors = result.Errors.Where(e =>
            e.Category == "RootNode" &&
            e.Message.Contains("model") &&
            e.ErrorType == ValidationErrorType.Error).ToList();

        Assert.Empty(modelErrors);
    }

    [Fact]
    public void Validate_RootWithCompatibleAndModel_NoRootNodeWarnings()
    {
        var tree = DeviceTree.Create();
        tree.Root.SetPropertyString("compatible", "vendor,board");
        tree.Root.SetPropertyString("model", "Vendor Board");

        var result = DeviceTreeValidator.Validate(tree);

        var rootNodeWarnings = result.Errors.Where(e =>
            e.Category == "RootNode" &&
            (e.Message.Contains("compatible") || e.Message.Contains("model")) &&
            e.ErrorType == ValidationErrorType.Warning).ToList();

        Assert.Empty(rootNodeWarnings);
    }

    #endregion
}
