using System;
using System.IO;

namespace WeText.utils;

public enum LogLevel { Info, Warning, Error }

public static class Logger
{
    private static readonly string _filePath = "wetext.log";
    private static readonly object _lock = new object();
    
    public static void Log(LogLevel level, string message)
    {
        string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level.ToString().ToUpper()}] {message}";

        lock (_lock)
        {
            Console.ForegroundColor = level switch
            {
                LogLevel.Warning => ConsoleColor.Yellow,
                LogLevel.Error => ConsoleColor.Red,
                _ => ConsoleColor.Gray
            };
            Console.WriteLine(logEntry);
            Console.ResetColor();

            File.AppendAllText(_filePath, logEntry + Environment.NewLine);
        }
    }
    
    public static void Info(string message) => Log(LogLevel.Info, message);
    public static void Warning(string message) => Log(LogLevel.Warning, message);
    
    public static void Error(string message, Exception? ex = null)
    {
        string fullMessage = ex != null ? $"{message} | Exception: {ex.Message}\n{ex.StackTrace}" : message;
        Log(LogLevel.Error, fullMessage);
    }
}