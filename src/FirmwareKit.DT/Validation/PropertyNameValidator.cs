namespace FirmwareKit.DT.Validation
{
    /// <summary>
    /// Provides validation for device tree property names according to the Device Tree Specification.
    /// Property names must consist of characters from a limited set and follow specific naming rules.
    /// <para>提供根据设备树规范对设备树属性名称的验证。
    /// 属性名称必须由有限字符集中的字符组成，并遵循特定的命名规则。</para>
    /// </summary>
    public static class PropertyNameValidator
    {
        /// <summary>
        /// The set of valid characters for device tree property names, as defined by the
        /// Device Tree Specification. Valid characters are: letters, digits, comma, period,
        /// underscore, plus, hash, question mark, and hyphen.
        /// <para>设备树属性名称的有效字符集，由设备树规范定义。
        /// 有效字符包括：字母、数字、逗号、句点、下划线、加号、井号、问号和连字符。</para>
        /// </summary>
        private static readonly bool[] ValidChars = BuildValidChars();

        private static bool[] BuildValidChars()
        {
            var valid = new bool[128];
            for (char c = 'a'; c <= 'z'; c++) valid[c] = true;
            for (char c = 'A'; c <= 'Z'; c++) valid[c] = true;
            for (char c = '0'; c <= '9'; c++) valid[c] = true;
            valid[','] = true;
            valid['.'] = true;
            valid['_'] = true;
            valid['+'] = true;
            valid['#'] = true;
            valid['?'] = true;
            valid['-'] = true;
            return valid;
        }

        /// <summary>
        /// Validates a property name according to the Device Tree Specification.
        /// <para>根据设备树规范验证属性名称。</para>
        /// </summary>
        /// <param name="name">The property name to validate.<para>要验证的属性名称。</para></param>
        /// <returns>A validation result indicating whether the name is valid and any issues found.<para>验证结果，指示名称是否有效以及发现的任何问题。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para><paramref name="name"/>为null。</para></exception>
        public static PropertyNameValidationResult Validate(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));

            var result = new PropertyNameValidationResult { Name = name };

            if (name.Length == 0)
            {
                result.IsValid = false;
                result.ErrorMessage = "Property name cannot be empty";
                return result;
            }

            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];

                if (c >= 128)
                {
                    result.IsValid = false;
                    result.ErrorMessage = $"Property name contains non-ASCII character at position {i}: 0x{((int)c):X2}";
                    return result;
                }

                if (c < 32 || c == 127)
                {
                    result.IsValid = false;
                    result.ErrorMessage = $"Property name contains non-printable character at position {i}: 0x{((int)c):X2}";
                    return result;
                }

                if (!ValidChars[c])
                {
                    result.IsValid = false;
                    result.ErrorMessage = $"Property name contains invalid character '{c}' at position {i}. Valid characters are: a-z, A-Z, 0-9, comma, period, underscore, plus, hash, question mark, and hyphen.";
                    return result;
                }
            }

            result.IsValid = true;
            return result;
        }

        /// <summary>
        /// Determines whether a property name is valid according to the Device Tree Specification.
        /// <para>根据设备树规范确定属性名称是否有效。</para>
        /// </summary>
        /// <param name="name">The property name to check.<para>要检查的属性名称。</para></param>
        /// <returns>true if the property name is valid; otherwise, false.<para>如果属性名称有效则返回true，否则返回false。</para></returns>
        public static bool IsValid(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c >= 128 || c < 32 || c == 127 || !ValidChars[c])
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Validates a property name and throws an exception if it is invalid.
        /// <para>验证属性名称，如果无效则抛出异常。</para>
        /// </summary>
        /// <param name="name">The property name to validate.<para>要验证的属性名称。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.<para><paramref name="name"/>为null。</para></exception>
        /// <exception cref="ArgumentException">The property name is invalid.<para>属性名称无效。</para></exception>
        public static void ValidateOrThrow(string name)
        {
            var result = Validate(name);
            if (!result.IsValid)
                throw new ArgumentException(result.ErrorMessage, nameof(name));
        }

        /// <summary>
        /// Gets the list of standard property names defined by the Device Tree Specification.
        /// <para>获取设备树规范定义的标准属性名称列表。</para>
        /// </summary>
        public static readonly string[] StandardPropertyNames = new[]
        {
            "compatible",
            "model",
            "phandle",
            "status",
            "#address-cells",
            "#size-cells",
            "reg",
            "ranges",
            "dma-ranges",
            "device_type",
            "interrupt-parent",
            "interrupts",
            "interrupts-extended",
            "#interrupt-cells",
            "interrupt-controller",
            "interrupt-names",
            "clocks",
            "clock-names",
            "#clock-cells",
            "clock-ranges",
            "dmas",
            "dma-names",
            "#dma-cells",
            "gpios",
            "#gpio-cells",
            "gpio-controller",
            "phys",
            "#phy-cells",
            "resets",
            "#reset-cells",
            "power-domains",
            "#power-domain-cells",
            "reg-names",
            "assigned-clocks",
            "assigned-clock-parents",
            "assigned-clock-rates",
            "linux,phandle",
            "linux,stdout-path"
        };

        /// <summary>
        /// Determines whether the specified property name is a standard property name
        /// defined by the Device Tree Specification.
        /// <para>确定指定的属性名称是否为设备树规范定义的标准属性名称。</para>
        /// </summary>
        /// <param name="name">The property name to check.<para>要检查的属性名称。</para></param>
        /// <returns>true if the property name is a standard property; otherwise, false.<para>如果属性名称是标准属性则返回true，否则返回false。</para></returns>
        public static bool IsStandardProperty(string name)
        {
            if (name == null) return false;
            return Array.IndexOf(StandardPropertyNames, name) >= 0;
        }

        /// <summary>
        /// Determines whether the specified node name part is valid according to the
        /// Device Tree Specification v0.4. A valid node-name must start with a letter
        /// and be followed by zero or more characters from [a-zA-Z0-9,._+-].
        /// <para>根据设备树规范v0.4确定指定的节点名称部分是否有效。
        /// 有效的节点名称必须以字母开头，后跟零个或多个[a-zA-Z0-9,._+-]字符。</para>
        /// </summary>
        /// <param name="name">The node-name part to validate (without @unit-address).<para>要验证的节点名称部分（不含@unit-address）。</para></param>
        /// <returns>true if the node-name is valid; otherwise, false.<para>如果节点名称有效则返回true，否则返回false。</para></returns>
        public static bool IsValidNodeName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            if (!IsLetter(name[0]))
                return false;

            for (int i = 1; i < name.Length; i++)
            {
                char c = name[i];
                if (!IsNodeNameChar(c))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Determines whether the specified unit address is valid according to the
        /// Device Tree Specification v0.4. A valid unit-address must contain at least
        /// one character from the set [a-zA-Z0-9,._+-].
        /// <para>根据设备树规范v0.4确定指定的单元地址是否有效。
        /// 有效的单元地址必须包含至少一个[a-zA-Z0-9,._+-]字符。</para>
        /// </summary>
        /// <param name="unitAddress">The unit address to validate.<para>要验证的单元地址。</para></param>
        /// <returns>true if the unit address is valid; otherwise, false.<para>如果单元地址有效则返回true，否则返回false。</para></returns>
        public static bool IsValidUnitAddress(string unitAddress)
        {
            if (string.IsNullOrEmpty(unitAddress))
                return false;

            for (int i = 0; i < unitAddress.Length; i++)
            {
                char c = unitAddress[i];
                if (!IsNodeNameChar(c))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Determines whether the specified full node name is valid according to the
        /// Device Tree Specification v0.4. The full name must follow the pattern
        /// node-name@unit-address, where node-name matches [a-zA-Z][a-zA-Z0-9,._+-]*
        /// and unit-address matches [a-zA-Z0-9,._+-]+. The @unit-address part is optional.
        /// <para>根据设备树规范v0.4确定指定的完整节点名称是否有效。
        /// 完整名称必须遵循node-name@unit-address模式，其中node-name匹配[a-zA-Z][a-zA-Z0-9,._+-]*，
        /// unit-address匹配[a-zA-Z0-9,._+-]+。@unit-address部分是可选的。</para>
        /// </summary>
        /// <param name="fullName">The full node name to validate (may include @unit-address).<para>要验证的完整节点名称（可包含@unit-address）。</para></param>
        /// <returns>true if the full node name is valid; otherwise, false.<para>如果完整节点名称有效则返回true，否则返回false。</para></returns>
        public static bool IsValidFullNodeName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
                return false;

            int atIndex = fullName.IndexOf('@');

            if (atIndex < 0)
                return IsValidNodeName(fullName);

            if (atIndex == 0 || atIndex == fullName.Length - 1)
                return false;

            string nodeName = fullName.Substring(0, atIndex);
            string unitAddress = fullName.Substring(atIndex + 1);

            return IsValidNodeName(nodeName) && IsValidUnitAddress(unitAddress);
        }

        private static bool IsLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }

        private static bool IsNodeNameChar(char c)
        {
            return IsLetter(c) ||
                   (c >= '0' && c <= '9') ||
                   c == ',' || c == '.' || c == '_' || c == '+' || c == '-';
        }
    }

    /// <summary>
    /// Represents the result of a property name validation.
    /// <para>表示属性名称验证的结果。</para>
    /// </summary>
    public sealed class PropertyNameValidationResult
    {
        /// <summary>
        /// Gets the property name that was validated.
        /// <para>获取已验证的属性名称。</para>
        /// </summary>
        public string Name { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the property name is valid.
        /// <para>获取一个值，指示属性名称是否有效。</para>
        /// </summary>
        public bool IsValid { get; internal set; }

        /// <summary>
        /// Gets the error message if the property name is invalid, or null if it is valid.
        /// <para>如果属性名称无效则获取错误消息，如果有效则为null。</para>
        /// </summary>
        public string? ErrorMessage { get; internal set; }

        /// <summary>
        /// Returns a string representation of the validation result.
        /// <para>返回验证结果的字符串表示。</para>
        /// </summary>
        public override string ToString()
        {
            return IsValid ? $"Valid: {Name}" : $"Invalid: {Name} - {ErrorMessage}";
        }
    }

    /// <summary>
    /// Provides validation for device tree node names according to the Device Tree Specification.
    /// Node names follow the pattern: node-name@unit-address, where node-name consists of
    /// 1-31 characters from [a-zA-Z0-9,._+-], and unit-address is a hex string.
    /// <para>提供根据设备树规范对设备树节点名称的验证。
    /// 节点名称遵循模式：node-name@unit-address，其中node-name由1-31个[a-zA-Z0-9,._+-]字符组成，
    /// unit-address是十六进制字符串。</para>
    /// </summary>
    public static class NodeNameValidator
    {
        private static readonly bool[] ValidNameChars = BuildValidNameChars();

        private static bool[] BuildValidNameChars()
        {
            var valid = new bool[128];
            for (char c = 'a'; c <= 'z'; c++) valid[c] = true;
            for (char c = 'A'; c <= 'Z'; c++) valid[c] = true;
            for (char c = '0'; c <= '9'; c++) valid[c] = true;
            valid[','] = true;
            valid['.'] = true;
            valid['_'] = true;
            valid['+'] = true;
            valid['-'] = true;
            return valid;
        }

        /// <summary>
        /// Validates a node name according to the Device Tree Specification.
        /// <para>根据设备树规范验证节点名称。</para>
        /// </summary>
        /// <param name="fullName">The full node name (may include @unit-address).<para>完整节点名称（可包含@unit-address）。</para></param>
        /// <returns>A validation result indicating whether the name is valid and any issues found.<para>验证结果，指示名称是否有效以及发现的任何问题。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="fullName"/> is null.<para><paramref name="fullName"/>为null。</para></exception>
        public static NodeNameValidationResult Validate(string fullName)
        {
            if (fullName == null) throw new ArgumentNullException(nameof(fullName));

            var result = new NodeNameValidationResult { FullName = fullName };

            if (fullName.Length == 0)
            {
                result.IsValid = false;
                result.ErrorMessage = "Node name cannot be empty";
                return result;
            }

            int atIndex = fullName.IndexOf('@');

            string nodeName;
            string? unitAddress = null;

            if (atIndex >= 0)
            {
                nodeName = fullName.Substring(0, atIndex);
                unitAddress = atIndex + 1 < fullName.Length ? fullName.Substring(atIndex + 1) : string.Empty;
                result.UnitAddress = unitAddress;
            }
            else
            {
                nodeName = fullName;
            }

            result.NodeName = nodeName;

            if (nodeName.Length == 0)
            {
                result.IsValid = false;
                result.ErrorMessage = "Node name part before '@' cannot be empty";
                return result;
            }

            if (nodeName.Length > 31)
            {
                result.IsValid = false;
                result.ErrorMessage = $"Node name '{nodeName}' exceeds maximum length of 31 characters (actual: {nodeName.Length})";
                return result;
            }

            for (int i = 0; i < nodeName.Length; i++)
            {
                char c = nodeName[i];
                if (c >= 128)
                {
                    result.IsValid = false;
                    result.ErrorMessage = $"Node name contains non-ASCII character at position {i}: 0x{((int)c):X2}";
                    return result;
                }

                if (c < 32 || c == 127)
                {
                    result.IsValid = false;
                    result.ErrorMessage = $"Node name contains non-printable character at position {i}: 0x{((int)c):X2}";
                    return result;
                }

                if (!ValidNameChars[c])
                {
                    result.IsValid = false;
                    result.ErrorMessage = $"Node name contains invalid character '{c}' at position {i}. Valid characters are: a-z, A-Z, 0-9, comma, period, underscore, plus, and hyphen.";
                    return result;
                }
            }

            if (unitAddress != null && unitAddress.Length == 0)
            {
                result.IsValid = false;
                result.ErrorMessage = "Unit address after '@' cannot be empty";
                return result;
            }

            if (unitAddress != null)
            {
                for (int i = 0; i < unitAddress.Length; i++)
                {
                    char c = unitAddress[i];
                    if (!IsHexDigit(c) && c != ',' && c != '.' && c != '_' && c != '+' && c != '-')
                    {
                        result.IsValid = false;
                        result.ErrorMessage = $"Unit address contains invalid character '{c}' at position {i}. Expected hexadecimal digits and separators.";
                        return result;
                    }
                }
            }

            result.IsValid = true;
            return result;
        }

        /// <summary>
        /// Determines whether a node name is valid according to the Device Tree Specification.
        /// <para>根据设备树规范确定节点名称是否有效。</para>
        /// </summary>
        /// <param name="fullName">The full node name to check.<para>要检查的完整节点名称。</para></param>
        /// <returns>true if the node name is valid; otherwise, false.<para>如果节点名称有效则返回true，否则返回false。</para></returns>
        public static bool IsValid(string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
                return false;

            int atIndex = fullName.IndexOf('@');
            string nodeName = atIndex >= 0 ? fullName.Substring(0, atIndex) : fullName;

            if (nodeName.Length == 0 || nodeName.Length > 31)
                return false;

            for (int i = 0; i < nodeName.Length; i++)
            {
                char c = nodeName[i];
                if (c >= 128 || c < 32 || c == 127 || !ValidNameChars[c])
                    return false;
            }

            if (atIndex >= 0 && atIndex + 1 >= fullName.Length)
                return false;

            return true;
        }

        /// <summary>
        /// Validates a node name and throws an exception if it is invalid.
        /// <para>验证节点名称，如果无效则抛出异常。</para>
        /// </summary>
        /// <param name="fullName">The node name to validate.<para>要验证的节点名称。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="fullName"/> is null.<para><paramref name="fullName"/>为null。</para></exception>
        /// <exception cref="ArgumentException">The node name is invalid.<para>节点名称无效。</para></exception>
        public static void ValidateOrThrow(string fullName)
        {
            var result = Validate(fullName);
            if (!result.IsValid)
                throw new ArgumentException(result.ErrorMessage, nameof(fullName));
        }

        private static bool IsHexDigit(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
        }
    }

    /// <summary>
    /// Represents the result of a node name validation.
    /// <para>表示节点名称验证的结果。</para>
    /// </summary>
    public sealed class NodeNameValidationResult
    {
        /// <summary>
        /// Gets the full node name that was validated.
        /// <para>获取已验证的完整节点名称。</para>
        /// </summary>
        public string FullName { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the node name part (before the '@' separator).
        /// <para>获取节点名称部分（在'@'分隔符之前）。</para>
        /// </summary>
        public string NodeName { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the unit address part (after the '@' separator), or null if no unit address.
        /// <para>获取单元地址部分（在'@'分隔符之后），如果没有单元地址则为null。</para>
        /// </summary>
        public string? UnitAddress { get; internal set; }

        /// <summary>
        /// Gets a value indicating whether the node name is valid.
        /// <para>获取一个值，指示节点名称是否有效。</para>
        /// </summary>
        public bool IsValid { get; internal set; }

        /// <summary>
        /// Gets the error message if the node name is invalid, or null if it is valid.
        /// <para>如果节点名称无效则获取错误消息，如果有效则为null。</para>
        /// </summary>
        public string? ErrorMessage { get; internal set; }

        /// <summary>
        /// Returns a string representation of the validation result.
        /// <para>返回验证结果的字符串表示。</para>
        /// </summary>
        public override string ToString()
        {
            return IsValid ? $"Valid: {FullName}" : $"Invalid: {FullName} - {ErrorMessage}";
        }
    }
}
