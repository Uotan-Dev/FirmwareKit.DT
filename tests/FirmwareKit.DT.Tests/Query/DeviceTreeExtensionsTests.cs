namespace FirmwareKit.DT.Tests.Query
{
    public class DeviceTreeExtensionsTests
    {
        [Fact]
        public void Descendants_ShouldReturnAllDescendants()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var child1 = new DeviceTreeNode("child1");
            var grandchild1 = new DeviceTreeNode("grandchild1");
            var child2 = new DeviceTreeNode("child2");

            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);
            child1.AddChild(grandchild1);

            var descendants = tree.Root.Descendants().ToList();
            Assert.Equal(3, descendants.Count);
            Assert.Contains(descendants, d => d.Name == "child1");
            Assert.Contains(descendants, d => d.Name == "child2");
            Assert.Contains(descendants, d => d.Name == "grandchild1");
        }

        [Fact]
        public void Ancestors_ShouldReturnAllAncestors()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            var grandchild = new DeviceTreeNode("grandchild");
            tree.Root.AddChild(child);
            child.AddChild(grandchild);

            var ancestors = grandchild.Ancestors().ToList();
            Assert.Equal(2, ancestors.Count);
            Assert.Equal("child", ancestors[0].Name);
            Assert.Equal(string.Empty, ancestors[1].Name);
        }

        [Fact]
        public void SelfAndDescendants_ShouldIncludeSelf()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);

            var result = tree.Root.SelfAndDescendants().ToList();
            Assert.Equal(2, result.Count);
            Assert.Equal(string.Empty, result[0].Name);
            Assert.Equal("child", result[1].Name);
        }

        [Fact]
        public void SelfAndAncestors_ShouldIncludeSelf()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);

            var result = child.SelfAndAncestors().ToList();
            Assert.Equal(2, result.Count);
            Assert.Equal("child", result[0].Name);
            Assert.Equal(string.Empty, result[1].Name);
        }

        [Fact]
        public void PropertiesWithPrefix_ShouldFilterProperties()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("clock-names", "a"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("clock", "b"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("clocks", 1));

            var result = tree.Root.PropertiesWithPrefix("clock").ToList();
            Assert.Equal(3, result.Count);
        }

        [Fact]
        public void NodesWithProperty_ShouldFindNodesWithProperty()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "root"));

            var child1 = new DeviceTreeNode("child1");
            child1.AddProperty(DeviceTreeProperty.CreateString("compatible", "child1"));
            var child2 = new DeviceTreeNode("child2");

            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var result = tree.Root.NodesWithProperty("compatible").ToList();
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void NodesWithCompatible_ShouldFindCompatibleNodes()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board", "vendor,soc"));

            var child = new DeviceTreeNode("child");
            child.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,uart"));

            tree.Root.AddChild(child);

            var result = tree.Root.NodesWithCompatible("vendor,uart").ToList();
            Assert.Single(result);
            Assert.Equal("child", result[0].Name);
        }

        [Fact]
        public void NodesWithPhandle_ShouldFindNodesWithPhandle()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1") { Phandle = 1 };
            child1.AddProperty(DeviceTreeProperty.CreateCells("phandle", 1));
            var child2 = new DeviceTreeNode("child2") { Phandle = 2 };
            child2.AddProperty(DeviceTreeProperty.CreateCells("phandle", 2));

            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var result = tree.Root.NodesWithPhandle(1).ToList();
            Assert.Single(result);
            Assert.Equal("child1", result[0].Name);
        }

        [Fact]
        public void ReservationsInRange_ShouldFilterReservations()
        {
            var tree = new DeviceTree();
            tree.MemoryReservations.Add(new MemoryReservation(0x1000, 0x100));
            tree.MemoryReservations.Add(new MemoryReservation(0x2000, 0x200));
            tree.MemoryReservations.Add(new MemoryReservation(0x5000, 0x100));

            var result = tree.ReservationsInRange(0x1000, 0x3000).ToList();
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void FindCommonAncestor_ShouldReturnCommonAncestor()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var child2 = new DeviceTreeNode("child2");
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var result = child1.FindCommonAncestor(child2);
            Assert.NotNull(result);
            Assert.Equal(tree.Root, result);
        }

        [Fact]
        public void FindCommonAncestor_NoCommonAncestor_ShouldReturnNull()
        {
            var tree1 = new DeviceTree();
            var tree2 = new DeviceTree();
            var node1 = new DeviceTreeNode("node1");
            var node2 = new DeviceTreeNode("node2");
            tree1.Root.AddChild(node1);
            tree2.Root.AddChild(node2);

            var result = node1.FindCommonAncestor(node2);
            Assert.Null(result);
        }

        [Fact]
        public void GetDepth_ShouldReturnCorrectDepth()
        {
            var tree = new DeviceTree();
            Assert.Equal(0, tree.Root.GetDepth());

            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);
            Assert.Equal(1, child.GetDepth());

            var grandchild = new DeviceTreeNode("grandchild");
            child.AddChild(grandchild);
            Assert.Equal(2, grandchild.GetDepth());
        }

        [Fact]
        public void GetSiblings_ShouldReturnOtherChildren()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var child2 = new DeviceTreeNode("child2");
            var child3 = new DeviceTreeNode("child3");
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);
            tree.Root.AddChild(child3);

            var siblings = child1.GetSiblings().ToList();
            Assert.Equal(2, siblings.Count);
            Assert.DoesNotContain(child1, siblings);
        }

        [Fact]
        public void GetSiblings_RootNode_ShouldReturnEmpty()
        {
            var tree = new DeviceTree();
            var siblings = tree.Root.GetSiblings();
            Assert.Empty(siblings);
        }

        [Fact]
        public void IsAncestorOf_ShouldReturnCorrectResult()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            var grandchild = new DeviceTreeNode("grandchild");
            tree.Root.AddChild(child);
            child.AddChild(grandchild);

            Assert.True(tree.Root.IsAncestorOf(grandchild));
            Assert.True(child.IsAncestorOf(grandchild));
            Assert.False(grandchild.IsAncestorOf(child));
        }

        [Fact]
        public void IsDescendantOf_ShouldReturnCorrectResult()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);

            Assert.True(child.IsDescendantOf(tree.Root));
            Assert.False(tree.Root.IsDescendantOf(child));
        }

        [Fact]
        public void ExtractSubtree_ShouldExtractSubtree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "root"));
            var child = new DeviceTreeNode("child");
            child.AddProperty(DeviceTreeProperty.CreateString("compatible", "child"));
            tree.Root.AddChild(child);

            var subtree = tree.ExtractSubtree("/child");
            Assert.NotNull(subtree);
            Assert.Equal("child", subtree.Root.Name);
            Assert.Equal("child", subtree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void ExtractSubtree_NotFound_ShouldThrow()
        {
            var tree = new DeviceTree();
            Assert.Throws<NodeNotFoundException>(() => tree.ExtractSubtree("/nonexistent"));
        }

        [Fact]
        public void TopologicalSort_ShouldSortCorrectly()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var child2 = new DeviceTreeNode("child2");
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var sorted = tree.Root.TopologicalSort().ToList();
            Assert.Equal(tree.Root, sorted[0]);
            Assert.Contains(child1, sorted);
            Assert.Contains(child2, sorted);
        }

        [Fact]
        public void NodesWithPaths_ShouldReturnPathPairs()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child", "1000");
            tree.Root.AddChild(child);

            var result = tree.Root.NodesWithPaths().ToList();
            Assert.True(result.Count >= 2);
        }

        [Fact]
        public void WherePropertyExists_ShouldFilterNodes()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            var child1 = new DeviceTreeNode("child1");
            child1.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            var child2 = new DeviceTreeNode("child2");

            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var result = tree.Root.SelfAndDescendants().WherePropertyExists("status").ToList();
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void WherePropertyValue_ShouldFilterByValue()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            var child = new DeviceTreeNode("child");
            child.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));

            tree.Root.AddChild(child);

            var result = tree.Root.SelfAndDescendants().WherePropertyValue("status", "okay").ToList();
            Assert.Single(result);
        }

        [Fact]
        public void WherePropertyContains_ShouldFilterBySubstring()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board-rev2"));
            var child = new DeviceTreeNode("child");
            child.AddProperty(DeviceTreeProperty.CreateString("compatible", "other,device"));

            tree.Root.AddChild(child);

            var result = tree.Root.SelfAndDescendants().WherePropertyContains("compatible", "vendor").ToList();
            Assert.Single(result);
        }

        [Fact]
        public void WhereCompatible_ShouldFilterByCompatibleValue()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,board"));
            var child = new DeviceTreeNode("child");
            child.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "vendor,uart"));

            tree.Root.AddChild(child);

            var result = tree.Root.SelfAndDescendants().WhereCompatible("vendor,uart").ToList();
            Assert.Single(result);
        }

        [Fact]
        public void WherePhandle_ShouldFilterByPhandle()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1") { Phandle = 1 };
            var child2 = new DeviceTreeNode("child2") { Phandle = 2 };

            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var result = tree.Root.SelfAndDescendants().WherePhandle(2).ToList();
            Assert.Single(result);
            Assert.Equal("child2", result[0].Name);
        }

        [Fact]
        public void WhereDepth_ShouldFilterByDepth()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            var grandchild = new DeviceTreeNode("grandchild");
            tree.Root.AddChild(child);
            child.AddChild(grandchild);

            var result = tree.Root.SelfAndDescendants().WhereDepth(1, 1).ToList();
            Assert.Single(result);
            Assert.Equal("child", result[0].Name);
        }

        [Fact]
        public void WhereHasChildren_ShouldFilterNodesWithChildren()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var grandchild = new DeviceTreeNode("grandchild");
            child1.AddChild(grandchild);
            var child2 = new DeviceTreeNode("child2");

            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var result = tree.Root.SelfAndDescendants().WhereHasChildren().ToList();
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void WhereLeaf_ShouldFilterLeafNodes()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var child2 = new DeviceTreeNode("child2");
            var grandchild = new DeviceTreeNode("grandchild");
            child1.AddChild(grandchild);

            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var result = tree.Root.SelfAndDescendants().WhereLeaf().ToList();
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void SelectNames_ShouldProjectNames()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var child2 = new DeviceTreeNode("child2");
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var names = tree.Root.Children.SelectNames().ToList();
            Assert.Equal(new[] { "child1", "child2" }, names);
        }

        [Fact]
        public void SelectPaths_ShouldProjectPaths()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child", "1000");
            tree.Root.AddChild(child);

            var paths = tree.Root.Children.SelectPaths().ToList();
            Assert.Single(paths);
        }

        [Fact]
        public void SelectPhandles_ShouldProjectPhandles()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child") { Phandle = 5 };
            tree.Root.AddChild(child);

            var phandles = tree.Root.Children.SelectPhandles().ToList();
            Assert.Single(phandles);
            Assert.Equal(5u, phandles[0]);
        }

        [Fact]
        public void SelectProperties_ShouldProjectProperties()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));

            var result = tree.Root.SelfAndDescendants().SelectProperties().ToList();
            Assert.Single(result);
            Assert.Single(result[0]);
        }

        [Fact]
        public void SelectPropertyDictionary_ShouldProjectDictionaries()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));

            var result = tree.Root.SelfAndDescendants().SelectPropertyDictionary().ToList();
            Assert.Single(result);
            Assert.Equal(2, result[0].Count);
        }

        [Fact]
        public void CountProperties_ShouldCountAllProperties()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("a", "1"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("b", "2"));

            var count = tree.Root.SelfAndDescendants().CountProperties();
            Assert.Equal(2, count);
        }

        [Fact]
        public void CountChildren_ShouldCountAllChildren()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var child2 = new DeviceTreeNode("child2");
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var count = tree.Root.SelfAndDescendants().CountChildren();
            Assert.Equal(2, count);
        }

        [Fact]
        public void MaxPhandle_ShouldReturnMaxPhandle()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1") { Phandle = 3 };
            var child2 = new DeviceTreeNode("child2") { Phandle = 7 };
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var max = tree.Root.SelfAndDescendants().MaxPhandle();
            Assert.Equal(7u, max);
        }

        [Fact]
        public void MinPhandle_ShouldReturnMinPhandle()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1") { Phandle = 3 };
            var child2 = new DeviceTreeNode("child2") { Phandle = 7 };
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var min = tree.Root.SelfAndDescendants().MinPhandle();
            Assert.Equal(3u, min);
        }

        [Fact]
        public void MaxDepth_ShouldReturnMaxDepth()
        {
            var tree = new DeviceTree();
            var child = new DeviceTreeNode("child");
            var grandchild = new DeviceTreeNode("grandchild");
            tree.Root.AddChild(child);
            child.AddChild(grandchild);

            var maxDepth = tree.Root.SelfAndDescendants().MaxDepth();
            Assert.Equal(2, maxDepth);
        }

        [Fact]
        public void AllHaveProperty_ShouldReturnTrueWhenAllHaveIt()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            var child = new DeviceTreeNode("child");
            child.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            tree.Root.AddChild(child);

            Assert.True(tree.Root.SelfAndDescendants().AllHaveProperty("status"));
        }

        [Fact]
        public void AllHaveProperty_ShouldReturnFalseWhenNotAllHaveIt()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);

            Assert.False(tree.Root.SelfAndDescendants().AllHaveProperty("status"));
        }

        [Fact]
        public void AnyHasProperty_ShouldReturnTrueWhenAnyHasIt()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            var child = new DeviceTreeNode("child");
            tree.Root.AddChild(child);

            Assert.True(tree.Root.SelfAndDescendants().AnyHasProperty("status"));
        }

        [Fact]
        public void ForEach_ShouldIterateAllItems()
        {
            var items = new List<int> { 1, 2, 3 };
            var sum = 0;
            items.ForEach(i => sum += i);
            Assert.Equal(6, sum);
        }

        [Fact]
        public void ForEachNode_ShouldIterateAllNodes()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var child2 = new DeviceTreeNode("child2");
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var names = new List<string>();
            tree.Root.Children.ForEachNode(n => names.Add(n.Name));
            Assert.Equal(new[] { "child1", "child2" }, names);
        }

        [Fact]
        public void ForEachProperty_ShouldIterateAllProperties()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("a", "1"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("b", "2"));

            var names = new List<string>();
            tree.Root.SelfAndDescendants().ForEachProperty(p => names.Add(p.Name));
            Assert.Equal(new[] { "a", "b" }, names);
        }

        [Fact]
        public void IsValidTree_ShouldReturnTrueForValidTree()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test"));
            Assert.True(tree.IsValidTree());
        }

        [Fact]
        public void HasDuplicatePhandles_ShouldReturnFalseForNoDuplicates()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1") { Phandle = 1 };
            var child2 = new DeviceTreeNode("child2") { Phandle = 2 };
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            Assert.False(tree.HasDuplicatePhandles());
        }

        [Fact]
        public void HasDuplicatePhandles_ShouldReturnTrueForDuplicates()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1") { Phandle = 1 };
            var child2 = new DeviceTreeNode("child2") { Phandle = 1 };
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            Assert.True(tree.HasDuplicatePhandles());
        }

        [Fact]
        public void SearchByName_ShouldFindMatchingNodes()
        {
            var tree = new DeviceTree();
            var uart1 = new DeviceTreeNode("uart", "1000");
            var uart2 = new DeviceTreeNode("uart", "2000");
            var gpio = new DeviceTreeNode("gpio", "3000");
            tree.Root.AddChild(uart1);
            tree.Root.AddChild(uart2);
            tree.Root.AddChild(gpio);

            var result = tree.Root.SearchByName("uart").ToList();
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void SearchByName_CaseInsensitive_ShouldFindMatches()
        {
            var tree = new DeviceTree();
            var uart = new DeviceTreeNode("UART", "1000");
            tree.Root.AddChild(uart);

            var result = tree.Root.SearchByName("uart").ToList();
            Assert.Single(result);
        }

        [Fact]
        public void SearchByNameRegex_ShouldFindMatches()
        {
            var tree = new DeviceTree();
            var uart1 = new DeviceTreeNode("uart0", "1000");
            var uart2 = new DeviceTreeNode("uart1", "2000");
            var gpio = new DeviceTreeNode("gpio0", "3000");
            tree.Root.AddChild(uart1);
            tree.Root.AddChild(uart2);
            tree.Root.AddChild(gpio);

            var result = tree.Root.SearchByNameRegex("uart[0-9]").ToList();
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public void SearchByPropertyValue_ShouldFindMatches()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            var child = new DeviceTreeNode("child");
            child.AddProperty(DeviceTreeProperty.CreateString("status", "disabled"));
            tree.Root.AddChild(child);

            var result = tree.Root.SearchByPropertyValue("status", "okay").ToList();
            Assert.Single(result);
        }

        [Fact]
        public void ToSubtrees_ShouldConvertToSubtrees()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            child1.AddProperty(DeviceTreeProperty.CreateString("name", "c1"));
            var child2 = new DeviceTreeNode("child2");
            child2.AddProperty(DeviceTreeProperty.CreateString("name", "c2"));
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var subtrees = tree.Root.Children.ToSubtrees().ToList();
            Assert.Equal(2, subtrees.Count);
            Assert.Equal("child1", subtrees[0].Root.Name);
            Assert.Equal("child2", subtrees[1].Root.Name);
        }

        [Fact]
        public void ToPathDictionary_ShouldCreateDictionary()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1");
            var child2 = new DeviceTreeNode("child2");
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var dict = tree.Root.Children.ToPathDictionary();
            Assert.Equal(2, dict.Count);
        }

        [Fact]
        public void ToPhandleDictionary_ShouldCreateDictionary()
        {
            var tree = new DeviceTree();
            var child1 = new DeviceTreeNode("child1") { Phandle = 1 };
            var child2 = new DeviceTreeNode("child2") { Phandle = 2 };
            tree.Root.AddChild(child1);
            tree.Root.AddChild(child2);

            var dict = tree.Root.Children.ToPhandleDictionary();
            Assert.Equal(2, dict.Count);
            Assert.Equal("child1", dict[1].Name);
            Assert.Equal("child2", dict[2].Name);
        }
    }

}
