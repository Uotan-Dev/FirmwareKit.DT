namespace FirmwareKit.DTOverlay.Models
{
    /// <summary>
    /// Specifies the type of change that would be made by an overlay during a dry-run preview.
    /// <para>指定在干运行预览期间覆盖将做出的更改类型。</para>
    /// </summary>
    public enum OverlayChangeType
    {
        /// <summary>
        /// A new node would be added to the tree.
        /// <para>将向树中添加新节点。</para>
        /// </summary>
        NodeAdded,

        /// <summary>
        /// An existing node would be removed from the tree.
        /// <para>将从树中移除现有节点。</para>
        /// </summary>
        NodeRemoved,

        /// <summary>
        /// A new property would be added to a node.
        /// <para>将向节点添加新属性。</para>
        /// </summary>
        PropertyAdded,

        /// <summary>
        /// An existing property would be modified.
        /// <para>将修改现有属性。</para>
        /// </summary>
        PropertyModified,

        /// <summary>
        /// An existing property would be removed from a node.
        /// <para>将从节点中移除现有属性。</para>
        /// </summary>
        PropertyRemoved
    }

    /// <summary>
    /// Specifies the type of conflict that would occur when applying an overlay.
    /// <para>指定应用覆盖时将发生的冲突类型。</para>
    /// </summary>
    public enum OverlayConflictType
    {
        /// <summary>
        /// A property value conflict where the overlay would overwrite an existing property.
        /// <para>属性值冲突，覆盖将覆盖现有属性。</para>
        /// </summary>
        PropertyConflict,

        /// <summary>
        /// A node conflict where the overlay would overwrite an existing node.
        /// <para>节点冲突，覆盖将覆盖现有节点。</para>
        /// </summary>
        NodeConflict,

        /// <summary>
        /// A phandle conflict where the overlay introduces a phandle that already exists.
        /// <para>Phandle冲突，覆盖引入了已存在的phandle。</para>
        /// </summary>
        PhandleConflict
    }

    /// <summary>
    /// Represents a single change that would be made by an overlay during a dry-run preview.
    /// <para>表示在干运行预览期间覆盖将做出的单个更改。</para>
    /// </summary>
    public sealed class OverlayChange
    {
        /// <summary>
        /// Gets or sets the type of change.
        /// <para>获取或设置更改类型。</para>
        /// </summary>
        public OverlayChangeType ChangeType { get; set; }

        /// <summary>
        /// Gets or sets the path of the node affected by this change.
        /// <para>获取或设置受此更改影响的节点路径。</para>
        /// </summary>
        public string NodePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the property affected by this change, or null if the change is a node-level change.
        /// <para>获取或设置受此更改影响的属性名称，如果更改是节点级别的则为null。</para>
        /// </summary>
        public string? PropertyName { get; set; }

        /// <summary>
        /// Gets or sets the original value before the change, or null if the property or node is being added.
        /// <para>获取或设置更改前的原始值，如果属性或节点正在被添加则为null。</para>
        /// </summary>
        public byte[]? OldValue { get; set; }

        /// <summary>
        /// Gets or sets the new value after the change, or null if the property or node is being removed.
        /// <para>获取或设置更改后的新值，如果属性或节点正在被移除则为null。</para>
        /// </summary>
        public byte[]? NewValue { get; set; }

        /// <summary>
        /// Returns a string representation of the overlay change.
        /// <para>返回覆盖更改的字符串表示。</para>
        /// </summary>
        /// <returns>A string describing the change.<para>描述更改的字符串。</para></returns>
        public override string ToString()
        {
            return ChangeType switch
            {
                OverlayChangeType.NodeAdded => $"NodeAdded: {NodePath}",
                OverlayChangeType.NodeRemoved => $"NodeRemoved: {NodePath}",
                OverlayChangeType.PropertyAdded => $"PropertyAdded: {NodePath}/{PropertyName}",
                OverlayChangeType.PropertyModified => $"PropertyModified: {NodePath}/{PropertyName}",
                OverlayChangeType.PropertyRemoved => $"PropertyRemoved: {NodePath}/{PropertyName}",
                _ => $"Unknown change at {NodePath}"
            };
        }
    }

    /// <summary>
    /// Represents a conflict that would occur when applying an overlay, detected during a dry-run preview.
    /// <para>表示在干运行预览期间检测到的应用覆盖时将发生的冲突。</para>
    /// </summary>
    public sealed class OverlayConflict
    {
        /// <summary>
        /// Gets or sets the type of conflict.
        /// <para>获取或设置冲突类型。</para>
        /// </summary>
        public OverlayConflictType ConflictType { get; set; }

        /// <summary>
        /// Gets or sets the path of the node where the conflict occurs.
        /// <para>获取或设置发生冲突的节点路径。</para>
        /// </summary>
        public string NodePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the property involved in the conflict, or null if the conflict is a node-level conflict.
        /// <para>获取或设置冲突中涉及的属性名称，如果冲突是节点级别的则为null。</para>
        /// </summary>
        public string? PropertyName { get; set; }

        /// <summary>
        /// Gets or sets a human-readable description of the conflict.
        /// <para>获取或设置冲突的可读描述。</para>
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the existing value in the base tree that conflicts with the overlay, or null if not applicable.
        /// <para>获取或设置基础树中与覆盖冲突的现有值，如果不适用则为null。</para>
        /// </summary>
        public byte[]? ExistingValue { get; set; }

        /// <summary>
        /// Gets or sets the value from the overlay that conflicts with the existing value, or null if not applicable.
        /// <para>获取或设置覆盖中与现有值冲突的值，如果不适用则为null。</para>
        /// </summary>
        public byte[]? OverlayValue { get; set; }

        /// <summary>
        /// Returns a string representation of the overlay conflict.
        /// <para>返回覆盖冲突的字符串表示。</para>
        /// </summary>
        /// <returns>A string describing the conflict.<para>描述冲突的字符串。</para></returns>
        public override string ToString() =>
            $"[{ConflictType}] {Description}";
    }

    /// <summary>
    /// Represents the result of a dry-run preview of an overlay application, containing information about
    /// whether the overlay can be applied, the changes it would make, and any conflicts that would occur.
    /// <para>表示覆盖应用干运行预览的结果，包含覆盖是否可以应用、将做出的更改以及将发生的冲突的信息。</para>
    /// </summary>
    public sealed class OverlayPreviewResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the overlay can be applied without errors.
        /// <para>获取或设置一个值，指示覆盖是否可以无错误地应用。</para>
        /// </summary>
        public bool CanApply { get; set; }

        /// <summary>
        /// Gets or sets the list of changes that would be made by the overlay.
        /// <para>获取或设置覆盖将做出的更改列表。</para>
        /// </summary>
        public IReadOnlyList<OverlayChange> Changes { get; set; } = Array.Empty<OverlayChange>();

        /// <summary>
        /// Gets or sets the list of conflicts that would occur when applying the overlay.
        /// <para>获取或设置应用覆盖时将发生的冲突列表。</para>
        /// </summary>
        public IReadOnlyList<OverlayConflict> Conflicts { get; set; } = Array.Empty<OverlayConflict>();

        /// <summary>
        /// Gets or sets the error message if the overlay cannot be applied, or null if it can be applied.
        /// <para>获取或设置覆盖无法应用时的错误消息，如果可以应用则为null。</para>
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Returns a string representation of the preview result.
        /// <para>返回预览结果的字符串表示。</para>
        /// </summary>
        /// <returns>A string summarizing the preview result.<para>总结预览结果的字符串。</para></returns>
        public override string ToString() =>
            CanApply
                ? $"CanApply: true, {Changes.Count} changes, {Conflicts.Count} conflicts"
                : $"CanApply: false, Error: {ErrorMessage}";
    }
}
