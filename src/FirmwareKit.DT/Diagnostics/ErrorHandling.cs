using FirmwareKit.DT.Models;
using NotSupportedException = System.NotSupportedException;

namespace FirmwareKit.DT.Diagnostics
{
    /// <summary>
    /// Provides utilities for error handling and recovery in Device Tree operations.
    /// <para>提供设备树操作中的错误处理和恢复工具。</para>
    /// </summary>
    public static class ErrorHandling
    {
        /// <summary>
        /// Executes an operation with error handling and recovery.
        /// <para>执行具有错误处理和恢复的操作。</para>
        /// </summary>
        /// <typeparam name="T">The return type of the operation.<para>操作的返回类型。</para></typeparam>
        /// <param name="operation">The operation to execute.<para>要执行的操作。</para></param>
        /// <param name="errorHandler">The error handler to call if an exception occurs.<para>发生异常时调用的错误处理器。</para></param>
        /// <param name="recoveryAction">The recovery action to execute after error handling.<para>错误处理后执行的恢复操作。</para></param>
        /// <returns>The result of the operation, or the default value if an error occurred and recovery failed.<para>操作结果，如果发生错误且恢复失败则为默认值。</para></returns>
        public static T ExecuteWithRecovery<T>(Func<T> operation, Action<Exception>? errorHandler = null, Action? recoveryAction = null)
        {
            try
            {
                return operation();
            }
            catch (Exception ex)
            {
                errorHandler?.Invoke(ex);
                recoveryAction?.Invoke();
                return default(T)!;
            }
        }

        /// <summary>
        /// Executes an operation with error handling and recovery.
        /// <para>执行具有错误处理和恢复的操作。</para>
        /// </summary>
        /// <param name="operation">The operation to execute.<para>要执行的操作。</para></param>
        /// <param name="errorHandler">The error handler to call if an exception occurs.<para>发生异常时调用的错误处理器。</para></param>
        /// <param name="recoveryAction">The recovery action to execute after error handling.<para>错误处理后执行的恢复操作。</para></param>
        public static void ExecuteWithRecovery(Action operation, Action<Exception>? errorHandler = null, Action? recoveryAction = null)
        {
            try
            {
                operation();
            }
            catch (Exception ex)
            {
                errorHandler?.Invoke(ex);
                recoveryAction?.Invoke();
            }
        }

