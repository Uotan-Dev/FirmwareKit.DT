using FirmwareKit.DT.Models;

namespace FirmwareKit.DT.Validation
{
    /// <summary>
    /// Represents a custom validation rule that can be registered with the <see cref="ValidationRuleRegistry"/>
    /// and applied during Device Tree validation.
    /// <para>表示可注册到<see cref="ValidationRuleRegistry"/>并在设备树验证期间应用的自定义验证规则。</para>
    /// </summary>
    /// <example>
    /// <code>
    /// public class MyCustomRule : IValidationRule
    /// {
    ///     public string RuleName => "MyCustomRule";
    ///     public string Description => "Checks for custom conditions";
    ///     public ValidationErrorType DefaultSeverity => ValidationErrorType.Warning;
    ///
    ///     public IEnumerable&lt;ValidationError&gt; Validate(DeviceTree tree, ValidationOptions? options = null)
    ///     {
    ///         var errors = new List&lt;ValidationError&gt;();
    ///         // Add custom validation logic here
    ///         return errors;
    ///     }
    ///
    ///     public IEnumerable&lt;ValidationError&gt; Validate(DeviceTreeNode node, DeviceTree tree, ValidationOptions? options = null)
    ///     {
    ///         var errors = new List&lt;ValidationError&gt;();
    ///         // Add node-specific validation logic here
    ///         return errors;
    ///     }
    /// }
    /// </code>
    /// </example>
    public interface IValidationRule
    {
        /// <summary>
        /// Gets the unique name of this validation rule.
        /// <para>获取此验证规则的唯一名称。</para>
        /// </summary>
        string RuleName { get; }

        /// <summary>
        /// Gets a human-readable description of what this validation rule checks.
        /// <para>获取此验证规则检查内容的可读描述。</para>
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Gets the default severity level for errors produced by this rule.
        /// <para>获取此规则产生的错误的默认严重级别。</para>
        /// </summary>
        ValidationErrorType DefaultSeverity { get; }

        /// <summary>
        /// Validates the entire Device Tree against this rule.
        /// <para>根据此规则验证整个设备树。</para>
        /// </summary>
        /// <param name="tree">The Device Tree to validate.<para>要验证的设备树。</para></param>
        /// <param name="options">Optional validation options.<para>可选的验证选项。</para></param>
        /// <returns>An enumerable of <see cref="ValidationError"/> objects found during validation.<para>验证期间发现的<see cref="ValidationError"/>对象的可枚举集合。</para></returns>
        IEnumerable<ValidationError> Validate(DeviceTree tree, ValidationOptions? options = null);

        /// <summary>
        /// Validates a specific node within the Device Tree against this rule.
        /// <para>根据此规则验证设备树中的特定节点。</para>
        /// </summary>
        /// <param name="node">The node to validate.<para>要验证的节点。</para></param>
        /// <param name="tree">The Device Tree containing the node.<para>包含该节点的设备树。</para></param>
        /// <param name="options">Optional validation options.<para>可选的验证选项。</para></param>
        /// <returns>An enumerable of <see cref="ValidationError"/> objects found during validation.<para>验证期间发现的<see cref="ValidationError"/>对象的可枚举集合。</para></returns>
        IEnumerable<ValidationError> Validate(DeviceTreeNode node, DeviceTree tree, ValidationOptions? options = null);
    }
}
