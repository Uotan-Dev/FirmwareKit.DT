using FirmwareKit.DT.Formatting;
using FirmwareKit.DT.Models;
using FirmwareKit.DTOverlay.Formatting;
using FirmwareKit.DTOverlay.Models;
using System.Text;

namespace FirmwareKit.DTOverlay.Operations
{
    /// <summary>
    /// Manages the lifecycle of Device Tree overlays, including loading, applying, reverting, and snapshot operations.
    /// <para>管理设备树覆盖的生命周期，包括加载、应用、回滚和快照操作。</para>
    /// </summary>
    public sealed class DeviceTreeOverlayManager
    {
        private readonly DeviceTree _baseTree;
        private readonly List<AppliedOverlay> _appliedOverlays = new();
        private int _overlayCounter = 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeviceTreeOverlayManager"/> class.
        /// <para>初始化<see cref="DeviceTreeOverlayManager"/>类的新实例。</para>
        /// </summary>
        /// <param name="baseTree">The base Device Tree to manage overlays for.<para>要管理覆盖的基础设备树。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="baseTree"/> is null.</exception>
        public DeviceTreeOverlayManager(DeviceTree baseTree)
        {
            _baseTree = baseTree ?? throw new ArgumentNullException(nameof(baseTree));
        }

        /// <summary>
        /// Gets the base Device Tree being managed.
        /// <para>获取被管理的基础设备树。</para>
        /// </summary>
        public DeviceTree BaseTree => _baseTree;

        /// <summary>
        /// Gets the list of overlays that have been loaded into this manager.
        /// <para>获取已加载到此管理器中的覆盖列表。</para>
        /// </summary>
        public IReadOnlyList<AppliedOverlay> AppliedOverlays => _appliedOverlays.AsReadOnly();

        /// <summary>
        /// Loads a DTBO overlay from a file path.
        /// <para>从文件路径加载DTBO覆盖。</para>
        /// </summary>
        /// <param name="path">The file path to the DTBO file.<para>DTBO文件的路径。</para></param>
        /// <returns>The loaded overlay.<para>加载的覆盖。</para></returns>
        /// <exception cref="FileNotFoundException">The specified file does not exist.<para>指定的文件不存在。</para></exception>
        public AppliedOverlay LoadDtbo(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"DTBO file not found: {path}", path);

            var data = File.ReadAllBytes(path);
            return LoadDtbo(data, Path.GetFileName(path));
        }

        /// <summary>
        /// Loads a DTBO overlay from binary data.
        /// <para>从二进制数据加载DTBO覆盖。</para>
        /// </summary>
        /// <param name="dtboData">The binary DTBO data.<para>二进制DTBO数据。</para></param>
        /// <param name="name">Optional name for the overlay.<para>覆盖的可选名称。</para></param>
        /// <returns>The loaded overlay.<para>加载的覆盖。</para></returns>
        public AppliedOverlay LoadDtbo(byte[] dtboData, string? name = null)
        {
            var overlay = DtboFormat.Read(dtboData);
            return LoadDtbo(overlay, name ?? $"overlay_{_overlayCounter++}");
        }

        /// <summary>
        /// Loads a DTSO overlay from a file path.
        /// <para>从文件路径加载DTSO覆盖。</para>
        /// </summary>
        /// <param name="path">The file path to the DTSO file.<para>DTSO文件的路径。</para></param>
        /// <returns>The loaded overlay.<para>加载的覆盖。</para></returns>
        /// <exception cref="FileNotFoundException">The specified file does not exist.<para>指定的文件不存在。</para></exception>
        public AppliedOverlay LoadDtso(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"DTSO file not found: {path}", path);