        /// <summary>
        /// Converts a libfdt error code to a .NET exception.
        /// <para>将libfdt错误代码转换为.NET异常。</para>
        /// </summary>
        /// <param name="errorCode">The libfdt error code.<para>libfdt错误代码。</para></param>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="additionalInfo">Additional information for the exception.<para>异常的附加信息。</para></param>
        /// <returns>A .NET exception corresponding to the error code.<para>与错误代码对应的.NET异常。</para></returns>
        public static Exception ConvertErrorCodeToException(FdtErrorCode errorCode, string? message = null, Dictionary<string, object>? additionalInfo = null)
        {
            message ??= DeviceTreeException.GetDefaultMessage(errorCode);

            return errorCode switch
            {
                FdtErrorCode.NotFound => new NodeNotFoundException(additionalInfo?.ContainsKey("Path") == true ? (string)additionalInfo["Path"] : message ?? ""),
                FdtErrorCode.Exists => new AlreadyExistsException(message ?? ""),
                FdtErrorCode.NoSpace => new InsufficientSpaceException(message ?? ""),
                FdtErrorCode.BadOffset => new InvalidOffsetException(additionalInfo?.ContainsKey("Offset") == true ? (int)additionalInfo["Offset"] : 0),
                FdtErrorCode.BadPath => new InvalidPathException(additionalInfo?.ContainsKey("Path") == true ? (string)additionalInfo["Path"] : ""),
                FdtErrorCode.BadPhandle => new PhandleException(message ?? ""),
                FdtErrorCode.BadState => new InvalidStateException(message ?? ""),
                FdtErrorCode.Truncated => new TruncatedException(message ?? ""),
                FdtErrorCode.BadMagic => new BadMagicException(
                    additionalInfo?.ContainsKey("ActualMagic") == true ? (uint)additionalInfo["ActualMagic"] : 0,
                    additionalInfo?.ContainsKey("ExpectedMagic") == true ? (uint)additionalInfo["ExpectedMagic"] : FdtConstants.FdtMagic),
                FdtErrorCode.BadVersion => new VersionException(message ?? ""),
                FdtErrorCode.BadStructure => new InvalidFormatException(message ?? ""),
                FdtErrorCode.BadLayout => new BadLayoutException(message ?? ""),
                FdtErrorCode.Internal => new InternalException(message ?? ""),
                FdtErrorCode.BadNCells => new BadNCellsException(message ?? ""),
                FdtErrorCode.BadValue => new PropertyValueException(message ?? ""),
                FdtErrorCode.BadOverlay => new DeviceTreeException(message ?? "", FdtErrorCode.BadOverlay),
                FdtErrorCode.NoPhandles => new NoPhandlesException(message ?? ""),
                FdtErrorCode.BadFlags => new BadFlagsException(message ?? ""),
                FdtErrorCode.Alignment => new AlignmentException(message ?? ""),
                FdtErrorCode.InvalidPropertyType => new InvalidPropertyTypeException(message ?? ""),
                FdtErrorCode.NotSupported => new NotSupportedException(message ?? ""),
                _ => new DeviceTreeException(message ?? "", errorCode)
            };
        }

        /// <summary>
        /// Throws an exception based on a libfdt error code.
        /// <para>根据libfdt错误代码抛出异常。</para>
        /// </summary>
        /// <param name="errorCode">The error code.<para>错误代码。</para></param>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="additionalInfo">Additional information for the exception.<para>异常的附加信息。</para></param>
        public static void ThrowException(FdtErrorCode errorCode, string? message = null, Dictionary<string, object>? additionalInfo = null)
        {
            throw ConvertErrorCodeToException(errorCode, message, additionalInfo);
        }

        /// <summary>
        /// Validates a condition and throws an exception if the condition is false.
        /// <para>验证条件，如果条件为false则抛出异常。</para>
        /// </summary>
        /// <param name="condition">The condition to validate.<para>要验证的条件。</para></param>
        /// <param name="errorCode">The error code to use if the condition is false.<para>条件为false时使用的错误代码。</para></param>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="additionalInfo">Additional information for the exception.<para>异常的附加信息。</para></param>
        public static void Validate(bool condition, FdtErrorCode errorCode, string? message = null, Dictionary<string, object>? additionalInfo = null)
        {
            if (!condition)
            {
                ThrowException(errorCode, message, additionalInfo);
            }
        }

        /// <summary>
        /// Validates that an object is not null and throws an exception if it is.
        /// <para>验证对象不为null，如果为null则抛出异常。</para>
        /// </summary>
        /// <param name="obj">The object to validate.<para>要验证的对象。</para></param>
        /// <param name="paramName">The parameter name.<para>参数名称。</para></param>
        /// <param name="errorCode">The error code to use if the object is null.<para>对象为null时使用的错误代码。</para></param>
        public static void ValidateNotNull(object? obj, string paramName, FdtErrorCode errorCode = FdtErrorCode.BadValue)
        {
            if (obj == null)
            {
                ThrowException(errorCode, $"{paramName} cannot be null", new Dictionary<string, object> { { "Parameter", paramName } });
            }
        }

