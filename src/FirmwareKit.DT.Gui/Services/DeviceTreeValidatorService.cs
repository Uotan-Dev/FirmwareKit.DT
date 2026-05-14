using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
namespace FirmwareKit.DT.Gui.Services;

public class ValidationEntry
{
    public ValidationEntryType Type { get; }
    public string Path { get; }
    public string Message { get; }
    public string? Suggestion { get; }
    public int Line { get; }
    public int Column { get; }

    public string DisplayText => Type == ValidationEntryType.Error
        ? $"✗ {Path}: {Message}"
        : $"⚠ {Path}: {Message}";

    public ValidationEntry(ValidationEntryType type, string path, string message, string? suggestion = null, int line = 0, int column = 0)
    {
        Type = type;
        Path = path;
        Message = message;
        Suggestion = suggestion;
        Line = line;
        Column = column;
    }
}

public enum ValidationEntryType { Error, Warning }

public class ValidationResults
{
    public List<ValidationEntry> Errors { get; } = new();
    public List<ValidationEntry> Warnings { get; } = new();
}

public class DeviceTreeValidatorService
{
    public ValidationResults Validate(DeviceTree deviceTree)
    {
        var results = new ValidationResults();

        if (!deviceTree.Root.HasProperty("#address-cells"))
        {
            results.Warnings.Add(new ValidationEntry(ValidationEntryType.Warning, "/",
                "Root node missing #address-cells property",
                "Add: #address-cells = <2>;"));
        }

        if (!deviceTree.Root.HasProperty("#size-cells"))
        {
            results.Warnings.Add(new ValidationEntry(ValidationEntryType.Warning, "/",
                "Root node missing #size-cells property",
                "Add: #size-cells = <1>;"));
        }

        var cpusNode = deviceTree.CpusNode;
        if (cpusNode is not null)
        {
            if (!cpusNode.HasProperty("#address-cells"))
            {
                results.Warnings.Add(new ValidationEntry(ValidationEntryType.Warning, "/cpus",
                    "Missing #address-cells property",
                    "Add: #address-cells = <1>;"));
            }

            if (!cpusNode.HasProperty("#size-cells"))
            {
                results.Warnings.Add(new ValidationEntry(ValidationEntryType.Warning, "/cpus",
                    "Missing #size-cells property",
                    "Add: #size-cells = <0>;"));
            }

            foreach (var cpu in cpusNode.Children.Where(IsActualCpuNode))
            {
                Debug.WriteLine($"[Validator] Checking CPU node: {cpu.FullName}");
                if (!cpu.HasProperty("device_type"))
                    results.Warnings.Add(new ValidationEntry(ValidationEntryType.Warning, cpu.Path,
                        "CPU node missing device_type property", "Add: device_type = \"cpu\";"));
                if (!cpu.HasProperty("compatible"))
                    results.Warnings.Add(new ValidationEntry(ValidationEntryType.Warning, cpu.Path,
                        "CPU node missing compatible property", "Add: compatible = \"arm,cortex-a72\";"));
                if (!cpu.HasProperty("reg"))
                    results.Errors.Add(new ValidationEntry(ValidationEntryType.Error, cpu.Path,
                        "CPU node missing reg property", "Add: reg = <0>;"));
            }
        }

        foreach (var node in deviceTree.AllNodes)
        {
            if (node.HasProperty("reg") && node.Parent is not null)
            {
                if (!node.Parent.HasProperty("#address-cells"))
                {
                    results.Warnings.Add(new ValidationEntry(ValidationEntryType.Warning, node.Path,
                        "Node has 'reg' but parent missing #address-cells",
                        $"Add to {node.Parent.Path}: #address-cells = <2>;"));
                }
                if (!node.Parent.HasProperty("#size-cells"))
                {
                    results.Warnings.Add(new ValidationEntry(ValidationEntryType.Warning, node.Path,
                        "Node has 'reg' but parent missing #size-cells",
                        $"Add to {node.Parent.Path}: #size-cells = <1>;"));
                }
            }

            if (node.Name.Contains('@') && string.IsNullOrEmpty(node.UnitAddress))
            {
                results.Errors.Add(new ValidationEntry(ValidationEntryType.Error, node.Path,
                    "Node name contains '@' but unit address is empty",
                    "Ensure the unit address follows the '@' symbol"));
            }
        }

        return results;
    }

    public List<ValidationEntry> ValidateDtsText(string dtsText)
    {
        var results = new List<ValidationEntry>();

        if (string.IsNullOrWhiteSpace(dtsText))
        {
            results.Add(new ValidationEntry(ValidationEntryType.Error, "", "DTS source is empty"));
            return results;
        }

        if (!dtsText.Contains("/dts-v1/;"))
        {
            results.Add(new ValidationEntry(ValidationEntryType.Warning, "",
                "Missing /dts-v1/; header",
                "Add /dts-v1/; at the beginning of the file"));
        }

        var openBraces = 0;
        var lines = dtsText.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            openBraces += line.Count(c => c == '{');
            openBraces -= line.Count(c => c == '}');

            if (openBraces < 0)
            {
                results.Add(new ValidationEntry(ValidationEntryType.Error, "",
                    $"Unexpected closing brace at line {i + 1}",
                    "Check for missing opening brace"));
            }
        }

        if (openBraces > 0)
        {
            results.Add(new ValidationEntry(ValidationEntryType.Error, "",
                $"Missing {openBraces} closing brace(s)",
                "Check for missing '}' at the end of node definitions"));
        }

        return results;
    }

    private static bool IsActualCpuNode(DeviceTreeNode node)
    {
        if (node.HasProperty("device_type"))
        {
            var dt = node.Property("device_type");
            if (dt is not null)
            {
                var typeValue = dt.AsString();
                if (typeValue == "cpu")
                    return true;
            }
        }

        if (node.Name.StartsWith("cpu@"))
            return true;

        Debug.WriteLine($"[Validator] Skipping non-CPU node under /cpus: {node.Name}");
        return false;
    }
}
