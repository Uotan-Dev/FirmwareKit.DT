namespace FirmwareKit.DT.Tests.Parsing;

public class FdtPathResolverTests
{
    private static FdtPathResolver CreateResolver()
    {
        var dts = """
/dts-v1/;
/ {
    #address-cells = <1>;
    #size-cells = <1>;

    child@0 {
        reg = <0x0 0x100>;
        grandchild {
            compatible = "test";
        };
    };

    child@1 {
        reg = <0x100 0x100>;
    };
};
""";
        var tree = DeviceTree.FromDts(dts);
        var dtbData = tree.ToDtb();
        return new FdtPathResolver(dtbData);
    }

    private static FdtPathResolver CreateResolverWithPhandle()
    {
        var dts = """
/dts-v1/;
/ {
    #address-cells = <1>;
    #size-cells = <1>;

    child@0 {
        reg = <0x0 0x100>;
        phandle = <0x1>;
        grandchild {
            compatible = "test";
            phandle = <0x2>;
        };
    };

    child@1 {
        reg = <0x100 0x100>;
    };
};
""";
        var tree = DeviceTree.FromDts(dts);
        var dtbData = tree.ToDtb();
        return new FdtPathResolver(dtbData);
    }

    [Fact]
    public void GetPath_RootNodeOffset_ShouldReturnSlash()
    {
        var resolver = CreateResolver();
        var result = resolver.GetPath(resolver.RootNodeOffset);
        Assert.Equal("/", result);
    }

    [Fact]
    public void GetPath_ChildNodeOffset_ShouldReturnFullPath()
    {
        var resolver = CreateResolver();
        var childOffset = resolver.FindNodeOffset("/child@0");
        var result = resolver.GetPath(childOffset);
        Assert.Equal("/child@0", result);
    }

    [Fact]
    public void GetPath_DeeplyNestedNode_ShouldReturnFullPath()
    {
        var resolver = CreateResolver();
        var grandchildOffset = resolver.FindNodeOffset("/child@0/grandchild");
        var result = resolver.GetPath(grandchildOffset);
        Assert.Equal("/child@0/grandchild", result);
    }

    [Fact]
    public void FindNodeOffset_RootPath_ShouldReturnRootOffset()
    {
        var resolver = CreateResolver();
        var result = resolver.FindNodeOffset("/");
        Assert.Equal(resolver.RootNodeOffset, result);
    }

    [Fact]
    public void FindNodeOffset_ChildPath_ShouldFindCorrectOffset()
    {
        var resolver = CreateResolver();
        var result = resolver.FindNodeOffset("/child@0");
        Assert.True(result >= 0);
        Assert.NotEqual(resolver.RootNodeOffset, result);
        Assert.Equal("/child@0", resolver.GetPath(result));
    }

    [Fact]
    public void FindNodeOffset_NonExistentPath_ShouldReturnMinusOne()
    {
        var resolver = CreateResolver();
        var result = resolver.FindNodeOffset("/nonexistent");
        Assert.Equal(-1, result);
    }

    [Fact]
    public void FindNodeOffsetByPhandle_ExistingPhandle_ShouldFindNode()
    {
        var resolver = CreateResolverWithPhandle();
        var result = resolver.FindNodeOffsetByPhandle(0x1);
        Assert.True(result >= 0);
        var path = resolver.GetPath(result);
        Assert.Equal("/child@0", path);
    }

    [Fact]
    public void FindNodeOffsetByPhandle_NonExistentPhandle_ShouldReturnMinusOne()
    {
        var resolver = CreateResolverWithPhandle();
        var result = resolver.FindNodeOffsetByPhandle(0xFF);
        Assert.Equal(-1, result);
    }

    [Fact]
    public void GetNodeDepth_RootNode_ShouldReturnZero()
    {
        var resolver = CreateResolver();
        var result = resolver.GetNodeDepth(resolver.RootNodeOffset);
        Assert.Equal(0, result);
    }

