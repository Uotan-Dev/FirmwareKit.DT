using FirmwareKit.DT.Models;
using System.Text;

namespace FirmwareKit.DT.Validation
{
    /// <summary>
    /// Provides validation methods for Device Trees.
    /// <para>提供设备树的验证方法。</para>
    /// </summary>
    public static class DeviceTreeValidator
    {
        /// <summary>
        /// Validates a Device Tree for correctness and compliance with the Device Tree Specification.
        /// <para>验证设备树的正确性和对设备树规范的合规性。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to validate.<para>要验证的设备树。</para></param>
        /// <param name="options">Validation options.<para>验证选项。</para></param>
        /// <returns>A <see cref="ValidationResult"/> containing any errors or warnings.<para>包含错误或警告的<see cref="ValidationResult"/>。</para></returns>
        public static ValidationResult Validate(DeviceTree tree, ValidationOptions? options = null)
        {
            options ??= new ValidationOptions();
            var errors = new List<ValidationError>();

            ValidateHeader(tree, errors, options);
            ValidateRootNode(tree.Root, errors, options);
            ValidateNodesRecursively(tree.Root, errors, options);
            ValidateNodeNameSpecCompliance(tree, errors, options);
            ValidateRegRequiresUnitAddress(tree, errors, options);
            ValidateSiblingNodeNameUniqueness(tree, errors, options);
            ValidateMemoryReservations(tree, errors, options);
            ValidatePhandles(tree, errors, options);
            ValidatePhandleReferences(tree, errors, options);
            ValidateLabelReferences(tree, errors, options);
            ValidateCircularReferences(tree, errors, options);
            ValidateSemanticProperties(tree, errors, options);
            ValidateControllerNodes(tree, errors, options);
            ValidateNameCountConsistency(tree, errors, options);
            ValidateCustomRules(tree, errors, options);

            var nodeCount = CountNodes(tree.Root);
            errors.Add(new ValidationError(
                ValidationErrorType.Info,
                "Validation",
                $"Device tree validation completed. {nodeCount} nodes checked.",
                "/"));

            return new ValidationResult(errors);
        }

        private static void ValidateCustomRules(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            var customErrors = ValidationRuleRegistry.Instance.RunCustomRules(tree, options);
            errors.AddRange(customErrors);
        }

        private static void ValidateNodeNameSpecCompliance(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            ValidateNodeNameSpecComplianceRecursive(tree.Root, errors);
        }

