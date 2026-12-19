using System;
using System.IO;

namespace WeText.utils;

public enum LogLevel { Info, Warning, Error }

public static class Logger
{
    private static readonly string _filePath = "wetext.log";
    private static readonly object _lock = new();

    public static bool ConsoleOutputEnabled { get; set; } = true;
    
    public static event Action<string>? OnLog;

    public static ContextLogger For(string context) => new(context.ToLowerInvariant());

    public static ContextLogger For<T>()
    {
        string? ns = typeof(T).Namespace;
        string context = ns?.Split('.') is { Length: >= 2 } parts
            ? parts[1].ToLowerInvariant()
            : "main";

        return new ContextLogger(context);
    }

    public static void Log(LogLevel level, string context, string message)
    {
        string prefix = string.IsNullOrWhiteSpace(context) ? "" : $"[{context}] ";
        string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level.ToString().ToUpper()}] {prefix}{message}";

        lock (_lock)
        {
            if (ConsoleOutputEnabled)
            {
                Console.ForegroundColor = level switch
                {
                    LogLevel.Warning => ConsoleColor.Yellow,
                    LogLevel.Error => ConsoleColor.Red,
                    _ => ConsoleColor.Gray
                };
                Console.WriteLine(logEntry);
                Console.ResetColor();
            }

            File.AppendAllText(_filePath, logEntry + Environment.NewLine);
            OnLog?.Invoke(logEntry);
        }
    }

    public static void Info(string message) => Log(LogLevel.Info, "", message);
    public static void Warning(string message) => Log(LogLevel.Warning, "", message);
    public static void Error(string message, Exception? ex = null) =>
        Log(LogLevel.Error, "", FormatError(message, ex));

    internal static string FormatError(string message, Exception? ex) =>
        ex != null ? $"{message} | Exception: {ex.Message}\n{ex.StackTrace}" : message;
}

public readonly struct ContextLogger(string context)
{
    public void Info(string message) => Logger.Log(LogLevel.Info, context, message);
    public void Warning(string message) => Logger.Log(LogLevel.Warning, context, message);
    public void Error(string message, Exception? ex = null) =>
        Logger.Log(LogLevel.Error, context, Logger.FormatError(message, ex));
}