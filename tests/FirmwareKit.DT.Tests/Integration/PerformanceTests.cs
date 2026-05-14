using System.Diagnostics;
namespace FirmwareKit.DT.Tests.Integration
{
    public class PerformanceTests
    {
        private readonly Stopwatch _stopwatch = new();

        [Fact]
        public void DtbParsingPerformance_ShouldBeFast()
        {
            var tree = CreateLargeTree(1000, 10);

            _stopwatch.Restart();
            var dtbData = tree.ToDtb();
            _stopwatch.Stop();
            var serializeTime = _stopwatch.ElapsedMilliseconds;

            _stopwatch.Restart();
            var parsedTree = DeviceTree.FromDtb(dtbData);
            _stopwatch.Stop();
            var parseTime = _stopwatch.ElapsedMilliseconds;

            Assert.NotNull(parsedTree);
            Assert.True(serializeTime < 1000, $"Serialization took {serializeTime}ms, expected < 1000ms");
            Assert.True(parseTime < 1000, $"Parsing took {parseTime}ms, expected < 1000ms");
        }

        [Fact]
        public void DtsParsingPerformance_ShouldBeFast()
        {
            var tree = CreateLargeTree(500, 5);

            _stopwatch.Restart();
            var dtsText = tree.ToDts();
            _stopwatch.Stop();
            var serializeTime = _stopwatch.ElapsedMilliseconds;

            _stopwatch.Restart();
            var parsedTree = DeviceTree.FromDts(dtsText);
            _stopwatch.Stop();
            var parseTime = _stopwatch.ElapsedMilliseconds;

            Assert.NotNull(parsedTree);
            Assert.True(serializeTime < 2000, $"Serialization took {serializeTime}ms, expected < 2000ms");
            Assert.True(parseTime < 2000, $"Parsing took {parseTime}ms, expected < 2000ms");
        }

        [Fact]
        public async Task AsyncFileOperations_ShouldBeEfficient()
        {
            var tree = CreateLargeTree(200, 5);
            var tempPath = System.IO.Path.GetTempFileName();

            try
            {
                _stopwatch.Restart();
                await tree.SaveDtbFileAsync(tempPath, TestContext.Current.CancellationToken);
                _stopwatch.Stop();
                var writeTime = _stopwatch.ElapsedMilliseconds;

                _stopwatch.Restart();
                var loadedTree = await DeviceTree.LoadDtbFileAsync(tempPath, TestContext.Current.CancellationToken);
                _stopwatch.Stop();
                var readTime = _stopwatch.ElapsedMilliseconds;

                Assert.NotNull(loadedTree);
                Assert.True(writeTime < 500, $"Async write took {writeTime}ms, expected < 500ms");
                Assert.True(readTime < 500, $"Async read took {readTime}ms, expected < 500ms");
            }
            finally
            {
                System.IO.File.Delete(tempPath);
            }
        }

        [Fact]
        public void ValidationPerformance_ShouldBeFast()
        {
            var tree = CreateLargeTree(500, 5);

            _stopwatch.Restart();
            _ = DeviceTreeValidator.Validate(tree);
            _stopwatch.Stop();
            var validationTime = _stopwatch.ElapsedMilliseconds;

            Assert.True(validationTime < 500, $"Validation took {validationTime}ms, expected < 500ms");
        }

        [Fact]
        public void NodeSearchPerformance_ShouldBeFast()
        {
            var tree = CreateLargeTree(1000, 3);

            _stopwatch.Restart();
            var nodes = tree.FindAllCompatible("test-device").ToList();
            _stopwatch.Stop();
            var searchTime = _stopwatch.ElapsedMilliseconds;

            Assert.True(nodes.Count > 0);
            Assert.True(searchTime < 100, $"Search took {searchTime}ms, expected < 100ms");
        }

        [Fact]
        public void OverlayApplicationPerformance_ShouldBeFast()
        {
            var baseTree = CreateLargeTree(500, 3);
            var overlay = CreateOverlayTree(100);

            _stopwatch.Restart();
            baseTree.ApplyOverlay(overlay);
            _stopwatch.Stop();
            var applyTime = _stopwatch.ElapsedMilliseconds;

            Assert.True(applyTime < 500, $"Overlay application took {applyTime}ms, expected < 500ms");
        }

        [Fact]
        public void ParallelValidation_ShouldScaleWell()
        {
            var trees = Enumerable.Range(0, 100)
                .Select(_ => CreateLargeTree(1000, 5))
                .ToArray();

            _stopwatch.Restart();
            foreach (var tree in trees)
            {
                DeviceTreeValidator.Validate(tree);
            }
            _stopwatch.Stop();
            var sequentialTime = _stopwatch.ElapsedMilliseconds;

            _stopwatch.Restart();
            DeviceTreeParallel.ValidateParallel(trees);
            _stopwatch.Stop();
            var parallelTime = _stopwatch.ElapsedMilliseconds;

            var speedup = (double)sequentialTime / Math.Max(1, parallelTime);
            Assert.True(speedup >= 1.0,
                $"Parallel ({parallelTime}ms) should not be slower than sequential ({sequentialTime}ms)");

            Assert.True(sequentialTime > 50,
                $"Sequential time ({sequentialTime}ms) should be meaningful for benchmarking");
        }

