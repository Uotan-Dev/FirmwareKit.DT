using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Query
{
    /// <summary>
    /// Provides utility methods for Device Tree path normalization, validation, and manipulation.
    /// Device Tree paths follow the format "/node1@addr/node2@addr" as defined in the
    /// Device Tree Specification.
    /// <para>提供设备树路径规范化、验证和操作的实用方法。设备树路径遵循设备树规范中定义的
    /// "/node1@addr/node2@addr"格式。</para>
    /// </summary>
    public static class PathUtility
    {
        /// <summary>
        /// Normalizes a Device Tree path by removing redundant slashes, resolving "."
        /// and ".." segments, and ensuring consistent formatting.
        /// <para>通过移除冗余斜杠、解析"."和".."段并确保格式一致来规范化设备树路径。</para>
        /// </summary>
        /// <param name="path">The path to normalize.<para>要规范化的路径。</para></param>
        /// <returns>The normalized path.<para>规范化后的路径。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.<para><paramref name="path"/>为null。</para></exception>
        /// <exception cref="InvalidPathException">The path is invalid or goes above the root.<para>路径无效或超出根目录。</para></exception>
        /// <example>
        /// <code>
        /// var normalized = PathUtility.NormalizePath("/soc@0//serial@10000");
        /// // Result: "/soc@0/serial@10000"
        /// var normalized2 = PathUtility.NormalizePath("/soc@0/serial@10000/.");
        /// // Result: "/soc@0/serial@10000"
        /// </code>
        /// </example>
        public static string NormalizePath(string path)
        {
            if (path is null) throw new ArgumentNullException(nameof(path));

            if (string.IsNullOrWhiteSpace(path))
                return "/";

            if (!path.StartsWith("/"))
                throw new InvalidPathException($"Path must start with '/': {path}");

            var segments = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            var stack = new List<string>();

            foreach (var segment in segments)
            {
                if (segment == ".")
                    continue;

                if (segment == "..")
                {
                    if (stack.Count == 0)
                        throw new InvalidPathException($"Path goes above root: {path}");
                    stack.RemoveAt(stack.Count - 1);
                    continue;
                }

                stack.Add(segment);
            }

            return stack.Count == 0 ? "/" : "/" + string.Join("/", stack);
        }

        /// <summary>
        /// Validates a Device Tree path for correctness.
        /// <para>验证设备树路径的正确性。</para>
        /// </summary>
        /// <param name="path">The path to validate.<para>要验证的路径。</para></param>
        /// <returns>A validation result indicating whether the path is valid.<para>指示路径是否有效的验证结果。</para></returns>
        public static PathValidationResult ValidatePath(string path)
        {
            if (path is null)
                return PathValidationResult.Failure("Path cannot be null");

            if (string.IsNullOrWhiteSpace(path))
                return PathValidationResult.Failure("Path cannot be empty");

            if (!path.StartsWith("/"))
                return PathValidationResult.Failure("Path must start with '/'");

            if (path.Length > 1 && path.EndsWith("/"))
                return PathValidationResult.Failure("Path cannot end with '/' (except root)");

            var segments = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                var result = ValidatePathSegment(segment);
                if (!result.IsValid)
                    return PathValidationResult.Failure($"Invalid segment at position {i}: {result.ErrorMessage}");
            }

            return PathValidationResult.Success();
        }

        /// <summary>
        /// Validates a single path segment (node name with optional unit address).
        /// <para>验证单个路径段（带有可选单元地址的节点名称）。</para>
        /// </summary>
        /// <param name="segment">The path segment to validate.<para>要验证的路径段。</para></param>
        /// <returns>A validation result.<para>验证结果。</para></returns>
        public static PathValidationResult ValidatePathSegment(string segment)
        {
            if (string.IsNullOrEmpty(segment))
                return PathValidationResult.Failure("Segment cannot be empty");

            if (segment.Length > 31)
                return PathValidationResult.Failure($"Segment '{segment}' exceeds maximum length of 31 characters");

            var atIndex = segment.IndexOf('@');
            var name = atIndex >= 0 ? segment.Substring(0, atIndex) : segment;
            var unitAddr = atIndex >= 0 ? segment.Substring(atIndex + 1) : null;

            if (string.IsNullOrEmpty(name))
                return PathValidationResult.Failure("Node name cannot be empty");

            if (!IsValidNodeName(name))
                return PathValidationResult.Failure($"Invalid node name '{name}': must start with a letter or underscore and contain only alphanumeric characters, ',', '.', '_', '+', '-'");

            if (unitAddr != null && !IsValidUnitAddress(unitAddr))
                return PathValidationResult.Failure($"Invalid unit address '{unitAddr}': must contain only hexadecimal digits");

            return PathValidationResult.Success();
        }

        /// <summary>
        /// Combines two path segments into a single path.
        /// <para>将两个路径段组合为单个路径。</para>
        /// </summary>
        /// <param name="basePath">The base path.<para>基础路径。</para></param>
        /// <param name="relativePath">The relative path to append.<para>要追加的相对路径。</para></param>
        /// <returns>The combined and normalized path.<para>组合并规范化后的路径。</para></returns>
        /// <exception cref="ArgumentNullException">Any argument is null.<para>任何参数为null。</para></exception>
        public static string Combine(string basePath, string relativePath)
        {
            if (basePath is null) throw new ArgumentNullException(nameof(basePath));
            if (relativePath is null) throw new ArgumentNullException(nameof(relativePath));

            if (relativePath.StartsWith("/"))
                return NormalizePath(relativePath);

            if (basePath == "/")
                return NormalizePath("/" + relativePath);

            return NormalizePath(basePath + "/" + relativePath);
        }

        /// <summary>
        /// Gets the parent path of the specified path.
        /// <para>获取指定路径的父路径。</para>
        /// </summary>
        /// <param name="path">The path.<para>路径。</para></param>
        /// <returns>The parent path, or "/" if the path is already root.<para>父路径，如果路径已是根则返回"/"。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.<para><paramref name="path"/>为null。</para></exception>
        public static string GetParentPath(string path)
        {
            if (path is null) throw new ArgumentNullException(nameof(path));

            var normalized = NormalizePath(path);
            if (normalized == "/")
                return "/";

            var lastSlash = normalized.LastIndexOf('/');
            return lastSlash <= 0 ? "/" : normalized.Substring(0, lastSlash);
        }

        /// <summary>
        /// Gets the node name (last segment) from a path.
        /// <para>从路径获取节点名称（最后一段）。</para>
        /// </summary>
        /// <param name="path">The path.<para>路径。</para></param>
        /// <returns>The node name, or empty string for root.<para>节点名称，根节点返回空字符串。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.<para><paramref name="path"/>为null。</para></exception>
        public static string GetNodeName(string path)
        {
            if (path is null) throw new ArgumentNullException(nameof(path));

            var normalized = NormalizePath(path);
            if (normalized == "/")
                return string.Empty;

            var lastSlash = normalized.LastIndexOf('/');
            var fullName = normalized.Substring(lastSlash + 1);
            var atIndex = fullName.IndexOf('@');
            return atIndex >= 0 ? fullName.Substring(0, atIndex) : fullName;
        }

        /// <summary>
        /// Gets the unit address from a path's last segment.
        /// <para>从路径的最后一段获取单元地址。</para>
        /// </summary>
        /// <param name="path">The path.<para>路径。</para></param>
        /// <returns>The unit address, or null if not present.<para>单元地址，如果不存在则返回null。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.<para><paramref name="path"/>为null。</para></exception>
        public static string? GetUnitAddress(string path)
        {
            if (path is null) throw new ArgumentNullException(nameof(path));

            var normalized = NormalizePath(path);
            if (normalized == "/")
                return null;

            var lastSlash = normalized.LastIndexOf('/');
            var fullName = normalized.Substring(lastSlash + 1);
            var atIndex = fullName.IndexOf('@');
            return atIndex >= 0 ? fullName.Substring(atIndex + 1) : null;
        }

        /// <summary>
        /// Splits a path into its constituent segments.
        /// <para>将路径拆分为其组成段。</para>
        /// </summary>
        /// <param name="path">The path to split.<para>要拆分的路径。</para></param>
        /// <returns>An array of path segments.<para>路径段数组。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.<para><paramref name="path"/>为null。</para></exception>
        public static string[] SplitPath(string path)
        {
            if (path is null) throw new ArgumentNullException(nameof(path));

            var normalized = NormalizePath(path);
            if (normalized == "/")
                return Array.Empty<string>();

            return normalized.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        /// Determines whether a path is an absolute path (starts with '/').
        /// <para>确定路径是否为绝对路径（以'/'开头）。</para>
        /// </summary>
        /// <param name="path">The path to check.<para>要检查的路径。</para></param>
        /// <returns>true if the path is absolute; otherwise, false.<para>如果路径是绝对的则返回true，否则返回false。</para></returns>
        public static bool IsAbsolutePath(string path)
        {
            return !string.IsNullOrEmpty(path) && path.StartsWith("/");
        }

        /// <summary>
        /// Determines whether a path is the root path ("/").
        /// <para>确定路径是否为根路径（"/"）。</para>
        /// </summary>
        /// <param name="path">The path to check.<para>要检查的路径。</para></param>
        /// <returns>true if the path is root; otherwise, false.<para>如果路径是根则返回true，否则返回false。</para></returns>
        public static bool IsRootPath(string path)
        {
            return path == "/" || string.IsNullOrEmpty(path);
        }

        private static bool IsValidNodeName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            var first = name[0];
            if (!char.IsLetter(first) && first != '_' && first != ',')
                return false;

            foreach (var c in name)
            {
                if (!char.IsLetterOrDigit(c) && c != ',' && c != '.' && c != '_' && c != '+' && c != '-')
                    return false;
            }

            return true;
        }

        private static bool IsValidUnitAddress(string unitAddr)
        {
            if (string.IsNullOrEmpty(unitAddr))
                return false;

            foreach (var c in unitAddr)
            {
                if (!IsHexDigit(c))
                    return false;
            }

            return true;
        }

        private static bool IsHexDigit(char c)
        {
            return char.IsDigit(c) ||
                   (c >= 'a' && c <= 'f') ||
                   (c >= 'A' && c <= 'F');
        }
    }

    /// <summary>
    /// Represents the result of a path validation operation.
    /// <para>表示路径验证操作的结果。</para>
    /// </summary>
    public sealed class PathValidationResult
    {
        /// <summary>
        /// Gets a value indicating whether the path is valid.
        /// <para>获取一个值，指示路径是否有效。</para>
        /// </summary>
        public bool IsValid { get; }

        /// <summary>
        /// Gets the error message if the path is invalid, or null if valid.
        /// <para>如果路径无效则获取错误消息，有效则为null。</para>
        /// </summary>
        public string? ErrorMessage { get; }

        private PathValidationResult(bool isValid, string? errorMessage)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        /// <summary>
        /// Creates a successful validation result.
        /// <para>创建成功的验证结果。</para>
        /// </summary>
        /// <returns>A successful result.<para>成功的结果。</para></returns>
        public static PathValidationResult Success() => new PathValidationResult(true, null);

        /// <summary>
        /// Creates a failed validation result with the specified error message.
        /// <para>创建带有指定错误消息的失败验证结果。</para>
        /// </summary>
        /// <param name="errorMessage">The error message.<para>错误消息。</para></param>
        /// <returns>A failed result.<para>失败的结果。</para></returns>
        public static PathValidationResult Failure(string errorMessage) => new PathValidationResult(false, errorMessage);

        /// <summary>
        /// Returns a string representation of the validation result.
        /// <para>返回验证结果的字符串表示。</para>
        /// </summary>
        public override string ToString() => IsValid ? "Valid" : $"Invalid: {ErrorMessage}";
    }

}
