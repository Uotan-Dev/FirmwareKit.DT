namespace FirmwareKit.DT.Tests.Semantics
{
    public class InterruptMapParserTests
    {
        [Fact]
        public void ParseInterruptMap_BasicEntry_ShouldParseCorrectly()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        reg = <0x1000 0x100>;
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        reg = <0x2000 0x100>;
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 0x2 &intc 0xA 0xB>;
        interrupt-map-mask = <0xFF 0xFF 0xFF>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;
            var entries = nexus.ParseInterruptMap(tree);

            Assert.Single(entries);
            Assert.Equal(0x0u, entries[0].ChildAddress[0]);
            Assert.Equal(0x1u, entries[0].ChildInterrupt[0]);
            Assert.Equal(0x2u, entries[0].ChildInterrupt[1]);
            Assert.Equal(2, entries[0].ParentInterrupt.Length);
            Assert.Equal(0xAu, entries[0].ParentInterrupt[0]);
            Assert.Equal(0xBu, entries[0].ParentInterrupt[1]);
        }

        [Fact]
        public void ParseInterruptMap_MultipleEntries_ShouldParseAll()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        reg = <0x1000 0x100>;
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        reg = <0x2000 0x100>;
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 0x2 &intc 0xA 0xB 0x1 0x3 0x4 &intc 0xC 0xD>;
        interrupt-map-mask = <0xFF 0xFF 0xFF>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;
            var entries = nexus.ParseInterruptMap(tree);

            Assert.Equal(2, entries.Count);
            Assert.Equal(0x0u, entries[0].ChildAddress[0]);
            Assert.Equal(0x1u, entries[0].ChildInterrupt[0]);
            Assert.Equal(0x2u, entries[0].ChildInterrupt[1]);
            Assert.Equal(0x1u, entries[1].ChildAddress[0]);
            Assert.Equal(0x3u, entries[1].ChildInterrupt[0]);
            Assert.Equal(0x4u, entries[1].ChildInterrupt[1]);
        }

        [Fact]
        public void ParseInterruptMapMask_ShouldParseCorrectly()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        reg = <0x1000 0x100>;
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        reg = <0x2000 0x100>;
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 0x2 &intc 0xA 0xB>;
        interrupt-map-mask = <0xFF00 0xFF 0xFF>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;
            var mask = nexus.ParseInterruptMapMask();

            Assert.Single(mask.AddressMask);
            Assert.Equal(0xFF00u, mask.AddressMask[0]);
            Assert.Equal(2, mask.InterruptMask.Length);
            Assert.Equal(0xFFu, mask.InterruptMask[0]);
            Assert.Equal(0xFFu, mask.InterruptMask[1]);
        }

        [Fact]
        public void ParseInterruptMapMask_MissingMaskProperty_ShouldReturnDefaultMask()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        reg = <0x1000 0x100>;
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        reg = <0x2000 0x100>;
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 0x2 &intc 0xA 0xB>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;
            var mask = nexus.ParseInterruptMapMask();

            Assert.Single(mask.AddressMask);
            Assert.Equal(0xFFFFFFFFu, mask.AddressMask[0]);
            Assert.Equal(2, mask.InterruptMask.Length);
            Assert.Equal(0xFFFFFFFFu, mask.InterruptMask[0]);
            Assert.Equal(0xFFFFFFFFu, mask.InterruptMask[1]);
        }

        [Fact]
        public void ResolveInterrupt_MatchingEntry_ShouldReturnEntry()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        reg = <0x1000 0x100>;
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        reg = <0x2000 0x100>;
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 0x2 &intc 0xA 0xB>;
        interrupt-map-mask = <0xFF 0xFF 0xFF>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;
            var result = nexus.ResolveInterrupt(tree, new uint[] { 0x0 }, new uint[] { 0x1, 0x2 });

            Assert.NotNull(result);
            Assert.Equal(0x0u, result.Value.ChildAddress[0]);
            Assert.Equal(0x1u, result.Value.ChildInterrupt[0]);
            Assert.Equal(0x2u, result.Value.ChildInterrupt[1]);
            Assert.Equal(0xAu, result.Value.ParentInterrupt[0]);
            Assert.Equal(0xBu, result.Value.ParentInterrupt[1]);
        }

        [Fact]
        public void ResolveInterrupt_NoMatchingEntry_ShouldReturnNull()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        reg = <0x1000 0x100>;
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        reg = <0x2000 0x100>;
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 0x2 &intc 0xA 0xB>;
        interrupt-map-mask = <0xFF 0xFF 0xFF>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;
            var result = nexus.ResolveInterrupt(tree, new uint[] { 0x99 }, new uint[] { 0xFF, 0xFF });

            Assert.Null(result);
        }

        [Fact]
        public void ResolveInterruptRecursive_SingleLevel_ShouldResolve()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        reg = <0x1000 0x100>;
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        reg = <0x2000 0x100>;
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 0x2 &intc 0xA 0xB>;
        interrupt-map-mask = <0xFF 0xFF 0xFF>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;
            var path = nexus.ResolveInterruptRecursive(tree, new uint[] { 0x0 }, new uint[] { 0x1, 0x2 });

            Assert.Single(path);
            Assert.Equal(0x0u, path[0].ChildAddress[0]);
            Assert.Equal(0xAu, path[0].ParentInterrupt[0]);
            Assert.Equal(0xBu, path[0].ParentInterrupt[1]);
        }

        [Fact]
        public void ResolveInterruptRecursive_MultiLevel_ShouldResolveChain()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        reg = <0x1000 0x100>;
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus1: nexus@3000 {
        reg = <0x3000 0x100>;
        #address-cells = <0>;
        #interrupt-cells = <1>;
        interrupt-map = <0x5 &intc 0xC 0xD>;
        interrupt-map-mask = <0xFF>;
    };

    nexus@2000 {
        reg = <0x2000 0x100>;
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 0x2 &nexus1 0x5>;
        interrupt-map-mask = <0xFF 0xFF 0xFF>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;
            var path = nexus.ResolveInterruptRecursive(tree, new uint[] { 0x0 }, new uint[] { 0x1, 0x2 });

            Assert.Equal(2, path.Count);
            Assert.Equal(0x0u, path[0].ChildAddress[0]);
            Assert.Equal(0x1u, path[0].ChildInterrupt[0]);
            Assert.Equal(0x2u, path[0].ChildInterrupt[1]);
            Assert.Equal(0x5u, path[0].ParentInterrupt[0]);
            Assert.Empty(path[1].ChildAddress);
            Assert.Equal(0x5u, path[1].ChildInterrupt[0]);
            Assert.Equal(0xCu, path[1].ParentInterrupt[0]);
            Assert.Equal(0xDu, path[1].ParentInterrupt[1]);
        }

        [Fact]
        public void ResolveInterruptRecursive_CircularReference_ShouldTerminate()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    nexus_a: nexus@a000 {
        reg = <0xA000 0x100>;
        #address-cells = <0>;
        #interrupt-cells = <1>;
        interrupt-map = <0x1 &nexus_b 0x3>;
        interrupt-map-mask = <0xFF>;
    };

    nexus_b: nexus@b000 {
        reg = <0xB000 0x100>;
        #address-cells = <0>;
        #interrupt-cells = <1>;
        interrupt-map = <0x3 &nexus_a 0x1>;
        interrupt-map-mask = <0xFF>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexusA = tree.Root.FindChild("nexus@a000")!;

            Assert.Throws<InvalidOperationException>(() =>
                nexusA.ResolveInterruptRecursive(tree, Array.Empty<uint>(), new uint[] { 0x1 }));
        }

        [Fact]
        public void InterruptMapEntry_Equality_ShouldWork()
        {
            var a = new InterruptMapEntry(
                new uint[] { 0x0 }, new uint[] { 0x1, 0x2 }, 1, new uint[] { 0xA, 0xB });
            var b = new InterruptMapEntry(
                new uint[] { 0x0 }, new uint[] { 0x1, 0x2 }, 1, new uint[] { 0xA, 0xB });
            var c = new InterruptMapEntry(
                new uint[] { 0x1 }, new uint[] { 0x1, 0x2 }, 1, new uint[] { 0xA, 0xB });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
            Assert.True(a != c);
            Assert.False(a == c);
        }

        [Fact]
        public void InterruptMapMask_Equality_ShouldWork()
        {
            var a = new InterruptMapMask(new uint[] { 0xFF }, new uint[] { 0xFF, 0xFF });
            var b = new InterruptMapMask(new uint[] { 0xFF }, new uint[] { 0xFF, 0xFF });
            var c = new InterruptMapMask(new uint[] { 0x00 }, new uint[] { 0xFF, 0xFF });

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
            Assert.True(a == b);
            Assert.False(a != b);
            Assert.True(a != c);
            Assert.False(a == c);
        }
    }
}