        [Fact]
        public void LabelCache_ShouldProvideFastLookup()
        {
            var tree = CreateTreeWithSymbols(500);
            var labels = tree.LabelToNode.Keys.ToList();

            _stopwatch.Restart();
            for (int i = 0; i < 1000; i++)
            {
                foreach (var label in labels)
                {
                    _ = tree.FindNodeByLabel(label);
                }
            }
            _stopwatch.Stop();
            var cachedTime = _stopwatch.ElapsedMilliseconds;

            Assert.True(labels.Count > 0);
            Assert.True(cachedTime < 500, $"Label lookup took {cachedTime}ms, expected < 500ms");
        }

        [Fact]
        public void PhandleCache_ShouldProvideFastLookup()
        {
            var tree = CreateTreeWithPhandles(500);
            var phandles = tree.PhandleToNode.Keys.ToList();

            _stopwatch.Restart();
            for (int i = 0; i < 1000; i++)
            {
                foreach (var phandle in phandles)
                {
                    _ = tree.FindNodeByPhandleFast(phandle);
                }
            }
            _stopwatch.Stop();
            var cachedTime = _stopwatch.ElapsedMilliseconds;

            Assert.True(phandles.Count > 0);
            Assert.True(cachedTime < 500, $"Phandle lookup took {cachedTime}ms, expected < 500ms");
        }

        [Fact]
        public void CacheInvalidation_ShouldRebuildOnDemand()
        {
            var tree = CreateLargeTree(100, 3);
            _ = tree.LabelToNode;
            _ = tree.PhandleToNode;

            _stopwatch.Restart();
            tree.InvalidateCaches();
            _ = tree.LabelToNode;
            _ = tree.PhandleToNode;
            _stopwatch.Stop();
            var rebuildTime = _stopwatch.ElapsedMilliseconds;

            Assert.True(rebuildTime < 200, $"Cache rebuild took {rebuildTime}ms, expected < 200ms");
        }

        private DeviceTree CreateLargeTree(int nodeCount, int maxChildrenPerNode)
        {
            var tree = new DeviceTree();
            tree.BootCpuId = 0;
            tree.MemoryReservations.Add(new MemoryReservation(0x10000000, 0x10000000));
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2u));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2u));

            var rnd = new Random(42);

            for (int i = 0; i < nodeCount; i++)
            {
                var depth = rnd.Next(1, 4);
                DeviceTreeNode current = tree.Root;

                for (int d = 0; d < depth; d++)
                {
                    current = current.AddChild($"level{d}-{i}", $"0x{rnd.Next(0x10000000):X8}");
                }

                current.AddProperty(DeviceTreeProperty.CreateString("compatible", "test-device"));
                current.AddProperty(DeviceTreeProperty.CreateCells("reg", (uint)rnd.Next(0x10000000), (uint)rnd.Next(0x1000)));
            }

            return tree;
        }

        private DeviceTree CreateOverlayTree(int nodeCount)
        {
            var tree = new DeviceTree();
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test-root"));

            var overlayNode = tree.Root.AddChild("__overlay__");
            overlayNode.AddProperty(DeviceTreeProperty.CreateString("compatible", "test-overlay"));

            var rnd = new Random(99);

            for (int i = 0; i < nodeCount; i++)
            {
                var childNode = overlayNode.AddChild($"overlay-node-{i}");
                childNode.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
                childNode.AddProperty(DeviceTreeProperty.CreateCells("phandle", (uint)(0x1000 + i)));
            }

            return tree;
        }

        private DeviceTree CreateTreeWithSymbols(int nodeCount)
        {
            var tree = new DeviceTree();
            tree.BootCpuId = 0;
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));

            var symbolsNode = tree.Root.AddChild("__symbols__");
            var rnd = new Random(42);

            for (int i = 0; i < nodeCount; i++)
            {
                var node = tree.Root.AddChild($"node-{i}", $"0x{i:X8}");
                node.AddProperty(DeviceTreeProperty.CreateString("label", $"label_{i}"));
                symbolsNode.AddProperty(DeviceTreeProperty.CreateString($"sym_{i}", $"/node-{i}"));
            }

            return tree;
        }

        private DeviceTree CreateTreeWithPhandles(int nodeCount)
        {
            var tree = new DeviceTree();
            tree.BootCpuId = 0;
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));

            var rnd = new Random(42);

            for (int i = 0; i < nodeCount; i++)
            {
                var node = tree.Root.AddChild($"node-{i}", $"0x{i:X8}");
                node.AddProperty(DeviceTreeProperty.CreateCells("phandle", (uint)(0x1000 + i)));
                node.AddProperty(DeviceTreeProperty.CreateString("compatible", "test-device"));
            }

            return tree;
        }
    }
}