        /// <summary>
        /// Validates that a string is not null or empty and throws an exception if it is.
        /// <para>验证字符串不为null或空，如果为null或空则抛出异常。</para>
        /// </summary>
        /// <param name="str">The string to validate.<para>要验证的字符串。</para></param>
        /// <param name="paramName">The parameter name.<para>参数名称。</para></param>
        /// <param name="errorCode">The error code to use if the string is null or empty.<para>字符串为null或空时使用的错误代码。</para></param>
        public static void ValidateNotNullOrEmpty(string? str, string paramName, FdtErrorCode errorCode = FdtErrorCode.BadValue)
        {
            if (string.IsNullOrEmpty(str))
            {
                ThrowException(errorCode, $"{paramName} cannot be null or empty", new Dictionary<string, object> { { "Parameter", paramName } });
            }
        }

        /// <summary>
        /// Provides a transactional scope for device tree operations.
        /// <para>为设备树操作提供事务范围。</para>
        /// </summary>
        /// <param name="deviceTree">The device tree to operate on.<para>要操作的设备树。</para></param>
        /// <returns>A transactional scope.<para>事务范围。</para></returns>
        public static TransactionScope CreateTransactionScope(DeviceTree deviceTree)
        {
            return new TransactionScope(deviceTree);
        }

        /// <summary>
        /// Represents a transactional scope for device tree operations.
        /// <para>表示设备树操作的事务范围。</para>
        /// </summary>
        public class TransactionScope : IDisposable
        {
            private readonly DeviceTree _deviceTree;
            private readonly DeviceTree _snapshot;
            private bool _committed;
            private bool _disposed;

            /// <summary>
            /// Initializes a new instance of the TransactionScope class.
            /// <para>初始化TransactionScope类的新实例。</para>
            /// </summary>
            /// <param name="deviceTree">The device tree to operate on.<para>要操作的设备树。</para></param>
            public TransactionScope(DeviceTree deviceTree)
            {
                _deviceTree = deviceTree;

                var dtbData = deviceTree.ToDtb();
                _snapshot = DeviceTree.FromDtb(dtbData);

                _deviceTree.BeginBatchUpdate();
            }

            /// <summary>
            /// Commits the transaction.
            /// <para>提交事务。</para>
            /// </summary>
            public void Commit()
            {
                if (_disposed)
                    throw new ObjectDisposedException(nameof(TransactionScope));

                _committed = true;
                _deviceTree.EndBatchUpdate();
            }

            /// <summary>
            /// Rolls back the transaction to the original state.
            /// <para>将事务回滚到原始状态。</para>
            /// </summary>
            public void Rollback()
            {
                if (_disposed)
                    throw new ObjectDisposedException(nameof(TransactionScope));

                if (!_committed)
                {

                    var snapshotData = _snapshot.ToDtb();
                    var restoredTree = DeviceTree.FromDtb(snapshotData);

                    _deviceTree.Root.ClearChildren();
                    _deviceTree.Root.ClearProperties();

                    foreach (var child in restoredTree.Root.Children)
                    {
                        _deviceTree.Root.AddChild(child);
                    }

                    foreach (var property in restoredTree.Root.Properties)
                    {
                        _deviceTree.Root.SetProperty(property.Name, property.Value.ToArray());
                    }

                    _deviceTree.Version = restoredTree.Version;
                    _deviceTree.BootCpuId = restoredTree.BootCpuId;
                    _deviceTree.MemoryReservations.Clear();
                    _deviceTree.MemoryReservations.AddRange(restoredTree.MemoryReservations);
                }
            }

            /// <summary>
            /// Releases resources and rolls back if not committed.
            /// <para>释放资源，如果未提交则回滚。</para>
            /// </summary>
            public void Dispose()
            {
                if (!_disposed)
                {
                    if (!_committed)
                    {
                        Rollback();
                    }

                    _disposed = true;
                }
            }
        }

        /// <summary>
        /// Provides error information for debugging and logging.
        /// <para>提供用于调试和日志记录的错误信息。</para>
        /// </summary>
        public class ErrorInfo
        {
            /// <summary>
            /// Gets the error code.
            /// <para>获取错误代码。</para>
            /// </summary>
            public FdtErrorCode ErrorCode { get; }

