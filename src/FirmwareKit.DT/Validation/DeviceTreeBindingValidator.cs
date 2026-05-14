using FirmwareKit.DT.Models;
using FirmwareKit.DT.Query;
using System.Text.RegularExpressions;

namespace FirmwareKit.DT.Validation
{
    /// <summary>
    /// Defines a binding rule that can be applied to Device Tree nodes for validation.
    /// <para>定义可应用于设备树节点进行验证的绑定规则。</para>
    /// </summary>
    public interface IBindingRule
    {
        /// <summary>
        /// Gets the unique identifier for this rule.
        /// <para>获取此规则的唯一标识符。</para>
        /// </summary>
        string RuleId { get; }

        /// <summary>
        /// Gets a human-readable description of this rule.
        /// <para>获取此规则的可读描述。</para>
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Determines whether this rule applies to the specified node.
        /// <para>确定此规则是否适用于指定的节点。</para>
        /// </summary>
        /// <param name="node">The node to check.<para>要检查的节点。</para></param>
        /// <returns>true if the rule applies; otherwise, false.<para>如果规则适用则为true；否则为false。</para></returns>
        bool AppliesTo(DeviceTreeNode node);

        /// <summary>
        /// Validates the specified node against this rule.
        /// <para>根据此规则验证指定的节点。</para>
        /// </summary>
        /// <param name="node">The node to validate.<para>要验证的节点。</para></param>
        /// <param name="tree">The device tree containing the node.<para>包含该节点的设备树。</para></param>
        /// <returns>A list of validation errors found.<para>发现的验证错误列表。</para></returns>
        List<ValidationError> Validate(DeviceTreeNode node, DeviceTree tree);
    }

    /// <summary>
    /// Abstract base class for binding rules providing common matching logic.
    /// <para>绑定规则的抽象基类，提供通用的匹配逻辑。</para>
    /// </summary>
    public abstract class BindingRule : IBindingRule
    {
        /// <summary>
        /// Gets the unique identifier for this rule.
        /// <para>获取此规则的唯一标识符。</para>
        /// </summary>
        public string RuleId { get; }

        /// <summary>
        /// Gets a human-readable description of this rule.
        /// <para>获取此规则的可读描述。</para>
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Gets the compatible strings that this rule matches against.
        /// <para>获取此规则匹配的兼容字符串。</para>
        /// </summary>
        protected List<string> CompatibleMatches { get; } = new();

        /// <summary>
        /// Gets the node name patterns that this rule matches against.
        /// <para>获取此规则匹配的节点名称模式。</para>
        /// </summary>
        protected List<Regex> NodeNamePatterns { get; } = new();

        /// <summary>
        /// Gets the node path patterns that this rule matches against.
        /// <para>获取此规则匹配的节点路径模式。</para>
        /// </summary>
        protected List<Regex> NodePathPatterns { get; } = new();

        /// <summary>
        /// Gets the property names that must exist on a node for this rule to apply.
        /// <para>获取此规则应用所需的属性名称。</para>
        /// </summary>
        protected List<string> PropertyExistsFilters { get; } = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="BindingRule"/> class.
        /// <para>初始化<see cref="BindingRule"/>类的新实例。</para>
        /// </summary>
        /// <param name="ruleId">The unique rule identifier.<para>唯一的规则标识符。</para></param>
        /// <param name="description">The rule description.<para>规则描述。</para></param>
        protected BindingRule(string ruleId, string description)
        {
            RuleId = ruleId ?? throw new ArgumentNullException(nameof(ruleId));
            Description = description ?? throw new ArgumentNullException(nameof(description));
        }

