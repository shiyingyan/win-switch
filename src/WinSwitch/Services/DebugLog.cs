using System.IO;
using System.Runtime.InteropServices;

namespace WinSwitch.Services;

/// <summary>
/// Synchronous debug logger. Writes to %LocalAppData%\WinSwitch\debug.log.
/// All I/O errors are silently swallowed — safe to call from crash handlers.
/// </summary>
internal static class DebugLog
{
    public static bool Enabled { get; set; } = true;

    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WinSwitch", "debug.log");

    public static void Log(string msg)
    {
        if (!Enabled) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath,
                $"{DateTime.Now:HH:mm:ss.fff} [tid={Environment.CurrentManagedThreadId}] {msg}\n");
        }
        catch { }
    }

    public static void LogException(string context, Exception ex)
    {
        if (!Enabled) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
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
            File.AppendAllText(LogPath, sb.ToString());
        }
        catch { }
    }
}