    [Fact]
    public void GetNodeDepth_ChildNode_ShouldReturnOne()
    {
        var resolver = CreateResolver();
        var childOffset = resolver.FindNodeOffset("/child@0");
        var result = resolver.GetNodeDepth(childOffset);
        Assert.Equal(1, result);
    }

    [Fact]
    public void GetNodeDepth_GrandchildNode_ShouldReturnTwo()
    {
        var resolver = CreateResolver();
        var grandchildOffset = resolver.FindNodeOffset("/child@0/grandchild");
        var result = resolver.GetNodeDepth(grandchildOffset);
        Assert.Equal(2, result);
    }

    [Fact]
    public void GetParentOffset_ChildNode_ShouldReturnRootOffset()
    {
        var resolver = CreateResolver();
        var childOffset = resolver.FindNodeOffset("/child@0");
        var result = resolver.GetParentOffset(childOffset);
        Assert.Equal(resolver.RootNodeOffset, result);
    }

    [Fact]
    public void GetParentOffset_RootNode_ShouldReturnMinusOne()
    {
        var resolver = CreateResolver();
        var result = resolver.GetParentOffset(resolver.RootNodeOffset);
        Assert.Equal(-1, result);
    }

    [Fact]
    public void GetNodeName_RootNode_ShouldReturnEmptyString()
    {
        var resolver = CreateResolver();
        var result = resolver.GetNodeName(resolver.RootNodeOffset);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void GetNodeName_ChildNode_ShouldReturnNodeName()
    {
        var resolver = CreateResolver();
        var childOffset = resolver.FindNodeOffset("/child@0");
        var result = resolver.GetNodeName(childOffset);
        Assert.Equal("child@0", result);
    }

    [Fact]
    public void FirstSubnodeOffset_RootNode_ShouldReturnFirstChild()
    {
        var resolver = CreateResolver();
        var result = resolver.FirstSubnodeOffset(resolver.RootNodeOffset);
        Assert.True(result >= 0);
        var name = resolver.GetNodeName(result);
        Assert.Equal("child@0", name);
    }

    [Fact]
    public void FirstSubnodeOffset_LeafNode_ShouldReturnMinusOne()
    {
        var resolver = CreateResolver();
        var grandchildOffset = resolver.FindNodeOffset("/child@0/grandchild");
        var result = resolver.FirstSubnodeOffset(grandchildOffset);
        Assert.Equal(-1, result);
    }

    [Fact]
    public void NextSubnodeOffset_ShouldReturnNextSibling()
    {
        var resolver = CreateResolver();
        var firstChild = resolver.FirstSubnodeOffset(resolver.RootNodeOffset);
        var result = resolver.NextSubnodeOffset(firstChild);
        Assert.True(result >= 0);
        var name = resolver.GetNodeName(result);
        Assert.Equal("child@1", name);
    }

    [Fact]
    public void NextSubnodeOffset_LastChild_ShouldReturnMinusOne()
    {
        var resolver = CreateResolver();
        var firstChild = resolver.FirstSubnodeOffset(resolver.RootNodeOffset);
        var secondChild = resolver.NextSubnodeOffset(firstChild);
        var result = resolver.NextSubnodeOffset(secondChild);
        Assert.Equal(-1, result);
    }

    [Fact]
    public void RootNodeOffset_ShouldBeValid()
    {
        var resolver = CreateResolver();
        var rootOffset = resolver.RootNodeOffset;
        Assert.True(rootOffset >= 0);
        Assert.True(resolver.IsValidOffset(rootOffset));
    }

    [Fact]
    public void IsValidOffset_ValidOffset_ShouldReturnTrue()
    {
        var resolver = CreateResolver();
        var childOffset = resolver.FindNodeOffset("/child@0");
        Assert.True(resolver.IsValidOffset(childOffset));
    }

    [Fact]
    public void IsValidOffset_InvalidOffset_ShouldReturnFalse()
    {
        var resolver = CreateResolver();
        Assert.False(resolver.IsValidOffset(-1));
        Assert.False(resolver.IsValidOffset(0));
        Assert.False(resolver.IsValidOffset(int.MaxValue));
    }
}
