namespace UHE.Core.Diagnostics;

/// <summary>Log severity levels.</summary>
public enum LogLevel
{
    Debug = 0,
    Info = 1,
    Warn = 2,
    Error = 3
}

/// <summary>A single log record.</summary>
/// <param name="Time">Local timestamp.</param>
/// <param name="Level">Severity.</param>
/// <param name="Category">Subsystem category (for example "Graphics", "Scripting").</param>
/// <param name="Message">Human readable message.</param>
public readonly record struct LogEntry(DateTime Time, LogLevel Level, string Category, string Message)
{
    /// <summary>Formats the entry for console output.</summary>
    public string Format() => $"[{Time:HH:mm:ss.fff}] [{Level.ToString().ToUpperInvariant()}] [{Category}] {Message}";
}

/// <summary>Process-wide logger with console output and an event for UI consoles.</summary>
public static class UheLog
{
    private static readonly object Sync = new();

    /// <summary>Messages below this level are dropped.</summary>
    public static LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

    /// <summary>Raised for every accepted log entry (may be called from any thread).</summary>
    public static event Action<LogEntry>? Logged;

    /// <summary>When false nothing is written to the console.</summary>
    public static bool WriteToConsole { get; set; } = true;

    /// <summary>Writes a debug message.</summary>
    public static void Debug(string category, string message) => Write(LogLevel.Debug, category, message);

    /// <summary>Writes an informational message.</summary>
    public static void Info(string category, string message) => Write(LogLevel.Info, category, message);

    /// <summary>Writes a warning.</summary>
    public static void Warn(string category, string message) => Write(LogLevel.Warn, category, message);

    /// <summary>Writes an error.</summary>
    public static void Error(string category, string message) => Write(LogLevel.Error, category, message);

    /// <summary>Writes an error with an exception.</summary>
    public static void Error(string category, string message, Exception exception) =>
        Write(LogLevel.Error, category, $"{message}: {exception.GetType().Name}: {exception.Message}");

    private static void Write(LogLevel level, string category, string message)
    {
        if (level < MinimumLevel)
        {
            return;
        }
        LogEntry entry = new(DateTime.Now, level, category, message);
        if (WriteToConsole)
        {
            lock (Sync)
            {
                ConsoleColor previous = Console.ForegroundColor;
                Console.ForegroundColor = level switch
                {
                    LogLevel.Debug => ConsoleColor.DarkGray,
                    LogLevel.Info => ConsoleColor.Gray,
                    LogLevel.Warn => ConsoleColor.Yellow,
                    LogLevel.Error => ConsoleColor.Red,
                    _ => previous
                };
                Console.WriteLine(entry.Format());
                Console.ForegroundColor = previous;
            }
        }
        Logged?.Invoke(entry);
    }
}
