using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace WinSwitch.Services;

/// <summary>
/// Async debug logger. Enqueues messages to a bounded queue; a background thread
/// writes them to %LocalAppData%\WinSwitch\debug.log with a persistent StreamWriter.
/// All I/O errors are silently swallowed — safe to call from crash handlers.
/// </summary>
internal static class DebugLog
{
    public static bool Enabled { get; set; } = true;

    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WinSwitch", "debug.log");

    private static readonly BlockingCollection<string> _queue = new(boundedCapacity: 1024);
    private static StreamWriter? _writer;
    private static readonly Thread _writerThread;

    static DebugLog()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            var fs = new FileStream(LogPath, FileMode.Append, FileAccess.Write, FileShare.Read);
            _writer = new StreamWriter(fs) { AutoFlush = false };
        }
        catch
        {
            _writer = null;
        }

        _writerThread = new Thread(WriterLoop) { IsBackground = true, Name = "DebugLog.Writer" };
        _writerThread.Start();
    }

    public static void Log(string msg)
    {
        if (!Enabled || _writer == null) return;
        var line = $"{DateTime.Now:HH:mm:ss.fff} [tid={Environment.CurrentManagedThreadId}] {msg}";
        _queue.TryAdd(line);
    }

    public static void LogException(string context, Exception ex)
    {
        if (!Enabled || _writer == null) return;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"--- {context} EXCEPTION [{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] ---");
        sb.AppendLine($"Type:    {ex.GetType().FullName}");
        sb.AppendLine($"Message: {ex.Message}");
        sb.AppendLine($"Stack:   {ex.StackTrace}");
        if (ex.InnerException != null)
        {
            sb.AppendLine($"Inner:   {ex.InnerException.GetType().FullName}: {ex.InnerException.Message}");
            sb.AppendLine($"         {ex.InnerException.StackTrace}");
        }
        sb.AppendLine($"Process: {Environment.ProcessId}, Arch: {RuntimeInformation.ProcessArchitecture}");
        sb.AppendLine($"OS:      {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
        sb.AppendLine("---");
        _queue.TryAdd(sb.ToString());
    }

    private static void WriterLoop()
    {
        while (true)
        {
            try
            {
                if (!_queue.TryTake(out var msg, 500))
                {
                    _writer?.Flush();
                    continue;
                }

                _writer?.WriteLine(msg);

                while (_queue.TryTake(out var extra, 0))
                    _writer?.WriteLine(extra);

                _writer?.Flush();
            }
            catch
            {
                // best effort — never crash the writer thread
            }
        }
    }
}
