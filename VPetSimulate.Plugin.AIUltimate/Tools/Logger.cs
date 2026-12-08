using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using LinePutScript.Localization.WPF;

namespace VPetSimulator.Plugin.AIUltimate.Tools
{
    public static class Logger
    {

        private static readonly string LogDirectory = Path.Combine(Environment.CurrentDirectory, "AIUltimate_Logs");
        private static readonly string LogFilePath = Path.Combine(LogDirectory, $"Log_{DateTime.Now:yyyyMMdd}.txt");
        private static readonly object _lock = new object();

        static Logger()
        {
            try
            {
                if (!Directory.Exists(LogDirectory))
                    Directory.CreateDirectory(LogDirectory);
            }
            catch {  }
        }

        public static void Info(string message)
        {
            WriteLog("INFO", message, ConsoleColor.Gray);
        }

        public static void Warn(string message)
        {
            WriteLog("WARN", message, ConsoleColor.Yellow);
        }

        public static void Error(string message, Exception ex = null)
        {
            string errorMsg = ex == null ? message : "{0} - 异常信息: {1}".Translate(message, ex.Message);
            WriteLog("ERROR", errorMsg, ConsoleColor.Red);

            if (ex != null && !string.IsNullOrEmpty(ex.StackTrace))
            {
                WriteLog("STACK", ex.StackTrace, ConsoleColor.DarkRed);
            }
        }

        private static void WriteLog(string level, string message, ConsoleColor color)
        {

            Debug.WriteLine($"[{level}] {message}");

            string logLine = $"[{DateTime.Now:HH:mm:ss.fff}] [{level}] [ThreadID:{Thread.CurrentThread.ManagedThreadId}] {message}";

            lock (_lock)
            {
                try
                {
                    File.AppendAllText(LogFilePath, logLine + Environment.NewLine);
                }
                catch
                {

                }
            }
        }
    }
}