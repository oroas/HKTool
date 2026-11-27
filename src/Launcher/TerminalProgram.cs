using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace HKPracticeToolLauncher
{
    static class TerminalProgram
    {
        private const string TOOL_DLL = "HKPracticeTool.dll";

        private static readonly Dictionary<string, string> AreaScenes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "dirtmouth", "Town" },
            { "crossroads", "Crossroads_01" },
            { "forgotten crossroads", "Crossroads_01" },
            { "greenpath", "Fungus1_01" },
            { "fog canyon", "Fungus3_01" },
            { "fungal wastes", "Fungus2_01" },
            { "city of tears", "Ruins1_01" },
            { "city", "Ruins1_01" },
            { "crystal peak", "Mines_01" },
            { "peak", "Mines_01" },
            { "resting grounds", "RestingGrounds_02" },
            { "royal waterways", "Waterways_01" },
            { "waterways", "Waterways_01" },
            { "ancient basin", "Abyss_04" },
            { "basin", "Abyss_04" },
            { "kingdoms edge", "Deepnest_East_01" },
            { "kingdom's edge", "Deepnest_East_01" },
            { "deepnest", "Deepnest_01" },
            { "queens gardens", "Fungus3_34" },
            { "queen's gardens", "Fungus3_34" },
            { "howling cliffs", "Cliffs_01" },
            { "cliffs", "Cliffs_01" },
            { "white palace", "White_Palace_01" },
            { "palace", "White_Palace_01" },
            { "godhome", "GG_Atrium" },
            { "abyss", "Abyss_06_Core" },
            { "hive", "Hive_01" }
        };

        static void Main(string[] args)
        {
            Console.Title = "Hollownest Terminal";
            PrintBanner();

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string dllPath = Path.Combine(baseDir, TOOL_DLL);
            string cmdPath = Path.Combine(baseDir, "HKPracticeTool.cmd");

            if (!File.Exists(dllPath))
            {
                Console.WriteLine("[!] Missing " + TOOL_DLL + " in " + baseDir);
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                return;
            }

            Process proc = AttachOrWaitForGame();
            if (proc == null) return;

            Console.WriteLine("[*] Injecting " + TOOL_DLL + " into hollow_knight.exe (PID " + proc.Id + ")...");
            string error;
            if (!MonoInjector.Inject(proc, dllPath, "HKPracticeTool", "Entrypoint", "Main", out error))
            {
                Console.WriteLine("[!] Injection failed: " + error);
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                return;
            }

            Console.WriteLine("[+] Injected! Type 'help' for commands.\n");

            while (true)
            {
                Console.Write("hollownest> ");
                string input = Console.ReadLine();
                if (input == null) break;
                input = input.Trim();
                if (input.Length == 0) continue;

                if (string.Equals(input, "exit", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(input, "quit", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                if (string.Equals(input, "help", StringComparison.OrdinalIgnoreCase))
                {
                    PrintHelp();
                    continue;
                }

                if (input.StartsWith("help ", StringComparison.OrdinalIgnoreCase))
                {
                    PrintCommandHelp(input.Substring(5).Trim());
                    continue;
                }

                if (string.Equals(input, "logs", StringComparison.OrdinalIgnoreCase))
                {
                    PrintLogs(baseDir);
                    continue;
                }

                if (input.StartsWith("warp ", StringComparison.OrdinalIgnoreCase))
                {
                    string area = input.Substring(5).Trim();
                    string scene;
                    if (AreaScenes.TryGetValue(area, out scene))
                    {
                        File.WriteAllText(cmdPath, "warp " + scene);
                        Console.WriteLine("[*] Warping to " + area + " (" + scene + ")...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Unknown area: '" + area + "'. Type 'help' to see areas.");
                    }
                    continue;
                }

                Console.WriteLine("[!] Unknown command. Type 'help' for commands.");
            }
        }

        private static Process AttachOrWaitForGame()
        {
            Process[] procs = Process.GetProcessesByName("hollow_knight");
            if (procs.Length > 0)
            {
                return procs[0];
            }

            Console.WriteLine("[*] Waiting for hollow_knight.exe to start...");
            while (true)
            {
                procs = Process.GetProcessesByName("hollow_knight");
                if (procs.Length > 0)
                {
                    Thread.Sleep(2500);
                    return procs[0];
                }
                Thread.Sleep(500);
            }
        }

        private static void PrintBanner()
        {
            Console.WriteLine(@"
 _   _       _ _                               _     _                      _             _ 
| | | | ___ | | | _____      ___ __   ___  ___| |_  | |_ ___ _ __ _ __ ___ (_)_ __   __ _| |
| |_| |/ _ \| | |/ _ \ \ /\ / / '_ \ / _ \/ __| __| | __/ _ \ '__| '_ ` _ \| | '_ \ / _` | |
|  _  | (_) | | | (_) \ V  V /| | | |  __/\__ \ |_  | ||  __/ |  | | | | | | | | | | (_| | |
|_| |_|\___/|_|_|\___/ \_/\_/ |_| |_|\___||___/\__|  \__\___|_|  |_| |_| |_|_|_| |_|\__,_|_|
");
        }

        private static void PrintHelp()
        {
            Console.WriteLine("Commands:");
            Console.WriteLine("  warp <area>      - Warp to the start of an area");
            Console.WriteLine("  logs             - Show recent logs and errors");
            Console.WriteLine("  help <command>   - Show details for a specific command");
            Console.WriteLine("  exit             - Close terminal");
        }

        private static void PrintCommandHelp(string cmd)
        {
            if (string.Equals(cmd, "warp", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: warp <area>");
                Console.WriteLine("Areas: " + string.Join(", ", new List<string>(AreaScenes.Keys).ToArray()));
            }
            else if (string.Equals(cmd, "logs", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: logs");
                Console.WriteLine("Displays recent entries and any errors/warnings from HKPracticeTool.log.");
            }
            else
            {
                Console.WriteLine("[!] No detailed help for '" + cmd + "'.");
            }
        }

        private static void PrintLogs(string baseDir)
        {
            string logPath = Path.Combine(baseDir, "HKPracticeTool.log");
            if (!File.Exists(logPath))
            {
                Console.WriteLine("[!] No log file found at " + logPath);
                return;
            }

            string[] lines = File.ReadAllLines(logPath);
            var errors = new List<string>();
            foreach (string line in lines)
            {
                if (line.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("WARNING", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("FATAL", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errors.Add(line);
                }
            }

            Console.WriteLine("--- Errors & Warnings (" + errors.Count + ") ---");
            if (errors.Count == 0)
            {
                Console.WriteLine("  (none)");
            }
            else
            {
                int startErr = Math.Max(0, errors.Count - 15);
                for (int i = startErr; i < errors.Count; i++)
                    Console.WriteLine("  " + errors[i]);
            }

            Console.WriteLine("\n--- Recent Logs ---");
            int start = Math.Max(0, lines.Length - 15);
            for (int i = start; i < lines.Length; i++)
                Console.WriteLine("  " + lines[i]);
        }
    }
}
