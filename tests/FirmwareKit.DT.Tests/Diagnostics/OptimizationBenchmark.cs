using System.Diagnostics;
namespace FirmwareKit.DT.Tests.Diagnostics
{
    public class OptimizationBenchmark
    {
        private readonly Stopwatch _stopwatch = new();
        private const int Iterations = 100;
        private const int WarmupIterations = 10;

        [Fact]
        public void DtbParsing_Benchmark()
        {
            var tree = CreateLargeTree(1000, 10);
            var dtbData = tree.ToDtb();

            for (int i = 0; i < WarmupIterations; i++)
            {
                _ = DeviceTree.FromDtb(dtbData);
            }

            _stopwatch.Restart();
            for (int i = 0; i < Iterations; i++)
            {
                _ = DeviceTree.FromDtb(dtbData);
            }
            _stopwatch.Stop();

            var avgTime = _stopwatch.ElapsedMilliseconds / (double)Iterations;
            Console.WriteLine($"[DTB Parsing] Average time per parse: {avgTime:F2}ms");
            Console.WriteLine($"[DTB Parsing] Total time for {Iterations} iterations: {_stopwatch.ElapsedMilliseconds}ms");

            Assert.True(avgTime < 50, $"DTB parsing too slow: {avgTime:F2}ms per parse");
        }

        [Fact]
        public void DtsParsing_Benchmark()
        {
            var tree = CreateLargeTree(500, 5);
            var dtsText = tree.ToDts();

            for (int i = 0; i < WarmupIterations; i++)
            {
                _ = DeviceTree.FromDts(dtsText);
            }

            _stopwatch.Restart();
            for (int i = 0; i < Iterations; i++)
            {
                _ = DeviceTree.FromDts(dtsText);
            }
            _stopwatch.Stop();

            var avgTime = _stopwatch.ElapsedMilliseconds / (double)Iterations;
            Console.WriteLine($"[DTS Parsing] Average time per parse: {avgTime:F2}ms");
            Console.WriteLine($"[DTS Parsing] Total time for {Iterations} iterations: {_stopwatch.ElapsedMilliseconds}ms");

            Assert.True(avgTime < 100, $"DTS parsing too slow: {avgTime:F2}ms per parse");
        }

        [Fact]
        public void DtbSerialization_Benchmark()
        {
            var tree = CreateLargeTree(1000, 10);

            for (int i = 0; i < WarmupIterations; i++)
            {
                _ = tree.ToDtb();
            }

            _stopwatch.Restart();
            for (int i = 0; i < Iterations; i++)
            {
                _ = tree.ToDtb();
            }
            _stopwatch.Stop();

            var avgTime = _stopwatch.ElapsedMilliseconds / (double)Iterations;
            Console.WriteLine($"[DTB Serialization] Average time per serialize: {avgTime:F2}ms");
            Console.WriteLine($"[DTB Serialization] Total time for {Iterations} iterations: {_stopwatch.ElapsedMilliseconds}ms");

            Assert.True(avgTime < 30, $"DTB serialization too slow: {avgTime:F2}ms per serialize");
        }

        [Fact]
        public void DtsSerialization_Benchmark()
        {
            var tree = CreateLargeTree(500, 5);

            for (int i = 0; i < WarmupIterations; i++)
            {
                _ = tree.ToDts();
            }

            _stopwatch.Restart();
            for (int i = 0; i < Iterations; i++)
            {
                _ = tree.ToDts();
            }
            _stopwatch.Stop();

            var avgTime = _stopwatch.ElapsedMilliseconds / (double)Iterations;
            Console.WriteLine($"[DTS Serialization] Average time per serialize: {avgTime:F2}ms");
            Console.WriteLine($"[DTS Serialization] Total time for {Iterations} iterations: {_stopwatch.ElapsedMilliseconds}ms");

            Assert.True(avgTime < 50, $"DTS serialization too slow: {avgTime:F2}ms per serialize");
        }

        [Fact]
        public void NodeSearch_Benchmark()
        {
            var tree = CreateLargeTree(10000, 3);

            for (int i = 0; i < WarmupIterations; i++)
            {
                _ = tree.FindAllCompatible("test-device").ToList();
            }

            _stopwatch.Restart();
            for (int i = 0; i < Iterations; i++)
            {
                _ = tree.FindAllCompatible("test-device").ToList();
            }
            _stopwatch.Stop();

            var avgTime = _stopwatch.ElapsedMilliseconds / (double)Iterations;
            Console.WriteLine($"[Node Search] Average time per search: {avgTime:F2}ms");
            Console.WriteLine($"[Node Search] Total time for {Iterations} iterations: {_stopwatch.ElapsedMilliseconds}ms");

            Assert.True(avgTime < 50, $"Node search too slow: {avgTime:F2}ms per search");
        }