            var dtsoSource = File.ReadAllText(path);
            return LoadDtso(dtsoSource, Path.GetFileName(path));
        }

        /// <summary>
        /// Loads a DTSO overlay from source text.
        /// <para>从源文本加载DTSO覆盖。</para>
        /// </summary>
        /// <param name="dtsoSource">The DTSO source text.<para>DTSO源文本。</para></param>
        /// <param name="name">Optional name for the overlay.<para>覆盖的可选名称。</para></param>
        /// <returns>The loaded overlay.<para>加载的覆盖。</para></returns>
        public AppliedOverlay LoadDtso(string dtsoSource, string? name = null)
        {
            var overlay = DtsoCompiler.CompileToTree(dtsoSource);
            return LoadDtbo(overlay, name ?? $"overlay_{_overlayCounter++}");
        }

        /// <summary>
        /// Loads a DTBO file and immediately applies it to the base tree.
        /// <para>加载DTBO文件并立即将其应用到基础树。</para>
        /// </summary>
        /// <param name="path">The file path to the DTBO file.<para>DTBO文件的路径。</para></param>
        /// <param name="name">Optional name for the overlay.<para>覆盖的可选名称。</para></param>
        /// <returns>The applied overlay.<para>已应用的覆盖。</para></returns>
        public AppliedOverlay LoadAndApplyDtbo(string path, string? name = null)
        {
            var loaded = LoadDtbo(path);
            if (name != null)
                loaded.Name = name;
            Apply(loaded);
            return loaded;
        }

        /// <summary>
        /// Loads a DTSO file and immediately applies it to the base tree.
        /// <para>加载DTSO文件并立即将其应用到基础树。</para>
        /// </summary>
        /// <param name="path">The file path to the DTSO file.<para>DTSO文件的路径。</para></param>
        /// <param name="name">Optional name for the overlay.<para>覆盖的可选名称。</para></param>
        /// <returns>The applied overlay.<para>已应用的覆盖。</para></returns>
        public AppliedOverlay LoadAndApplyDtso(string path, string? name = null)
        {
            var loaded = LoadDtso(path);
            if (name != null)
                loaded.Name = name;
            Apply(loaded);
            return loaded;
        }

        /// <summary>
        /// Loads a Device Tree as an overlay without applying it.
        /// <para>加载设备树作为覆盖而不应用它。</para>
        /// </summary>
        /// <param name="overlay">The overlay Device Tree.<para>覆盖设备树。</para></param>
        /// <param name="name">The name for the overlay.<para>覆盖的名称。</para></param>
        /// <returns>The loaded overlay.<para>加载的覆盖。</para></returns>
        /// <exception cref="OverlayValidationException">The overlay fails validation.<para>覆盖验证失败。</para></exception>
        public AppliedOverlay LoadDtbo(DeviceTree overlay, string name)
        {
            ValidateOverlay(overlay);

            return new AppliedOverlay
            {
                Name = name,
                Tree = overlay,
                AppliedAt = null,
                IsApplied = false
            };
        }

        /// <summary>
        /// Applies a loaded overlay to the base tree.
        /// <para>将已加载的覆盖应用到基础树。</para>
        /// </summary>
        /// <param name="overlay">The overlay to apply.<para>要应用的覆盖。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.</exception>
        /// <exception cref="OverlayManagementException">The overlay is already applied.<para>覆盖已经应用。</para></exception>
        public void Apply(AppliedOverlay overlay)
        {
            if (overlay is null)
                throw new ArgumentNullException(nameof(overlay));

            if (overlay.IsApplied)
                throw new OverlayManagementException($"Overlay '{overlay.Name}' is already applied");

            var modifications = new List<OverlayModification>();
            DeviceTreeOverlay.Apply(_baseTree, overlay.Tree, modifications);

            overlay.Modifications = modifications;
            overlay.AppliedAt = DateTime.UtcNow;
            overlay.IsApplied = true;
            _appliedOverlays.Add(overlay);
        }

        /// <summary>
        /// Tries to apply a loaded overlay, returning false on failure instead of throwing.
        /// <para>尝试应用已加载的覆盖，失败时返回false而不是抛出异常。</para>
        /// </summary>
        /// <param name="overlay">The overlay to apply.<para>要应用的覆盖。</para></param>
        /// <returns>true if the overlay was applied successfully; otherwise, false.<para>如果覆盖成功应用则返回true，否则返回false。</para></returns>
        public bool TryApply(AppliedOverlay overlay)
        {
            try
            {
                Apply(overlay);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Reverts an applied overlay, restoring the base tree to its state before the overlay was applied.
        /// <para>回滚已应用的覆盖，将基础树恢复到应用覆盖之前的状态。</para>
        /// </summary>
        /// <param name="overlay">The overlay to revert.<para>要回滚的覆盖。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.</exception>
        /// <exception cref="OverlayManagementException">The overlay is not currently applied or has no modification records.<para>
        /// 覆盖当前未应用或没有修改记录。</para></exception>
        public void Revert(AppliedOverlay overlay)
        {
            if (overlay is null)
                throw new ArgumentNullException(nameof(overlay));

            if (!overlay.IsApplied)
                throw new OverlayManagementException($"Overlay '{overlay.Name}' is not currently applied");

            if (overlay.Modifications == null || overlay.Modifications.Count == 0)
                throw new OverlayManagementException($"Overlay '{overlay.Name}' has no modification records for revert");

            for (int i = overlay.Modifications.Count - 1; i >= 0; i--)
            {
                var mod = overlay.Modifications[i];
                var node = _baseTree.FindNode(mod.NodePath);
                if (node == null)
                    continue;

                switch (mod.Type)
                {
                    case OverlayModificationType.PropertyAdded:
                        node.RemoveProperty(mod.PropertyName!);
                        break;

                    case OverlayModificationType.PropertyModified:
                        if (mod.OriginalValue != null)
                        {
                            var prop = node.Property(mod.PropertyName!);
                            if (prop != null)
                                prop.SetValue(mod.OriginalValue);
                        }
                        break;

                    case OverlayModificationType.NodeAdded:
                        var parentNode = mod.ParentPath != null ? _baseTree.FindNode(mod.ParentPath) : null;
                        if (parentNode != null)
                        {
                            var childToRemove = parentNode.FindChildByFullName(node.FullName) ?? parentNode.FindChild(node.Name);
                            if (childToRemove != null)
                                parentNode.RemoveChild(childToRemove);
                        }
                        break;

                    case OverlayModificationType.PropertyRemoved:
                        if (mod.OriginalValue != null && mod.PropertyName != null)
                        {
                            node.AddProperty(new DeviceTreeProperty(mod.PropertyName, mod.OriginalValue));
                        }
                        break;

                    case OverlayModificationType.NodeRemoved:
                        var restoreParent = mod.ParentPath != null ? _baseTree.FindNode(mod.ParentPath) : null;
                        if (restoreParent != null && mod.RemovedNode != null)
                        {
                            var restored = CloneNodeForRestore(mod.RemovedNode, restoreParent);
                            restoreParent.AddChild(restored);
                        }
                        break;
                }
            }

            overlay.IsApplied = false;
            overlay.AppliedAt = null;
            overlay.Modifications = null;
        }

        /// <summary>
        /// Tries to revert an applied overlay, returning false on failure instead of throwing.
        /// <para>尝试回滚已应用的覆盖，失败时返回false而不是抛出异常。</para>
        /// </summary>
        /// <param name="overlay">The overlay to revert.<para>要回滚的覆盖。</para></param>
        /// <returns>true if the overlay was reverted successfully; otherwise, false.<para>如果覆盖成功回滚则返回true，否则返回false。</para></returns>
        public bool TryRevert(AppliedOverlay overlay)
        {
            try
            {
                Revert(overlay);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Reverts all applied overlays in reverse order.
        /// <para>按相反顺序回滚所有已应用的覆盖。</para>
        /// </summary>
        public void RevertAll()
        {
            for (int i = _appliedOverlays.Count - 1; i >= 0; i--)
            {
                var overlay = _appliedOverlays[i];
                if (overlay.IsApplied)
                    Revert(overlay);
            }
        }

        /// <summary>
        /// Reverts overlays from the most recently applied one down to (and including) the specified overlay.
        /// <para>从最近应用的覆盖开始回滚，直到（并包括）指定的覆盖。</para>
        /// </summary>
        /// <param name="overlay">The overlay to revert to (inclusive).<para>要回滚到的覆盖（包含）。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.<para><paramref name="overlay"/>为null。</para></exception>
        /// <exception cref="OverlayManagementException">The overlay is not currently applied.<para>覆盖当前未应用。</para></exception>
        public void RevertTo(AppliedOverlay overlay)
        {
            if (overlay is null)
                throw new ArgumentNullException(nameof(overlay));

            var index = _appliedOverlays.IndexOf(overlay);
            if (index < 0)
                throw new OverlayManagementException($"Overlay '{overlay.Name}' is not managed by this manager");

            if (!overlay.IsApplied)
                throw new OverlayManagementException($"Overlay '{overlay.Name}' is not currently applied");

            for (int i = _appliedOverlays.Count - 1; i >= index; i--)
            {
                var current = _appliedOverlays[i];
                if (current.IsApplied)
                    Revert(current);
            }
        }

        /// <summary>
        /// Attempts to revert a specific overlay even if other overlays were applied after it.
        /// This performs a partial rollback by reverting all overlays above the target, reverting the target, then re-applying the overlays above.
        /// <para>尝试回滚特定覆盖，即使其他覆盖在其之后应用。这通过回滚目标之上的所有覆盖、回滚目标、然后重新应用其上的覆盖来执行部分回滚。</para>
        /// </summary>
        /// <param name="overlay">The overlay to partially rollback.<para>要部分回滚的覆盖。</para></param>
        /// <param name="reapplyDependents">If true, re-applies overlays that were applied after the target overlay.<para>如果为true，则重新应用在目标覆盖之后应用的覆盖。</para></param>
        /// <returns>A <see cref="PartialRollbackResult"/> indicating the outcome.<para>指示结果的<see cref="PartialRollbackResult"/>。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.<para><paramref name="overlay"/>为null。</para></exception>
        public PartialRollbackResult PartialRollback(AppliedOverlay overlay, bool reapplyDependents = true)
        {
            if (overlay is null)
                throw new ArgumentNullException(nameof(overlay));

            var result = new PartialRollbackResult { TargetOverlay = overlay };

            var index = _appliedOverlays.IndexOf(overlay);
            if (index < 0)
            {
                result.Success = false;
                result.ErrorMessage = $"Overlay '{overlay.Name}' is not managed by this manager";
                return result;
            }

            if (!overlay.IsApplied)
            {
                result.Success = false;
                result.ErrorMessage = $"Overlay '{overlay.Name}' is not currently applied";
                return result;
            }

            var dependents = _appliedOverlays.Skip(index + 1).Where(o => o.IsApplied).ToList();
            result.DependentOverlays = dependents;

            foreach (var dep in dependents.AsEnumerable().Reverse())
            {
                try
                {
                    Revert(dep);
                    result.RevertedDependents.Add(dep);
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.ErrorMessage = $"Failed to revert dependent overlay '{dep.Name}': {ex.Message}";
                    return result;
                }
            }

            try
            {
                Revert(overlay);
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = $"Failed to revert target overlay '{overlay.Name}': {ex.Message}";
                return result;
            }

            if (reapplyDependents)
            {
                foreach (var dep in result.RevertedDependents)
                {
                    try
                    {
                        var modifications = new List<OverlayModification>();
                        DeviceTreeOverlay.Apply(_baseTree, dep.Tree, modifications);
                        dep.Modifications = modifications;
                        dep.AppliedAt = DateTime.UtcNow;
                        dep.IsApplied = true;
                        result.ReappliedDependents.Add(dep);
                    }
                    catch (Exception ex)
                    {
                        result.ReapplyErrors.Add(new OverlayReapplyError(dep.Name, ex.Message));
                    }
                }
            }

            result.Success = true;
            return result;
        }

        /// <summary>
        /// Applies a chain of overlays in the specified order, ensuring each overlay is applied before the next.
        /// <para>按指定顺序应用覆盖链，确保每个覆盖在前一个之后应用。</para>
        /// </summary>
        /// <param name="overlayTrees">The overlay Device Trees to apply in order.<para>要按顺序应用的覆盖设备树。</para></param>
        /// <param name="names">Optional names for the overlays.<para>覆盖的可选名称。</para></param>
        /// <returns>A list of <see cref="AppliedOverlay"/> instances in application order.<para>按应用顺序的<see cref="AppliedOverlay"/>实例列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="overlayTrees"/> is null.<para><paramref name="overlayTrees"/>为null。</para></exception>
        public List<AppliedOverlay> ApplyChain(IEnumerable<DeviceTree> overlayTrees, IEnumerable<string>? names = null)
        {
            if (overlayTrees is null)
                throw new ArgumentNullException(nameof(overlayTrees));

            var nameList = names?.ToList();
            var results = new List<AppliedOverlay>();
            int index = 0;

            foreach (var overlayTree in overlayTrees)
            {
                var name = nameList != null && index < nameList.Count
                    ? nameList[index]
                    : $"chain_overlay_{_overlayCounter++}";

                var modifications = new List<OverlayModification>();
                DeviceTreeOverlay.Apply(_baseTree, overlayTree, modifications);

                var applied = new AppliedOverlay
                {
                    Name = name,
                    Tree = overlayTree,
                    AppliedAt = DateTime.UtcNow,
                    IsApplied = true,
                    Modifications = modifications
                };

                _appliedOverlays.Add(applied);
                results.Add(applied);
                index++;
            }

            return results;
        }

        /// <summary>
        /// Gets the overlay dependency chain for a given overlay, returning all overlays applied after it.
        /// <para>获取给定覆盖的依赖链，返回在其之后应用的所有覆盖。</para>
        /// </summary>
        /// <param name="overlay">The overlay to query dependents for.<para>要查询依赖的覆盖。</para></param>
        /// <returns>A list of overlays that depend on the specified overlay (applied after it).<para>依赖于指定覆盖（在其之后应用）的覆盖列表。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.<para><paramref name="overlay"/>为null。</para></exception>
        public List<AppliedOverlay> GetDependents(AppliedOverlay overlay)
        {
            if (overlay is null)
                throw new ArgumentNullException(nameof(overlay));

            var index = _appliedOverlays.IndexOf(overlay);
            if (index < 0)
                return new List<AppliedOverlay>();

            return _appliedOverlays.Skip(index + 1).Where(o => o.IsApplied).ToList();
        }

        /// <summary>
        /// Gets the application order index of the specified overlay.
        /// <para>获取指定覆盖的应用顺序索引。</para>
        /// </summary>
        /// <param name="overlay">The overlay to query.<para>要查询的覆盖。</para></param>
        /// <returns>The zero-based index of the overlay in the application order, or -1 if not found.<para>覆盖在应用顺序中的从零开始的索引，如果未找到则为-1。</para></returns>
        public int GetApplicationIndex(AppliedOverlay overlay)
        {
            if (overlay is null)
                throw new ArgumentNullException(nameof(overlay));
            return _appliedOverlays.IndexOf(overlay);
        }

        /// <summary>
        /// Removes an overlay from the manager, reverting it first if it is applied.
        /// <para>从管理器中移除覆盖，如果已应用则先回滚。</para>
        /// </summary>
        /// <param name="overlay">The overlay to remove.<para>要移除的覆盖。</para></param>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.<para><paramref name="overlay"/>为null。</para></exception>
        public void Remove(AppliedOverlay overlay)
        {
            if (overlay is null)
                throw new ArgumentNullException(nameof(overlay));

            if (overlay.IsApplied)
                Revert(overlay);

            _appliedOverlays.Remove(overlay);
        }

        /// <summary>
        /// Removes all overlays from the manager.
        /// <para>从管理器中移除所有覆盖。</para>
        /// </summary>
        public void Clear()
        {
            _appliedOverlays.Clear();
        }

        /// <summary>
        /// Gets an overlay by name.
        /// <para>按名称获取覆盖。</para>
        /// </summary>
        /// <param name="name">The name of the overlay to find.<para>要查找的覆盖名称。</para></param>
        /// <returns>The overlay with the specified name, or null if not found.<para>具有指定名称的覆盖，如果未找到则返回null。</para></returns>
        public AppliedOverlay? GetOverlay(string name)
        {
            return _appliedOverlays.FirstOrDefault(o => o.Name == name);
        }

        /// <summary>
        /// Gets overlays whose names contain the specified pattern.
        /// <para>获取名称包含指定模式的覆盖。</para>
        /// </summary>
        /// <param name="pattern">The pattern to search for in overlay names.<para>在覆盖名称中搜索的模式。</para></param>
        /// <returns>An enumerable of matching overlays.<para>匹配覆盖的可枚举集合。</para></returns>
        public IEnumerable<AppliedOverlay> GetOverlaysByName(string pattern)
        {
            return _appliedOverlays.Where(o => o.Name.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// Determines whether an overlay with the specified name exists.
        /// <para>确定具有指定名称的覆盖是否存在。</para>
        /// </summary>
        /// <param name="name">The name to search for.<para>要搜索的名称。</para></param>
        /// <returns>true if an overlay with the name exists; otherwise, false.<para>如果存在具有该名称的覆盖则返回true，否则返回false。</para></returns>
        public bool HasOverlay(string name)
        {
            return _appliedOverlays.Any(o => o.Name == name);
        }

        /// <summary>
        /// Validates that a Device Tree contains valid overlay content.
        /// <para>验证设备树是否包含有效的覆盖内容。</para>
        /// </summary>
        /// <param name="overlay">The overlay Device Tree to validate.<para>要验证的覆盖设备树。</para></param>
        /// <exception cref="OverlayValidationException">The overlay is invalid.<para>覆盖无效。</para></exception>
        public void ValidateOverlay(DeviceTree overlay)
        {
            bool hasValidContent = overlay.Root.Children.Any(c =>
                c.Name == "__overlay__" ||
                c.Name == "fragment" ||
                c.Name.StartsWith("fragment@") ||
                c.Name.StartsWith("fragment_") ||
                c.Name == "__fixups__" ||
                c.Name == "__local_fixups__");

            if (!hasValidContent)
            {
                throw new OverlayValidationException(
                    "Overlay does not contain any overlay content (no __overlay__, fragment, __fixups__, or __local_fixups__ nodes)");
            }

            var fragments = overlay.Root.Children.Where(c =>
                c.Name == "fragment" || c.Name.StartsWith("fragment@") || c.Name.StartsWith("fragment_"));

            foreach (var fragment in fragments)
            {
                ValidateFragment(fragment);
            }
        }

        private void ValidateFragment(DeviceTreeNode fragment)
        {
            var targetProp = fragment.Property("target");
            var targetPathProp = fragment.Property("target-path");

            if (targetProp is null && targetPathProp is null)
            {
                throw new OverlayValidationException(
                    $"Fragment '{fragment.Name}' must have either 'target' or 'target-path' property");
            }

            var overlayNode = fragment.FindChild("__overlay__");
            if (overlayNode is null)
            {
                throw new OverlayValidationException(
                    $"Fragment '{fragment.Name}' must contain an '__overlay__' child node");
            }
        }

        /// <summary>
        /// Tries to apply an overlay, returning a result object instead of throwing.
        /// <para>尝试应用覆盖，返回结果对象而不是抛出异常。</para>
        /// </summary>
        /// <param name="overlay">The overlay Device Tree to apply.<para>要应用的覆盖设备树。</para></param>
        /// <param name="name">Optional name for the overlay.<para>覆盖的可选名称。</para></param>
        /// <returns>An <see cref="OverlayApplyResult"/> indicating success or failure.<para>指示成功或失败的<see cref="OverlayApplyResult"/>。</para></returns>
        public OverlayApplyResult TryApplyOverlay(DeviceTree overlay, string? name = null)
        {
            var result = new OverlayApplyResult { Success = false };

            try
            {
                ValidateOverlay(overlay);

                var modifications = new List<OverlayModification>();
                DeviceTreeOverlay.Apply(_baseTree, overlay, modifications);

                var appliedOverlay = new AppliedOverlay
                {
                    Name = name ?? $"overlay_{_overlayCounter++}",
                    Tree = overlay,
                    AppliedAt = DateTime.UtcNow,
                    IsApplied = true,
                    Modifications = modifications
                };

                _appliedOverlays.Add(appliedOverlay);

                result.Success = true;
                result.AppliedOverlay = appliedOverlay;
            }
            catch (OverlayValidationException ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.ErrorType = OverlayErrorType.ValidationError;
            }
            catch (OverlayManagementException ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.ErrorType = OverlayErrorType.ManagementError;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.ErrorType = OverlayErrorType.ApplyError;
            }

            return result;
        }

        /// <summary>
        /// Simulates applying an overlay to the base tree without modifying it, returning a preview of the changes and conflicts.
        /// <para>模拟将覆盖应用到基础树而不修改它，返回更改和冲突的预览。</para>
        /// </summary>
        /// <param name="overlay">The overlay Device Tree to preview.<para>要预览的覆盖设备树。</para></param>
        /// <returns>An <see cref="OverlayPreviewResult"/> containing the preview information.<para>包含预览信息的<see cref="OverlayPreviewResult"/>。</para></returns>
        /// <exception cref="ArgumentNullException"><paramref name="overlay"/> is null.<para><paramref name="overlay"/>为null。</para></exception>
        /// <exception cref="OverlayValidationException">The overlay fails validation.<para>覆盖验证失败。</para></exception>
        /// <example>
        /// <code>
        /// var manager = new DeviceTreeOverlayManager(baseTree);
        /// var preview = manager.PreviewOverlay(overlayTree);
        /// Console.WriteLine($"Can apply: {preview.CanApply}");
        /// Console.WriteLine($"Changes: {preview.Changes.Count}");
        /// Console.WriteLine($"Conflicts: {preview.Conflicts.Count}");
        /// </code>
        /// </example>
        public OverlayPreviewResult PreviewOverlay(DeviceTree overlay)
        {
            if (overlay is null)
                throw new ArgumentNullException(nameof(overlay));

            var changes = new List<OverlayChange>();
            var conflicts = new List<OverlayConflict>();

            var detector = new MergeConflictDetector();
            var mergeConflicts = detector.DetectOverlayConflicts(overlay, _baseTree);

            foreach (var mc in mergeConflicts)
            {
                var conflictType = mc.Type switch
                {
                    MergeConflictType.PropertyOverwrite => OverlayConflictType.PropertyConflict,
                    MergeConflictType.IncompatiblePropertyValue => OverlayConflictType.PropertyConflict,
                    MergeConflictType.NodeOverwrite => OverlayConflictType.NodeConflict,
                    MergeConflictType.PhandleCollision => OverlayConflictType.PhandleConflict,
                    MergeConflictType.LabelCollision => OverlayConflictType.NodeConflict,
                    MergeConflictType.MemoryReservationOverlap => OverlayConflictType.NodeConflict,
                    _ => OverlayConflictType.PropertyConflict
                };

                conflicts.Add(new OverlayConflict
                {
                    ConflictType = conflictType,
                    NodePath = mc.Path,
                    PropertyName = mc.PropertyName,
                    Description = mc.ToString(),
                    ExistingValue = ToByteArray(mc.TargetValue),
                    OverlayValue = ToByteArray(mc.SourceValue)
                });
            }

            var clonedBase = _baseTree.Clone();
            var clonedOverlay = overlay.Clone();

            ValidateOverlay(clonedOverlay);

            var modifications = new List<OverlayModification>();
            DeviceTreeOverlay.Apply(clonedBase, clonedOverlay, modifications);

            foreach (var mod in modifications)
            {
                var changeType = mod.Type switch
                {
                    OverlayModificationType.PropertyAdded => OverlayChangeType.PropertyAdded,
                    OverlayModificationType.PropertyModified => OverlayChangeType.PropertyModified,
                    OverlayModificationType.PropertyRemoved => OverlayChangeType.PropertyRemoved,
                    OverlayModificationType.NodeAdded => OverlayChangeType.NodeAdded,
                    OverlayModificationType.NodeRemoved => OverlayChangeType.NodeRemoved,
                    _ => OverlayChangeType.PropertyAdded
                };

                changes.Add(new OverlayChange
                {
                    ChangeType = changeType,
                    NodePath = mod.NodePath,
                    PropertyName = mod.PropertyName,
                    OldValue = mod.OriginalValue,
                    NewValue = mod.NewValue
                });
            }

            return new OverlayPreviewResult
            {
                CanApply = true,
                Changes = changes.AsReadOnly(),
                Conflicts = conflicts.AsReadOnly(),
                ErrorMessage = null
            };
        }

        /// <summary>
        /// Tries to simulate applying an overlay, returning a preview result without throwing exceptions.
        /// If the overlay cannot be applied, the result will have <see cref="OverlayPreviewResult.CanApply"/> set to false
        /// and <see cref="OverlayPreviewResult.ErrorMessage"/> will contain the error description.
        /// <para>尝试模拟应用覆盖，返回预览结果而不抛出异常。如果覆盖无法应用，结果的<see cref="OverlayPreviewResult.CanApply"/>将设置为false，
        /// <see cref="OverlayPreviewResult.ErrorMessage"/>将包含错误描述。</para>
        /// </summary>
        /// <param name="overlay">The overlay Device Tree to preview.<para>要预览的覆盖设备树。</para></param>
        /// <returns>An <see cref="OverlayPreviewResult"/> containing the preview information.<para>包含预览信息的<see cref="OverlayPreviewResult"/>。</para></returns>
        /// <example>
        /// <code>
        /// var manager = new DeviceTreeOverlayManager(baseTree);
        /// var preview = manager.TryPreviewOverlay(overlayTree);
        /// if (!preview.CanApply)
        /// {
        ///     Console.WriteLine($"Cannot apply: {preview.ErrorMessage}");
        /// }
        /// </code>
        /// </example>
        public OverlayPreviewResult TryPreviewOverlay(DeviceTree overlay)
        {
            if (overlay is null)
                return new OverlayPreviewResult
                {
                    CanApply = false,
                    ErrorMessage = "Overlay cannot be null"
                };

            try
            {
                return PreviewOverlay(overlay);
            }
            catch (OverlayValidationException ex)
            {
                return new OverlayPreviewResult
                {
                    CanApply = false,
                    ErrorMessage = ex.Message,
                    Changes = Array.Empty<OverlayChange>(),
                    Conflicts = Array.Empty<OverlayConflict>()
                };
            }
            catch (OverlayManagementException ex)
            {
                return new OverlayPreviewResult
                {
                    CanApply = false,
                    ErrorMessage = ex.Message,
                    Changes = Array.Empty<OverlayChange>(),
                    Conflicts = Array.Empty<OverlayConflict>()
                };
            }
            catch (Exception ex)
            {
                return new OverlayPreviewResult
                {
                    CanApply = false,
                    ErrorMessage = ex.Message,
                    Changes = Array.Empty<OverlayChange>(),
                    Conflicts = Array.Empty<OverlayConflict>()
                };
            }
        }

        private static byte[]? ToByteArray(object? value)
        {
            return value switch
            {
                null => null,
                byte[] bytes => bytes,
                string s => Encoding.UTF8.GetBytes(s),
                uint u => BitConverter.GetBytes(u),
                int i => BitConverter.GetBytes(i),
                ulong ul => BitConverter.GetBytes(ul),
                long l => BitConverter.GetBytes(l),
                _ => null
            };
        }

        /// <summary>
        /// Clones a device tree node for restoration during rollback, setting the parent reference.
        /// <para>为回滚期间的恢复克隆设备树节点，并设置父节点引用。</para>
        /// </summary>
        /// <param name="source">The source node to clone.<para>要克隆的源节点。</para></param>
        /// <param name="parent">The parent node for the cloned node.<para>克隆节点的父节点。</para></param>
        /// <returns>A deep clone of the source node.<para>源节点的深拷贝。</para></returns>
        private static DeviceTreeNode CloneNodeForRestore(DeviceTreeNode source, DeviceTreeNode parent)
        {
            var clone = new DeviceTreeNode(source.Name, source.UnitAddress)
            {
                Parent = parent,
                Phandle = source.Phandle
            };

            foreach (var prop in source.Properties)
                clone.AddProperty(new DeviceTreeProperty(prop.Name, prop.AsBytes()));

            foreach (var child in source.Children)
                clone.AddChild(CloneNodeForRestore(child, clone));

            return clone;
        }

        /// <summary>
        /// Exports the current base tree to a DTB file.
        /// <para>将当前基础树导出到DTB文件。</para>
        /// </summary>
        /// <param name="path">The file path to write the DTB data to.<para>要写入DTB数据的文件路径。</para></param>
        public void Export(string path)
        {
            var dtbData = DtbFormat.Write(_baseTree);
            File.WriteAllBytes(path, dtbData);
        }

        /// <summary>
        /// Creates a snapshot of the current state, including the base tree and all applied overlays.
        /// <para>创建当前状态的快照，包括基础树和所有已应用的覆盖。</para>
        /// </summary>
        /// <returns>A <see cref="DeviceTreeSnapshot"/> containing the current state.<para>包含当前状态的<see cref="DeviceTreeSnapshot"/>。</para></returns>
        public DeviceTreeSnapshot CreateSnapshot()
        {
            return new DeviceTreeSnapshot
            {
                BaseTreeData = DtbFormat.Write(_baseTree),
                AppliedOverlayData = _appliedOverlays.Select(o => DtboFormat.Write(o.Tree)).ToList(),
                OverlayNames = _appliedOverlays.Select(o => o.Name).ToList(),
                SnapshotTime = DateTime.UtcNow
            };
        }
    }

    /// <summary>
    /// Represents an overlay that has been loaded into the overlay manager.
    /// <para>表示已加载到覆盖管理器中的覆盖。</para>
    /// </summary>
    public sealed class AppliedOverlay
    {
        /// <summary>
        /// Gets or sets the name of the overlay.
        /// <para>获取或设置覆盖的名称。</para>
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the overlay Device Tree.
        /// <para>获取或设置覆盖设备树。</para>
        /// </summary>
        public DeviceTree Tree { get; set; } = null!;

        /// <summary>
        /// Gets or sets the time when the overlay was applied, or null if not applied.
        /// <para>获取或设置覆盖应用的时间，如果未应用则为null。</para>
        /// </summary>
        public DateTime? AppliedAt { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the overlay is currently applied.
        /// <para>获取或设置一个值，指示覆盖当前是否已应用。</para>
        /// </summary>
        public bool IsApplied { get; set; }

        /// <summary>
        /// Gets or sets the list of modifications made by this overlay, or null if not applied.
        /// <para>获取或设置此覆盖所做的修改列表，如果未应用则为null。</para>
        /// </summary>
        public List<OverlayModification>? Modifications { get; set; }

        /// <summary>
        /// Returns a string representation of the applied overlay.
        /// <para>返回已应用覆盖的字符串表示。</para>
        /// </summary>
        /// <returns>A string describing the overlay's state.<para>描述覆盖状态的字符串。</para></returns>
        public override string ToString() => IsApplied
            ? $"{Name} (applied at {AppliedAt})"
            : $"{Name} (not applied)";
    }

    /// <summary>
    /// Exception thrown when an overlay management operation fails.
    /// <para>当覆盖管理操作失败时抛出的异常。</para>
    /// </summary>
    public class OverlayManagementException : DeviceTreeException
    {
        /// <summary>
        /// Initializes a new instance with a message.
        /// <para>使用消息初始化新实例。</para>
        /// </summary>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        public OverlayManagementException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance with a message and inner exception.
        /// <para>使用消息和内部异常初始化新实例。</para>
        /// </summary>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="innerException">The inner exception.<para>内部异常。</para></param>
        public OverlayManagementException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    /// <summary>
    /// Exception thrown when overlay validation fails.
    /// <para>当覆盖验证失败时抛出的异常。</para>
    /// </summary>
    public class OverlayValidationException : DeviceTreeException
    {
        /// <summary>
        /// Initializes a new instance with a message.
        /// <para>使用消息初始化新实例。</para>
        /// </summary>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        public OverlayValidationException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance with a message and inner exception.
        /// <para>使用消息和内部异常初始化新实例。</para>
        /// </summary>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="innerException">The inner exception.<para>内部异常。</para></param>
        public OverlayValidationException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    /// <summary>
    /// Represents the result of an overlay apply attempt.
    /// <para>表示覆盖应用尝试的结果。</para>
    /// </summary>
    public class OverlayApplyResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the overlay was applied successfully.
        /// <para>获取或设置一个值，指示覆盖是否成功应用。</para>
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the applied overlay, or null if the apply failed.
        /// <para>获取或设置已应用的覆盖，如果应用失败则为null。</para>
        /// </summary>
        public AppliedOverlay? AppliedOverlay { get; set; }

        /// <summary>
        /// Gets or sets the error message if the apply failed, or null if successful.
        /// <para>获取或设置应用失败时的错误消息，如果成功则为null。</para>
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets the type of error that occurred.
        /// <para>获取或设置发生的错误类型。</para>
        /// </summary>
        public OverlayErrorType ErrorType { get; set; }
    }

    /// <summary>
    /// Specifies the type of error that occurred during overlay application.
    /// <para>指定覆盖应用期间发生的错误类型。</para>
    /// </summary>
    public enum OverlayErrorType
    {
        /// <summary>
        /// No error occurred.
        /// <para>未发生错误。</para>
        /// </summary>
        None,

        /// <summary>
        /// The overlay failed validation.
        /// <para>覆盖验证失败。</para>
        /// </summary>
        ValidationError,

        /// <summary>
        /// A management error occurred.
        /// <para>发生管理错误。</para>
        /// </summary>
        ManagementError,

        /// <summary>
        /// An error occurred while applying the overlay.
        /// <para>应用覆盖时发生错误。</para>
        /// </summary>
        ApplyError,

        /// <summary>
        /// A symbol reference resolution error occurred.
        /// <para>发生符号引用解析错误。</para>
        /// </summary>
        ResolveError
    }

    /// <summary>
    /// Represents a snapshot of the overlay manager state, including the base tree and all applied overlays.
    /// <para>表示覆盖管理器状态的快照，包括基础树和所有已应用的覆盖。</para>
    /// </summary>
    public class DeviceTreeSnapshot
    {
        /// <summary>
        /// Gets or sets the binary DTB data of the base tree.
        /// <para>获取或设置基础树的二进制DTB数据。</para>
        /// </summary>
        public byte[] BaseTreeData { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// Gets or sets the list of binary DTBO data for each applied overlay.
        /// <para>获取或设置每个已应用覆盖的二进制DTBO数据列表。</para>
        /// </summary>
        public List<byte[]> AppliedOverlayData { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of overlay names.
        /// <para>获取或设置覆盖名称列表。</para>
        /// </summary>
        public List<string> OverlayNames { get; set; } = new();

        /// <summary>
        /// Gets or sets the time when the snapshot was created.
        /// <para>获取或设置快照创建的时间。</para>
        /// </summary>
        public DateTime SnapshotTime { get; set; }

        /// <summary>
        /// Restores the base tree from the snapshot data.
        /// <para>从快照数据恢复基础树。</para>
        /// </summary>
        /// <returns>The restored Device Tree.<para>恢复的设备树。</para></returns>
        public DeviceTree RestoreBaseTree()
        {
            return DeviceTree.FromDtb(BaseTreeData);
        }

        /// <summary>
        /// Restores all overlays from the snapshot data.
        /// <para>从快照数据恢复所有覆盖。</para>
        /// </summary>
        /// <returns>A list of restored overlay Device Trees.<para>恢复的覆盖设备树列表。</para></returns>
        public List<DeviceTree> RestoreOverlays()
        {
            return AppliedOverlayData.Select(data => DtboFormat.Read(data)).ToList();
        }

        /// <summary>
        /// Saves the snapshot to a file.
        /// <para>将快照保存到文件。</para>
        /// </summary>
        /// <param name="path">The file path to save the snapshot to.<para>要保存快照的文件路径。</para></param>
        public void Save(string path)
        {
            using var stream = File.Create(path);
            using var writer = new BinaryWriter(stream);

            writer.Write(BaseTreeData.Length);
            writer.Write(BaseTreeData);

            writer.Write(AppliedOverlayData.Count);
            foreach (var overlayData in AppliedOverlayData)
            {
                writer.Write(overlayData.Length);
                writer.Write(overlayData);
            }

            writer.Write(OverlayNames.Count);
            foreach (var name in OverlayNames)
            {
                writer.Write(name);
            }

            writer.Write(SnapshotTime.ToBinary());
        }

        /// <summary>
        /// Loads a snapshot from a file.
        /// <para>从文件加载快照。</para>
        /// </summary>
        /// <param name="path">The file path to load the snapshot from.<para>要加载快照的文件路径。</para></param>
        /// <returns>The loaded <see cref="DeviceTreeSnapshot"/>.<para>加载的<see cref="DeviceTreeSnapshot"/>。</para></returns>
        public static DeviceTreeSnapshot Load(string path)
        {
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);

            var baseTreeData = new byte[reader.ReadInt32()];
            reader.Read(baseTreeData, 0, baseTreeData.Length);

            var snapshot = new DeviceTreeSnapshot
            {
                BaseTreeData = baseTreeData
            };

            var overlayCount = reader.ReadInt32();
            for (int i = 0; i < overlayCount; i++)
            {
                var overlayData = new byte[reader.ReadInt32()];
                reader.Read(overlayData, 0, overlayData.Length);
                snapshot.AppliedOverlayData.Add(overlayData);
            }

            var nameCount = reader.ReadInt32();
            for (int i = 0; i < nameCount; i++)
            {
                snapshot.OverlayNames.Add(reader.ReadString());
            }

            snapshot.SnapshotTime = DateTime.FromBinary(reader.ReadInt64());

            return snapshot;
        }
    }

    /// <summary>
    /// Provides extension methods for the <see cref="DeviceTreeOverlayManager"/> class.
    /// <para>提供<see cref="DeviceTreeOverlayManager"/>类的扩展方法。</para>
    /// </summary>
    public static class DeviceTreeOverlayManagerExtensions
    {
        /// <summary>
        /// Creates an overlay manager from a base DTB file and optionally applies all DTBO files in a directory.
        /// <para>从基础DTB文件创建覆盖管理器，并可选择应用目录中的所有DTBO文件。</para>
        /// </summary>
        /// <param name="baseDtbPath">The file path to the base DTB file.<para>基础DTB文件的路径。</para></param>
        /// <param name="overlayDirectory">Optional directory containing DTBO files to apply.<para>包含要应用的DTBO文件的可选目录。</para></param>
        /// <returns>A new <see cref="DeviceTreeOverlayManager"/> with overlays applied.<para>已应用覆盖的新<see cref="DeviceTreeOverlayManager"/>。</para></returns>
        public static DeviceTreeOverlayManager FromFile(string baseDtbPath, string? overlayDirectory = null)
        {
            var baseTree = DeviceTree.LoadDtbFile(baseDtbPath);
            var manager = new DeviceTreeOverlayManager(baseTree);

            if (overlayDirectory != null && Directory.Exists(overlayDirectory))
            {
                var dtboFiles = Directory.GetFiles(overlayDirectory, "*.dtbo");
                foreach (var dtboFile in dtboFiles.OrderBy(f => f))
                {
                    try
                    {
                        manager.LoadAndApplyDtbo(dtboFile);
                    }
                    catch
                    {
                    }
                }
            }

            return manager;
        }

        /// <summary>
        /// Applies a sequence of overlay files (DTBO or DTSO) to the manager.
        /// <para>将一系列覆盖文件（DTBO或DTSO）应用到管理器。</para>
        /// </summary>
        /// <param name="manager">The overlay manager.<para>覆盖管理器。</para></param>
        /// <param name="overlayPaths">The file paths of the overlays to apply.<para>要应用的覆盖文件路径。</para></param>
        public static void ApplyOverlaySequence(this DeviceTreeOverlayManager manager, IEnumerable<string> overlayPaths)
        {
            foreach (var path in overlayPaths)
            {
                var ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext == ".dtbo")
                {
                    manager.LoadAndApplyDtbo(path);
                }
                else if (ext == ".dtso")
                {
                    manager.LoadAndApplyDtso(path);
                }
            }
        }
    }

    /// <summary>
    /// Represents the result of a partial rollback operation.
    /// <para>表示部分回滚操作的结果。</para>
    /// </summary>
    public class PartialRollbackResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the partial rollback was successful.
        /// <para>获取或设置一个值，指示部分回滚是否成功。</para>
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the target overlay that was requested to be rolled back.
        /// <para>获取或设置请求回滚的目标覆盖。</para>
        /// </summary>
        public AppliedOverlay TargetOverlay { get; set; } = null!;

        /// <summary>
        /// Gets or sets the list of overlays that depend on the target overlay (applied after it).
        /// <para>获取或设置依赖于目标覆盖的覆盖列表（在其之后应用）。</para>
        /// </summary>
        public List<AppliedOverlay> DependentOverlays { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of dependent overlays that were successfully reverted.
        /// <para>获取或设置成功回滚的依赖覆盖列表。</para>
        /// </summary>
        public List<AppliedOverlay> RevertedDependents { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of dependent overlays that were successfully re-applied.
        /// <para>获取或设置成功重新应用的依赖覆盖列表。</para>
        /// </summary>
        public List<AppliedOverlay> ReappliedDependents { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of errors that occurred during re-application of dependent overlays.
        /// <para>获取或设置重新应用依赖覆盖期间发生的错误列表。</para>
        /// </summary>
        public List<OverlayReapplyError> ReapplyErrors { get; set; } = new();

        /// <summary>
        /// Gets or sets the error message if the operation failed.
        /// <para>获取或设置操作失败时的错误消息。</para>
        /// </summary>
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// Represents an error that occurred when re-applying an overlay during a partial rollback.
    /// <para>表示在部分回滚期间重新应用覆盖时发生的错误。</para>
    /// </summary>
    public class OverlayReapplyError
    {
        /// <summary>
        /// Gets the name of the overlay that failed to re-apply.
        /// <para>获取重新应用失败的覆盖名称。</para>
        /// </summary>
        public string OverlayName { get; }

        /// <summary>
        /// Gets the error message describing why the re-application failed.
        /// <para>获取描述重新应用失败原因的错误消息。</para>
        /// </summary>
        public string ErrorMessage { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="OverlayReapplyError"/> class.
        /// <para>初始化<see cref="OverlayReapplyError"/>类的新实例。</para>
        /// </summary>
        /// <param name="overlayName">The name of the overlay.<para>覆盖名称。</para></param>
        /// <param name="errorMessage">The error message.<para>错误消息。</para></param>
        public OverlayReapplyError(string overlayName, string errorMessage)
        {
            OverlayName = overlayName;
            ErrorMessage = errorMessage;
        }
    }
}