            /// <summary>
            /// Gets the error message.
            /// <para>获取错误消息。</para>
            /// </summary>
            public string Message { get; }

            /// <summary>
            /// Gets the node path where the error occurred, if applicable.
            /// <para>获取发生错误的节点路径（如适用）。</para>
            /// </summary>
            public string? NodePath { get; }

            /// <summary>
            /// Gets the property name where the error occurred, if applicable.
            /// <para>获取发生错误的属性名称（如适用）。</para>
            /// </summary>
            public string? PropertyName { get; }

            /// <summary>
            /// Gets the offset where the error occurred, if applicable.
            /// <para>获取发生错误的偏移量（如适用）。</para>
            /// </summary>
            public int? Offset { get; }

            /// <summary>
            /// Gets additional error information.
            /// <para>获取附加错误信息。</para>
            /// </summary>
            public IReadOnlyDictionary<string, object> AdditionalInfo { get; }

            /// <summary>
            /// Initializes a new instance of the ErrorInfo class.
            /// <para>初始化ErrorInfo类的新实例。</para>
            /// </summary>
            /// <param name="errorCode">The error code.<para>错误代码。</para></param>
            /// <param name="message">The error message.<para>错误消息。</para></param>
            /// <param name="nodePath">The node path.<para>节点路径。</para></param>
            /// <param name="propertyName">The property name.<para>属性名称。</para></param>
            /// <param name="offset">The offset.<para>偏移量。</para></param>
            /// <param name="additionalInfo">Additional information.<para>附加信息。</para></param>
            public ErrorInfo(FdtErrorCode errorCode, string message, string? nodePath = null, string? propertyName = null, int? offset = null, Dictionary<string, object>? additionalInfo = null)
            {
                ErrorCode = errorCode;
                Message = message;
                NodePath = nodePath;
                PropertyName = propertyName;
                Offset = offset;
                AdditionalInfo = additionalInfo ?? new Dictionary<string, object>();
            }

            /// <summary>
            /// Creates an ErrorInfo from an exception.
            /// <para>从异常创建ErrorInfo。</para>
            /// </summary>
            /// <param name="exception">The exception.<para>异常。</para></param>
            /// <returns>An ErrorInfo instance.<para>ErrorInfo实例。</para></returns>
            public static ErrorInfo FromException(Exception exception)
            {
                if (exception is DeviceTreeException deviceTreeException)
                {
                    var nodePath = (exception as NodeNotFoundException)?.NodePath ??
                                  (exception as PropertyNotFoundException)?.NodePath;
                    var propertyName = (exception as PropertyNotFoundException)?.PropertyName;
                    var offset = (exception as InvalidOffsetException)?.Offset;

                    return new ErrorInfo(
                        deviceTreeException.ErrorCode,
                        deviceTreeException.Message,
                        nodePath,
                        propertyName,
                        offset);
                }

                return new ErrorInfo(FdtErrorCode.Unknown, exception.Message);
            }

            /// <summary>
            /// Returns a string representation of the error information.
            /// <para>返回错误信息的字符串表示。</para>
            /// </summary>
            /// <returns>A string representation.<para>字符串表示。</para></returns>
            public override string ToString()
            {
                var parts = new List<string>
                {
                    $"ErrorCode: {ErrorCode}",
                    $"Message: {Message}"
                };

                if (!string.IsNullOrEmpty(NodePath))
                    parts.Add($"NodePath: {NodePath}");

                if (!string.IsNullOrEmpty(PropertyName))
                    parts.Add($"PropertyName: {PropertyName}");

                if (Offset.HasValue)
                    parts.Add($"Offset: {Offset}");

                if (AdditionalInfo.Count > 0)
                    parts.Add($"AdditionalInfo: {string.Join(", ", AdditionalInfo)}");

                return string.Join(" | ", parts);
            }
        }
    }
}
