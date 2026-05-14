using System.Text;

namespace FirmwareKit.DT.Formatting
{
    internal static class AsyncFileHelper
    {
        public static async Task<byte[]> ReadAllBytesAsync(string path, CancellationToken cancellationToken)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
            var buffer = new byte[stream.Length];
            await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false);
            return buffer;
        }

        public static async Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken)
        {
            using var stream = new StreamReader(path, Encoding.UTF8);
            return await stream.ReadToEndAsync().ConfigureAwait(false);
        }

        public static async Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken)
        {
            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous);
            await stream.WriteAsync(bytes, 0, bytes.Length, cancellationToken).ConfigureAwait(false);
        }

        public static async Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken)
        {
            using var stream = new StreamWriter(path, false, Encoding.UTF8);
            await stream.WriteAsync(content).ConfigureAwait(false);
        }
    }
}