        /// <summary>
        /// Determines whether this rule applies to the specified node.
        /// <para>确定此规则是否适用于指定的节点。</para>
        /// </summary>
        /// <param name="node">The node to check.<para>要检查的节点。</para></param>
        /// <returns>true if the rule applies; otherwise, false.</returns>
        public virtual bool AppliesTo(DeviceTreeNode node)
        {
            if (CompatibleMatches.Count > 0)
            {
                var compatProp = node.Property("compatible");
                if (compatProp != null)
                {
                    if (compatProp.AsStringList().Any(c => CompatibleMatches.Contains(c)))
                        return true;
                }
            }

            if (NodeNamePatterns.Count > 0)
            {
                if (NodeNamePatterns.Any(p => p.IsMatch(node.FullName)))
                    return true;
            }

            if (NodePathPatterns.Count > 0)
            {
                if (NodePathPatterns.Any(p => p.IsMatch(node.Path)))
                    return true;
            }

            if (PropertyExistsFilters.Count > 0)
            {
                if (PropertyExistsFilters.Any(p => node.Property(p) != null))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Validates the specified node against this rule.
        /// <para>根据此规则验证指定的节点。</para>
        /// </summary>
        /// <param name="node">The node to validate.<para>要验证的节点。</para></param>
        /// <param name="tree">The device tree containing the node.<para>包含该节点的设备树。</para></param>
        /// <returns>A list of validation errors found.</returns>
        public abstract List<ValidationError> Validate(DeviceTreeNode node, DeviceTree tree);
    }

    /// <summary>
    /// A binding rule that validates required and optional properties on a node.
    /// <para>验证节点上必需和可选属性的绑定规则。</para>
    /// </summary>
    public class PropertyBindingRule : BindingRule
    {
        private readonly List<PropertyRequirement> _requiredProperties = new();
        private readonly List<PropertyRequirement> _optionalProperties = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyBindingRule"/> class.
        /// <para>初始化<see cref="PropertyBindingRule"/>类的新实例。</para>
        /// </summary>
        /// <param name="ruleId">The unique rule identifier.<para>唯一的规则标识符。</para></param>
        /// <param name="description">The rule description.<para>规则描述。</para></param>
        public PropertyBindingRule(string ruleId, string description)
            : base(ruleId, description)
        {
        }

        /// <summary>
        /// Adds a compatible string that this rule matches against.
        /// <para>添加此规则匹配的兼容字符串。</para>
        /// </summary>
        /// <param name="compatible">The compatible string.<para>兼容字符串。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public PropertyBindingRule WithCompatible(string compatible)
        {
            CompatibleMatches.Add(compatible);
            return this;
        }

        /// <summary>
        /// Adds a node name regex pattern that this rule matches against.
        /// <para>添加此规则匹配的节点名称正则表达式模式。</para>
        /// </summary>
        /// <param name="pattern">The regex pattern.<para>正则表达式模式。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public PropertyBindingRule WithNodeNamePattern(string pattern)
        {
            NodeNamePatterns.Add(new Regex(pattern, RegexOptions.Compiled));
            return this;
        }

        /// <summary>
        /// Adds a node path regex pattern that this rule matches against.
        /// <para>添加此规则匹配的节点路径正则表达式模式。</para>
        /// </summary>
        /// <param name="pattern">The regex pattern.<para>正则表达式模式。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public PropertyBindingRule WithNodePathPattern(string pattern)
        {
            NodePathPatterns.Add(new Regex(pattern, RegexOptions.Compiled));
            return this;
        }

        /// <summary>
        /// Adds a property existence filter to this rule. The rule applies to nodes that have the specified property.
        /// <para>向此规则添加属性存在性过滤器。该规则适用于具有指定属性的节点。</para>
        /// </summary>
        /// <param name="propertyName">The property name that must exist on the node.<para>节点上必须存在的属性名称。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public PropertyBindingRule WithPropertyExists(string propertyName)
        {
            PropertyExistsFilters.Add(propertyName);
            return this;
        }

        /// <summary>
        /// Adds a required property to this rule.
        /// <para>向此规则添加必需属性。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="expectedType">The expected value type.<para>期望的值类型。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public PropertyBindingRule RequireProperty(string name, PropertyValueType expectedType = PropertyValueType.Any)
        {
            _requiredProperties.Add(new PropertyRequirement(name, expectedType, true));
            return this;
        }

        /// <summary>
        /// Adds an optional property to this rule.
        /// <para>向此规则添加可选属性。</para>
        /// </summary>
        /// <param name="name">The property name.<para>属性名称。</para></param>
        /// <param name="expectedType">The expected value type.<para>期望的值类型。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public PropertyBindingRule OptionalProperty(string name, PropertyValueType expectedType = PropertyValueType.Any)
        {
            _optionalProperties.Add(new PropertyRequirement(name, expectedType, false));
            return this;
        }

        /// <inheritdoc/>
        public override List<ValidationError> Validate(DeviceTreeNode node, DeviceTree tree)
        {
            var errors = new List<ValidationError>();

            foreach (var req in _requiredProperties)
            {
                var prop = node.Property(req.Name);
                if (prop == null)
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "BindingRule",
                        $"Required property '{req.Name}' is missing",
                        node.FullName));
                    continue;
                }

                ValidatePropertyType(prop, req, node, errors);
            }

