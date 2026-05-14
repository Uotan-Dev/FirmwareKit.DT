namespace FirmwareKit.DT.Tests.Integration;

public class DeviceTreeFileValidator
{
    public class ValidationResult
    {
        public bool IsValid { get; }
        public string FileName { get; }
        public string Extension { get; }
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();

        public ValidationResult(string fileName, bool isValid)
        {
            FileName = fileName;
            IsValid = isValid;
            Extension = Path.GetExtension(fileName).ToLowerInvariant();
        }
    }

    public ValidationResult ValidateDts(string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        var result = new ValidationResult(fileName, true);

        try
        {
            var content = File.ReadAllText(filePath);

            if (string.IsNullOrWhiteSpace(content))
            {
                result.Errors.Add("File is empty");
                return new ValidationResult(fileName, false);
            }

            if (!content.Contains("/dts-v1/"))
            {
                result.Warnings.Add("Missing /dts-v1/ header");
            }

            var braceCount = 0;
            var inString = false;
            var inComment = false;
            var lineComment = false;

            for (int i = 0; i < content.Length; i++)
            {
                var c = content[i];

                if (lineComment)
                {
                    if (c == '\n') lineComment = false;
                    continue;
                }

                if (inComment)
                {
                    if (c == '*' && i + 1 < content.Length && content[i + 1] == '/')
                    {
                        inComment = false;
                        i++;
                    }
                    continue;
                }

                if (c == '/' && i + 1 < content.Length)
                {
                    if (content[i + 1] == '/')
                    {
                        lineComment = true;
                        i++;
                        continue;
                    }
                    if (content[i + 1] == '*')
                    {
                        inComment = true;
                        i++;
                        continue;
                    }
                }

                if (c == '"' && (i == 0 || content[i - 1] != '\\'))
                    inString = !inString;

                if (!inString)
                {
                    if (c == '{') braceCount++;
                    if (c == '}') braceCount--;
                }
            }

            if (braceCount != 0)
            {
                result.Warnings.Add($"Unbalanced braces (count: {braceCount})");
            }

            try
            {
                var tree = DeviceTree.FromDts(content);
                if (tree == null || tree.Root == null)
                {
                    result.Errors.Add("Parsed tree is null");
                    return new ValidationResult(fileName, false);
                }

                if (tree.Root.Children.Count == 0 && !tree.Root.Properties.Any())
                {
                    result.Warnings.Add("Root node has no children and no properties");
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Parse error: {ex.Message}");
                return new ValidationResult(fileName, false);
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"File read error: {ex.Message}");
            return new ValidationResult(fileName, false);
        }

        return result;
    }

    public ValidationResult ValidateDtb(string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        var result = new ValidationResult(fileName, true);

        try
        {
            var data = File.ReadAllBytes(filePath);

            if (data.Length < 40)
            {
                result.Errors.Add("DTB file too small (less than header size)");
                return new ValidationResult(fileName, false);
            }

            var magic = (uint)((data[0] << 24) | (data[1] << 16) | (data[2] << 8) | data[3]);
            if (magic != 0xD00DFEED)
            {
                result.Errors.Add($"Invalid DTB magic: 0x{magic:X8}");
                return new ValidationResult(fileName, false);
            }

            try
            {
                var tree = DeviceTree.FromDtb(data);
                if (tree == null || tree.Root == null)
                {
                    result.Errors.Add("Parsed tree is null");
                    return new ValidationResult(fileName, false);
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Parse error: {ex.Message}");
                return new ValidationResult(fileName, false);
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"File read error: {ex.Message}");
            return new ValidationResult(fileName, false);
        }

        return result;
    }

    public ValidationResult ValidateDtso(string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        var result = new ValidationResult(fileName, true);

        try
        {
            var content = File.ReadAllText(filePath);

            if (!content.Contains("/dts-v1/"))
            {
                result.Warnings.Add("Missing /dts-v1/ header");
            }

            if (!content.Contains("/plugin/"))
            {
                result.Warnings.Add("Missing /plugin/ directive for overlay");
            }

            try
            {
                var tree = FirmwareKit.DTOverlay.DtsoFormat.Parse(content);
                if (tree == null || tree.Root == null)
                {
                    result.Errors.Add("Parsed overlay tree is null");
                    return new ValidationResult(fileName, false);
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"DTSO parse error: {ex.Message}");
                return new ValidationResult(fileName, false);
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"File read error: {ex.Message}");
            return new ValidationResult(fileName, false);
        }

        return result;
    }

    public ValidationResult Validate(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        return ext switch
        {
            ".dts" => ValidateDts(filePath),
            ".dtb" => ValidateDtb(filePath),
            ".dtso" => ValidateDtso(filePath),
            ".dtbo" => ValidateDtb(filePath),
            _ => new ValidationResult(Path.GetFileName(filePath), false)
        };
    }

    public Dictionary<string, ValidationResult> ValidateAll(IEnumerable<string> filePaths)
    {
        var results = new Dictionary<string, ValidationResult>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in filePaths)
        {
            results[path] = Validate(path);
        }
        return results;
    }
}
