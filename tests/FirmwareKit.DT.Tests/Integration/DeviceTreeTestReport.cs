using System.Text;

namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeTestReport
{
    public class ResourceTestResult
    {
        public string FileName { get; set; } = string.Empty;
        public DeviceTreeArchitecture Architecture { get; set; }
        public string Platform { get; set; } = string.Empty;
        public bool ParseSucceeded { get; set; }
        public bool DtbRoundTripSucceeded { get; set; }
        public bool DtsRoundTripSucceeded { get; set; }
        public bool DeepEqualsSucceeded { get; set; }
        public bool ValidationSucceeded { get; set; }
        public bool StreamingParserSucceeded { get; set; }
        public int NodeCount { get; set; }
        public int PropertyCount { get; set; }
        public string? Compatible { get; set; }
        public string? ErrorMessage { get; set; }
        public long FileSizeBytes { get; set; }
    }

    public List<ResourceTestResult> Results { get; } = new();

    public DateTime GeneratedAt { get; } = DateTime.UtcNow;

    public int TotalResources => Results.Count;
    public int PassedCount => Results.Count(r => r.ParseSucceeded && r.DtbRoundTripSucceeded && r.DtsRoundTripSucceeded);
    public int FailedCount => Results.Count(r => !r.ParseSucceeded || !r.DtbRoundTripSucceeded || !r.DtsRoundTripSucceeded);

    public Dictionary<DeviceTreeArchitecture, int> ArchitectureCount => Results
        .GroupBy(r => r.Architecture)
        .ToDictionary(g => g.Key, g => g.Count());

    public string GenerateReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Device Tree Test Compatibility Report");
        sb.AppendLine("=====================================");
        sb.AppendLine($"Generated: {GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine();

        sb.AppendLine("Summary");
        sb.AppendLine("-------");
        sb.AppendLine($"Total Resources: {TotalResources}");
        sb.AppendLine($"Passed: {PassedCount}");
        sb.AppendLine($"Failed: {FailedCount}");
        sb.AppendLine();

        sb.AppendLine("Architecture Coverage");
        sb.AppendLine("---------------------");
        foreach (var kvp in ArchitectureCount)
        {
            sb.AppendLine($"  {kvp.Key}: {kvp.Value} resources");
        }
        sb.AppendLine();

        sb.AppendLine("Detailed Results");
        sb.AppendLine("----------------");
        sb.AppendLine($"{"File",-40} {"Arch",-8} {"Parse",-6} {"DTB RT",-7} {"DTS RT",-7} {"DeepEq",-7} {"Valid",-6} {"Nodes",-7} {"Compat",-30}");
        sb.AppendLine(new string('-', 120));

        foreach (var result in Results)
        {
            sb.AppendLine($"{result.FileName,-40} {result.Architecture,-8} {(result.ParseSucceeded ? "OK" : "FAIL"),-6} {(result.DtbRoundTripSucceeded ? "OK" : "FAIL"),-7} {(result.DtsRoundTripSucceeded ? "OK" : "FAIL"),-7} {(result.DeepEqualsSucceeded ? "OK" : "FAIL"),-7} {(result.ValidationSucceeded ? "OK" : "FAIL"),-6} {result.NodeCount,-7} {result.Compatible ?? "N/A",-30}");
        }

        sb.AppendLine();

        var failures = Results.Where(r => !r.ParseSucceeded || !r.DtbRoundTripSucceeded || !r.DtsRoundTripSucceeded || !r.DeepEqualsSucceeded).ToList();
        if (failures.Count > 0)
        {
            sb.AppendLine("Failures");
            sb.AppendLine("--------");
            foreach (var failure in failures)
            {
                sb.AppendLine($"  {failure.FileName}: {failure.ErrorMessage ?? "Unknown error"}");
            }
        }
        else
        {
            sb.AppendLine("All tests passed successfully.");
        }

        return sb.ToString();
    }

    public static DeviceTreeTestReport RunComprehensiveTest(DeviceTreeResourceProvider provider)
    {
        var report = new DeviceTreeTestReport();
        var resources = provider.GetDtsResources();

        foreach (var resource in resources)
        {
            var result = new ResourceTestResult
            {
                FileName = resource.FileName,
                Architecture = resource.Architecture,
                Platform = resource.Platform,
                Compatible = resource.Compatible,
                FileSizeBytes = resource.FileSize
            };

            try
            {
                var tree = provider.LoadDeviceTree(resource);
                result.ParseSucceeded = true;
                result.NodeCount = tree.AllNodes.Count();
                result.PropertyCount = tree.Root.Descendants().Sum(n => n.Properties.Count());
                result.Compatible = tree.Root.Property("compatible")?.AsString();

                try
                {
                    var dtbData = tree.ToDtb();
                    var reimported = DeviceTree.FromDtb(dtbData);
                    result.DtbRoundTripSucceeded = reimported.Root.Children.Count == tree.Root.Children.Count;
                }
                catch (Exception ex)
                {
                    result.DtbRoundTripSucceeded = false;
                    result.ErrorMessage = $"DTB round-trip: {ex.Message}";
                }

                try
                {
                    var dts = tree.ToDts();
                    var reimported = DeviceTree.FromDts(dts);
                    result.DtsRoundTripSucceeded =
                        reimported.Root.Property("compatible")?.AsString() == result.Compatible;
                }
                catch (Exception ex)
                {
                    result.DtsRoundTripSucceeded = false;
                    result.ErrorMessage = $"DTS round-trip: {ex.Message}";
                }

                try
                {
                    var dtbData = tree.ToDtb();
                    var reimported = DeviceTree.FromDtb(dtbData);
                    result.DeepEqualsSucceeded = tree.Root.DeepEquals(reimported.Root);
                }
                catch (Exception ex)
                {
                    result.DeepEqualsSucceeded = false;
                    result.ErrorMessage = $"DeepEquals: {ex.Message}";
                }

                try
                {
                    var validationResult = DeviceTreeValidator.Validate(tree);
                    result.ValidationSucceeded = true;
                }
                catch (Exception ex)
                {
                    result.ValidationSucceeded = false;
                    result.ErrorMessage = $"Validation: {ex.Message}";
                }

                try
                {
                    var dtbData = tree.ToDtb();
                    using var stream = new MemoryStream(dtbData);
                    using var parser = new StreamingDtbParser(stream);
                    var parsed = parser.Parse();
                    result.StreamingParserSucceeded = parsed != null && parsed.Root != null;
                }
                catch (Exception ex)
                {
                    result.StreamingParserSucceeded = false;
                    result.ErrorMessage = $"Streaming parser: {ex.Message}";
                }
            }
            catch (Exception ex)
            {
                result.ParseSucceeded = false;
                result.ErrorMessage = ex.Message;
            }

            report.Results.Add(result);
        }

        return report;
    }
}