        [Fact]
        public void MemoryUsage_Benchmark()
        {
            var tree = CreateLargeTree(5000, 5);
            var dtbData = tree.ToDtb();

            long startMemory = GC.GetTotalMemory(true);

            _stopwatch.Restart();
            for (int i = 0; i < Iterations; i++)
            {
                var parsed = DeviceTree.FromDtb(dtbData);
                parsed = null;
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
            _stopwatch.Stop();

            long endMemory = GC.GetTotalMemory(true);
            long memoryDiff = endMemory - startMemory;

            Console.WriteLine($"[Memory Usage] Memory delta after {Iterations} parses: {memoryDiff / 1024.0 / 1024.0:F2} MB");
            Console.WriteLine($"[Memory Usage] Average memory per parse: {memoryDiff / (double)Iterations / 1024.0:F2} KB");

            Assert.True(memoryDiff / (double)Iterations < 5000 * 1024,
                $"Memory usage too high: {memoryDiff / (double)Iterations / 1024.0:F2} KB per parse");
        }

        [Fact]
        public void SymbolReferenceResolution_Benchmark()
        {
            var tree = CreateTreeWithSymbolReferences(1000);
            var dtsText = tree.ToDts();

            for (int i = 0; i < WarmupIterations; i++)
            {
                _ = DeviceTree.FromDts(dtsText);
            }

            _stopwatch.Restart();
            for (int i = 0; i < Iterations; i++)
            {
                _ = DeviceTree.FromDts(dtsText);
            }
            _stopwatch.Stop();

            var avgTime = _stopwatch.ElapsedMilliseconds / (double)Iterations;
            Console.WriteLine($"[Symbol Resolution] Average time per parse: {avgTime:F2}ms");
            Console.WriteLine($"[Symbol Resolution] Total time for {Iterations} iterations: {_stopwatch.ElapsedMilliseconds}ms");

            Assert.True(avgTime < 100, $"Symbol resolution too slow: {avgTime:F2}ms per parse");
        }

        [Fact]
        public void OverlayApplication_Benchmark()
        {
            var baseTree = CreateLargeTree(500, 3);
            var overlay = CreateOverlayTree(100);

            for (int i = 0; i < WarmupIterations; i++)
            {
                var tempBase = CreateLargeTree(500, 3);
                tempBase.ApplyOverlay(overlay);
            }

            _stopwatch.Restart();
            for (int i = 0; i < Iterations; i++)
            {
                var tempBase = CreateLargeTree(500, 3);
                tempBase.ApplyOverlay(overlay);
            }
            _stopwatch.Stop();

            var avgTime = _stopwatch.ElapsedMilliseconds / (double)Iterations;
            Console.WriteLine($"[Overlay Application] Average time per apply: {avgTime:F2}ms");
            Console.WriteLine($"[Overlay Application] Total time for {Iterations} iterations: {_stopwatch.ElapsedMilliseconds}ms");

            Assert.True(avgTime < 150, $"Overlay application too slow: {avgTime:F2}ms per apply");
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

        private DeviceTree CreateTreeWithSymbolReferences(int nodeCount)
        {
            var tree = new DeviceTree();
            tree.BootCpuId = 0;
            tree.Root.AddProperty(DeviceTreeProperty.CreateString("compatible", "test,board"));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 2u));
            tree.Root.AddProperty(DeviceTreeProperty.CreateCells("#size-cells", 2u));

            var symbolsNode = tree.Root.AddChild("__symbols__");
            var rnd = new Random(42);

            for (int i = 0; i < nodeCount; i++)
            {
                var node = tree.Root.AddChild($"node-{i}", $"0x{i:X8}");
                node.Phandle = (uint)(0x1000 + i);
                symbolsNode.AddProperty(DeviceTreeProperty.CreateString($"label_{i}", $"/node-{i}"));
            }

            var refNode = tree.Root.AddChild("reference-node");
            var refValues = new List<uint>();
            for (int i = 0; i < Math.Min(100, nodeCount); i += 10)
            {
                refValues.Add((uint)(0x1000 + i));
            }
            refNode.AddProperty(DeviceTreeProperty.CreateCells("referenced-nodes", refValues.ToArray()));

            return tree;
        }
    }

}
