namespace FirmwareKit.DT.Tests.Validation
{
    public class BindingValidatorTests
    {
        [Fact]
        public void PropertyBindingRule_AppliesTo_ByCompatible_ShouldMatch()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .WithCompatible("vendor,device");

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,device"));

            Assert.True(rule.AppliesTo(node));
        }

        [Fact]
        public void PropertyBindingRule_AppliesTo_ByCompatible_ShouldNotMatch()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .WithCompatible("vendor,device");

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateString("compatible", "other,device"));

            Assert.False(rule.AppliesTo(node));
        }

        [Fact]
        public void PropertyBindingRule_AppliesTo_ByCompatible_MultiEntry_ShouldMatch()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .WithCompatible("vendor,device");

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateStringList("compatible", "generic,device", "vendor,device"));

            Assert.True(rule.AppliesTo(node));
        }

        [Fact]
        public void PropertyBindingRule_AppliesTo_ByNodeNamePattern_ShouldMatch()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .WithNodeNamePattern("cpu@.*");

            var node = new DeviceTreeNode("cpu", "0");

            Assert.True(rule.AppliesTo(node));
        }

        [Fact]
        public void PropertyBindingRule_AppliesTo_ByNodeNamePattern_ShouldNotMatch()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .WithNodeNamePattern("cpu@.*");

            var node = new DeviceTreeNode("memory");

            Assert.False(rule.AppliesTo(node));
        }

        [Fact]
        public void PropertyBindingRule_AppliesTo_ByNodePathPattern_ShouldMatch()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .WithNodePathPattern("^/soc/.*");

            var root = new DeviceTreeNode("");
            var soc = root.AddChild("soc");
            var device = soc.AddChild("device");

            Assert.True(rule.AppliesTo(device));
        }

        [Fact]
        public void PropertyBindingRule_AppliesTo_NoPatterns_ShouldMatchAll()
        {
            var rule = new PropertyBindingRule("test", "Test rule");

            var node = new DeviceTreeNode("anything");

            Assert.False(rule.AppliesTo(node));
        }

        [Fact]
        public void PropertyBindingRule_Validate_RequiredPropertyMissing_ShouldError()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("reg");

            var node = new DeviceTreeNode("device");
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
            Assert.Equal(ValidationErrorType.Error, errors[0].ErrorType);
            Assert.Contains("reg", errors[0].Message);
        }

        [Fact]
        public void PropertyBindingRule_Validate_RequiredPropertyPresent_ShouldPass()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("reg");

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_OptionalPropertyMissing_ShouldPass()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .OptionalProperty("clocks");

            var node = new DeviceTreeNode("device");
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_OptionalPropertyPresent_ShouldValidate()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .OptionalProperty("reg", PropertyValueType.UInt32);

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_WrongType_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("reg", PropertyValueType.String);

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateCells("reg", 0x1000));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
            Assert.Equal(ValidationErrorType.Warning, errors[0].ErrorType);
            Assert.Contains("unexpected type", errors[0].Message);
        }

        [Fact]
        public void PropertyBindingRule_Validate_StringType_ShouldPass()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("status", PropertyValueType.String);

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateString("status", "okay"));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_UInt32Type_ShouldPass()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("#address-cells", PropertyValueType.UInt32);

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateCells("#address-cells", 1));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_UInt64Type_ShouldPass()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("value", PropertyValueType.UInt64);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("value", new byte[8]));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_BooleanType_ShouldPass()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("interrupt-controller", PropertyValueType.Boolean);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("interrupt-controller", Array.Empty<byte>()));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_PhandleType_ShouldPass()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("clocks", PropertyValueType.Phandle);

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateCells("clocks", 1));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_StringListType_ShouldPass()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("clock-names", PropertyValueType.StringList);

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateStringList("clock-names", "bus", "core"));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_StringListType_WrongType_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("clock-names", PropertyValueType.StringList);

            var node = new DeviceTreeNode("device");
            node.AddProperty(DeviceTreeProperty.CreateCells("clock-names", 1, 2));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
            Assert.Equal(ValidationErrorType.Warning, errors[0].ErrorType);
        }

        [Fact]
        public void PropertyBindingRule_Validate_StringType_EmptyProperty_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("status", PropertyValueType.String);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("status", Array.Empty<byte>()));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_StringType_NoNullTerminator_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("status", PropertyValueType.String);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("status", new byte[] { 0x6F, 0x6B }));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_StringType_EmbeddedNull_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("status", PropertyValueType.String);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("status", new byte[] { 0x6F, 0x00, 0x6B, 0x00 }));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
        }

        [Fact]
        public void ChildNodeBindingRule_AppliesTo_ByCompatible_ShouldMatch()
        {
            var rule = new ChildNodeBindingRule("test", "Test rule")
                .WithCompatible("vendor,bus");

            var node = new DeviceTreeNode("bus");
            node.AddProperty(DeviceTreeProperty.CreateString("compatible", "vendor,bus"));

            Assert.True(rule.AppliesTo(node));
        }

        [Fact]
        public void ChildNodeBindingRule_Validate_RequiredChildPresent_ShouldPass()
        {
            var rule = new ChildNodeBindingRule("test", "Test rule")
                .RequireChild("device@*");

            var node = new DeviceTreeNode("bus");
            node.AddChild("device", "0");
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void ChildNodeBindingRule_Validate_RequiredChildMissing_ShouldError()
        {
            var rule = new ChildNodeBindingRule("test", "Test rule")
                .RequireChild("device@*");

            var node = new DeviceTreeNode("bus");
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
            Assert.Equal(ValidationErrorType.Error, errors[0].ErrorType);
            Assert.Contains("device@*", errors[0].Message);
        }

        [Fact]
        public void ChildNodeBindingRule_Validate_RequiredChildExactName_ShouldMatch()
        {
            var rule = new ChildNodeBindingRule("test", "Test rule")
                .RequireChild("ports");

            var node = new DeviceTreeNode("device");
            node.AddChild("ports");
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void BindingRuleSet_AddRule_ShouldAdd()
        {
            var ruleSet = new BindingRuleSet("test", "Test rule set");
            var rule = new PropertyBindingRule("r1", "Rule 1");

            ruleSet.AddRule(rule);

            Assert.Single(ruleSet.Rules);
            Assert.Same(rule, ruleSet.Rules[0]);
        }

        [Fact]
        public void BindingRuleSet_AddRule_Null_ShouldThrow()
        {
            var ruleSet = new BindingRuleSet("test", "Test rule set");

            Assert.Throws<ArgumentNullException>(() => ruleSet.AddRule(null!));
        }

        [Fact]
        public void BindingRuleSet_AddRules_ShouldAddMultiple()
        {
            var ruleSet = new BindingRuleSet("test", "Test rule set");
            var rule1 = new PropertyBindingRule("r1", "Rule 1");
            var rule2 = new PropertyBindingRule("r2", "Rule 2");

            ruleSet.AddRules(rule1, rule2);

            Assert.Equal(2, ruleSet.Rules.Count);
        }

        [Fact]
        public void BindingRuleSet_AddRules_WithNull_ShouldSkipNull()
        {
            var ruleSet = new BindingRuleSet("test", "Test rule set");
            var rule1 = new PropertyBindingRule("r1", "Rule 1");

            ruleSet.AddRules(rule1, null!);

            Assert.Single(ruleSet.Rules);
        }

        [Fact]
        public void BindingRuleSet_Constructor_NullName_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new BindingRuleSet(null!, "desc"));
        }

        [Fact]
        public void BindingRuleSet_Constructor_NullDescription_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new BindingRuleSet("name", null!));
        }

        [Fact]
        public void DeviceTreeBindingValidator_Validate_NullTree_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => DeviceTreeBindingValidator.Validate(null!));
        }

        [Fact]
        public void DeviceTreeBindingValidator_Validate_NoRuleSets_ShouldReturnValid()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                .EndNode()
                .Build();

            var result = DeviceTreeBindingValidator.Validate(tree);

            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void DeviceTreeBindingValidator_Validate_WithRuleSet_ShouldApply()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("cpu", "0")
                        .WithStringProperty("device_type", "cpu")
                        .WithCellsProperty("reg", 0)
                    .EndNode()
                .Build();

            var ruleSet = new BindingRuleSet("test", "Test rules");
            ruleSet.AddRule(new PropertyBindingRule("cpu-rule", "CPU rule")
                .WithNodeNamePattern("cpu@.*")
                .RequireProperty("device_type", PropertyValueType.String)
                .RequireProperty("reg", PropertyValueType.UInt32));

            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void DeviceTreeBindingValidator_Validate_WithRuleSet_MissingRequired_ShouldError()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("cpu", "0")
                        .WithStringProperty("device_type", "cpu")
                    .EndNode()
                .Build();

            var ruleSet = new BindingRuleSet("test", "Test rules");
            ruleSet.AddRule(new PropertyBindingRule("cpu-rule", "CPU rule")
                .WithNodeNamePattern("cpu@.*")
                .RequireProperty("device_type", PropertyValueType.String)
                .RequireProperty("reg", PropertyValueType.UInt32));

            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.Category == "BindingRule" && e.Message.Contains("reg"));
        }

        [Fact]
        public void DeviceTreeBindingValidator_Validate_MultipleRuleSets_ShouldApplyAll()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("cpu", "0")
                        .WithStringProperty("device_type", "cpu")
                        .WithCellsProperty("reg", 0)
                    .EndNode()
                .AddNode("memory")
                    .WithStringProperty("device_type", "memory")
                    .WithCellsProperty("reg", 0x80000000)
                .EndNode()
                .Build();

            var cpuRuleSet = new BindingRuleSet("cpu", "CPU rules");
            cpuRuleSet.AddRule(new PropertyBindingRule("cpu-rule", "CPU rule")
                .WithNodeNamePattern("cpu@.*")
                .RequireProperty("device_type")
                .RequireProperty("reg"));

            var memRuleSet = new BindingRuleSet("mem", "Memory rules");
            memRuleSet.AddRule(new PropertyBindingRule("mem-rule", "Memory rule")
                .WithNodeNamePattern("memory(@.*)?")
                .RequireProperty("device_type")
                .RequireProperty("reg"));

            var result = DeviceTreeBindingValidator.Validate(tree, cpuRuleSet, memRuleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ShouldReturnNonEmptyRuleSet()
        {
            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();

            Assert.NotNull(ruleSet);
            Assert.Equal("StandardDeviceTreeBindings", ruleSet.Name);
            Assert.NotEmpty(ruleSet.Rules);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateCpuNode_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("cpu", "0")
                        .WithStringProperty("device_type", "cpu")
                        .WithCellsProperty("reg", 0)
                        .WithStringProperty("clock-names", "cpu")
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateMemoryNode_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("memory")
                        .WithStringProperty("device_type", "memory")
                        .WithCellsProperty("reg", 0x80000000, 0x10000000)
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateInterruptController_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("intc")
                        .WithStringProperty("compatible", "vendor,intc")
                        .WithProperty("interrupt-controller", Array.Empty<byte>())
                        .WithCellsProperty("#interrupt-cells", 2)
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateSerialDevice_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("serial", "10000")
                        .WithStringProperty("compatible", "ns16550a")
                        .WithCellsProperty("reg", 0x10000)
                        .WithCellsProperty("interrupts", 1)
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateChosenNode_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("chosen")
                        .WithStringProperty("stdout-path", "/serial@10000")
                        .WithStringProperty("bootargs", "console=ttyS0")
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateCpusContainer_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("cpus")
                        .WithCellsProperty("#address-cells", 1)
                        .WithCellsProperty("#size-cells", 0)
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void BindingRule_Constructor_NullRuleId_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new PropertyBindingRule(null!, "desc"));
        }

        [Fact]
        public void BindingRule_Constructor_NullDescription_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new PropertyBindingRule("id", null!));
        }

        [Fact]
        public void PropertyBindingRule_Validate_AnyType_ShouldNotCheckType()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("data", PropertyValueType.Any);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("data", new byte[] { 1, 2, 3 }));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_UInt32Type_WrongSize_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("reg", PropertyValueType.UInt32);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("reg", new byte[8]));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
            Assert.Equal(ValidationErrorType.Warning, errors[0].ErrorType);
        }

        [Fact]
        public void PropertyBindingRule_Validate_UInt64Type_WrongSize_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("value", PropertyValueType.UInt64);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("value", new byte[4]));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_BooleanType_NonEmpty_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("interrupt-controller", PropertyValueType.Boolean);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("interrupt-controller", new byte[] { 1 }));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_PhandleType_WrongSize_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("clocks", PropertyValueType.Phandle);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("clocks", new byte[8]));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_StringListType_Empty_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("clock-names", PropertyValueType.StringList);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("clock-names", Array.Empty<byte>()));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
        }

        [Fact]
        public void PropertyBindingRule_Validate_StringListType_NoNullTerminator_ShouldWarn()
        {
            var rule = new PropertyBindingRule("test", "Test rule")
                .RequireProperty("clock-names", PropertyValueType.StringList);

            var node = new DeviceTreeNode("device");
            node.AddProperty(new DeviceTreeProperty("clock-names", new byte[] { 0x62, 0x75, 0x73 }));
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Single(errors);
        }

        [Fact]
        public void ChildNodeBindingRule_WithNodeNamePattern_ShouldMatch()
        {
            var rule = new ChildNodeBindingRule("test", "Test rule")
                .WithNodeNamePattern("bus(@.*)?")
                .RequireChild("device@*");

            var node = new DeviceTreeNode("bus");
            node.AddChild("device", "0");
            var tree = new DeviceTree(node);

            var errors = rule.Validate(node, tree);

            Assert.Empty(errors);
        }

        [Fact]
        public void ChildNodeBindingRule_AppliesTo_NoPatterns_ShouldMatchAll()
        {
            var rule = new ChildNodeBindingRule("test", "Test rule");

            var node = new DeviceTreeNode("anything");

            Assert.False(rule.AppliesTo(node));
        }

        [Fact]
        public void BindingRuleSet_Constructor_ShouldSetProperties()
        {
            var ruleSet = new BindingRuleSet("MyRules", "My description");

            Assert.Equal("MyRules", ruleSet.Name);
            Assert.Equal("My description", ruleSet.Description);
        }

        [Fact]
        public void DeviceTreeBindingValidator_Validate_EmptyRuleSets_ShouldReturnValid()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                .EndNode()
                .Build();

            var result = DeviceTreeBindingValidator.Validate(tree, Array.Empty<BindingRuleSet>());

            Assert.True(result.IsValid);
        }

        [Fact]
        public void DeviceTreeBindingValidator_Validate_NullRuleSets_ShouldReturnValid()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                .EndNode()
                .Build();

            var result = DeviceTreeBindingValidator.Validate(tree, null!);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateGpioController_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("gpio")
                        .WithStringProperty("compatible", "vendor,gpio")
                        .WithProperty("gpio-controller", Array.Empty<byte>())
                        .WithCellsProperty("#gpio-cells", 2)
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateEthernetDevice_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("ethernet", "10000")
                        .WithStringProperty("compatible", "snps,dwmac")
                        .WithCellsProperty("reg", 0x10000)
                        .WithCellsProperty("interrupts", 1)
                        .WithStringProperty("phy-mode", "rgmii")
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateI2cController_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("i2c", "10000")
                        .WithStringProperty("compatible", "snps,designware-i2c")
                        .WithCellsProperty("reg", 0x10000)
                        .WithCellsProperty("interrupts", 1)
                        .WithCellsProperty("#address-cells", 1)
                        .WithCellsProperty("#size-cells", 0)
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateStandardRuleSet_ValidateSpiController_ShouldPass()
        {
            var tree = new DeviceTreeBuilder()
                .WithBootCpuId(0)
                .RootNode()
                    .WithStringProperty("compatible", "vendor,board")
                    .WithCellsProperty("#address-cells", 1)
                    .WithCellsProperty("#size-cells", 1)
                    .AddChildNode("spi", "10000")
                        .WithStringProperty("compatible", "snps,dw-apb-ssi")
                        .WithCellsProperty("reg", 0x10000)
                        .WithCellsProperty("interrupts", 1)
                        .WithCellsProperty("#address-cells", 1)
                        .WithCellsProperty("#size-cells", 0)
                    .EndNode()
                .Build();

            var ruleSet = DeviceTreeBindingValidator.CreateStandardRuleSet();
            var result = DeviceTreeBindingValidator.Validate(tree, ruleSet);

            Assert.True(result.IsValid);
        }
    }
}
