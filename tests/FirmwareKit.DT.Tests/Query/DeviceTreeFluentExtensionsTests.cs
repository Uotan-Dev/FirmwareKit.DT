namespace FirmwareKit.DT.Tests.Query
{
    public class DeviceTreeFluentExtensionsTests
    {
        [Fact]
        public void WithRootProperty_ShouldAddProperty()
        {
            var tree = new DeviceTree()
                .WithRootProperty("test", new byte[] { 1, 2, 3 });

            Assert.NotNull(tree.Root.Property("test"));
        }

        [Fact]
        public void WithRootString_ShouldAddStringProperty()
        {
            var tree = new DeviceTree()
                .WithRootString("compatible", "vendor,board");

            Assert.Equal("vendor,board", tree.Root.Property("compatible")?.AsString());
        }

        [Fact]
        public void WithRootCells_ShouldAddCellsProperty()
        {
            var tree = new DeviceTree()
                .WithRootCells("reg", 0x1000, 0x100);

            var prop = tree.Root.Property("reg");
            Assert.NotNull(prop);
            Assert.Equal(8, prop.AsBytes().Length);
        }

        [Fact]
        public void AddChild_ShouldAddChildNode()
        {
            var tree = new DeviceTree();
            var child = tree.Root.AddChild("uart", "1000");

            Assert.Equal("uart", child.Name);
            Assert.Equal("1000", child.UnitAddress);
            Assert.Single(tree.Root.Children);
        }

        [Fact]
        public void AddChild_WithoutUnitAddress_ShouldAddChildNode()
        {
            var tree = new DeviceTree();
            var child = tree.Root.AddChild("memory");

            Assert.Equal("memory", child.Name);
            Assert.Null(child.UnitAddress);
        }

        [Fact]
        public void WithProperty_ShouldAddPropertyToNode()
        {
            var tree = new DeviceTree();
            var child = tree.Root.AddChild("node")
                .WithProperty("data", new byte[] { 1, 2, 3 });

            Assert.NotNull(child.Property("data"));
        }

        [Fact]
        public void WithString_ShouldAddStringPropertyToNode()
        {
            var tree = new DeviceTree();
            var child = tree.Root.AddChild("node")
                .WithString("compatible", "vendor,device");

            Assert.Equal("vendor,device", child.Property("compatible")?.AsString());
        }

        [Fact]
        public void WithStringList_ShouldAddStringListPropertyToNode()
        {
            var tree = new DeviceTree();
            var child = tree.Root.AddChild("node")
                .WithStringList("compatible", "vendor,device", "vendor,soc");

            var values = child.Property("compatible")?.AsStringList();
            Assert.Equal(2, values?.Count());
        }

        [Fact]
        public void WithCells_ShouldAddCellsPropertyToNode()
        {
            var tree = new DeviceTree();
            var child = tree.Root.AddChild("node")
                .WithCells("reg", 0x1000, 0x100);

            Assert.NotNull(child.Property("reg"));
        }

        [Fact]
        public void WithPhandle_ShouldAddPhandleProperty()
        {
            var tree = new DeviceTree();
            var child = tree.Root.AddChild("node")
                .WithPhandle(5);

            Assert.Equal(5u, child.Phandle);
            Assert.NotNull(child.Property("phandle"));
        }

        [Fact]
        public void FluentChaining_ShouldBuildComplexTree()
        {
            var tree = new DeviceTree()
                .WithRootString("compatible", "vendor,board")
                .WithRootCells("#address-cells", 1)
                .WithRootCells("#size-cells", 1);

            var uart = tree.Root.AddChild("serial", "10000")
                .WithString("compatible", "ns16550")
                .WithCells("reg", 0x10000, 0x100)
                .WithCells("interrupts", 5);

            Assert.Equal("vendor,board", tree.Root.Property("compatible")?.AsString());
            Assert.Equal("ns16550", uart.Property("compatible")?.AsString());
            Assert.Equal("serial", uart.Name);
            Assert.Equal("10000", uart.UnitAddress);
        }

        [Fact]
        public void ApplyOverlayIfValid_ShouldApplyValidOverlay()
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 1));

            var overlay = new DeviceTree();
            overlay.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,board"));

            tree.ApplyOverlayIfValid(overlay);
        }

        [Fact]
        public void ApplyOverlayIfValid_InvalidOverlay_ShouldNotThrow()
        {
            var tree = new DeviceTree();
            var overlay = new DeviceTree();

            tree.ApplyOverlayIfValid(overlay);
        }
    }

}
