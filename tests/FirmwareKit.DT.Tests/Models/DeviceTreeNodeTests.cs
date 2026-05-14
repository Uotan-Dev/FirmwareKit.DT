namespace FirmwareKit.DT.Tests.Models;

public class DeviceTreeNodeTests
{
    [Fact]
    public void Constructor_ShouldSetNameAndUnitAddress()
    {
        var node = new DeviceTreeNode("serial", "10000");

        Assert.Equal("serial", node.Name);
        Assert.Equal("10000", node.UnitAddress);
        Assert.Equal("serial@10000", node.FullName);
    }

    [Fact]
    public void Constructor_NoUnitAddress_ShouldHaveNullUnitAddress()
    {
        var node = new DeviceTreeNode("cpus");

        Assert.Equal("cpus", node.Name);
        Assert.Null(node.UnitAddress);
        Assert.Equal("cpus", node.FullName);
    }

    [Fact]
    public void Path_RootNode_ShouldReturnSlash()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };

        Assert.Equal("/", root.Path);
    }

    [Fact]
    public void Path_ChildNode_ShouldReturnFullPath()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var soc = new DeviceTreeNode("soc", "0");
        root.AddChild(soc);
        var serial = new DeviceTreeNode("serial", "10000");
        soc.AddChild(serial);

        Assert.Equal("/soc@0/serial@10000", serial.Path);
    }

    [Fact]
    public void Root_ShouldReturnRootNode()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var child = new DeviceTreeNode("child");
        root.AddChild(child);
        var grandchild = new DeviceTreeNode("grandchild");
        child.AddChild(grandchild);

        Assert.Same(root, grandchild.Root);
    }

    [Fact]
    public void AddProperty_ShouldAddProperty()
    {
        var node = new DeviceTreeNode("test");
        node.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        Assert.Single(node.Properties);
        Assert.Equal("okay", node.Property("status")?.AsString());
    }

    [Fact]
    public void AddProperty_DuplicateName_ShouldReplace()
    {
        var node = new DeviceTreeNode("test");
        node.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
        node.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        Assert.Single(node.Properties);
        Assert.Equal("okay", node.Property("status")?.AsString());
    }

    [Fact]
    public void SetProperty_ShouldCreateOrReplace()
    {
        var node = new DeviceTreeNode("test");

        node.SetPropertyString("status", "disabled");
        Assert.Equal("disabled", node.Property("status")?.AsString());

        node.SetPropertyString("status", "okay");
        Assert.Equal("okay", node.Property("status")?.AsString());
    }

    [Fact]
    public void SetPropertyCells_ShouldCreateOrReplace()
    {
        var node = new DeviceTreeNode("test");

        node.SetPropertyCells("#address-cells", 1);
        Assert.Equal(1u, node.Property("#address-cells")?.AsUInt32());

        node.SetPropertyCells("#address-cells", 2);
        Assert.Equal(2u, node.Property("#address-cells")?.AsUInt32());
    }

    [Fact]
    public void RemoveProperty_ShouldRemoveProperty()
    {
        var node = new DeviceTreeNode("test");
        node.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        Assert.True(node.RemoveProperty("status"));
        Assert.Empty(node.Properties);
    }

    [Fact]
    public void RemoveProperty_NonExistent_ShouldReturnFalse()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.RemoveProperty("nonexistent"));
    }

    [Fact]
    public void HasProperty_ShouldCheckExistence()
    {
        var node = new DeviceTreeNode("test");
        node.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        Assert.True(node.HasProperty("status"));
        Assert.False(node.HasProperty("nonexistent"));
    }

    [Fact]
    public void RequiredProperty_ShouldThrowIfNotFound()
    {
        var node = new DeviceTreeNode("test");

        Assert.Throws<PropertyNotFoundException>(() => node.RequiredProperty("nonexistent"));
    }

    [Fact]
    public void AddChild_ShouldSetParent()
    {
        var parent = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");

        parent.AddChild(child);

        Assert.Single(parent.Children);
        Assert.Same(parent, child.Parent);
    }

    [Fact]
    public void AddChild_WithName_ShouldCreateAndAdd()
    {
        var parent = new DeviceTreeNode("parent");
        var child = parent.AddChild("child", "100");

        Assert.Single(parent.Children);
        Assert.Equal("child", child.Name);
        Assert.Equal("100", child.UnitAddress);
        Assert.Same(parent, child.Parent);
    }

    [Fact]
    public void RemoveChild_ShouldRemoveAndClearParent()
    {
        var parent = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");
        parent.AddChild(child);

        Assert.True(parent.RemoveChild(child));
        Assert.Empty(parent.Children);
        Assert.Null(child.Parent);
    }

    [Fact]
    public void RemoveChild_ByName_ShouldRemove()
    {
        var parent = new DeviceTreeNode("parent");
        parent.AddChild("child");

        Assert.True(parent.RemoveChild("child"));
        Assert.Empty(parent.Children);
    }

    [Fact]
    public void FindChild_ShouldFindByName()
    {
        var parent = new DeviceTreeNode("parent");
        parent.AddChild("child1");
        parent.AddChild("child2", "100");

        Assert.NotNull(parent.FindChild("child1"));
        Assert.NotNull(parent.FindChild("child2"));
    }

    [Fact]
    public void FindChild_NotFound_ShouldThrow()
    {
        var parent = new DeviceTreeNode("parent");
        Assert.Throws<NodeNotFoundException>(() => parent.Child("nonexistent"));
    }

    [Fact]
    public void FindChildByFullName_ShouldMatchFullName()
    {
        var parent = new DeviceTreeNode("parent");
        parent.AddChild("serial", "10000");
        parent.AddChild("serial", "20000");

        Assert.NotNull(parent.FindChildByFullName("serial@10000"));
        Assert.NotNull(parent.FindChildByFullName("serial@20000"));
    }

    [Fact]
    public void FindNode_ShouldTraversePath()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var soc = new DeviceTreeNode("soc", "0");
        root.AddChild(soc);
        var serial = new DeviceTreeNode("serial", "10000");
        soc.AddChild(serial);

        var found = root.FindNode("soc@0/serial@10000");
        Assert.NotNull(found);
        Assert.Equal("serial", found.Name);
    }

    [Fact]
    public void FindNode_RootPath_ShouldReturnRoot()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };

        Assert.Same(root, root.FindNode("/"));
    }

    [Fact]
    public void FindNode_NonExistent_ShouldReturnNull()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };

        Assert.Null(root.FindNode("nonexistent"));
    }

    [Fact]
    public void FindAllNodes_ShouldFindAllMatching()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var soc = new DeviceTreeNode("soc", "0");
        root.AddChild(soc);
        var serial1 = new DeviceTreeNode("serial", "10000");
        var serial2 = new DeviceTreeNode("serial", "20000");
        soc.AddChild(serial1);
        soc.AddChild(serial2);

        var found = root.FindAllNodes("serial").ToList();
        Assert.Equal(2, found.Count);
    }

    [Fact]
    public void FindNodeByPhandle_ShouldFindNode()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var intc = new DeviceTreeNode("intc", "1000") { Phandle = 1 };
        root.AddChild(intc);

        var found = root.FindNodeByPhandle(1);
        Assert.NotNull(found);
        Assert.Equal("intc", found.Name);
    }

    [Fact]
    public void FindNodeByPhandle_NotFound_ShouldReturnNull()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        Assert.Null(root.FindNodeByPhandle(99));
    }

    [Fact]
    public void Descendants_ShouldReturnAllDescendants()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var c1 = new DeviceTreeNode("c1");
        var c2 = new DeviceTreeNode("c2");
        var gc1 = new DeviceTreeNode("gc1");
        root.AddChild(c1);
        root.AddChild(c2);
        c1.AddChild(gc1);

        var descendants = root.Descendants().ToList();
        Assert.Equal(3, descendants.Count);
    }

    [Fact]
    public void AllNodes_ShouldIncludeSelf()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var child = new DeviceTreeNode("child");
        root.AddChild(child);

        var all = root.AllNodes().ToList();
        Assert.Equal(2, all.Count);
        Assert.Contains(root, all);
    }

    [Fact]
    public void AddressCells_DefaultShouldBe2()
    {
        var node = new DeviceTreeNode("test");
        Assert.Equal(2u, node.AddressCells);
    }

    [Fact]
    public void SizeCells_DefaultShouldBe1()
    {
        var node = new DeviceTreeNode("test");
        Assert.Equal(1u, node.SizeCells);
    }

    [Fact]
    public void AddressCells_WhenSet_ShouldReturnValue()
    {
        var node = new DeviceTreeNode("test");
        node.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        Assert.Equal(1u, node.AddressCells);
    }

    [Fact]
    public void ParentCellSizes_ShouldInheritFromParent()
    {
        var parent = new DeviceTreeNode("parent");
        parent.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
        parent.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));

        var child = new DeviceTreeNode("child");
        parent.AddChild(child);

        var (addrCells, sizeCells) = child.ParentCellSizes;
        Assert.Equal(2u, addrCells);
        Assert.Equal(2u, sizeCells);
    }

    [Fact]
    public void GetRegEntries_ShouldParseRegProperty()
    {
        var parent = new DeviceTreeNode("parent");
        parent.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
        parent.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

        var child = new DeviceTreeNode("device", "10000");
        child.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x10000, 0x200));
        parent.AddChild(child);

        var entries = child.GetRegEntries().ToList();
        Assert.Single(entries);
        Assert.Equal(0x10000ul, entries[0].Address);
        Assert.Equal(0x200ul, entries[0].Size);
    }

    [Fact]
    public void GetRegEntries_64BitAddress_ShouldParseCorrectly()
    {
        var parent = new DeviceTreeNode("parent");
        parent.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2));
        parent.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));

        var child = new DeviceTreeNode("device", "10000000");
        child.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x0, 0x10000000, 0x0, 0x20000));
        parent.AddChild(child);

        var entries = child.GetRegEntries().ToList();
        Assert.Single(entries);
        Assert.Equal(0x10000000ul, entries[0].Address);
        Assert.Equal(0x20000ul, entries[0].Size);
    }

    [Fact]
    public void GetRegEntries_NoRegProperty_ShouldReturnEmpty()
    {
        var node = new DeviceTreeNode("test");
        Assert.Empty(node.GetRegEntries());
    }

    [Fact]
    public void Equals_SameStructure_ShouldBeEqual()
    {
        var node1 = new DeviceTreeNode("test");
        node1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        var node2 = new DeviceTreeNode("test");
        node2.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        Assert.Equal(node1, node2);
    }

    [Fact]
    public void Equals_DifferentStructure_ShouldNotBeEqual()
    {
        var node1 = new DeviceTreeNode("test1");
        var node2 = new DeviceTreeNode("test2");

        Assert.NotEqual(node1, node2);
    }

    [Fact]
    public void AddChild_Null_ShouldThrow()
    {
        var node = new DeviceTreeNode("test");
        Assert.Throws<ArgumentNullException>(() => node.AddChild(null!));
    }

    [Fact]
    public void MoveTo_ShouldMoveNodeToNewParent()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var parent1 = new DeviceTreeNode("parent1");
        var parent2 = new DeviceTreeNode("parent2");
        root.AddChild(parent1);
        root.AddChild(parent2);
        var child = new DeviceTreeNode("child");
        parent1.AddChild(child);

        child.MoveTo(parent2);

        Assert.Empty(parent1.Children);
        Assert.Single(parent2.Children);
        Assert.Same(parent2, child.Parent);
        Assert.Equal("child", parent2.Children.First().Name);
    }

    [Fact]
    public void MoveTo_RootNode_ShouldThrow()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var target = new DeviceTreeNode("target");

        Assert.Throws<InvalidOperationException>(() => root.MoveTo(target));
    }

    [Fact]
    public void MoveTo_Descendant_ShouldThrow()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var parent = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");
        root.AddChild(parent);
        parent.AddChild(child);

        Assert.Throws<InvalidOperationException>(() => parent.MoveTo(child));
    }

    [Fact]
    public void MoveTo_NullParent_ShouldThrow()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var child = new DeviceTreeNode("child");
        root.AddChild(child);

        Assert.Throws<ArgumentNullException>(() => child.MoveTo(null!));
    }

    [Fact]
    public void MoveTo_WithRename_ShouldMoveAndRename()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var parent1 = new DeviceTreeNode("parent1");
        var parent2 = new DeviceTreeNode("parent2");
        root.AddChild(parent1);
        root.AddChild(parent2);
        var child = new DeviceTreeNode("child");
        parent1.AddChild(child);

        child.MoveTo(parent2, "renamed@300");

        Assert.Same(parent2, child.Parent);
        Assert.Equal("renamed", child.Name);
        Assert.Equal("300", child.UnitAddress);
    }

    [Fact]
    public void IsAncestorOf_DirectParent_ShouldReturnTrue()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var parent = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");
        root.AddChild(parent);
        parent.AddChild(child);

        Assert.True(parent.IsAncestorOf(child));
        Assert.True(root.IsAncestorOf(child));
    }

    [Fact]
    public void IsAncestorOf_UnrelatedNode_ShouldReturnFalse()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var node1 = new DeviceTreeNode("node1");
        var node2 = new DeviceTreeNode("node2");
        root.AddChild(node1);
        root.AddChild(node2);

        Assert.False(node1.IsAncestorOf(node2));
    }

    [Fact]
    public void IsAncestorOf_Null_ShouldReturnFalse()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.IsAncestorOf(null!));
    }

    [Fact]
    public void IsAncestorOf_Self_ShouldReturnFalse()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.IsAncestorOf(node));
    }

    [Fact]
    public void IsDescendantOf_DirectChild_ShouldReturnTrue()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var parent = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");
        root.AddChild(parent);
        parent.AddChild(child);

        Assert.True(child.IsDescendantOf(parent));
        Assert.True(child.IsDescendantOf(root));
    }

    [Fact]
    public void IsDescendantOf_Null_ShouldReturnFalse()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.IsDescendantOf(null!));
    }

    [Fact]
    public void DeepClone_ShouldCreateIndependentCopy()
    {
        var original = new DeviceTreeNode("serial", "10000");
        original.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        original.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x10000, 0x200));
        original.AddLabel("uart0");
        var child = new DeviceTreeNode("child");
        child.AddProperty(DeviceTreeProperty.CreateString("child-prop", "value"));
        original.AddChild(child);

        var clone = original.DeepClone();

        Assert.Equal(original.Name, clone.Name);
        Assert.Equal(original.UnitAddress, clone.UnitAddress);
        Assert.Equal(original.Phandle, clone.Phandle);
        Assert.Equal(original.Properties.Count(), clone.Properties.Count());
        Assert.Equal(original.Children.Count(), clone.Children.Count());
        Assert.NotSame(original, clone);
        Assert.NotSame(original.Property("status"), clone.Property("status"));
        Assert.NotSame(original.Children.First(), clone.Children.First());
        Assert.Null(clone.Parent);
    }

    [Fact]
    public void DeepClone_ModifyingCloneDoesNotAffectOriginal()
    {
        var original = new DeviceTreeNode("test");
        original.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        var clone = original.DeepClone();
        clone.SetPropertyString("status", "disabled");

        Assert.Equal("okay", original.Property("status")?.AsString());
        Assert.Equal("disabled", clone.Property("status")?.AsString());
    }

    [Fact]
    public void DeepClone_LabelsAreCloned()
    {
        var original = new DeviceTreeNode("test");
        original.AddLabel("label1");
        original.AddLabel("label2");

        var clone = original.DeepClone();

        Assert.Equal(2, clone.Labels.Count());
        Assert.Contains("label1", clone.Labels);
        Assert.Contains("label2", clone.Labels);
    }

    [Fact]
    public void Depth_RootNode_ShouldBe0()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        Assert.Equal(0, root.Depth);
    }

    [Fact]
    public void Depth_ChildNode_ShouldBe1()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var child = new DeviceTreeNode("child");
        root.AddChild(child);

        Assert.Equal(1, child.Depth);
    }

    [Fact]
    public void Depth_GrandchildNode_ShouldBe2()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var child = new DeviceTreeNode("child");
        var grandchild = new DeviceTreeNode("grandchild");
        root.AddChild(child);
        child.AddChild(grandchild);

        Assert.Equal(2, grandchild.Depth);
    }

    [Fact]
    public void DescendantCount_NoChildren_ShouldBe0()
    {
        var node = new DeviceTreeNode("test");
        Assert.Equal(0, node.DescendantCount);
    }

    [Fact]
    public void DescendantCount_WithChildrenAndGrandchildren()
    {
        var root = new DeviceTreeNode { Name = "", Parent = null };
        var c1 = new DeviceTreeNode("c1");
        var c2 = new DeviceTreeNode("c2");
        var gc1 = new DeviceTreeNode("gc1");
        root.AddChild(c1);
        root.AddChild(c2);
        c1.AddChild(gc1);

        Assert.Equal(3, root.DescendantCount);
        Assert.Equal(1, c1.DescendantCount);
        Assert.Equal(0, gc1.DescendantCount);
    }

    [Fact]
    public void SetName_ShouldUpdateNameAndUnitAddress()
    {
        var node = new DeviceTreeNode("serial", "10000");
        node.SetName("uart@20000");

        Assert.Equal("uart", node.Name);
        Assert.Equal("20000", node.UnitAddress);
    }

    [Fact]
    public void SetName_WithoutUnitAddress()
    {
        var node = new DeviceTreeNode("serial", "10000");
        node.SetName("memory");

        Assert.Equal("memory", node.Name);
        Assert.Null(node.UnitAddress);
    }

    [Fact]
    public void SetName_Null_ShouldThrow()
    {
        var node = new DeviceTreeNode("test");
        Assert.Throws<ArgumentNullException>(() => node.SetName(null!));
    }

    [Fact]
    public void IsCompatible_MatchingString_ShouldReturnTrue()
    {
        var node = new DeviceTreeNode("test");
        node.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc"));

        Assert.True(node.IsCompatible("vendor,board"));
        Assert.True(node.IsCompatible("vendor,soc"));
    }

    [Fact]
    public void IsCompatible_NoCompatibleProperty_ShouldReturnFalse()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.IsCompatible("anything"));
    }

    [Fact]
    public void IsCompatible_NullOrEmpty_ShouldReturnFalse()
    {
        var node = new DeviceTreeNode("test");
        node.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board"));

        Assert.False(node.IsCompatible(null!));
        Assert.False(node.IsCompatible(""));
    }

    [Fact]
    public void RemoveChildAndReturn_ShouldReturnRemovedChild()
    {
        var parent = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");
        parent.AddChild(child);

        var removed = parent.RemoveChildAndReturn("child");

        Assert.NotNull(removed);
        Assert.Equal("child", removed.Name);
        Assert.Null(removed.Parent);
        Assert.Empty(parent.Children);
    }

    [Fact]
    public void RemoveChildAndReturn_NotFound_ShouldReturnNull()
    {
        var parent = new DeviceTreeNode("parent");
        var result = parent.RemoveChildAndReturn("nonexistent");
        Assert.Null(result);
    }

    [Fact]
    public void RemoveChild_ByInstance_ShouldRemove()
    {
        var parent = new DeviceTreeNode("parent");
        var child = new DeviceTreeNode("child");
        parent.AddChild(child);

        Assert.True(parent.RemoveChild(child));
        Assert.Empty(parent.Children);
        Assert.Null(child.Parent);
    }

    [Fact]
    public void RemoveChild_Null_ShouldThrow()
    {
        var parent = new DeviceTreeNode("parent");
        Assert.Throws<ArgumentNullException>(() => parent.RemoveChild((DeviceTreeNode)null!));
    }

    [Fact]
    public void RemoveChild_NotAChild_ShouldReturnFalse()
    {
        var parent = new DeviceTreeNode("parent");
        var orphan = new DeviceTreeNode("orphan");

        Assert.False(parent.RemoveChild(orphan));
    }

    [Fact]
    public void GetAddressCells_InheritedFromParent()
    {
        var parent = new DeviceTreeNode("parent");
        parent.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));

        var child = new DeviceTreeNode("child");
        parent.AddChild(child);

        Assert.Equal(1u, child.GetAddressCells());
    }

    [Fact]
    public void GetSizeCells_InheritedFromParent()
    {
        var parent = new DeviceTreeNode("parent");
        parent.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2));

        var child = new DeviceTreeNode("child");
        parent.AddChild(child);

        Assert.Equal(2u, child.GetSizeCells());
    }

    [Fact]
    public void GetAddressCells_DefaultIs2()
    {
        var node = new DeviceTreeNode("test");
        Assert.Equal(2u, node.GetAddressCells());
    }

    [Fact]
    public void GetSizeCells_DefaultIs1()
    {
        var node = new DeviceTreeNode("test");
        Assert.Equal(1u, node.GetSizeCells());
    }

    [Fact]
    public void InterruptCells_DefaultIs0()
    {
        var node = new DeviceTreeNode("test");
        Assert.Equal(0u, node.InterruptCells);
    }

    [Fact]
    public void Equals_WithChildren_ShouldCompareRecursively()
    {
        var node1 = new DeviceTreeNode("parent");
        node1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        var child1 = new DeviceTreeNode("child");
        child1.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x100));
        node1.AddChild(child1);

        var node2 = new DeviceTreeNode("parent");
        node2.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        var child2 = new DeviceTreeNode("child");
        child2.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x100));
        node2.AddChild(child2);

        Assert.Equal(node1, node2);
    }

    [Fact]
    public void Equals_DifferentChildren_ShouldNotBeEqual()
    {
        var node1 = new DeviceTreeNode("parent");
        node1.AddChild("child1");

        var node2 = new DeviceTreeNode("parent");
        node2.AddChild("child2");

        Assert.NotEqual(node1, node2);
    }

    [Fact]
    public void GetHashCode_SameName_SameHash()
    {
        var node1 = new DeviceTreeNode("test", "100");
        var node2 = new DeviceTreeNode("test", "100");

        Assert.Equal(node1.GetHashCode(), node2.GetHashCode());
    }

    [Fact]
    public void ToString_WithUnitAddress()
    {
        var node = new DeviceTreeNode("serial", "10000");
        Assert.Equal("serial@10000", node.ToString());
    }

    [Fact]
    public void ToString_WithoutUnitAddress()
    {
        var node = new DeviceTreeNode("memory");
        Assert.Equal("memory", node.ToString());
    }

    [Fact]
    public void Rename_WithNewName_ShouldUpdateName()
    {
        var node = new DeviceTreeNode("old-name", "1000");
        node.Rename("new-name");

        Assert.Equal("new-name", node.Name);
        Assert.Equal("1000", node.UnitAddress);
    }

    [Fact]
    public void Rename_WithNewNameAndUnitAddress_ShouldUpdateBoth()
    {
        var node = new DeviceTreeNode("old-name", "1000");
        node.Rename("new-name", "2000");

        Assert.Equal("new-name", node.Name);
        Assert.Equal("2000", node.UnitAddress);
    }

    [Fact]
    public void Rename_NullName_ShouldThrow()
    {
        var node = new DeviceTreeNode("test");
        Assert.Throws<ArgumentNullException>(() => node.Rename(null!));
    }

    [Fact]
    public void Rename_EmptyName_ShouldThrow()
    {
        var node = new DeviceTreeNode("test");
        Assert.Throws<ArgumentNullException>(() => node.Rename(""));
    }

    [Fact]
    public void Rename_NullUnitAddress_ShouldSetEmpty()
    {
        var node = new DeviceTreeNode("test", "1000");
        node.Rename("renamed", null!);

        Assert.Equal("renamed", node.Name);
        Assert.Equal(string.Empty, node.UnitAddress);
    }

    [Fact]
    public void DeepEquals_SameNode_ShouldReturnTrue()
    {
        var node = new DeviceTreeNode("test", "100");
        node.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        Assert.True(node.DeepEquals(node));
    }

    [Fact]
    public void DeepEquals_IdenticalNodes_ShouldReturnTrue()
    {
        var node1 = new DeviceTreeNode("test", "100");
        node1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        node1.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000, 0x100));
        node1.AddLabel("lbl1");

        var node2 = new DeviceTreeNode("test", "100");
        node2.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
        node2.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000, 0x100));
        node2.AddLabel("lbl1");

        Assert.True(node1.DeepEquals(node2));
        Assert.True(node2.DeepEquals(node1));
    }

    [Fact]
    public void DeepEquals_DifferentName_ShouldReturnFalse()
    {
        var node1 = new DeviceTreeNode("test1");
        var node2 = new DeviceTreeNode("test2");

        Assert.False(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_DifferentUnitAddress_ShouldReturnFalse()
    {
        var node1 = new DeviceTreeNode("test", "100");
        var node2 = new DeviceTreeNode("test", "200");

        Assert.False(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_DifferentPropertyValues_ShouldReturnFalse()
    {
        var node1 = new DeviceTreeNode("test");
        node1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        var node2 = new DeviceTreeNode("test");
        node2.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

        Assert.False(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_DifferentPropertyCount_ShouldReturnFalse()
    {
        var node1 = new DeviceTreeNode("test");
        node1.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

        var node2 = new DeviceTreeNode("test");

        Assert.False(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_DifferentLabels_ShouldReturnFalse()
    {
        var node1 = new DeviceTreeNode("test");
        node1.AddLabel("lbl1");

        var node2 = new DeviceTreeNode("test");
        node2.AddLabel("lbl2");

        Assert.False(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_DifferentChildren_ShouldReturnFalse()
    {
        var node1 = new DeviceTreeNode("test");
        node1.AddChild(new DeviceTreeNode("child1"));

        var node2 = new DeviceTreeNode("test");
        node2.AddChild(new DeviceTreeNode("child2"));

        Assert.False(node1.DeepEquals(node2));
    }

    [Fact]
    public void DeepEquals_NullOther_ShouldReturnFalse()
    {
        var node = new DeviceTreeNode("test");
        Assert.False(node.DeepEquals(null!));
    }

    [Fact]
    public void DeepEquals_WithMatchingChildren_ShouldReturnTrue()
    {
        var node1 = new DeviceTreeNode("parent");
        var child1 = new DeviceTreeNode("child", "0");
        child1.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,dev"));
        node1.AddChild(child1);

        var node2 = new DeviceTreeNode("parent");
        var child2 = new DeviceTreeNode("child", "0");
        child2.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,dev"));
        node2.AddChild(child2);

        Assert.True(node1.DeepEquals(node2));
    }
}