        private static void ValidateNodeNameSpecComplianceRecursive(DeviceTreeNode node, List<ValidationError> errors)
        {
            if (node.Parent is not null && !PropertyNameValidator.IsValidFullNodeName(node.FullName))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "NodeNameSpec",
                    $"Node name '{node.FullName}' does not conform to the Device Tree Specification v0.4 pattern. node-name must start with a letter and contain only [a-zA-Z0-9,._+-]; unit-address must contain at least one character from [a-zA-Z0-9,._+-]",
                    node.FullName));
            }

            foreach (var child in node.Children)
                ValidateNodeNameSpecComplianceRecursive(child, errors);
        }

        private static void ValidateRegRequiresUnitAddress(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            ValidateRegRequiresUnitAddressRecursive(tree.Root, errors);
        }

        private static void ValidateRegRequiresUnitAddressRecursive(DeviceTreeNode node, List<ValidationError> errors)
        {
            if (node.Parent is not null && node.HasProperty("reg") && string.IsNullOrEmpty(node.UnitAddress))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "RegUnitAddress",
                    $"Node '{node.FullName}' has a 'reg' property but is missing a unit address (@unit-address). The Device Tree Specification requires @unit-address when a node has a 'reg' property",
                    node.FullName));
            }

            foreach (var child in node.Children)
                ValidateRegRequiresUnitAddressRecursive(child, errors);
        }

        private static void ValidateSiblingNodeNameUniqueness(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            ValidateSiblingNodeNameUniquenessRecursive(tree.Root, errors);
        }

        private static void ValidateSiblingNodeNameUniquenessRecursive(DeviceTreeNode node, List<ValidationError> errors)
        {
            var duplicateNames = node.Children
                .GroupBy(c => c.Name)
                .Where(g => g.Count() > 1);

            foreach (var group in duplicateNames)
            {
                var paths = group.Select(c => c.FullName).ToList();
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "SiblingNodeName",
                    $"Duplicate node name '{group.Key}' among siblings: {string.Join(", ", paths)}. Node names should be unique within the same parent",
                    node.FullName));
            }

            foreach (var child in node.Children)
                ValidateSiblingNodeNameUniquenessRecursive(child, errors);
        }

        private static int CountNodes(DeviceTreeNode node)
        {
            int count = 1;
            foreach (var child in node.Children)
                count += CountNodes(child);
            return count;
        }

        private static void ValidateHeader(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            if (tree.Version > FdtConstants.FdtVersion)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "Header",
                    $"Version {tree.Version} exceeds recommended maximum version {FdtConstants.FdtVersion}",
                    "/"));
            }

            if (tree.BootCpuId == 0 && !tree.MemoryReservations.Any())
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "Header",
                    "No memory reservations defined",
                    "/"));
            }
        }

        private static void ValidateRootNode(DeviceTreeNode root, List<ValidationError> errors, ValidationOptions options)
        {
            if (!root.HasProperty("compatible"))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "RootNode",
                    "Root node should have 'compatible' property",
                    "/"));
            }

            if (!root.HasProperty("model"))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "RootNode",
                    "Root node should have 'model' property",
                    "/"));
            }

            if (!root.HasProperty("#address-cells"))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "RootNode",
                    "Root node should have '#address-cells' property",
                    "/"));
            }

            if (!root.HasProperty("#size-cells"))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "RootNode",
                    "Root node should have '#size-cells' property",
                    "/"));
            }
        }

        private static void ValidateNodesRecursively(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            ValidateNodeName(node, errors, options);
            ValidateNodeProperties(node, errors, options);
            ValidateNodeStructure(node, errors, options);
            ValidateAddressMatch(node, errors, options);

            foreach (var child in node.Children)
            {
                ValidateNodesRecursively(child, errors, options);
            }
        }

        private static void ValidateNodeName(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            if (node.Parent is null)
            {
                return;
            }

            if (string.IsNullOrEmpty(node.Name))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "NodeName",
                    "Node name cannot be empty",
                    node.FullName));
            }

            if (node.Name.Contains('/'))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "NodeName",
                    "Node name cannot contain '/' character",
                    node.FullName));
            }

            if (!string.IsNullOrEmpty(node.UnitAddress))
            {
                if (!node.UnitAddress.All(c => "0123456789abcdefABCDEF".Contains(c)))
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "NodeName",
                        "Unit address must be a valid hexadecimal string",
                        node.FullName));
                }
            }
        }

        private static void ValidateNodeProperties(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            foreach (var prop in node.Properties)
            {
                ValidateProperty(prop, node, errors, options);
            }
        }

        private static void ValidateProperty(DeviceTreeProperty prop, DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            ValidatePropertyName(prop, node, errors, options);
            ValidatePropertyValue(prop, node, errors, options);
        }

        private static void ValidatePropertyName(DeviceTreeProperty prop, DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            if (string.IsNullOrEmpty(prop.Name))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Property",
                    "Property name cannot be empty",
                    $"{node.FullName}/{prop.Name}"));
                return;
            }

            if (prop.Name[0] == '\0')
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Property",
                    "Property name cannot start with null character",
                    $"{node.FullName}/{prop.Name}"));
                return;
            }

            var nameValidation = PropertyNameValidator.Validate(prop.Name);
            if (!nameValidation.IsValid)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Property",
                    nameValidation.ErrorMessage ?? "Invalid property name",
                    $"{node.FullName}/{prop.Name}"));
            }
        }

        private static void ValidatePropertyValue(DeviceTreeProperty prop, DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var value = prop.Value;

            if (value.Length == 0)
            {
                return;
            }

            switch (prop.Name)
            {
                case "phandle":
                case "linux,phandle":
                    if (value.Length != 4)
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Error,
                            "Property",
                            "phandle must be 4 bytes",
                            $"{node.FullName}/{prop.Name}"));
                    }
                    break;

                case "#address-cells":
                case "#size-cells":
                case "#interrupt-cells":
                    if (value.Length != 4)
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Error,
                            "Property",
                            $"{prop.Name} must be 4 bytes",
                            $"{node.FullName}/{prop.Name}"));
                    }
                    break;

                case "reg":
                    ValidateRegProperty(prop, node, errors, options);
                    break;

                case "interrupts":
                    ValidateInterruptsProperty(prop, node, errors, options);
                    break;

                case "compatible":
                    ValidateCompatibleFormat(prop, node, errors, options);
                    break;

                case "status":
                    ValidateStatusValue(prop, node, errors, options);
                    break;
            }
        }

        private static void ValidateRegProperty(DeviceTreeProperty prop, DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var parent = node.Parent;
            int addressCells = 1;
            int sizeCells = 1;

            if (parent != null)
            {
                var addrCellsProp = parent.Property("#address-cells");
                if (addrCellsProp != null)
                {
                    addressCells = (int)addrCellsProp.AsUInt32();
                }

                var sizeCellsProp = parent.Property("#size-cells");
                if (sizeCellsProp != null)
                {
                    sizeCells = (int)sizeCellsProp.AsUInt32();
                }
            }

            int entrySize = (addressCells + sizeCells) * 4;

            if (prop.Value.Length % entrySize != 0)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Property",
                    $"reg property length ({prop.Value.Length}) is not a multiple of entry size ({entrySize})",
                    $"{node.FullName}/{prop.Name}"));
            }
        }

        private static void ValidateInterruptsProperty(DeviceTreeProperty prop, DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var parent = node.Parent;
            int interruptCells = 1;

            if (parent != null)
            {
                var interruptCellsProp = parent.Property("#interrupt-cells");
                if (interruptCellsProp != null)
                {
                    interruptCells = (int)interruptCellsProp.AsUInt32();
                }
            }

            int entrySize = interruptCells * 4;

            if (prop.Value.Length % entrySize != 0)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Property",
                    $"interrupts property length ({prop.Value.Length}) is not a multiple of entry size ({entrySize})",
                    $"{node.FullName}/{prop.Name}"));
            }
        }

        private static void ValidateCompatibleFormat(DeviceTreeProperty prop, DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var value = prop.Value;

            if (value.Length > 0 && value[value.Length - 1] != 0)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Property",
                    "compatible string must be null-terminated",
                    $"{node.FullName}/{prop.Name}"));
                return;
            }

            var compatStr = prop.AsString();
            if (string.IsNullOrEmpty(compatStr))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Property",
                    "compatible property cannot be empty",
                    $"{node.FullName}/{prop.Name}"));
                return;
            }

            var compatList = compatStr.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var compat in compatList)
            {
                if (string.IsNullOrWhiteSpace(compat))
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "Property",
                        "compatible entry cannot be empty or whitespace",
                        $"{node.FullName}/{prop.Name}"));
                    continue;
                }

                if (!compat.Contains(','))
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Warning,
                        "Property",
                        $"compatible string '{compat}' should follow 'vendor,device' format",
                        $"{node.FullName}/{prop.Name}"));
                }
            }
        }

        private static readonly HashSet<string> ValidStatusValues = new(StringComparer.Ordinal)
        {
            "okay", "ok", "disabled", "reserved", "fail", "fail-sss"
        };

        private static void ValidateStatusValue(DeviceTreeProperty prop, DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var statusStr = prop.AsString().TrimEnd('\0');

            if (!ValidStatusValues.Contains(statusStr))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "Property",
                    $"status value '{statusStr}' is not a standard value. Expected one of: {string.Join(", ", ValidStatusValues)}",
                    $"{node.FullName}/{prop.Name}"));
            }
        }

        private static void ValidateAddressMatch(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            if (node.Parent == null || string.IsNullOrEmpty(node.UnitAddress))
                return;

            var regProp = node.Property("reg");
            if (regProp == null || regProp.Value.Length < 4)
                return;

            var parent = node.Parent;
            int addressCells = 1;

            var addrCellsProp = parent.Property("#address-cells");
            if (addrCellsProp != null)
            {
                addressCells = (int)addrCellsProp.AsUInt32();
            }

            if (addressCells == 0)
                return;

            int expectedAddrBytes = addressCells * 4;
            if (regProp.Value.Length < expectedAddrBytes)
                return;

            var regAddrBytes = new byte[expectedAddrBytes];
            var regBytes = regProp.AsBytes();
            Array.Copy(regBytes, 0, regAddrBytes, 0, expectedAddrBytes);

            var regAddrHex = BitConverter.ToString(regAddrBytes).Replace("-", "").TrimStart('0');
            if (string.IsNullOrEmpty(regAddrHex))
                regAddrHex = "0";

            var unitAddr = node.UnitAddress?.TrimStart('0') ?? string.Empty;
            if (string.IsNullOrEmpty(unitAddr))
                unitAddr = "0";

            if (!string.Equals(regAddrHex, unitAddr, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "AddressMatch",
                    $"Node unit-address '0x{node.UnitAddress}' does not match reg property first address '0x{regAddrHex}'",
                    node.FullName));
            }
        }

        private static void ValidateNodeStructure(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var duplicateNames = node.Children
                .GroupBy(c => c.Name + "@" + c.UnitAddress)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);

            foreach (var name in duplicateNames)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "NodeStructure",
                    $"Duplicate child node name: {name}",
                    node.FullName));
            }

            var duplicateProps = node.Properties
                .GroupBy(p => p.Name)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);

            foreach (var name in duplicateProps)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "NodeStructure",
                    $"Duplicate property: {name}",
                    node.FullName));
            }
        }

        private static void ValidateMemoryReservations(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            foreach (var reservation in tree.MemoryReservations)
            {
                if (reservation.Size == 0)
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Warning,
                        "MemoryReservation",
                        "Memory reservation with zero size",
                        "/"));
                }

                if (reservation.Address == 0 && reservation.Size > 0)
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Warning,
                        "MemoryReservation",
                        "Memory reservation starting at address 0",
                        "/"));
                }
            }

            var overlaps = new List<string>();
            for (int i = 0; i < tree.MemoryReservations.Count; i++)
            {
                for (int j = i + 1; j < tree.MemoryReservations.Count; j++)
                {
                    var r1 = tree.MemoryReservations[i];
                    var r2 = tree.MemoryReservations[j];

                    if (r1.Address < r2.Address + r2.Size && r2.Address < r1.Address + r1.Size)
                    {
                        overlaps.Add($"0x{r1.Address:X}-0x{r1.Address + r1.Size:X} overlaps with 0x{r2.Address:X}-0x{r2.Address + r2.Size:X}");
                    }
                }
            }

            foreach (var overlap in overlaps)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "MemoryReservation",
                    $"Overlapping memory reservations: {overlap}",
                    "/"));
            }
        }

        private static void ValidatePhandles(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            var phandles = new Dictionary<uint, List<string>>();

            CollectPhandles(tree.Root, phandles);

            foreach (var kvp in phandles.Where(k => k.Value.Count > 1))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Phandle",
                    $"Duplicate phandle value 0x{kvp.Key:X8} used in nodes: {string.Join(", ", kvp.Value)}",
                    "/"));
            }
        }

        private static void CollectPhandles(DeviceTreeNode node, Dictionary<uint, List<string>> phandles)
        {

            var phandleProp = node.Property("phandle");
            if (phandleProp != null)
            {
                try
                {
                    var phandle = phandleProp.AsUInt32();
                    if (!phandles.TryGetValue(phandle, out var nodes))
                    {
                        nodes = new List<string>();
                        phandles[phandle] = nodes;
                    }
                    nodes.Add(node.FullName);
                }
                catch { }
            }

            var linuxPhandleProp = node.Property("linux,phandle");
            if (linuxPhandleProp != null)
            {
                try
                {
                    var phandle = linuxPhandleProp.AsUInt32();
                    if (!phandles.TryGetValue(phandle, out var nodes))
                    {
                        nodes = new List<string>();
                        phandles[phandle] = nodes;
                    }
                    nodes.Add(node.FullName);
                }
                catch { }
            }

            foreach (var child in node.Children)
            {
                CollectPhandles(child, phandles);
            }
        }

        private static void ValidatePhandleReferences(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            var validPhandles = new HashSet<uint>();
            CollectValidPhandles(tree.Root, validPhandles);

            ValidateNodePhandleReferences(tree.Root, validPhandles, errors);
        }

        private static void CollectValidPhandles(DeviceTreeNode node, HashSet<uint> validPhandles)
        {
            if (node.Phandle.HasValue)
            {
                validPhandles.Add(node.Phandle.Value);
            }

            var phandleProp = node.Property("phandle");
            if (phandleProp != null && phandleProp.Value.Length == 4)
            {
                validPhandles.Add(BinaryPrimitives.ReadUInt32BigEndian(phandleProp.Value));
            }

            var linuxPhandleProp = node.Property("linux,phandle");
            if (linuxPhandleProp != null && linuxPhandleProp.Value.Length == 4)
            {
                validPhandles.Add(BinaryPrimitives.ReadUInt32BigEndian(linuxPhandleProp.Value));
            }

            foreach (var child in node.Children)
            {
                CollectValidPhandles(child, validPhandles);
            }
        }

        private static readonly HashSet<string> NonPhandleProperties = new(StringComparer.Ordinal)
        {
            "#address-cells", "#size-cells", "#interrupt-cells", "#gpio-cells",
            "#clock-cells", "#reset-cells", "#dma-cells", "#power-domain-cells",
            "#phy-cells", "#pwm-cells", "#thermal-sensor-cells", "#io-channel-cells",
            "reg", "ranges", "dma-ranges", "status", "compatible", "model",
            "device_type", "name", "phandle", "linux,phandle", "virtual-reg",
            "bootargs", "stdout-path", "stdin-path", "label", "serial-number",
            "system-rev", "board-rev", "num-cpus", "cache-size", "cache-sets",
            "cache-block-size", "cache-line-size", "clock-frequency", "bus-frequency",
            "timebase-frequency", "capacity-dmips-mhz", "cpu-release-addr",
            "num-l2-cache", "num-l3-cache", "num-cores", "num-threads",
            "bank-width", "max-frequency", "min-frequency", "voltage-tolerance",
            "current-speed", "max-speed", "assigned-addresses", "slot-names",
            "vendor-id", "device-id", "revision-id", "class-code", "interrupts",
            "interrupt-parent", "interrupt-names", "interrupt-map", "interrupt-map-mask"
        };

        private static readonly HashSet<string> PhandleContainerProperties = new(StringComparer.Ordinal)
        {
            "clocks", "clock-names", "resets", "reset-names", "gpios", "gpio-names",
            "pwms", "pwm-names", "dmas", "dma-names", "phys", "phy-names",
            "power-domains", "power-domain-names", "interrupts-extended",
            "cooling-device", "thermal-sensors", "iommus", "iommu-names",
            "mboxes", "mbox-names", "sound-dai", "io-channels", "io-channel-names",
            "pinctrl-0", "pinctrl-1", "pinctrl-2", "pinctrl-3", "pinctrl-4",
            "pinctrl-5", "pinctrl-6", "pinctrl-7", "pinctrl-8", "pinctrl-9",
            "pinctrl-names", "assigned-clocks", "assigned-clock-parents",
            "assigned-clock-rates", "memory-region", "memory-region-names",
            "backlight", "panel", "display", "connector", "remote-endpoint",
            "port", "endpoint", "ctrl-parent", "aux-parent", "funnel-parent",
            "etf-parent", "etr-parent", "stm-parent", "tpiu-parent",
            "cpu", "cpus", "next-level-cache", "l2-cache", "l3-cache"
        };

        private static void ValidateNodePhandleReferences(DeviceTreeNode node, HashSet<uint> validPhandles, List<ValidationError> errors)
        {
            foreach (var prop in node.Properties)
            {
                if (NonPhandleProperties.Contains(prop.Name))
                    continue;

                var data = prop.Value;
                if (data.Length < 4)
                    continue;

                bool isPhandleContainer = PhandleContainerProperties.Contains(prop.Name) ||
                    prop.Name.EndsWith("-gpios", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-gpio", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-clocks", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-clock", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-resets", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-reset", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-pwms", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-pwm", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-dmas", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-dma", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-phys", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-phy", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-supply", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-parent", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-source", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-sink", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-endpoint", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-port", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-panel", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-display", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-connector", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-backlight", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-regulator", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-sensor", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-detector", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-monitor", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-controller", StringComparison.Ordinal);

                if (!isPhandleContainer)
                    continue;

                for (int i = 0; i <= data.Length - 4; i += 4)
                {
                    var phandleValue = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(i));
                    if (phandleValue == 0 || phandleValue == 0xFFFFFFFF)
                        continue;

                    if (!validPhandles.Contains(phandleValue))
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Error,
                            "PhandleReference",
                            $"Property '{prop.Name}' references non-existent phandle 0x{phandleValue:X8} at offset {i}",
                            $"{node.FullName}/{prop.Name}"));
                    }
                }
            }

            foreach (var child in node.Children)
            {
                ValidateNodePhandleReferences(child, validPhandles, errors);
            }
        }

        private static void ValidateLabelReferences(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            var labels = tree.LabelToNode;

            ValidateNodeLabelReferences(tree.Root, labels, errors);
        }

        private static void ValidateNodeLabelReferences(DeviceTreeNode node, IReadOnlyDictionary<string, DeviceTreeNode> labels, List<ValidationError> errors)
        {
            foreach (var prop in node.Properties)
            {
                var strValue = prop.AsString();
                if (string.IsNullOrEmpty(strValue))
                    continue;

                if (strValue.StartsWith("&"))
                {
                    var labelRef = strValue.Substring(1).TrimEnd('\0');
                    if (!string.IsNullOrEmpty(labelRef) && !labels.ContainsKey(labelRef))
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Warning,
                            "LabelReference",
                            $"Property '{prop.Name}' references undefined label '&{labelRef}'",
                            $"{node.FullName}/{prop.Name}"));
                    }
                }
            }

            foreach (var child in node.Children)
            {
                ValidateNodeLabelReferences(child, labels, errors);
            }
        }

        private static void ValidateCircularReferences(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            var visited = new HashSet<string>();
            var recursionStack = new HashSet<string>();
            var phandleToNode = tree.PhandleToNode;

            ValidateNodeCircularReferences(tree.Root, visited, recursionStack, errors);

            ValidatePhandleCircularReferences(tree, errors, phandleToNode);

            ValidateAliasCircularReferences(tree, errors);
        }

        private static void ValidateNodeCircularReferences(
            DeviceTreeNode node,
            HashSet<string> visited,
            HashSet<string> recursionStack,
            List<ValidationError> errors)
        {
            var nodePath = node.Path;

            if (recursionStack.Contains(nodePath))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "CircularReference",
                    $"Circular reference detected in node hierarchy at path: {nodePath}",
                    nodePath));
                return;
            }

            if (visited.Contains(nodePath))
                return;

            visited.Add(nodePath);
            recursionStack.Add(nodePath);

            foreach (var child in node.Children)
            {
                ValidateNodeCircularReferences(child, visited, recursionStack, errors);
            }

            recursionStack.Remove(nodePath);
        }

        private static void ValidatePhandleCircularReferences(
            DeviceTree tree,
            List<ValidationError> errors,
            IReadOnlyDictionary<uint, DeviceTreeNode> phandleToNode)
        {
            var nodeToPhandleRefs = new Dictionary<string, List<string>>();

            CollectPhandleReferences(tree.Root, phandleToNode, nodeToPhandleRefs);

            foreach (var nodePath in nodeToPhandleRefs.Keys)
            {
                var visited = new HashSet<string>();
                var path = DetectPhandleCycle(nodePath, nodeToPhandleRefs, visited, new List<string>());

                if (path.Count > 0)
                {
                    var cyclePath = string.Join(" -> ", path);
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "PhandleCircularReference",
                        $"Phandle reference cycle detected: {cyclePath}",
                        nodePath));
                }
            }
        }

        private static void CollectPhandleReferences(
            DeviceTreeNode node,
            IReadOnlyDictionary<uint, DeviceTreeNode> phandleToNode,
            Dictionary<string, List<string>> nodeToPhandleRefs)
        {
            var nodePath = node.Path;

            foreach (var prop in node.Properties)
            {
                if (NonPhandleProperties.Contains(prop.Name))
                    continue;

                var data = prop.AsBytes();
                if (data.Length < 4)
                    continue;

                bool isPhandleContainer = PhandleContainerProperties.Contains(prop.Name) ||
                    prop.Name.EndsWith("-gpios", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-gpio", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-clocks", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-clock", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-resets", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-reset", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-pwms", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-pwm", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-dmas", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-dma", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-phys", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-phy", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-supply", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-parent", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-source", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-sink", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-endpoint", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-port", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-panel", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-display", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-connector", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-backlight", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-regulator", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-sensor", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-detector", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-monitor", StringComparison.Ordinal) ||
                    prop.Name.EndsWith("-controller", StringComparison.Ordinal);

                if (!isPhandleContainer)
                    continue;

                for (int i = 0; i <= data.Length - 4; i += 4)
                {
                    var phandleValue = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(i));
                    if (phandleValue == 0 || phandleValue == 0xFFFFFFFF)
                        continue;

                    if (phandleToNode.TryGetValue(phandleValue, out var targetNode))
                    {
                        var targetNodePath = targetNode.Path;
                        if (!nodeToPhandleRefs.TryGetValue(nodePath, out var refs))
                        {
                            refs = new List<string>();
                            nodeToPhandleRefs[nodePath] = refs;
                        }
                        refs.Add($"{targetNodePath} (via {prop.Name} at offset {i})");
                    }
                }
            }

            foreach (var child in node.Children)
            {
                CollectPhandleReferences(child, phandleToNode, nodeToPhandleRefs);
            }
        }

        private static List<string> DetectPhandleCycle(
            string startPath,
            Dictionary<string, List<string>> nodeToPhandleRefs,
            HashSet<string> visited,
            List<string> currentPath)
        {
            currentPath.Add(startPath);

            if (visited.Contains(startPath))
            {
                return currentPath;
            }

            visited.Add(startPath);

            if (nodeToPhandleRefs.TryGetValue(startPath, out var refs))
            {
                foreach (var refInfo in refs)
                {
                    var parenIndex = refInfo.IndexOf(" (via");
                    var refPath = parenIndex >= 0 ? refInfo.Substring(0, parenIndex) : refInfo;
                    if (currentPath.Contains(refPath))
                    {
                        return currentPath;
                    }

                    var cycle = DetectPhandleCycle(refPath, nodeToPhandleRefs, visited, new List<string>(currentPath));
                    if (cycle.Count > currentPath.Count)
                    {
                        return cycle;
                    }
                }
            }

            return new List<string>();
        }

        private static void ValidateAliasCircularReferences(DeviceTree tree, List<ValidationError> errors)
        {
            var aliases = tree.AliasesNode;
            if (aliases == null)
                return;

            var aliasToPath = new Dictionary<string, string>();

            foreach (var prop in aliases.Properties)
            {
                var path = prop.AsString();
                if (!string.IsNullOrEmpty(path))
                {
                    aliasToPath[prop.Name] = path;
                }
            }

            foreach (var alias in aliasToPath.Keys)
            {
                var path = aliasToPath[alias];
                if (path.StartsWith("/"))
                {
                    var targetNode = tree.FindNode(path);
                    if (targetNode == null)
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Error,
                            "AliasReference",
                            $"Alias '{alias}' references non-existent path: {path}",
                            "/aliases"));
                    }
                }
                else
                {
                    if (aliasToPath.ContainsKey(path))
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Warning,
                            "AliasCircularReference",
                            $"Alias '{alias}' references another alias '{path}' which may indicate circular reference",
                            "/aliases"));
                    }
                }
            }
        }

        private static void ValidateSemanticProperties(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            ValidateSemanticPropertiesRecursive(tree.Root, tree, errors, options);
        }

        private static void ValidateSemanticPropertiesRecursive(DeviceTreeNode node, DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            ValidateRangesProperty(node, errors, options);
            ValidateDmaRangesProperty(node, errors, options);
            ValidateInterruptParent(node, tree, errors, options);
            ValidateInterruptsExtended(node, tree, errors, options);
            ValidateStringProperties(node, errors, options);
            ValidateCellProperties(node, errors, options);

            foreach (var child in node.Children)
            {
                ValidateSemanticPropertiesRecursive(child, tree, errors, options);
            }
        }

        private static void ValidateRangesProperty(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var rangesProp = node.Property("ranges");
            if (rangesProp is null)
                return;

            if (rangesProp.Value.Length == 0)
                return;

            var parent = node.Parent;
            if (parent is null)
                return;

            var childAddrCells = (int)node.GetAddressCells();
            var parentAddrCells = (int)parent.GetAddressCells();
            var sizeCells = (int)node.GetSizeCells();

            if (childAddrCells == 0 && parentAddrCells == 0 && sizeCells == 0)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "Semantic",
                    "ranges property with all zero cell counts may indicate misconfiguration",
                    node.FullName));
                return;
            }

            int entrySize = (childAddrCells + parentAddrCells + sizeCells) * 4;

            if (entrySize == 0)
                return;

            if (rangesProp.Value.Length % entrySize != 0)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Semantic",
                    $"ranges property length ({rangesProp.Value.Length}) is not a multiple of entry size ({entrySize}: child_addr={childAddrCells}, parent_addr={parentAddrCells}, size={sizeCells})",
                    $"{node.FullName}/ranges"));
            }
        }

        private static void ValidateDmaRangesProperty(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var dmaRangesProp = node.Property("dma-ranges");
            if (dmaRangesProp is null)
                return;

            if (dmaRangesProp.Value.Length == 0)
                return;

            var parent = node.Parent;
            if (parent is null)
                return;

            var childAddrCells = (int)node.GetAddressCells();
            var parentAddrCells = (int)parent.GetAddressCells();
            var sizeCells = (int)node.GetSizeCells();

            int entrySize = (childAddrCells + parentAddrCells + sizeCells) * 4;

            if (entrySize == 0)
                return;

            if (dmaRangesProp.Value.Length % entrySize != 0)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Semantic",
                    $"dma-ranges property length ({dmaRangesProp.Value.Length}) is not a multiple of entry size ({entrySize}: child_addr={childAddrCells}, parent_addr={parentAddrCells}, size={sizeCells})",
                    $"{node.FullName}/dma-ranges"));
            }
        }

        private static void ValidateInterruptParent(DeviceTreeNode node, DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            var intParentProp = node.Property("interrupt-parent");
            if (intParentProp is null)
                return;

            if (intParentProp.Value.Length != 4)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Semantic",
                    "interrupt-parent must be a 4-byte phandle value",
                    $"{node.FullName}/interrupt-parent"));
                return;
            }

            var phandle = intParentProp.AsUInt32();
            if (phandle == 0)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Semantic",
                    "interrupt-parent phandle value cannot be 0",
                    $"{node.FullName}/interrupt-parent"));
                return;
            }

            var targetNode = tree.FindNodeByPhandle(phandle);
            if (targetNode is null)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Semantic",
                    $"interrupt-parent references non-existent phandle 0x{phandle:X8}",
                    $"{node.FullName}/interrupt-parent"));
                return;
            }

            if (!targetNode.HasProperty("interrupt-controller"))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "Semantic",
                    $"interrupt-parent references node '{targetNode.FullName}' which is not an interrupt-controller",
                    $"{node.FullName}/interrupt-parent"));
            }
        }

        private static void ValidateInterruptsExtended(DeviceTreeNode node, DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            var intExtProp = node.Property("interrupts-extended");
            if (intExtProp is null)
                return;

            if (node.HasProperty("interrupts"))
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Error,
                    "Semantic",
                    "Node has both 'interrupts' and 'interrupts-extended' properties, which is not allowed",
                    node.FullName));
            }

            var data = intExtProp.AsBytes();
            int offset = 0;

            while (offset < data.Length)
            {
                if (offset + 4 > data.Length)
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "Semantic",
                        $"interrupts-extended property is truncated at offset {offset}",
                        $"{node.FullName}/interrupts-extended"));
                    break;
                }

                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                var targetNode = tree.FindNodeByPhandle(phandle);
                if (targetNode is null)
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "Semantic",
                        $"interrupts-extended references non-existent phandle 0x{phandle:X8} at offset {offset - 4}",
                        $"{node.FullName}/interrupts-extended"));
                }
                else
                {
                    if (!targetNode.HasProperty("interrupt-controller"))
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Warning,
                            "Semantic",
                            $"interrupts-extended references node '{targetNode.FullName}' which is not an interrupt-controller",
                            $"{node.FullName}/interrupts-extended"));
                    }

                    var intCellsProp = targetNode.Property("#interrupt-cells");
                    var intCells = intCellsProp != null ? (int)intCellsProp.AsUInt32() : 1;

                    int specBytes = intCells * 4;
                    if (offset + specBytes > data.Length)
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Error,
                            "Semantic",
                            $"interrupts-extended specifier at offset {offset} exceeds property length (expected {specBytes} bytes for #interrupt-cells={intCells})",
                            $"{node.FullName}/interrupts-extended"));
                        break;
                    }
                    offset += specBytes;
                }
            }
        }

        private static void ValidateStringProperties(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var stringPropertyNames = new[] { "compatible", "model", "status", "device_type", "label", "bootargs" };

            foreach (var propName in stringPropertyNames)
            {
                var prop = node.Property(propName);
                if (prop is null || prop.Value.Length == 0)
                    continue;

                if (prop.Value[prop.Value.Length - 1] != 0)
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "Semantic",
                        $"String property '{propName}' is not null-terminated",
                        $"{node.FullName}/{propName}"));
                }
            }
        }

        private static void ValidateCellProperties(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            var cellPropertyDefs = new Dictionary<string, int>
            {
                ["phandle"] = 4,
                ["linux,phandle"] = 4,
                ["#address-cells"] = 4,
                ["#size-cells"] = 4,
                ["#interrupt-cells"] = 4,
                ["#clock-cells"] = 4,
                ["#reset-cells"] = 4,
                ["#dma-cells"] = 4,
                ["#gpio-cells"] = 4,
                ["#phy-cells"] = 4,
                ["#power-domain-cells"] = 4,
                ["#mbox-cells"] = 4,
                ["#io-channel-cells"] = 4,
                ["#thermal-sensor-cells"] = 4,
                ["#cooling-cells"] = 4
            };

            foreach (var kvp in cellPropertyDefs)
            {
                var prop = node.Property(kvp.Key);
                if (prop is null)
                    continue;

                if (prop.Value.Length != kvp.Value)
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "Semantic",
                        $"Property '{kvp.Key}' must be exactly {kvp.Value} bytes, but is {prop.Value.Length} bytes",
                        $"{node.FullName}/{kvp.Key}"));
                }
                else
                {
                    var value = BinaryPrimitives.ReadUInt32BigEndian(prop.Value);
                    if (kvp.Key.StartsWith("#") && value > 8)
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Warning,
                            "Semantic",
                            $"Property '{kvp.Key}' has unusually large value {value}",
                            $"{node.FullName}/{kvp.Key}"));
                    }
                }
            }
        }

        private static void ValidateControllerNodes(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            ValidateControllerNodesRecursive(tree.Root, tree, errors, options);
        }

        private static void ValidateControllerNodesRecursive(DeviceTreeNode node, DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            if (node.HasProperty("interrupt-controller"))
            {
                if (!node.HasProperty("#interrupt-cells"))
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Warning,
                        "Controller",
                        $"interrupt-controller node '{node.FullName}' is missing #interrupt-cells property",
                        node.FullName));
                }
            }

            if (node.HasProperty("gpio-controller"))
            {
                if (!node.HasProperty("#gpio-cells"))
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Warning,
                        "Controller",
                        $"gpio-controller node '{node.FullName}' is missing #gpio-cells property",
                        node.FullName));
                }
            }

            if (node.HasProperty("#clock-cells"))
            {
                if (!node.HasProperty("clock-output-names") && !node.HasProperty("clock-frequency") && node.Name.Contains("clock"))
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Info,
                        "Controller",
                        $"Clock provider node '{node.FullName}' may benefit from clock-output-names property",
                        node.FullName));
                }
            }

            if (node.HasProperty("#dma-cells"))
            {
                if (!node.HasProperty("dma-channels") && node.Name.Contains("dma"))
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Info,
                        "Controller",
                        $"DMA controller node '{node.FullName}' may benefit from dma-channels property",
                        node.FullName));
                }
            }

            foreach (var child in node.Children)
            {
                ValidateControllerNodesRecursive(child, tree, errors, options);
            }
        }

        private static void ValidateNameCountConsistency(DeviceTree tree, List<ValidationError> errors, ValidationOptions options)
        {
            ValidateNameCountConsistencyRecursive(tree.Root, errors, options);
        }

        private static readonly string[][] NameCountPairs = new[]
        {
            new[] { "clocks", "clock-names" },
            new[] { "resets", "reset-names" },
            new[] { "gpios", "gpio-names" },
            new[] { "dmas", "dma-names" },
            new[] { "phys", "phy-names" },
            new[] { "power-domains", "power-domain-names" },
            new[] { "reg", "reg-names" },
            new[] { "interrupts", "interrupt-names" },
            new[] { "mboxes", "mbox-names" },
            new[] { "io-channels", "io-channel-names" },
            new[] { "assigned-clocks", "assigned-clock-names" }
        };

        private static void ValidateNameCountConsistencyRecursive(DeviceTreeNode node, List<ValidationError> errors, ValidationOptions options)
        {
            foreach (var pair in NameCountPairs)
            {
                var valuesProp = node.Property(pair[0]);
                var namesProp = node.Property(pair[1]);

                if (valuesProp is null || namesProp is null)
                    continue;

                var nameList = namesProp.AsStringList().ToList();
                int nameCount = nameList.Count;

                if (pair[0] == "reg")
                {
                    var parent = node.Parent;
                    int addrCells = parent != null ? (int)parent.GetAddressCells() : 2;
                    int sizeCells = parent != null ? (int)parent.GetSizeCells() : 1;
                    int entrySize = (addrCells + sizeCells) * 4;

                    if (entrySize > 0 && valuesProp.Value.Length % entrySize == 0)
                    {
                        int regCount = valuesProp.Value.Length / entrySize;
                        if (regCount != nameCount)
                        {
                            errors.Add(new ValidationError(
                                ValidationErrorType.Error,
                                "NameCountConsistency",
                                $"Property '{pair[0]}' has {regCount} entries but '{pair[1]}' has {nameCount} entries",
                                node.FullName));
                        }
                    }
                }
                else if (pair[0] == "interrupts")
                {
                    var parent = node.Parent;
                    int intCells = 1;
                    var intParentProp = node.Property("interrupt-parent");
                    if (intParentProp is null && parent != null)
                    {
                        var intCellsProp = parent.Property("#interrupt-cells");
                        if (intCellsProp != null)
                            intCells = (int)intCellsProp.AsUInt32();
                    }

                    int entrySize = intCells * 4;
                    if (entrySize > 0 && valuesProp.Value.Length % entrySize == 0)
                    {
                        int intCount = valuesProp.Value.Length / entrySize;
                        if (intCount != nameCount)
                        {
                            errors.Add(new ValidationError(
                                ValidationErrorType.Error,
                                "NameCountConsistency",
                                $"Property '{pair[0]}' has {intCount} entries but '{pair[1]}' has {nameCount} entries",
                                node.FullName));
                        }
                    }
                }
                else
                {
                    int phandleCount = CountPhandleSpecifiers(valuesProp);
                    if (phandleCount > 0 && phandleCount != nameCount)
                    {
                        errors.Add(new ValidationError(
                            ValidationErrorType.Error,
                            "NameCountConsistency",
                            $"Property '{pair[0]}' has {phandleCount} specifier(s) but '{pair[1]}' has {nameCount} entries",
                            node.FullName));
                    }
                }
            }

            foreach (var child in node.Children)
            {
                ValidateNameCountConsistencyRecursive(child, errors, options);
            }
        }

        private static int CountPhandleSpecifiers(DeviceTreeProperty prop)
        {
            var data = prop.AsBytes();
            if (data.Length < 4)
                return 0;

            int count = 0;
            int offset = 0;

            while (offset + 4 <= data.Length)
            {
                count++;
                var phandle = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
                offset += 4;

                if (phandle == 0 || phandle == 0xFFFFFFFF)
                    continue;
            }

            return count;
        }
    }

    /// <summary>
    /// Options for controlling Device Tree validation behavior.
    /// <para>用于控制设备树验证行为的选项。</para>
    /// </summary>
    public class ValidationOptions
    {
        /// <summary>
        /// Gets or sets a value indicating whether strict validation mode is enabled.
        /// <para>获取或设置一个值，指示是否启用严格验证模式。</para>
        /// </summary>
        public bool EnableStrictMode { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether to validate reg cells.
        /// <para>获取或设置一个值，指示是否验证 reg 单元格。</para>
        /// </summary>
        public bool ValidateRegCells { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether to check for overlapping memory reservations.
        /// <para>获取或设置一个值，指示是否检查重叠的内存保留。</para>
        /// </summary>
        public bool CheckOverlappingReservations { get; set; } = true;
    }

    /// <summary>
    /// Represents the result of a Device Tree validation.
    /// <para>表示设备树验证的结果。</para>
    /// </summary>
    public class ValidationResult
    {
        /// <summary>
        /// Gets a value indicating whether the validation passed (no errors).
        /// <para>获取一个值，指示验证是否通过（无错误）。</para>
        /// </summary>
        public bool IsValid => !Errors.Any(e => e.ErrorType == ValidationErrorType.Error);

        /// <summary>
        /// Gets a value indicating whether the validation found any warnings.
        /// <para>获取一个值，指示验证是否发现任何警告。</para>
        /// </summary>
        public bool HasWarnings => Errors.Any(e => e.ErrorType == ValidationErrorType.Warning);

        /// <summary>
        /// Gets a value indicating whether the validation found any informational messages.
        /// <para>获取一个值，指示验证是否发现任何信息性消息。</para>
        /// </summary>
        public bool HasInfos => Errors.Any(e => e.ErrorType == ValidationErrorType.Info);

        /// <summary>
        /// Gets the list of validation errors and warnings.
        /// <para>获取验证错误和警告的列表。</para>
        /// </summary>
        public List<ValidationError> Errors { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ValidationResult"/> class.
        /// <para>初始化<see cref="ValidationResult"/> 类的新实例。</para>
        /// </summary>
        /// <param name="errors">The list of validation errors.<para>验证错误列表。</para></param>
        public ValidationResult(List<ValidationError> errors)
        {
            Errors = errors ?? new List<ValidationError>();
        }

        /// <summary>
        /// Gets only the errors from the validation result.
        /// <para>仅获取验证结果中的错误。</para>
        /// </summary>
        /// <returns>A list of errors.<para>错误列表。</para></returns>
        public List<ValidationError> GetErrors() => Errors.Where(e => e.ErrorType == ValidationErrorType.Error).ToList();

        /// <summary>
        /// Gets only the warnings from the validation result.
        /// <para>仅获取验证结果中的警告。</para>
        /// </summary>
        /// <returns>A list of warnings.<para>警告列表。</para></returns>
        public List<ValidationError> GetWarnings() => Errors.Where(e => e.ErrorType == ValidationErrorType.Warning).ToList();

        /// <summary>
        /// Gets only the informational messages from the validation result.
        /// <para>仅获取验证结果中的信息性消息。</para>
        /// </summary>
        /// <returns>A list of informational messages.<para>信息性消息列表。</para></returns>
        public List<ValidationError> GetInfos() => Errors.Where(e => e.ErrorType == ValidationErrorType.Info).ToList();

        /// <summary>
        /// Returns a string representation of the validation result.
        /// <para>返回验证结果的字符串表示形式。</para>
        /// </summary>
        /// <returns>A string describing the validation result.<para>描述验证结果的字符串。</para></returns>
        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Validation Result: {(IsValid ? "PASS" : "FAIL")}");
            sb.AppendLine($"Errors: {GetErrors().Count}, Warnings: {GetWarnings().Count}, Infos: {GetInfos().Count}");

            foreach (var error in Errors)
            {
                sb.AppendLine($"[{error.ErrorType}] {error.Path}: {error.Message}");
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// Represents a single validation error or warning.
    /// <para>表示单个验证错误或警告。</para>
    /// </summary>
    public class ValidationError
    {
        /// <summary>
        /// Gets the type of error (Error or Warning).
        /// <para>获取错误类型（错误或警告）。</para>
        /// </summary>
        public ValidationErrorType ErrorType { get; }

        /// <summary>
        /// Gets the category of the error.
        /// <para>获取错误的类别。</para>
        /// </summary>
        public string Category { get; }

        /// <summary>
        /// Gets the error message.
        /// <para>获取错误消息。</para>
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Gets the path to the node where the error occurred.
        /// <para>获取发生错误的节点路径。</para>
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ValidationError"/> class.
        /// <para>初始化<see cref="ValidationError"/> 类的新实例。</para>
        /// </summary>
        /// <param name="errorType">The type of error.<para>错误类型。</para></param>
        /// <param name="category">The category of the error.<para>错误类别。</para></param>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="path">The path to the node.<para>节点路径。</para></param>
        public ValidationError(ValidationErrorType errorType, string category, string message, string path)
        {
            ErrorType = errorType;
            Category = category;
            Message = message;
            Path = path;
        }

        /// <summary>
        /// Returns a string representation of the validation error.
        /// <para>返回验证错误的字符串表示形式。</para>
        /// </summary>
        /// <returns>A string describing the validation error.<para>描述验证错误的字符串。</para></returns>
        public override string ToString()
        {
            return $"[{ErrorType}] {Category}: {Message} ({Path})";
        }
    }

    /// <summary>
    /// Specifies the type of validation error.
    /// <para>指定验证错误的类型。</para>
    /// </summary>
    public enum ValidationErrorType
    {
        /// <summary>An informational message about the Device Tree.<para>关于设备树的信息性消息。</para></summary>
        Info,
        /// <summary>A warning that does not prevent the Device Tree from being valid.<para>不影响设备树有效性的警告。</para></summary>
        Warning,
        /// <summary>An error that prevents the Device Tree from being valid.<para>导致设备树无效的错误。</para></summary>
        Error
    }
}
