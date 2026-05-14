namespace FirmwareKit.DT.Tests.Semantics
{
    public class NexusNodeParserTests
    {
        [Fact]
        public void DetectNexusType_InterruptNexus_ShouldReturnInterrupt()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 &intc 0xA 0xB>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;

            var result = nexus.DetectNexusType();

            Assert.Equal(NexusType.Interrupt, result);
        }

        [Fact]
        public void DetectNexusType_DmaNexus_ShouldReturnDma()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    dma-controller@3000 {
        #dma-cells = <1>;
        dma-ranges = <0x0 0x10000000 0x10000>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var node = tree.Root.FindChild("dma-controller@3000")!;

            var result = node.DetectNexusType();

            Assert.Equal(NexusType.Dma, result);
        }

        [Fact]
        public void DetectNexusType_ClockNexus_ShouldReturnClock()
        {
            var dts = """
/dts-v1/;

/ {
    clock-provider@4000 {
        #clock-cells = <1>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var node = tree.Root.FindChild("clock-provider@4000")!;

            var result = node.DetectNexusType();

            Assert.Equal(NexusType.Clock, result);
        }

        [Fact]
        public void DetectNexusType_RegularNode_ShouldReturnCustom()
        {
            var dts = """
/dts-v1/;

/ {
    regular-node {
        compatible = "vendor,device";
        reg = <0x5000 0x100>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var node = tree.Root.FindChild("regular-node")!;

            var result = node.DetectNexusType();

            Assert.Equal(NexusType.Custom, result);
        }

        [Fact]
        public void GetNexusInfo_InterruptNexus_ShouldReturnCorrectInfo()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        #address-cells = <1>;
        #interrupt-cells = <3>;
        interrupt-map = <0x0 0x1 0x2 &intc 0xA 0xB>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;

            var info = nexus.GetNexusInfo();

            Assert.Equal(NexusType.Interrupt, info.Type);
            Assert.Equal(1, info.AddressCells);
            Assert.Equal(3, info.InterruptCells);
            Assert.True(info.IsNexus);
            Assert.Equal("#interrupt-cells", info.CellsPropertyName);
            Assert.Same(nexus, info.Node);
        }

        [Fact]
        public void IsInterruptNexus_WithInterruptMap_ShouldReturnTrue()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    intc: interrupt-controller@1000 {
        interrupt-controller;
        #interrupt-cells = <2>;
    };

    nexus@2000 {
        #address-cells = <1>;
        #interrupt-cells = <2>;
        interrupt-map = <0x0 0x1 &intc 0xA 0xB>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var nexus = tree.Root.FindChild("nexus@2000")!;

            Assert.True(nexus.IsInterruptNexus());
        }

        [Fact]
        public void IsInterruptNexus_WithoutInterruptMap_ShouldReturnFalse()
        {
            var dts = """
/dts-v1/;

/ {
    intc: interrupt-controller@1000 {
        interrupt-controller;
        #interrupt-cells = <2>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var intc = tree.Root.FindChild("interrupt-controller@1000")!;

            Assert.False(intc.IsInterruptNexus());
        }

        [Fact]
        public void IsDmaNexus_WithDmaRanges_ShouldReturnTrue()
        {
            var dts = """
/dts-v1/;

/ {
    dma-controller@3000 {
        #dma-cells = <1>;
        dma-ranges = <0x0 0x10000000 0x10000>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var node = tree.Root.FindChild("dma-controller@3000")!;

            Assert.True(node.IsDmaNexus());
        }

        [Fact]
        public void ParseInterruptCells_WithProperty_ShouldReturnValue()
        {
            var dts = """
/dts-v1/;

/ {
    intc: interrupt-controller@1000 {
        interrupt-controller;
        #interrupt-cells = <3>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var intc = tree.Root.FindChild("interrupt-controller@1000")!;

            var result = intc.ParseInterruptCells();

            Assert.Equal(3, result);
        }

        [Fact]
        public void ParseInterruptCells_InheritedFromParent_ShouldReturnValue()
        {
            var dts = """
/dts-v1/;

/ {
    #address-cells = <1>;
    #size-cells = <1>;

    soc {
        #address-cells = <1>;
        #size-cells = <1>;
        #interrupt-cells = <2>;

        device@1000 {
            compatible = "vendor,device";
        };
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var device = tree.Root.FindChild("soc")!.FindChild("device@1000")!;

            var result = device.ParseInterruptCells();

            Assert.Equal(2, result);
        }

        [Fact]
        public void GetCellsProperty_DirectProperty_ShouldReturnValue()
        {
            var dts = """
/dts-v1/;

/ {
    clock-provider {
        #clock-cells = <2>;
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var node = tree.Root.FindChild("clock-provider")!;

            var result = node.GetCellsProperty("#clock-cells");

            Assert.Equal(2u, result);
        }

        [Fact]
        public void GetCellsProperty_MissingProperty_ShouldReturnZero()
        {
            var dts = """
/dts-v1/;

/ {
    regular-node {
        compatible = "vendor,device";
    };
};
""";
            var tree = DeviceTree.FromDts(dts);
            var node = tree.Root.FindChild("regular-node")!;

            var result = node.GetCellsProperty("#phy-cells");

            Assert.Equal(0u, result);
        }

        [Fact]
        public void NexusMappingResult_Equality_ShouldWork()
        {
            var targetNode = new DeviceTreeNode("target");
            var input = new uint[] { 1, 2 };
            var output = new uint[] { 3, 4 };

            var a = new NexusMappingResult(input, 0x10, output, targetNode);
            var b = new NexusMappingResult(new uint[] { 1, 2 }, 0x10, new uint[] { 3, 4 }, targetNode);

            Assert.True(a.Equals(b));
            Assert.True(a == b);
            Assert.False(a != b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());

            var c = new NexusMappingResult(input, 0x20, output, targetNode);
            Assert.False(a.Equals(c));
            Assert.False(a == c);
        }
    }
}
