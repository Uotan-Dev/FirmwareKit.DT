using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Validation
{
    /// <summary>
    /// Manages custom validation rules that can be registered and executed during Device Tree validation.
    /// This class implements the singleton pattern to provide a global registry for custom rules.
    /// <para>管理可在设备树验证期间注册和执行的自定义验证规则。
    /// 此类实现单例模式，为自定义规则提供全局注册表。</para>
    /// </summary>
    /// <example>
    /// <code>
    /// // Register a custom rule using the IValidationRule interface
    /// var registry = ValidationRuleRegistry.Instance;
    /// registry.Register(new MyCustomRule());
    ///
    /// // Register a custom rule using a delegate
    /// registry.Register(
    ///     "CheckRootCompatible",
    ///     tree => tree.Root.HasProperty("compatible")
    ///         ? Enumerable.Empty&lt;ValidationError&gt;()
    ///         : new[] { new ValidationError(ValidationErrorType.Error, "Custom", "Missing compatible", "/") },
    ///     "Checks that the root node has a compatible property");
    ///
    /// // Unregister a rule
    /// registry.Unregister("CheckRootCompatible");
    /// </code>
    /// </example>
    public sealed class ValidationRuleRegistry
    {
        private static readonly Lazy<ValidationRuleRegistry> _instance =
            new Lazy<ValidationRuleRegistry>(() => new ValidationRuleRegistry());

        private readonly Dictionary<string, IValidationRule> _rules =
            new Dictionary<string, IValidationRule>(StringComparer.Ordinal);

        private readonly object _lock = new object();

        /// <summary>
        /// Gets the singleton instance of the <see cref="ValidationRuleRegistry"/>.
        /// <para>获取<see cref="ValidationRuleRegistry"/>的单例实例。</para>
        /// </summary>
        public static ValidationRuleRegistry Instance => _instance.Value;

        /// <summary>
        /// Gets the number of registered custom validation rules.
        /// <para>获取已注册的自定义验证规则数量。</para>
        /// </summary>
        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _rules.Count;
                }
            }
        }

        private ValidationRuleRegistry() { }

        /// <summary>
        /// Registers a custom validation rule.
        /// <para>注册自定义验证规则。</para>
        /// </summary>
        /// <param name="rule">The validation rule to register.<para>要注册的验证规则。</para></param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="rule"/> is null.<para>当<paramref name="rule"/>为null时抛出。</para></exception>
        /// <exception cref="ArgumentException">Thrown when a rule with the same name is already registered.<para>当同名规则已注册时抛出。</para></exception>
        public void Register(IValidationRule rule)
        {
            if (rule is null)
                throw new ArgumentNullException(nameof(rule));

            lock (_lock)
            {
                if (_rules.ContainsKey(rule.RuleName))
                    throw new ArgumentException(
                        $"A validation rule with name '{rule.RuleName}' is already registered.",
                        nameof(rule));

                _rules[rule.RuleName] = rule;
            }
        }

        /// <summary>
        /// Registers a custom validation rule using a delegate function for tree-level validation.
        /// <para>使用委托函数注册自定义验证规则，用于树级别验证。</para>
        /// </summary>
        /// <param name="name">The unique name of the rule.<para>规则的唯一名称。</para></param>
        /// <param name="validateFunc">The delegate that performs the validation on a Device Tree.<para>对设备树执行验证的委托。</para></param>
        /// <param name="description">An optional description of the rule.<para>规则的可选描述。</para></param>
        /// <param name="severity">The default severity level for errors produced by this rule. Defaults to <see cref="ValidationErrorType.Error"/>.<para>此规则产生的错误的默认严重级别。默认为<see cref="ValidationErrorType.Error"/>。</para></param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> or <paramref name="validateFunc"/> is null.<para>当<paramref name="name"/>或<paramref name="validateFunc"/>为null时抛出。</para></exception>
        /// <exception cref="ArgumentException">Thrown when a rule with the same name is already registered.<para>当同名规则已注册时抛出。</para></exception>
        public void Register(
            string name,
            Func<DeviceTree, IEnumerable<ValidationError>> validateFunc,
            string? description = null,
            ValidationErrorType severity = ValidationErrorType.Error)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentNullException(nameof(name));
            if (validateFunc is null)
                throw new ArgumentNullException(nameof(validateFunc));

            var rule = new DelegateValidationRule(name, validateFunc, description, severity);
            Register(rule);
        }

        /// <summary>
        /// Unregisters a custom validation rule by its name.
        /// <para>按名称注销自定义验证规则。</para>
        /// </summary>
        /// <param name="ruleName">The name of the rule to unregister.<para>要注销的规则名称。</para></param>
        /// <returns><c>true</c> if the rule was found and removed; <c>false</c> if the rule was not registered.<para>如果找到并移除了规则则为<c>true</c>；如果规则未注册则为<c>false</c>。</para></returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ruleName"/> is null.<para>当<paramref name="ruleName"/>为null时抛出。</para></exception>
        public bool Unregister(string ruleName)
        {
            if (ruleName is null)
                throw new ArgumentNullException(nameof(ruleName));

            lock (_lock)
            {
                return _rules.Remove(ruleName);
            }
        }

        /// <summary>
        /// Gets a registered validation rule by its name.
        /// <para>按名称获取已注册的验证规则。</para>
        /// </summary>
        /// <param name="ruleName">The name of the rule to retrieve.<para>要检索的规则名称。</para></param>
        /// <returns>The <see cref="IValidationRule"/> with the specified name, or <c>null</c> if not found.<para>具有指定名称的<see cref="IValidationRule"/>，如果未找到则为<c>null</c>。</para></returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ruleName"/> is null.<para>当<paramref name="ruleName"/>为null时抛出。</para></exception>
        public IValidationRule? GetRule(string ruleName)
        {
            if (ruleName is null)
                throw new ArgumentNullException(nameof(ruleName));

            lock (_lock)
            {
                _rules.TryGetValue(ruleName, out var rule);
                return rule;
            }
        }

        /// <summary>
        /// Gets all registered custom validation rules.
        /// <para>获取所有已注册的自定义验证规则。</para>
        /// </summary>
        /// <returns>A read-only list of all registered validation rules.<para>所有已注册验证规则的只读列表。</para></returns>
        public IReadOnlyList<IValidationRule> GetRules()
        {
            lock (_lock)
            {
                return _rules.Values.ToList().AsReadOnly();
            }
        }

        /// <summary>
        /// Removes all registered custom validation rules from the registry.
        /// <para>从注册表中移除所有已注册的自定义验证规则。</para>
        /// </summary>
        public void Clear()
        {
            lock (_lock)
            {
                _rules.Clear();
            }
        }

        /// <summary>
        /// Determines whether a validation rule with the specified name is registered.
        /// <para>确定是否注册了具有指定名称的验证规则。</para>
        /// </summary>
        /// <param name="ruleName">The name of the rule to check.<para>要检查的规则名称。</para></param>
        /// <returns><c>true</c> if a rule with the specified name is registered; otherwise, <c>false</c>.<para>如果注册了具有指定名称的规则则为<c>true</c>；否则为<c>false</c>。</para></returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ruleName"/> is null.<para>当<paramref name="ruleName"/>为null时抛出。</para></exception>
        public bool Contains(string ruleName)
        {
            if (ruleName is null)
                throw new ArgumentNullException(nameof(ruleName));

            lock (_lock)
            {
                return _rules.ContainsKey(ruleName);
            }
        }

        /// <summary>
        /// Runs all registered custom validation rules against the specified Device Tree.
        /// <para>对指定的设备树运行所有已注册的自定义验证规则。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to validate.<para>要验证的设备树。</para></param>
        /// <param name="options">Optional validation options.<para>可选的验证选项。</para></param>
        /// <returns>An enumerable of <see cref="ValidationError"/> objects from all custom rules.<para>来自所有自定义规则的<see cref="ValidationError"/>对象的可枚举集合。</para></returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="tree"/> is null.<para>当<paramref name="tree"/>为null时抛出。</para></exception>
        public IEnumerable<ValidationError> RunCustomRules(DeviceTree tree, ValidationOptions? options = null)
        {
            if (tree is null)
                throw new ArgumentNullException(nameof(tree));

            IReadOnlyList<IValidationRule> snapshot;
            lock (_lock)
            {
                snapshot = _rules.Values.ToList().AsReadOnly();
            }

            var errors = new List<ValidationError>();
            foreach (var rule in snapshot)
            {
                try
                {
                    var ruleErrors = rule.Validate(tree, options);
                    if (ruleErrors != null)
                    {
                        errors.AddRange(ruleErrors);
                    }
                }
                catch
                {
                    errors.Add(new ValidationError(
                        rule.DefaultSeverity,
                        "CustomRule",
                        $"Custom validation rule '{rule.RuleName}' threw an exception during execution",
                        "/"));
                }
            }

            return errors;
        }

        private sealed class DelegateValidationRule : IValidationRule
        {
            private readonly Func<DeviceTree, IEnumerable<ValidationError>> _validateFunc;

            public string RuleName { get; }
            public string Description { get; }
            public ValidationErrorType DefaultSeverity { get; }

            public DelegateValidationRule(
                string name,
                Func<DeviceTree, IEnumerable<ValidationError>> validateFunc,
                string? description,
                ValidationErrorType severity)
            {
                RuleName = name;
                _validateFunc = validateFunc;
                Description = description ?? $"Custom validation rule: {name}";
                DefaultSeverity = severity;
            }

            public IEnumerable<ValidationError> Validate(DeviceTree tree, ValidationOptions? options = null)
            {
                return _validateFunc(tree);
            }

            public IEnumerable<ValidationError> Validate(DeviceTreeNode node, DeviceTree tree, ValidationOptions? options = null)
            {
                return _validateFunc(tree);
            }
        }
    }
}
