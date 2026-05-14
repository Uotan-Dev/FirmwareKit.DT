namespace FirmwareKit.DT.Tests.Integration;

public enum DeviceTreeArchitecture
{
    Arm,
    Arm64,
    RiscV
}

public class DeviceTreeResourceInfo
{
    public string FileName { get; }
    public string FilePath { get; }
    public string Extension { get; }
    public DeviceTreeArchitecture Architecture { get; }
    public string Platform { get; }
    public string Compatible { get; }
    public string Model { get; }
    public long FileSize { get; }

    public DeviceTreeResourceInfo(
        string filePath,
        DeviceTreeArchitecture architecture,
        string platform,
        string compatible,
        string model)
    {
        FilePath = filePath;
        FileName = Path.GetFileName(filePath);
        Extension = Path.GetExtension(filePath).ToLowerInvariant();
        Architecture = architecture;
        Platform = platform;
        Compatible = compatible;
        Model = model;
        FileSize = new FileInfo(filePath).Length;
    }

    public override string ToString() => $"[{Architecture}] {FileName} ({Platform})";
}

public class DeviceTreeResourceProvider
{
    private static readonly Lazy<DeviceTreeResourceProvider> _instance =
        new(() => new DeviceTreeResourceProvider());

    public static DeviceTreeResourceProvider Instance => _instance.Value;

    private readonly List<DeviceTreeResourceInfo> _resources = new();
    private bool _initialized;

    private static string FindResourcesRoot()
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var dir = baseDir;
        while (dir != null && !Directory.Exists(Path.Combine(dir, "tests")))
            dir = Directory.GetParent(dir)?.FullName;

        if (dir != null)
        {
            var path = Path.Combine(dir, "tests", "DeviceTreeResources");
            if (Directory.Exists(path))
                return path;
        }

        var directPath = Path.Combine(baseDir, "DeviceTreeResources");
        if (Directory.Exists(directPath))
            return directPath;

        throw new DirectoryNotFoundException("DeviceTreeResources directory not found");
    }

    public void Initialize()
    {
        if (_initialized) return;

        var root = FindResourcesRoot();
        DiscoverResources(root);
        _initialized = true;
    }

    private void DiscoverResources(string root)
    {
        DiscoverDirectory(Path.Combine(root, "arm"), DeviceTreeArchitecture.Arm);
        DiscoverDirectory(Path.Combine(root, "arm64"), DeviceTreeArchitecture.Arm64);
        DiscoverDirectory(Path.Combine(root, "riscv"), DeviceTreeArchitecture.RiscV);
        DiscoverDirectory(Path.Combine(root, "overlays"), DeviceTreeArchitecture.Arm, true);
        DiscoverDirectory(Path.Combine(root, "misc"), DeviceTreeArchitecture.Arm);
    }

    private void DiscoverDirectory(string directory, DeviceTreeArchitecture arch, bool isOverlay = false)
    {
        if (!Directory.Exists(directory)) return;

        foreach (var file in Directory.GetFiles(directory))
        {
            var ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext != ".dts" && ext != ".dtb" && ext != ".dtso" && ext != ".dtbo" && ext != ".img")
                continue;

            if (ext == ".dts" || ext == ".dtso")
            {
                try
                {
                    var content = File.ReadAllText(file);
                    var compatible = ExtractCompatible(content);
                    var model = ExtractModel(content);
                    var platform = ExtractPlatform(file, arch);

                    _resources.Add(new DeviceTreeResourceInfo(file, arch, platform, compatible, model));
                }
                catch
                {
                    _resources.Add(new DeviceTreeResourceInfo(file, arch,
                        Path.GetFileNameWithoutExtension(file), "unknown", "unknown"));
                }
            }
            else
            {
                _resources.Add(new DeviceTreeResourceInfo(file, arch,
                    Path.GetFileNameWithoutExtension(file), "binary", "binary"));
            }
        }
    }

    private static string ExtractCompatible(string content)
    {
        var match = System.Text.RegularExpressions.Regex.Match(
            content, @"compatible\s*=\s*""([^""]+)""");
        return match.Success ? match.Groups[1].Value : "unknown";
    }

    private static string ExtractModel(string content)
    {
        var match = System.Text.RegularExpressions.Regex.Match(
            content, @"model\s*=\s*""([^""]+)""");
        return match.Success ? match.Groups[1].Value : "unknown";
    }

    private static string ExtractPlatform(string filePath, DeviceTreeArchitecture arch)
    {
        var name = Path.GetFileNameWithoutExtension(filePath);
        return $"{arch}-{name}";
    }

    public IReadOnlyList<DeviceTreeResourceInfo> GetAllResources()
    {
        Initialize();
        return _resources.AsReadOnly();
    }

    public IReadOnlyList<DeviceTreeResourceInfo> GetResourcesByArchitecture(DeviceTreeArchitecture arch)
    {
        Initialize();
        return _resources.Where(r => r.Architecture == arch).ToList().AsReadOnly();
    }

    public IReadOnlyList<DeviceTreeResourceInfo> GetResourcesByExtension(string extension)
    {
        Initialize();
        var ext = extension.StartsWith(".") ? extension.ToLowerInvariant() : $".{extension.ToLowerInvariant()}";
        return _resources.Where(r => r.Extension == ext).ToList().AsReadOnly();
    }

    public IReadOnlyList<DeviceTreeResourceInfo> GetDtsResources() => GetResourcesByExtension(".dts");
    public IReadOnlyList<DeviceTreeResourceInfo> GetDtbResources() => GetResourcesByExtension(".dtb");
    public IReadOnlyList<DeviceTreeResourceInfo> GetDtsoResources() => GetResourcesByExtension(".dtso");
    public IReadOnlyList<DeviceTreeResourceInfo> GetDtboResources() => GetResourcesByExtension(".dtbo");

    public DeviceTreeResourceInfo? GetResource(string fileName)
    {
        Initialize();
        return _resources.FirstOrDefault(r => r.FileName == fileName);
    }

    public string ReadDtsContent(DeviceTreeResourceInfo resource)
    {
        if (resource.Extension != ".dts" && resource.Extension != ".dtso")
            throw new InvalidOperationException($"Cannot read DTS content from {resource.Extension} file");
        return File.ReadAllText(resource.FilePath);
    }

    public byte[] ReadBinaryContent(DeviceTreeResourceInfo resource)
    {
        return File.ReadAllBytes(resource.FilePath);
    }

    public DeviceTree LoadDeviceTree(DeviceTreeResourceInfo resource)
    {
        return resource.Extension switch
        {
            ".dts" => DeviceTree.FromDts(File.ReadAllText(resource.FilePath)),
            ".dtb" or ".dtbo" or ".img" => DeviceTree.FromDtb(File.ReadAllBytes(resource.FilePath)),
            _ => throw new NotSupportedException($"Unsupported extension: {resource.Extension}")
        };
    }
}
