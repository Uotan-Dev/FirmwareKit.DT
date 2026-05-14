namespace FirmwareKit.DT.Tests.Integration;

public class ResourceValidationTests
{
    private readonly DeviceTreeResourceProvider _provider = DeviceTreeResourceProvider.Instance;
    private readonly DeviceTreeFileValidator _validator = new();

    [Fact]
    public void ResourceProvider_ShouldDiscoverAllResources()
    {
        var resources = _provider.GetAllResources();
        Assert.True(resources.Count >= 7, $"Expected at least 7 resources, found {resources.Count}");
    }

    [Fact]
    public void ResourceProvider_ShouldDiscoverArmResources()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm);
        Assert.True(resources.Count >= 3, $"Expected at least 3 ARM resources, found {resources.Count}");
    }

    [Fact]
    public void ResourceProvider_ShouldDiscoverArm64Resources()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.Arm64);
        Assert.True(resources.Count >= 3, $"Expected at least 3 ARM64 resources, found {resources.Count}");
    }

    [Fact]
    public void ResourceProvider_ShouldDiscoverRiscVResources()
    {
        var resources = _provider.GetResourcesByArchitecture(DeviceTreeArchitecture.RiscV);
        Assert.True(resources.Count >= 2, $"Expected at least 2 RISC-V resources, found {resources.Count}");
    }

    [Fact]
    public void ResourceProvider_ShouldDiscoverDtsResources()
    {
        var resources = _provider.GetDtsResources();
        Assert.True(resources.Count >= 7, $"Expected at least 7 DTS resources, found {resources.Count}");
    }

    [Fact]
    public void ResourceProvider_ShouldDiscoverDtsoResources()
    {
        var resources = _provider.GetDtsoResources();
        Assert.True(resources.Count >= 3, $"Expected at least 3 DTSO resources, found {resources.Count}");
    }

    [Fact]
    public void AllDtsResources_ShouldPassValidation()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var result = _validator.Validate(resource.FilePath);
            Assert.True(result.IsValid, $"Validation failed for {resource.FileName}: {string.Join(", ", result.Errors)}");
        }
    }

    [Fact]
    public void AllDtsoResources_ShouldPassValidation()
    {
        var resources = _provider.GetDtsoResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var result = _validator.Validate(resource.FilePath);
            Assert.True(result.IsValid, $"Validation failed for {resource.FileName}: {string.Join(", ", result.Errors)}");
        }
    }

    [Fact]
    public void AllDtsResources_ShouldBeParseable()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            Assert.NotNull(tree);
            Assert.NotNull(tree.Root);
        }
    }

    [Fact]
    public void AllResources_ShouldHaveCompatibleStrings()
    {
        var resources = _provider.GetDtsResources();
        Assert.NotEmpty(resources);

        foreach (var resource in resources)
        {
            var tree = _provider.LoadDeviceTree(resource);
            var compatible = tree.Root.Property("compatible");
            Assert.NotNull(compatible);
            Assert.False(string.IsNullOrEmpty(compatible.AsString()),
                $"Resource {resource.FileName} has no compatible string");
        }
    }

    [Fact]
    public void ResourceProvider_GetResource_ShouldFindSpecificFile()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);
        Assert.Equal(DeviceTreeArchitecture.Arm, resource.Architecture);
    }

    [Fact]
    public void ResourceProvider_GetResource_ShouldReturnNullForMissing()
    {
        var resource = _provider.GetResource("nonexistent.dts");
        Assert.Null(resource);
    }

    [Fact]
    public void ResourceInfo_ShouldHaveCorrectProperties()
    {
        var resource = _provider.GetResource("bcm2835-rpi-b.dts");
        Assert.NotNull(resource);
        Assert.Equal(".dts", resource.Extension);
        Assert.Equal(DeviceTreeArchitecture.Arm, resource.Architecture);
        Assert.True(resource.FileSize > 0);
        Assert.NotEmpty(resource.FileName);
        Assert.NotEmpty(resource.FilePath);
    }

    [Fact]
    public void AllResources_ShouldCoverMultipleArchitectures()
    {
        var resources = _provider.GetAllResources();
        var architectures = resources.Select(r => r.Architecture).Distinct().ToList();
        Assert.True(architectures.Count >= 3,
            $"Expected resources from at least 3 architectures, found {architectures.Count}");
    }
}