            foreach (var req in _optionalProperties)
            {
                var prop = node.Property(req.Name);
                if (prop != null)
                {
                    ValidatePropertyType(prop, req, node, errors);
                }
            }

            return errors;
        }

        private void ValidatePropertyType(DeviceTreeProperty prop, PropertyRequirement req, DeviceTreeNode node, List<ValidationError> errors)
        {
            if (req.ExpectedType == PropertyValueType.Any)
                return;

            bool valid = req.ExpectedType switch
            {
                PropertyValueType.String => IsStringProperty(prop),
                PropertyValueType.UInt32 => prop.Value.Length == 4,
                PropertyValueType.UInt64 => prop.Value.Length == 8,
                PropertyValueType.Boolean => prop.IsEmpty,
                PropertyValueType.Phandle => prop.Value.Length == 4,
                PropertyValueType.StringList => IsStringListProperty(prop),
                _ => true
            };

            if (!valid)
            {
                errors.Add(new ValidationError(
                    ValidationErrorType.Warning,
                    "BindingRule",
                    $"Property '{req.Name}' has unexpected type. Expected {req.ExpectedType}",
                    $"{node.FullName}/{req.Name}"));
            }
        }

        private static bool IsStringProperty(DeviceTreeProperty prop)
        {
            if (prop.Value.Length == 0)
                return false;
            if (prop.Value[prop.Value.Length - 1] != 0)
                return false;
            for (int i = 0; i < prop.Value.Length - 1; i++)
            {
                if (prop.Value[i] == 0)
                    return false;
            }
            return true;
        }

        private static bool IsStringListProperty(DeviceTreeProperty prop)
        {
            if (prop.Value.Length == 0)
                return false;
            return prop.Value[prop.Value.Length - 1] == 0;
        }

        private sealed class PropertyRequirement
        {
            public string Name { get; }
            public PropertyValueType ExpectedType { get; }
            public bool IsRequired { get; }

