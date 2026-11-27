using System;
using System.IO;

namespace HKPracticeTool
{
    public static class Logger
    {
        private static string _logPath;
        private static readonly object _lock = new object();

        public static void Init()
        {
            string dir = Path.GetDirectoryName(typeof(Logger).Assembly.Location);
            _logPath = Path.Combine(dir, "HKPracticeTool.log");
        
            File.WriteAllText(_logPath, "[" + DateTime.Now + "] HK Practice Tool log started\n");
        }

        public static void Log(string message)
        {
            try
            {
                lock (_lock)
                {
                    string line = "[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] " + message + "\n";
                    File.AppendAllText(_logPath, line);
                    UnityEngine.Debug.Log(message);
                }
            }
            catch { /* don't crash the game over logging */ }
        }

        public static void LogError(string message, Exception ex)
        {
            Log("[ERROR] " + message + (ex != null ? "\n" + ex.ToString() : ""));
        }

        public static void LogError(string message)
        {
            LogError(message, null);
        }
    }
}
