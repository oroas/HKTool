using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace HKPracticeToolLauncher
{
    static class TerminalProgram
    {
        private const string TOOL_DLL = "HKPracticeTool.dll";

        private static readonly List<string> _history = new List<string>();

        private static readonly string[] CommandNames = new string[]
        {
            "warp", "maxhealth", "health", "speed", "geo", "spawn",
            "give", "charm", "slash", "reach", "bench", "die",
            "explosion", "meow", "fly", "godmode", "clear", "logs", "help", "exit"
        };

        private static readonly string[] SpawnableEnemies = new string[]
        {
            // non-boss
            "crawlid", "vengefly", "aspid", "primal aspid", "leaping husk", "husk", "hornhead",
            "squit", "obble", "mosskin", "moss walker", "hopper", "great hopper", "mantis",
            "mantis warrior", "belfly", "crystal hunter", "crystal crawler", "flukefey", "flukemon",
            "shrumal warrior", "shrumal ogre", "lightseed", "glimmerback", "shadow creeper",
            "deephunter", "fool", "battle obble", "hive soldier", "hive guardian",
            "moss charger", "gorgeous husk",
            // bosses
            "hornet", "hornet 2", "false knight", "broken vessel", "soul master",
            "dung defender", "nosk", "collector", "traitor lord", "failed champion",
            "grimm", "nightmare grimm", "flukemarm", "brooding mawlek", "uumuu",
            "hive knight", "crystal guardian", "enraged guardian", "gruz mother", "oblobbles"
        };

        // area alias -> "SceneName|GateName"
        private static readonly Dictionary<string, string> AreaScenes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "dirtmouth",           "Town|door_sly" },
            { "crossroads",         "Crossroads_01|left1" },
            { "forgotten crossroads","Crossroads_01|left1" },
            { "greenpath",          "Fungus1_01|left1" },
            { "fog canyon",         "Fungus3_01|left1" },
            { "fungal wastes",      "Fungus2_01|left1" },
            { "city of tears",      "Ruins1_01|left1" },
            { "city",               "Ruins1_01|left1" },
            { "crystal peak",       "Mines_01|left1" },
            { "peak",               "Mines_01|left1" },
            { "resting grounds",    "RestingGrounds_02|left1" },
            { "royal waterways",    "Waterways_01|top1" },
            { "waterways",          "Waterways_01|top1" },
            { "ancient basin",      "Abyss_04|left1" },
            { "basin",              "Abyss_04|left1" },
            { "kingdoms edge",      "Deepnest_East_01|left1" },
            { "kingdom's edge",     "Deepnest_East_01|left1" },
            { "deepnest",           "Deepnest_01|left1" },
            { "queens gardens",     "Fungus3_34|left1" },
            { "queen's gardens",    "Fungus3_34|left1" },
            { "howling cliffs",     "Cliffs_01|left1" },
            { "cliffs",             "Cliffs_01|left1" },
            { "white palace",       "White_Palace_01|left1" },
            { "palace",             "White_Palace_01|left1" },
            { "godhome",            "GG_Atrium|door1" },
            { "abyss",              "Abyss_06_Core|left1" },
            { "hive",               "Hive_01|left1" }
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
                string input = ReadLineWithHistoryAndTab("hollownest> ");
                if (input == null) break;
                input = input.Trim();
                if (input.Length == 0) continue;
                if (_history.Count == 0 || !string.Equals(_history[_history.Count - 1], input, StringComparison.Ordinal))
                    _history.Add(input);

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
                    PrintLogs(baseDir, false);
                    continue;
                }

                if (string.Equals(input, "logs all", StringComparison.OrdinalIgnoreCase))
                {
                    PrintLogs(baseDir, true);
                    continue;
                }

                if (string.Equals(input, "clear", StringComparison.OrdinalIgnoreCase))
                {
                    Console.Clear();
                    PrintBanner();
                    continue;
                }

                if (input.StartsWith("warp ", StringComparison.OrdinalIgnoreCase))
                {
                    string area = input.Substring(5).Trim();
                    string sceneGate;
                    if (AreaScenes.TryGetValue(area, out sceneGate))
                    {
                        File.WriteAllText(cmdPath, "warp " + sceneGate);
                        string scene = sceneGate.Split('|')[0];
                        Console.WriteLine("[*] Warping to " + area + " (" + scene + ")...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Unknown area: '" + area + "'. Type 'help warp' to see areas.");
                    }
                    continue;
                }

                if (input.StartsWith("maxhealth ", StringComparison.OrdinalIgnoreCase))
                {
                    int amount;
                    if (int.TryParse(input.Substring(10).Trim(), out amount) && amount >= 1)
                    {
                        File.WriteAllText(cmdPath, "maxhealth " + amount);
                        Console.WriteLine("[*] Setting max health to " + amount + "...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: maxhealth <1 or higher>");
                    }
                    continue;
                }

                if (input.StartsWith("health ", StringComparison.OrdinalIgnoreCase))
                {
                    int value;
                    if (int.TryParse(input.Substring(7).Trim(), out value) && value >= 0)
                    {
                        File.WriteAllText(cmdPath, "health " + value);
                        Console.WriteLine("[*] Setting current health to " + value + "...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: health <number>");
                    }
                    continue;
                }

                if (input.StartsWith("speed ", StringComparison.OrdinalIgnoreCase))
                {
                    float mult;
                    if (float.TryParse(input.Substring(6).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out mult) && mult > 0f)
                    {
                        File.WriteAllText(cmdPath, "speed " + mult.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        Console.WriteLine("[*] Setting movement speed to " + mult + "x...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: speed <multiplier> (e.g. 1, 1.5, 2)");
                    }
                    continue;
                }

                if (input.StartsWith("geo ", StringComparison.OrdinalIgnoreCase))
                {
                    int delta;
                    if (int.TryParse(input.Substring(4).Trim(), out delta) && delta != 0)
                    {
                        File.WriteAllText(cmdPath, "geo " + delta);
                        Console.WriteLine(delta > 0 ? "[*] Adding " + delta + " geo..." : "[*] Removing " + (-delta) + " geo...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: geo <amount> (e.g. geo 500 or geo -100)");
                    }
                    continue;
                }

                if (input.StartsWith("spawn ", StringComparison.OrdinalIgnoreCase))
                {
                    string enemy = input.Substring(6).Trim();
                    if (enemy.Length > 0)
                    {
                        File.WriteAllText(cmdPath, "spawn " + enemy);
                        Console.WriteLine("[*] Spawning '" + enemy + "'...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: spawn <enemy>");
                    }
                    continue;
                }

                if (string.Equals(input, "godmode", StringComparison.OrdinalIgnoreCase))
                {
                    File.WriteAllText(cmdPath, "godmode");
                    Console.WriteLine("[*] Toggling invincibility...");
                    continue;
                }

                if (string.Equals(input, "bench", StringComparison.OrdinalIgnoreCase))
                {
                    File.WriteAllText(cmdPath, "bench");
                    Console.WriteLine("[*] Warping to nearest bench...");
                    continue;
                }

                if (string.Equals(input, "die", StringComparison.OrdinalIgnoreCase))
                {
                    File.WriteAllText(cmdPath, "die");
                    Console.WriteLine("[*] Killing player...");
                    continue;
                }

                if (string.Equals(input, "explosion", StringComparison.OrdinalIgnoreCase))
                {
                    File.WriteAllText(cmdPath, "explosion");
                    Console.WriteLine("[*] Triggering explosion...");
                    continue;
                }

                if (string.Equals(input, "meow", StringComparison.OrdinalIgnoreCase))
                {
                    File.WriteAllText(cmdPath, "meow");
                    Console.WriteLine("[*] Meow! Spawning 100 crawlers...");
                    continue;
                }

                if (string.Equals(input, "fly", StringComparison.OrdinalIgnoreCase))
                {
                    File.WriteAllText(cmdPath, "fly");
                    Console.WriteLine("[*] Toggling flight...");
                    continue;
                }

                if (input.StartsWith("give ", StringComparison.OrdinalIgnoreCase))
                {
                    string item = input.Substring(5).Trim();
                    if (item.Length > 0)
                    {
                        File.WriteAllText(cmdPath, "give " + item);
                        Console.WriteLine("[*] Giving '" + item + "'...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: give <item> [amount]");
                    }
                    continue;
                }

                if (input.StartsWith("charm ", StringComparison.OrdinalIgnoreCase))
                {
                    string arg = input.Substring(6).Trim();
                    if (arg.Length > 0)
                    {
                        File.WriteAllText(cmdPath, "charm " + arg);
                        Console.WriteLine("[*] Updating charms (" + arg + ")...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: charm <give|equip|unequip> <name|all>");
                    }
                    continue;
                }

                if (input.StartsWith("slash ", StringComparison.OrdinalIgnoreCase))
                {
                    float mult;
                    if (float.TryParse(input.Substring(6).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out mult) && mult > 0f)
                    {
                        File.WriteAllText(cmdPath, "slash " + mult.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        Console.WriteLine("[*] Setting slash speed to " + mult + "x...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: slash <multiplier> (e.g. 1, 1.5, 2)");
                    }
                    continue;
                }

                if (input.StartsWith("reach ", StringComparison.OrdinalIgnoreCase))
                {
                    float mult;
                    if (float.TryParse(input.Substring(6).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out mult) && mult > 0f)
                    {
                        File.WriteAllText(cmdPath, "reach " + mult.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        Console.WriteLine("[*] Setting nail reach to " + mult + "x...");
                    }
                    else
                    {
                        Console.WriteLine("[!] Usage: reach <multiplier> (e.g. 1, 1.5, 2)");
                    }
                    continue;
                }

                Console.WriteLine("[!] Unknown command. Type 'help' for commands.");
            }
        }

        private static string ReadLineWithHistoryAndTab(string prompt)
        {
            Console.Write(prompt);
            var buf = new StringBuilder();
            int cursor = 0;
            int histIdx = _history.Count;
            string savedCurrent = "";

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return buf.ToString();
                }
                else if (key.Key == ConsoleKey.Backspace)
                {
                    if (cursor > 0)
                    {
                        buf.Remove(cursor - 1, 1);
                        cursor--;
                        RedrawLine(prompt, buf.ToString(), cursor);
                    }
                }
                else if (key.Key == ConsoleKey.Delete)
                {
                    if (cursor < buf.Length)
                    {
                        buf.Remove(cursor, 1);
                        RedrawLine(prompt, buf.ToString(), cursor);
                    }
                }
                else if (key.Key == ConsoleKey.LeftArrow)
                {
                    if (cursor > 0) { cursor--; Console.CursorLeft--; }
                }
                else if (key.Key == ConsoleKey.RightArrow)
                {
                    if (cursor < buf.Length) { cursor++; Console.CursorLeft++; }
                }
                else if (key.Key == ConsoleKey.Home)
                {
                    cursor = 0;
                    Console.CursorLeft = prompt.Length;
                }
                else if (key.Key == ConsoleKey.End)
                {
                    cursor = buf.Length;
                    Console.CursorLeft = prompt.Length + buf.Length;
                }
                else if (key.Key == ConsoleKey.UpArrow)
                {
                    if (_history.Count == 0) continue;
                    if (histIdx == _history.Count) savedCurrent = buf.ToString();
                    if (histIdx > 0)
                    {
                        histIdx--;
                        buf.Clear();
                        buf.Append(_history[histIdx]);
                        cursor = buf.Length;
                        RedrawLine(prompt, buf.ToString(), cursor);
                    }
                }
                else if (key.Key == ConsoleKey.DownArrow)
                {
                    if (_history.Count == 0) continue;
                    if (histIdx < _history.Count - 1)
                    {
                        histIdx++;
                        buf.Clear();
                        buf.Append(_history[histIdx]);
                        cursor = buf.Length;
                        RedrawLine(prompt, buf.ToString(), cursor);
                    }
                    else if (histIdx == _history.Count - 1)
                    {
                        histIdx = _history.Count;
                        buf.Clear();
                        buf.Append(savedCurrent);
                        cursor = buf.Length;
                        RedrawLine(prompt, buf.ToString(), cursor);
                    }
                }
                else if (key.Key == ConsoleKey.Tab)
                {
                    HandleTabComplete(prompt, buf, ref cursor);
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    buf.Insert(cursor, key.KeyChar);
                    cursor++;
                    RedrawLine(prompt, buf.ToString(), cursor);
                }
            }
        }

        private static void RedrawLine(string prompt, string text, int cursor)
        {
            int top = Console.CursorTop;
            Console.SetCursorPosition(0, top);
            int width = Console.WindowWidth - 1;
            string line = prompt + text;
            if (line.Length < width) line = line.PadRight(width);
            Console.Write(line);
            Console.SetCursorPosition(Math.Min(prompt.Length + cursor, width), top);
        }

        private static void HandleTabComplete(string prompt, StringBuilder buf, ref int cursor)
        {
            string current = buf.ToString();
            int spaceIdx = current.IndexOf(' ');

            string prefix;
            string basePart;
            IEnumerable<string> candidates;

            if (spaceIdx < 0)
            {
                basePart = "";
                prefix = current;
                candidates = CommandNames;
            }
            else
            {
                string cmd = current.Substring(0, spaceIdx);
                basePart = current.Substring(0, spaceIdx + 1);
                prefix = current.Substring(spaceIdx + 1);

                if (string.Equals(cmd, "help", StringComparison.OrdinalIgnoreCase))
                    candidates = CommandNames;
                else if (string.Equals(cmd, "warp", StringComparison.OrdinalIgnoreCase))
                    candidates = AreaScenes.Keys;
                else if (string.Equals(cmd, "spawn", StringComparison.OrdinalIgnoreCase))
                    candidates = SpawnableEnemies;
                else if (string.Equals(cmd, "charm", StringComparison.OrdinalIgnoreCase))
                    candidates = new string[] { "give ", "equip ", "unequip ", "equip all", "give all", "unequip all" };
                else
                    return;
            }

            var matches = new List<string>();
            foreach (string c in candidates)
            {
                if (c.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    matches.Add(c);
            }

            if (matches.Count == 0) return;

            if (matches.Count == 1)
            {
                buf.Clear();
                buf.Append(basePart + matches[0]);
                if (spaceIdx < 0)
                {
                    string m = matches[0];
                    if (m != "godmode" && m != "bench" && m != "die" && m != "explosion" &&
                        m != "meow" && m != "fly" && m != "clear" && m != "logs" && m != "exit")
                        buf.Append(' ');
                }
                cursor = buf.Length;
                RedrawLine(prompt, buf.ToString(), cursor);
                return;
            }

            // Find longest common prefix
            string common = matches[0];
            for (int i = 1; i < matches.Count; i++)
            {
                int len = 0;
                int max = Math.Min(common.Length, matches[i].Length);
                while (len < max && char.ToLowerInvariant(common[len]) == char.ToLowerInvariant(matches[i][len]))
                    len++;
                common = common.Substring(0, len);
            }

            if (common.Length > prefix.Length)
            {
                buf.Clear();
                buf.Append(basePart + common);
                cursor = buf.Length;
                RedrawLine(prompt, buf.ToString(), cursor);
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine("  " + string.Join("  ", matches.ToArray()));
                RedrawLine(prompt, buf.ToString(), cursor);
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
            Console.WriteLine("Commands (Tab to autocomplete, Up/Down for history):");
            Console.WriteLine("  World:");
            Console.WriteLine("    warp <area>          - Teleport to an area");
            Console.WriteLine("    bench                - Teleport and sit at the nearest bench");
            Console.WriteLine("    fly                  - Toggle flight");
            Console.WriteLine("  Player & Combat:");
            Console.WriteLine("    maxhealth <num>      - Set max masks (min 1)");
            Console.WriteLine("    health <num>         - Set current masks");
            Console.WriteLine("    speed <mult>         - Set movement speed");
            Console.WriteLine("    slash <mult>         - Set nail swing speed");
            Console.WriteLine("    reach <mult>         - Set nail reach");
            Console.WriteLine("    godmode              - Toggle invincibility");
            Console.WriteLine("    die                  - Kill the player");
            Console.WriteLine("  Items & Charms:");
            Console.WriteLine("    geo <amount>         - Add or remove geo");
            Console.WriteLine("    give <item> [amt]    - Give an ability, key, or item");
            Console.WriteLine("    charm <subcmd>       - Give, equip, or unequip charms");
            Console.WriteLine("  Spawning & Fun:");
            Console.WriteLine("    spawn <enemy>        - Spawn an enemy or boss");
            Console.WriteLine("    explosion            - Trigger an explosion");
            Console.WriteLine("    meow                 - Play a meow and spawn 100 crawlers");
            Console.WriteLine("  Terminal:");
            Console.WriteLine("    logs [all]           - Show recent logs and errors");
            Console.WriteLine("    clear                - Clear the screen");
            Console.WriteLine("    help <command>       - Show details and examples for a command");
            Console.WriteLine("    exit / quit          - Close terminal");
        }

        private static void PrintCommandHelp(string cmd)
        {
            if (string.Equals(cmd, "warp", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: warp <area>");
                Console.WriteLine("Warps to the area's natural entrance (door/gate).");
                Console.WriteLine("Areas: " + string.Join(", ", new List<string>(AreaScenes.Keys).ToArray()));
            }
            else if (string.Equals(cmd, "maxhealth", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: maxhealth <value>");
                Console.WriteLine("Sets max health to <value> masks (minimum 1). HUD rebuilds to show all masks.");
            }
            else if (string.Equals(cmd, "health", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: health <value>");
                Console.WriteLine("Sets current health to <value> masks and updates the HUD.");
            }
            else if (string.Equals(cmd, "speed", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: speed <multiplier>");
                Console.WriteLine("Multiplies run/walk speed (e.g. speed 1.5 or speed 1 to reset).");
            }
            else if (string.Equals(cmd, "geo", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: geo <amount>");
                Console.WriteLine("Positive adds geo, negative removes (e.g. geo 500, geo -200).");
            }
            else if (string.Equals(cmd, "spawn", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: spawn <enemy>");
                Console.WriteLine("Enemies: " + string.Join(", ", SpawnableEnemies));
            }
            else if (string.Equals(cmd, "godmode", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: godmode");
                Console.WriteLine("Toggles invincibility. The knight takes no damage while active.");
            }
            else if (string.Equals(cmd, "give", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: give <item> [amount]");
                Console.WriteLine("Abilities:    dash, walljump, doublejump, superdash, shadowdash, acidarmour,");
                Console.WriteLine("              dreamnail, dreamgate, kingsbrand, lantern, trampass, ismastoken,");
                Console.WriteLine("              xunflower, godfinder, voidheart, map");
                Console.WriteLine("Nail Arts:    cyclone, dashslash, greatslash");
                Console.WriteLine("Keys:         simplekey [amt], citykey, lovekey, slykey, spakey,");
                Console.WriteLine("              waterwayskey, whitekey, menderkey");
                Console.WriteLine("Collectibles: paleore [amt], egg [amt], journal [amt], seal [amt],");
                Console.WriteLine("              idol [amt], arcaneegg [amt], nailupgrade <1-4>, soul [bars]");
                Console.WriteLine("Examples: give dash, give simplekey 3, give nailupgrade 4, give voidheart");
            }
            else if (string.Equals(cmd, "charm", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: charm <give|equip|unequip> <name|id|all>");
                Console.WriteLine("Updates charms right away without a bench.");
                Console.WriteLine("Variations:");
                Console.WriteLine("  charm give <name|id|all>     - Unlock charm(s)");
                Console.WriteLine("  charm equip <name|id|all>    - Unlock and equip charm(s)");
                Console.WriteLine("  charm unequip <name|id|all>  - Unequip charm(s)");
                Console.WriteLine("Examples: charm equip all, charm equip quick slash, charm equip 32, charm unequip all");
            }
            else if (string.Equals(cmd, "slash", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: slash <multiplier>");
                Console.WriteLine("Multiplies nail attack speed (e.g. slash 2 or slash 1 to reset).");
            }
            else if (string.Equals(cmd, "reach", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: reach <multiplier>");
                Console.WriteLine("Multiplies nail reach and slash size (e.g. reach 2 or reach 1 to reset).");
            }
            else if (string.Equals(cmd, "bench", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: bench");
                Console.WriteLine("Teleports you to the nearest bench and sits you down.");
            }
            else if (string.Equals(cmd, "die", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: die");
                Console.WriteLine("Kills the player immediately.");
            }
            else if (string.Equals(cmd, "explosion", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: explosion");
                Console.WriteLine("Executes a Belfly-style explosion at the player's position.");
            }
            else if (string.Equals(cmd, "meow", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: meow");
                Console.WriteLine("Plays a meow sound and spawns 100 crawlers right onto the player.");
            }
            else if (string.Equals(cmd, "fly", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: fly");
                Console.WriteLine("Toggles free 8-directional flight with a falling animation.");
            }
            else if (string.Equals(cmd, "clear", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: clear");
                Console.WriteLine("Clears the terminal screen.");
            }
            else if (string.Equals(cmd, "logs", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Usage: logs | logs all");
                Console.WriteLine("Shows errors, warnings, and recent log entries.");
                Console.WriteLine("Examples: logs, logs all");
            }
            else
            {
                Console.WriteLine("[!] No detailed help for '" + cmd + "'.");
            }
        }

        private static void PrintLogs(string baseDir, bool showAll)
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
                    line.IndexOf("WARN", StringComparison.OrdinalIgnoreCase) >= 0 ||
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
                int startErr = showAll ? 0 : Math.Max(0, errors.Count - 20);
                for (int i = startErr; i < errors.Count; i++)
                    WriteColoredLogLine("  " + errors[i]);
            }

            Console.WriteLine("\n--- " + (showAll ? "All" : "Recent") + " Logs (" + lines.Length + " total) ---");
            int start = showAll ? 0 : Math.Max(0, lines.Length - 25);
            for (int i = start; i < lines.Length; i++)
                WriteColoredLogLine("  " + lines[i]);
        }

        private static void WriteColoredLogLine(string line)
        {
            ConsoleColor prev = Console.ForegroundColor;
            if (line.IndexOf("[ERROR]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                line.IndexOf("FATAL", StringComparison.OrdinalIgnoreCase) >= 0)
                Console.ForegroundColor = ConsoleColor.Red;
            else if (line.IndexOf("[WARN]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     line.IndexOf("WARNING", StringComparison.OrdinalIgnoreCase) >= 0)
                Console.ForegroundColor = ConsoleColor.Yellow;
            else if (line.IndexOf("[CMD]", StringComparison.OrdinalIgnoreCase) >= 0)
                Console.ForegroundColor = ConsoleColor.Cyan;

            Console.WriteLine(line);
            Console.ForegroundColor = prev;
        }
    }
}