            public PropertyRequirement(string name, PropertyValueType expectedType, bool isRequired)
            {
                Name = name;
                ExpectedType = expectedType;
                IsRequired = isRequired;
            }
        }
    }

    /// <summary>
    /// A binding rule that validates required child nodes on a node.
    /// <para>验证节点上必需子节点的绑定规则。</para>
    /// </summary>
    public class ChildNodeBindingRule : BindingRule
    {
        private readonly List<string> _requiredChildPatterns = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="ChildNodeBindingRule"/> class.
        /// <para>初始化<see cref="ChildNodeBindingRule"/>类的新实例。</para>
        /// </summary>
        /// <param name="ruleId">The unique rule identifier.<para>唯一的规则标识符。</para></param>
        /// <param name="description">The rule description.<para>规则描述。</para></param>
        public ChildNodeBindingRule(string ruleId, string description)
            : base(ruleId, description)
        {
        }

        /// <summary>
        /// Adds a compatible string that this rule matches against.
        /// <para>添加此规则匹配的兼容字符串。</para>
        /// </summary>
        /// <param name="compatible">The compatible string.<para>兼容字符串。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public ChildNodeBindingRule WithCompatible(string compatible)
        {
            CompatibleMatches.Add(compatible);
            return this;
        }

        /// <summary>
        /// Adds a node name regex pattern that this rule matches against.
        /// <para>添加此规则匹配的节点名称正则表达式模式。</para>
        /// </summary>
        /// <param name="pattern">The regex pattern.<para>正则表达式模式。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public ChildNodeBindingRule WithNodeNamePattern(string pattern)
        {
            NodeNamePatterns.Add(new Regex(pattern, RegexOptions.Compiled));
            return this;
        }

        /// <summary>
        /// Adds a property existence filter to this rule. The rule applies to child nodes that have the specified property.
        /// <para>向此规则添加属性存在性过滤器。该规则适用于具有指定属性的子节点。</para>
        /// </summary>
        /// <param name="propertyName">The property name that must exist on the child node.<para>子节点上必须存在的属性名称。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public ChildNodeBindingRule WithPropertyExists(string propertyName)
        {
            PropertyExistsFilters.Add(propertyName);
            return this;
        }

        /// <summary>
        /// Requires a child node matching the specified name pattern.
        /// <para>要求具有匹配指定名称模式的子节点。</para>
        /// </summary>
        /// <param name="childNamePattern">The child node name pattern (supports * wildcard).<para>子节点名称模式（支持*通配符）。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public ChildNodeBindingRule RequireChild(string childNamePattern)
        {
            _requiredChildPatterns.Add(childNamePattern);
            return this;
        }

        /// <inheritdoc/>
        public override List<ValidationError> Validate(DeviceTreeNode node, DeviceTree tree)
        {
            var errors = new List<ValidationError>();

            foreach (var pattern in _requiredChildPatterns)
            {
                var regex = new Regex("^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$", RegexOptions.Compiled);
                if (!node.Children.Any(c => regex.IsMatch(c.FullName)))
                {
                    errors.Add(new ValidationError(
                        ValidationErrorType.Error,
                        "BindingRule",
                        $"Required child node matching '{pattern}' is missing",
                        node.FullName));
                }
            }

            return errors;
        }
    }

    /// <summary>
    /// Specifies the expected value type for a property in a binding rule.
    /// <para>指定绑定规则中属性的期望值类型。</para>
    /// </summary>
    public enum PropertyValueType
    {
        /// <summary>Any value type is acceptable.<para>任意类型。</para></summary>
        Any,
        /// <summary>A null-terminated string.<para>字符串类型。</para></summary>
        String,
        /// <summary>A 32-bit unsigned integer (4 bytes).<para>32位无符号整数类型。</para></summary>
        UInt32,
        /// <summary>A 64-bit unsigned integer (8 bytes).<para>64位无符号整数类型。</para></summary>
        UInt64,
        /// <summary>A boolean (empty property).<para>布尔类型。</para></summary>
        Boolean,
        /// <summary>A phandle reference (4 bytes).<para>phandle引用类型。</para></summary>
        Phandle,
        /// <summary>A null-separated list of strings.<para>字符串列表类型。</para></summary>
        StringList
    }

    /// <summary>
    /// A collection of binding rules that can be applied together.
    /// <para>可一起应用的绑定规则集合。</para>
    /// </summary>
    public class BindingRuleSet
    {
        private readonly List<IBindingRule> _rules = new();

        /// <summary>
        /// Gets the name of this rule set.
        /// <para>获取此规则集的名称。</para>
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the description of this rule set.
        /// <para>获取此规则集的描述。</para>
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Gets the read-only list of rules in this set.
        /// <para>获取此规则集中的只读规则列表。</para>
        /// </summary>
        public IReadOnlyList<IBindingRule> Rules => _rules.AsReadOnly();

        /// <summary>
        /// Initializes a new instance of the <see cref="BindingRuleSet"/> class.
        /// <para>初始化<see cref="BindingRuleSet"/>类的新实例。</para>
        /// </summary>
        /// <param name="name">The name of the rule set.<para>规则集的名称。</para></param>
        /// <param name="description">The description of the rule set.<para>规则集的描述。</para></param>
        public BindingRuleSet(string name, string description)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Description = description ?? throw new ArgumentNullException(nameof(description));
        }

        /// <summary>
        /// Adds a rule to this set.
        /// <para>向此集合添加规则。</para>
        /// </summary>
        /// <param name="rule">The rule to add.<para>要添加的规则。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public BindingRuleSet AddRule(IBindingRule rule)
        {
            if (rule == null)
                throw new ArgumentNullException(nameof(rule));
            _rules.Add(rule);
            return this;
        }

        /// <summary>
        /// Adds multiple rules to this set.
        /// <para>向此集合添加多个规则。</para>
        /// </summary>
        /// <param name="rules">The rules to add.<para>要添加的规则。</para></param>
        /// <returns>This instance for fluent chaining.</returns>
        public BindingRuleSet AddRules(params IBindingRule[] rules)
        {
            foreach (var rule in rules)
            {
                if (rule != null)
                    _rules.Add(rule);
            }
            return this;
        }
    }

    /// <summary>
    /// Provides binding-based validation for Device Trees using configurable rule sets.
    /// <para>使用可配置的规则集为设备树提供基于绑定的验证。</para>
    /// </summary>
    public static class DeviceTreeBindingValidator
    {
        /// <summary>
        /// Validates a Device Tree against the specified binding rule sets.
        /// <para>根据指定的绑定规则集验证设备树。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to validate.<para>要验证的设备树。</para></param>
        /// <param name="ruleSets">The binding rule sets to apply.<para>要应用的绑定规则集。</para></param>
        /// <returns>A <see cref="ValidationResult"/> containing any errors or warnings.<para>包含任何错误或警告的<see cref="ValidationResult"/>。</para></returns>
        public static ValidationResult Validate(DeviceTree tree, params BindingRuleSet[] ruleSets)
        {
            if (tree == null)
                throw new ArgumentNullException(nameof(tree));

            var errors = new List<ValidationError>();

            if (ruleSets == null || ruleSets.Length == 0)
                return new ValidationResult(errors);

            var allNodes = tree.Root.SelfAndDescendants().ToList();

            foreach (var ruleSet in ruleSets)
            {
                foreach (var rule in ruleSet.Rules)
                {
                    foreach (var node in allNodes)
                    {
                        if (rule.AppliesTo(node))
                        {
                            var ruleErrors = rule.Validate(node, tree);
                            errors.AddRange(ruleErrors);
                        }
                    }
                }
            }

            return new ValidationResult(errors);
        }

        /// <summary>
        /// Creates a standard set of binding rules for common device types.
        /// <para>为常见设备类型创建一组标准绑定规则。</para>
        /// </summary>
        /// <returns>A <see cref="BindingRuleSet"/> with standard rules.<para>包含标准规则的<see cref="BindingRuleSet"/>。</para></returns>
        public static BindingRuleSet CreateStandardRuleSet()
        {
            var ruleSet = new BindingRuleSet(
                "StandardDeviceTreeBindings",
                "Standard binding rules for common Device Tree node types");

            ruleSet.AddRule(new PropertyBindingRule("cpu-node", "CPU node requirements")
                .WithNodeNamePattern("cpu@.*")
                .RequireProperty("device_type", PropertyValueType.String)
                .RequireProperty("reg", PropertyValueType.UInt32)
                .OptionalProperty("clocks")
                .OptionalProperty("clock-names"));

            ruleSet.AddRule(new PropertyBindingRule("memory-node", "Memory node requirements")
                .WithNodeNamePattern("memory(@.*)?")
                .RequireProperty("device_type", PropertyValueType.String)
                .RequireProperty("reg"));

            ruleSet.AddRule(new PropertyBindingRule("interrupt-controller", "Interrupt controller requirements")
                .WithPropertyExists("interrupt-controller")
                .RequireProperty("interrupt-controller", PropertyValueType.Boolean)
                .RequireProperty("#interrupt-cells", PropertyValueType.UInt32));

            ruleSet.AddRule(new PropertyBindingRule("gpio-controller", "GPIO controller requirements")
                .WithPropertyExists("gpio-controller")
                .RequireProperty("gpio-controller", PropertyValueType.Boolean)
                .RequireProperty("#gpio-cells", PropertyValueType.UInt32));

            ruleSet.AddRule(new PropertyBindingRule("serial-device", "Serial device requirements")
                .WithCompatible("ns16550")
                .WithCompatible("ns16550a")
                .WithCompatible("snps,dw-apb-uart")
                .RequireProperty("reg")
                .RequireProperty("interrupts")
                .OptionalProperty("clocks")
                .OptionalProperty("clock-names"));

            ruleSet.AddRule(new PropertyBindingRule("ethernet-device", "Ethernet device requirements")
                .WithCompatible("snps,dwmac")
                .RequireProperty("reg")
                .RequireProperty("interrupts")
                .OptionalProperty("phy-mode")
                .OptionalProperty("mac-address"));

            ruleSet.AddRule(new PropertyBindingRule("i2c-controller", "I2C controller requirements")
                .WithCompatible("snps,designware-i2c")
                .RequireProperty("reg")
                .RequireProperty("interrupts")
                .RequireProperty("#address-cells", PropertyValueType.UInt32)
                .RequireProperty("#size-cells", PropertyValueType.UInt32));

            ruleSet.AddRule(new PropertyBindingRule("spi-controller", "SPI controller requirements")
                .WithCompatible("snps,dw-apb-ssi")
                .RequireProperty("reg")
                .RequireProperty("interrupts")
                .RequireProperty("#address-cells", PropertyValueType.UInt32)
                .RequireProperty("#size-cells", PropertyValueType.UInt32));

            ruleSet.AddRule(new PropertyBindingRule("chosen-node", "Chosen node requirements")
                .WithNodePathPattern("^/chosen$")
                .OptionalProperty("stdout-path")
                .OptionalProperty("bootargs"));

            ruleSet.AddRule(new PropertyBindingRule("cpus-container", "CPUs container requirements")
                .WithNodePathPattern("^/cpus$")
                .RequireProperty("#address-cells", PropertyValueType.UInt32)
                .RequireProperty("#size-cells", PropertyValueType.UInt32));

            return ruleSet;
        }
    }

}
