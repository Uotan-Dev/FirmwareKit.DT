using FirmwareKit.DT.Formatting;
using FirmwareKit.DT.Models;
using FirmwareKit.DT.Validation;
using FirmwareKit.DTOverlay.Formatting;
using FirmwareKit.DTOverlay.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace FirmwareKit.DT.Cli;

class Program
{
    static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            ShowHelp();
            return 1;
        }

        try
        {
            return ProcessCommand(args);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    static int ProcessCommand(string[] args)
    {
        var command = args[0].ToLower();

        switch (command)
        {
            case "convert":
                return HandleConvertCommand(args);

            case "validate":
                return HandleValidateCommand(args);

            case "info":
                return HandleInfoCommand(args);

            case "diff":
                return HandleDiffCommand(args);

            case "apply-overlay":
                return HandleApplyOverlayCommand(args);

            case "--help":
            case "-h":
                ShowHelp();
                return 0;

            case "find-dtsi":
                return HandleFindDtsiCommand(args);

            default:
                Console.WriteLine($"Unknown command: {command}");
                ShowHelp();
                return 1;
        }
    }

    static int HandleFindDtsiCommand(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: dtc-cli find-dtsi <directory> [--recursive]");
            return 1;
        }

        var directory = args[1];
        var recursive = args.Contains("--recursive") || args.Contains("-r");

        if (!Directory.Exists(directory))
        {
            Console.WriteLine($"Error: Directory '{directory}' not found");
            return 1;
        }

        var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var dtsiFiles = Directory.GetFiles(directory, "*.dtsi", searchOption);

        if (dtsiFiles.Length == 0)
        {
            Console.WriteLine($"No .dtsi files found in '{directory}'");
            return 0;
        }

        Console.WriteLine($"Found {dtsiFiles.Length} .dtsi file(s):");
        foreach (var file in dtsiFiles.OrderBy(f => f))
        {
            Console.WriteLine($"  {file}");
        }

        return 0;
    }

    static int HandleConvertCommand(string[] args)
    {
        if (args.Length < 4)
        {
            Console.WriteLine("Usage: dtc-cli convert <input> <output> [--format <format>] [-I <path>]");
            return 1;
        }

        var input = args[1];
        var output = args[2];
        string? format = null;
        var includePaths = new List<string>();

        for (int i = 3; i < args.Length; i++)
        {
            if (args[i] == "--format" && i + 1 < args.Length)
            {
                format = args[i + 1].ToLower();
                i++;
            }
            else if ((args[i] == "-I" || args[i] == "--include-path") && i + 1 < args.Length)
            {
                includePaths.Add(args[i + 1]);
                i++;
            }
            else if (args[i].StartsWith("-I"))
            {
                includePaths.Add(args[i].Substring(2));
            }
        }

        if (!File.Exists(input))
        {
            Console.WriteLine($"Error: Input file '{input}' not found");
            return 1;
        }

        var inputBytes = File.ReadAllBytes(input);
        var tree = (DeviceTree?)null;

        try
        {
            tree = DtbFormat.Read(inputBytes);
        }
        catch
        {
            try
            {
                tree = DtboFormat.Read(inputBytes);
            }
            catch
            {
                var inputText = File.ReadAllText(input);
                try
                {
                    if (includePaths.Count > 0)
                    {
                        tree = DtsFormat.Parse(inputText, includePaths);
                    }
                    else
                    {
                        tree = DtsFormat.Parse(inputText);
                    }
                }
                catch
                {
                    tree = DtsoFormat.Parse(inputText);
                }
            }
        }

        string outputFormat = format ?? GetOutputFormat(output);

        switch (outputFormat)
        {
            case "dtb":
                var dtbData = DtbFormat.Write(tree);
                File.WriteAllBytes(output, dtbData);
                break;

            case "dtbo":
                var dtboData = DtboFormat.Write(tree);
                File.WriteAllBytes(output, dtboData);
                break;

            case "dts":
                var dtsText = DtsFormat.Write(tree);
                File.WriteAllText(output, dtsText);
                break;

            case "dtso":
                var dtsoText = DtsoFormat.Write(tree);
                File.WriteAllText(output, dtsoText);
                break;

            default:
                Console.WriteLine($"Unknown output format: {outputFormat}");
                return 1;
        }

        Console.WriteLine($"Successfully converted '{input}' to '{output}'");
        return 0;
    }

    static int HandleValidateCommand(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: dtc-cli validate <input> [-I <path>]");
            return 1;
        }

        var input = args[1];
        var includePaths = new List<string>();

        for (int i = 2; i < args.Length; i++)
        {
            if ((args[i] == "-I" || args[i] == "--include-path") && i + 1 < args.Length)
            {
                includePaths.Add(args[i + 1]);
                i++;
            }
            else if (args[i].StartsWith("-I"))
            {
                includePaths.Add(args[i].Substring(2));
            }
        }

        if (!File.Exists(input))
        {
            Console.WriteLine($"Error: Input file '{input}' not found");
            return 1;
        }

        var tree = (DeviceTree?)null;

        try
        {
            var inputBytes = File.ReadAllBytes(input);
            tree = DtbFormat.Read(inputBytes);
        }
        catch
        {
            var inputText = File.ReadAllText(input);
            if (includePaths.Count > 0)
            {
                tree = DtsFormat.Parse(inputText, includePaths);
            }
            else
            {
                tree = DtsFormat.Parse(inputText);
            }
        }

        var result = DeviceTreeValidator.Validate(tree);

        Console.WriteLine(result.ToString());

        return result.IsValid ? 0 : 1;
    }

    static int HandleInfoCommand(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: dtc-cli info <input> [-I <path>]");
            return 1;
        }

        var input = args[1];
        var includePaths = new List<string>();

        for (int i = 2; i < args.Length; i++)
        {
            if ((args[i] == "-I" || args[i] == "--include-path") && i + 1 < args.Length)
            {
                includePaths.Add(args[i + 1]);
                i++;
            }
            else if (args[i].StartsWith("-I"))
            {
                includePaths.Add(args[i].Substring(2));
            }
        }

        if (!File.Exists(input))
        {
            Console.WriteLine($"Error: Input file '{input}' not found");
            return 1;
        }

        var tree = (DeviceTree?)null;

        try
        {
            var inputBytes = File.ReadAllBytes(input);
            tree = DtbFormat.Read(inputBytes);
        }
        catch
        {
            var inputText = File.ReadAllText(input);
            if (includePaths.Count > 0)
            {
                tree = DtsFormat.Parse(inputText, includePaths);
            }
            else
            {
                tree = DtsFormat.Parse(inputText);
            }
        }

        Console.WriteLine("Device Tree Information:");
        Console.WriteLine($"  Version: {tree.Version}");
        Console.WriteLine($"  Boot CPU ID: {tree.BootCpuId}");
        Console.WriteLine($"  Memory Reservations: {tree.MemoryReservations.Count}");
        Console.WriteLine($"  Root Compatible: {tree.Root.Property("compatible")?.AsString() ?? "N/A"}");

        var nodeCount = tree.Root.AllNodes().Count();
        var propertyCount = tree.Root.AllNodes().Sum(n => n.Properties.Count);

        Console.WriteLine($"  Total Nodes: {nodeCount}");
        Console.WriteLine($"  Total Properties: {propertyCount}");

        return 0;
    }

    static int HandleDiffCommand(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("Usage: dtc-cli diff <file1> <file2>");
            return 1;
        }

        var file1 = args[1];
        var file2 = args[2];

        if (!File.Exists(file1))
        {
            Console.WriteLine($"Error: File '{file1}' not found");
            return 1;
        }

        if (!File.Exists(file2))
        {
            Console.WriteLine($"Error: File '{file2}' not found");
            return 1;
        }

        var tree1 = LoadTree(file1);
        var tree2 = LoadTree(file2);

        var differences = CompareTrees(tree1, tree2);

        if (differences.Count == 0)
        {
            Console.WriteLine("No differences found");
            return 0;
        }

        foreach (var diff in differences)
        {
            Console.WriteLine(diff);
        }

        return differences.Count;
    }

    static int HandleApplyOverlayCommand(string[] args)
    {
        if (args.Length < 4)
        {
            Console.WriteLine("Usage: dtc-cli apply-overlay <base> <overlay> <output>");
            return 1;
        }

        var basePath = args[1];
        var overlayPath = args[2];
        var output = args[3];

        if (!File.Exists(basePath))
        {
            Console.WriteLine($"Error: Base file '{basePath}' not found");
            return 1;
        }

        if (!File.Exists(overlayPath))
        {
            Console.WriteLine($"Error: Overlay file '{overlayPath}' not found");
            return 1;
        }

        var baseTree = LoadTree(basePath);
        var overlayTree = LoadTree(overlayPath);

        DeviceTreeOverlay.Apply(baseTree, overlayTree);

        var outputFormat = GetOutputFormat(output);
        switch (outputFormat)
        {
            case "dtb":
                File.WriteAllBytes(output, DtbFormat.Write(baseTree));
                break;
            case "dts":
            default:
                File.WriteAllText(output, DtsFormat.Write(baseTree));
                break;
        }

        Console.WriteLine($"Successfully applied overlay to '{output}'");
        return 0;
    }

    static DeviceTree LoadTree(string path)
    {
        var bytes = File.ReadAllBytes(path);
        try
        {
            return DtbFormat.Read(bytes);
        }
        catch
        {
            try
            {
                return DtboFormat.Read(bytes);
            }
            catch
            {
                var text = File.ReadAllText(path);
                try
                {
                    return DtsFormat.Parse(text);
                }
                catch
                {
                    return DtsoFormat.Parse(text);
                }
            }
        }
    }

    static string GetOutputFormat(string path)
    {
        var ext = Path.GetExtension(path).ToLower().TrimStart('.');
        return ext switch
        {
            "dtb" => "dtb",
            "dtbo" => "dtbo",
            "dts" => "dts",
            "dtso" => "dtso",
            _ => "dts"
        };
    }

    static List<string> CompareTrees(DeviceTree tree1, DeviceTree tree2)
    {
        var differences = new List<string>();

        CompareNodes(tree1.Root, tree2.Root, "/", differences);

        return differences;
    }

    static void CompareNodes(DeviceTreeNode node1, DeviceTreeNode node2, string path, List<string> differences)
    {
        foreach (var prop1 in node1.Properties)
        {
            var prop2 = node2.Property(prop1.Name);
            if (prop2 == null)
            {
                differences.Add($"Missing property: {path}/{prop1.Name}");
            }
            else if (!prop1.Value.SequenceEqual(prop2.Value))
            {
                differences.Add($"Property differs: {path}/{prop1.Name}");
            }
        }

        foreach (var prop2 in node2.Properties)
        {
            if (node1.Property(prop2.Name) == null)
            {
                differences.Add($"Extra property: {path}/{prop2.Name}");
            }
        }

        foreach (var child1 in node1.Children)
        {
            var child2 = node2.FindChild(child1.Name);
            if (child2 == null)
            {
                differences.Add($"Missing node: {path}/{child1.Name}");
            }
            else
            {
                CompareNodes(child1, child2, $"{path}/{child1.Name}", differences);
            }
        }

        foreach (var child2 in node2.Children)
        {
            if (node1.FindChild(child2.Name) == null)
            {
                differences.Add($"Extra node: {path}/{child2.Name}");
            }
        }
    }

    static void ShowHelp()
    {
        Console.WriteLine("dtc-cli - Device Tree Compiler CLI");
        Console.WriteLine();
        Console.WriteLine("Usage: dtc-cli <command> [options]");
        Console.WriteLine();
        Console.WriteLine("Commands:");
        Console.WriteLine("  convert       Convert between device tree formats");
        Console.WriteLine("    Usage: convert <input> <output> [--format <format>] [-I <path>]");
        Console.WriteLine("    Options:");
        Console.WriteLine("      --format <fmt>   Output format: dtb, dtbo, dts, dtso");
        Console.WriteLine("      -I, --include-path <dir>  Add directory to DTS include search path");
        Console.WriteLine("      (can be specified multiple times)");
        Console.WriteLine();
        Console.WriteLine("  validate      Validate a device tree file");
        Console.WriteLine("    Usage: validate <input> [-I <path>]");
        Console.WriteLine("    Options:");
        Console.WriteLine("      -I, --include-path <dir>  Add directory to DTS include search path");
        Console.WriteLine();
        Console.WriteLine("  info          Display information about a device tree");
        Console.WriteLine("    Usage: info <input> [-I <path>]");
        Console.WriteLine("    Options:");
        Console.WriteLine("      -I, --include-path <dir>  Add directory to DTS include search path");
        Console.WriteLine();
        Console.WriteLine("  diff          Compare two device tree files");
        Console.WriteLine("    Usage: diff <file1> <file2>");
        Console.WriteLine();
        Console.WriteLine("  apply-overlay Apply an overlay to a base device tree");
        Console.WriteLine("    Usage: apply-overlay <base> <overlay> <output>");
        Console.WriteLine();
        Console.WriteLine("  find-dtsi     Find all .dtsi files in a directory");
        Console.WriteLine("    Usage: find-dtsi <directory> [--recursive]");
        Console.WriteLine("    Options:");
        Console.WriteLine("      --recursive, -r  Search subdirectories recursively");
        Console.WriteLine();
        Console.WriteLine("  --help, -h    Show this help message");
        Console.WriteLine();
        Console.WriteLine("Supported formats: DTB, DTBO, DTS, DTSO");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  dtc-cli convert input.dts output.dtb");
        Console.WriteLine("  dtc-cli convert input.dts output.dtb -I ./include -I /usr/share/dts");
        Console.WriteLine("  dtc-cli validate myboard.dts -I ./dtsi");
    }
}
