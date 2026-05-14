using FirmwareKit.DT.Models;

namespace FirmwareKit.DTOverlay.Models
{
    /// <summary>
    /// Thrown when a Device Tree overlay cannot be applied.
    /// <para>当设备树叠加层无法应用时抛出。</para>
    /// </summary>
    public class OverlayException : DeviceTreeException
    {
        /// <summary>
        /// Initializes a new instance with a message.
        /// <para>使用消息初始化新实例。</para>
        /// </summary>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        public OverlayException(string message) : base(message, FdtErrorCode.BadOverlay) { }

        /// <summary>
        /// Initializes a new instance with a message and inner exception.
        /// <para>使用消息和内部异常初始化新实例。</para>
        /// </summary>
        /// <param name="message">The error message.<para>错误消息。</para></param>
        /// <param name="innerException">The inner exception.<para>内部异常。</para></param>
        public OverlayException(string message, Exception innerException) : base(message, FdtErrorCode.BadOverlay, innerException) { }
    }

}
