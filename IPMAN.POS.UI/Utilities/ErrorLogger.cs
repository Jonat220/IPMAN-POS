using System.IO;
using System.Text;

namespace IPMAN.POS.UI.Utilities;

public static class ErrorLogger
{
    private static readonly object SyncRoot = new();

    private static readonly string LogFolder =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "ShopMaster",
            "Logs");

    public static string LogFolderPath => LogFolder;

    public static void Log(
        Exception exception,
        string? context = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        try
        {
            string entry = BuildLogEntry(
                exception,
                context);

            lock (SyncRoot)
            {
                Directory.CreateDirectory(LogFolder);

                string logFile =
                    Path.Combine(
                        LogFolder,
                        $"ShopMaster_{DateTime.Now:yyyy-MM-dd}.log");

                File.AppendAllText(
                    logFile,
                    entry,
                    Encoding.UTF8);
            }
        }
        catch
        {
            // Logging must never crash the application.
        }
    }

    private static string BuildLogEntry(
        Exception exception,
        string? context)
    {
        return $"""
            ==================================================
            Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}
            Context: {context ?? "Unhandled application error"}
            Process: {Environment.ProcessId}
            Thread: {Environment.CurrentManagedThreadId}

            {exception}
            ==================================================

            """;
    }
}