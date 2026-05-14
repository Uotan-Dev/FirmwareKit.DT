namespace FirmwareKit.DT.Tests.Validation
{
    public class CustomValidationRuleTests
    {
        private sealed class TestValidationRule : IValidationRule
        {
            private readonly Func<DeviceTree, IEnumerable<ValidationError>> _validateTree;
            private readonly Func<DeviceTreeNode, DeviceTree, IEnumerable<ValidationError>> _validateNode;

            public string RuleName { get; }
            public string Description { get; }
            public ValidationErrorType DefaultSeverity { get; }

            public TestValidationRule(
                string ruleName,
                Func<DeviceTree, IEnumerable<ValidationError>> validateTree,
                string? description = null,
                ValidationErrorType severity = ValidationErrorType.Warning)
            {
                RuleName = ruleName;
                _validateTree = validateTree;
                _validateNode = (_, _) => Enumerable.Empty<ValidationError>();
                Description = description ?? $"Test rule: {ruleName}";
                DefaultSeverity = severity;
            }

            public IEnumerable<ValidationError> Validate(DeviceTree tree, ValidationOptions? options = null)
            {
                return _validateTree(tree);
            }

            public IEnumerable<ValidationError> Validate(DeviceTreeNode node, DeviceTree tree, ValidationOptions? options = null)
            {
                return _validateNode(node, tree);
            }
        }

        private sealed class ThrowingValidationRule : IValidationRule
        {
            public string RuleName => "ThrowingRule";
            public string Description => "A rule that always throws";
            public ValidationErrorType DefaultSeverity => ValidationErrorType.Error;

            public IEnumerable<ValidationError> Validate(DeviceTree tree, ValidationOptions? options = null)
            {
                throw new InvalidOperationException("Intentional test exception");
            }

            public IEnumerable<ValidationError> Validate(DeviceTreeNode node, DeviceTree tree, ValidationOptions? options = null)
            {
                throw new InvalidOperationException("Intentional test exception");
            }
        }

        private static DeviceTree BuildValidTree()
        {
            var root = new DeviceTreeNode("");
            root.AddProperty(new DeviceTreeProperty("compatible", "test,vendor\0"u8.ToArray()));
            root.AddProperty(new DeviceTreeProperty("#address-cells", new byte[] { 0, 0, 0, 2 }));
            root.AddProperty(new DeviceTreeProperty("#size-cells", new byte[] { 0, 0, 0, 1 }));
            return new DeviceTree(root);
        }

        [Fact]
        public void IValidationRule_Implementation_ShouldWork()
        {
            IValidationRule rule = new TestValidationRule(
                "TestRule",
                _ => Enumerable.Empty<ValidationError>(),
                "Test description",
                ValidationErrorType.Warning);

            Assert.Equal("TestRule", rule.RuleName);
            Assert.Equal("Test description", rule.Description);
            Assert.Equal(ValidationErrorType.Warning, rule.DefaultSeverity);
        }

        [Fact]
        public void IValidationRule_ValidateTree_ShouldReturnErrors()
        {
            var expectedErrors = new[]
            {
                new ValidationError(ValidationErrorType.Warning, "Test", "Test error", "/")
            };

            IValidationRule rule = new TestValidationRule(
                "TestRule",
                _ => expectedErrors);

            var tree = BuildValidTree();
            var errors = rule.Validate(tree).ToList();

            Assert.Single(errors);
            Assert.Equal("Test error", errors[0].Message);
        }

        [Fact]
        public void IValidationRule_ValidateNode_ShouldReturnErrors()
        {
            IValidationRule rule = new TestValidationRule(
                "TestRule",
                _ => Enumerable.Empty<ValidationError>());

            var tree = BuildValidTree();
            var errors = rule.Validate(tree.Root, tree).ToList();

            Assert.Empty(errors);
        }

        [Fact]
        public void ValidationRuleRegistry_RegisterIValidationRule_ShouldSucceed()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                var rule = new TestValidationRule("RegisterTestRule", _ => Enumerable.Empty<ValidationError>());
                registry.Register(rule);

                Assert.Equal(1, registry.Count);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_RegisterDelegate_ShouldSucceed()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register(
                    "DelegateRule",
                    _ => Enumerable.Empty<ValidationError>(),
                    "A delegate-based rule");

                Assert.Equal(1, registry.Count);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_RegisterDuplicateName_ShouldThrowArgumentException()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register("DuplicateRule", _ => Enumerable.Empty<ValidationError>());
                Assert.Throws<ArgumentException>(() => registry.Register("DuplicateRule", _ => Enumerable.Empty<ValidationError>()));
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_Unregister_ShouldRemoveRule()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register("UnregisterTestRule", _ => Enumerable.Empty<ValidationError>());
                Assert.True(registry.Contains("UnregisterTestRule"));

                var removed = registry.Unregister("UnregisterTestRule");

                Assert.True(removed);
                Assert.Equal(0, registry.Count);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_UnregisterNonExistent_ShouldReturnFalse()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                var removed = registry.Unregister("NonExistentRule");
                Assert.False(removed);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_GetRule_ShouldReturnRegisteredRule()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register("GetRuleTest", _ => Enumerable.Empty<ValidationError>());
                var rule = registry.GetRule("GetRuleTest");

                Assert.NotNull(rule);
                Assert.Equal("GetRuleTest", rule.RuleName);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_GetRuleNonExistent_ShouldReturnNull()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                var rule = registry.GetRule("NonExistent");
                Assert.Null(rule);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_Contains_ShouldReturnCorrectResult()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register("ContainsTestRule", _ => Enumerable.Empty<ValidationError>());

                Assert.True(registry.Contains("ContainsTestRule"));
                Assert.False(registry.Contains("NonExistentRule"));
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_Clear_ShouldRemoveAllRules()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register("Rule1", _ => Enumerable.Empty<ValidationError>());
                registry.Register("Rule2", _ => Enumerable.Empty<ValidationError>());
                Assert.Equal(2, registry.Count);

                registry.Clear();

                Assert.Equal(0, registry.Count);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_RunCustomRules_ShouldReturnErrors()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register(
                    "AlwaysFailRule",
                    _ => new[] { new ValidationError(ValidationErrorType.Error, "Custom", "Always fails", "/") });

                var tree = BuildValidTree();
                var errors = registry.RunCustomRules(tree).ToList();

                Assert.Single(errors);
                Assert.Equal("Always fails", errors[0].Message);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_RunCustomRules_WithNoRules_ShouldReturnEmpty()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                var tree = BuildValidTree();
                var errors = registry.RunCustomRules(tree).ToList();

                Assert.Empty(errors);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_RunCustomRules_NullTree_ShouldThrowArgumentNullException()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                Assert.Throws<ArgumentNullException>(() => registry.RunCustomRules(null!));
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_RunCustomRules_ThrowingRule_ShouldReportError()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register(new ThrowingValidationRule());

                var tree = BuildValidTree();
                var errors = registry.RunCustomRules(tree).ToList();

                Assert.Single(errors);
                Assert.Equal("CustomRule", errors[0].Category);
                Assert.Contains("ThrowingRule", errors[0].Message);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_CustomRulesIntegratedInValidate()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register(
                    "IntegrationTestRule",
                    _ => new[] { new ValidationError(ValidationErrorType.Error, "CustomIntegration", "Custom rule triggered during validation", "/") });

                var tree = BuildValidTree();
                var result = DeviceTreeValidator.Validate(tree);

                var customErrors = result.Errors.Where(e => e.Category == "CustomIntegration").ToList();
                Assert.Single(customErrors);
                Assert.Equal("Custom rule triggered during validation", customErrors[0].Message);
            }
            finally
            {
                registry.Clear();
            }
        }

        [Fact]
        public void ValidationRuleRegistry_RegisterNullRule_ShouldThrowArgumentNullException()
        {
            var registry = ValidationRuleRegistry.Instance;
            Assert.Throws<ArgumentNullException>(() => registry.Register((IValidationRule)null!));
        }

        [Fact]
        public void ValidationRuleRegistry_RegisterNullName_ShouldThrowArgumentNullException()
        {
            var registry = ValidationRuleRegistry.Instance;
            Assert.Throws<ArgumentNullException>(() => registry.Register(null!, _ => Enumerable.Empty<ValidationError>()));
        }

        [Fact]
        public void ValidationRuleRegistry_RegisterNullDelegate_ShouldThrowArgumentNullException()
        {
            var registry = ValidationRuleRegistry.Instance;
            Assert.Throws<ArgumentNullException>(() => registry.Register("RuleName", (Func<DeviceTree, IEnumerable<ValidationError>>)null!));
        }

        [Fact]
        public void ValidationRuleRegistry_UnregisterNullName_ShouldThrowArgumentNullException()
        {
            var registry = ValidationRuleRegistry.Instance;
            Assert.Throws<ArgumentNullException>(() => registry.Unregister(null!));
        }

        [Fact]
        public void ValidationRuleRegistry_GetRuleNullName_ShouldThrowArgumentNullException()
        {
            var registry = ValidationRuleRegistry.Instance;
            Assert.Throws<ArgumentNullException>(() => registry.GetRule(null!));
        }

        [Fact]
        public void ValidationRuleRegistry_ContainsNullName_ShouldThrowArgumentNullException()
        {
            var registry = ValidationRuleRegistry.Instance;
            Assert.Throws<ArgumentNullException>(() => registry.Contains(null!));
        }

        [Fact]
        public void ValidationRuleRegistry_RunCustomRules_MultipleRules_ShouldAggregateErrors()
        {
            var registry = ValidationRuleRegistry.Instance;
            registry.Clear();

            try
            {
                registry.Register(
                    "Rule1",
                    _ => new[] { new ValidationError(ValidationErrorType.Error, "C1", "Error 1", "/") });

                registry.Register(
                    "Rule2",
                    _ => new[] { new ValidationError(ValidationErrorType.Warning, "C2", "Warning 2", "/") });

                var tree = BuildValidTree();
                var errors = registry.RunCustomRules(tree).ToList();

                Assert.Equal(2, errors.Count);
            }
            finally
            {
                registry.Clear();
            }
        }
    }
}