public class DeviceTreeTestReportTests
{
    private readonly DeviceTreeResourceProvider _provider = DeviceTreeResourceProvider.Instance;

    [Fact]
    public void GenerateReport_ShouldProduceNonEmptyReport()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        var text = report.GenerateReport();
        Assert.NotEmpty(text);
        Assert.Contains("Device Tree Test Compatibility Report", text);
    }

    [Fact]
    public void GenerateReport_ShouldIncludeAllResources()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        Assert.True(report.TotalResources >= 7, $"Expected at least 7 resources, found {report.TotalResources}");
    }

    [Fact]
    public void GenerateReport_AllResourcesShouldParse()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        Assert.True(report.Results.All(r => r.ParseSucceeded),
            $"Parse failures: {string.Join(", ", report.Results.Where(r => !r.ParseSucceeded).Select(r => r.FileName))}");
    }

    [Fact]
    public void GenerateReport_AllResourcesShouldDtbRoundTrip()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        Assert.True(report.Results.All(r => r.DtbRoundTripSucceeded),
            $"DTB round-trip failures: {string.Join(", ", report.Results.Where(r => !r.DtbRoundTripSucceeded).Select(r => r.FileName))}");
    }

    [Fact]
    public void GenerateReport_AllResourcesShouldDtsRoundTrip()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        Assert.True(report.Results.All(r => r.DtsRoundTripSucceeded),
            $"DTS round-trip failures: {string.Join(", ", report.Results.Where(r => !r.DtsRoundTripSucceeded).Select(r => r.FileName))}");
    }

    [Fact]
    public void GenerateReport_MostResourcesShouldDeepEquals()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        var deepEqualsRate = (double)report.Results.Count(r => r.DeepEqualsSucceeded) / report.TotalResources;
        Assert.True(deepEqualsRate >= 0.5,
            $"DeepEquals success rate too low: {deepEqualsRate:P0}. Failures: {string.Join(", ", report.Results.Where(r => !r.DeepEqualsSucceeded).Select(r => r.FileName))}");
    }

    [Fact]
    public void GenerateReport_ShouldCoverMultipleArchitectures()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        Assert.True(report.ArchitectureCount.Count >= 3,
            $"Expected at least 3 architectures, found {report.ArchitectureCount.Count}");
    }

    [Fact]
    public void GenerateReport_AllResourcesShouldHaveNodes()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        Assert.True(report.Results.All(r => r.NodeCount > 0),
            $"Resources with 0 nodes: {string.Join(", ", report.Results.Where(r => r.NodeCount == 0).Select(r => r.FileName))}");
    }

    [Fact]
    public void GenerateReport_AllResourcesShouldHaveCompatible()
    {
        var report = DeviceTreeTestReport.RunComprehensiveTest(_provider);
        Assert.True(report.Results.All(r => !string.IsNullOrEmpty(r.Compatible)),
            $"Resources without compatible: {string.Join(", ", report.Results.Where(r => string.IsNullOrEmpty(r.Compatible)).Select(r => r.FileName))}");
    }
}
