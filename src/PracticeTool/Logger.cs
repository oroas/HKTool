using System;
using System.IO;
using UScene = UnityEngine.SceneManagement;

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
            Write("INFO", message);
        }

        public static void LogWarn(string message)
        {
            Write("WARN", message);
        }

        public static void LogError(string message, Exception ex)
        {
            Write("ERROR", message + (ex != null ? "\n" + ex.ToString() : ""));
        }

        public static void LogError(string message)
        {
            LogError(message, null);
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (_lock)
                {
                    string scene = "";
                    try { scene = UScene.SceneManager.GetActiveScene().name; } catch { }
                    string ctx = string.IsNullOrEmpty(scene) ? "" : " [" + scene + "]";
                    string line = "[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] [" + level + "]" + ctx + " " + message + "\n";
                    File.AppendAllText(_logPath, line);
                    UnityEngine.Debug.Log("[" + level + "]" + ctx + " " + message);
                }
            }
            catch { /* don't crash the game over logging */ }
        }
    }
}
