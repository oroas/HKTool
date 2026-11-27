

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace HKPracticeToolLauncher
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm());
        }
    }

    public class LauncherForm : Form
    {
        private Button _btnFindGame;
        private Button _btnLaunch;
        private Button _btnInjectRunning;
        private Button _btnRemoveMod;
        private Label _lblGamePath;
        private Label _lblStatus;
        private ListBox _lstLog;
        private Panel _topBar;

        private string _gameDir = "";
        private string _gameExe = "";
        private const string TOOL_DLL = "HKPracticeTool.dll";

        public LauncherForm()
        {
            Text = "HK Practice Tool";
            Size = new System.Drawing.Size(740, 500);
            MinimumSize = new System.Drawing.Size(640, 380);
            BackColor = System.Drawing.Color.FromArgb(14, 14, 20);
            ForeColor = System.Drawing.Color.FromArgb(210, 200, 175);
            Font = new System.Drawing.Font("Segoe UI", 10f);
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;

            BuildUI();
            TryAutoDetectGame();
        }

        private void BuildUI()
        {
            _topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = System.Drawing.Color.FromArgb(8, 8, 12)
            };
            var title = new Label
            {
                Text = "HOLLOW KNIGHT — SPEEDRUN PRACTICE TOOL",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Font = new System.Drawing.Font("Segoe UI", 11f, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.FromArgb(230, 210, 140)
            };
            _topBar.Controls.Add(title);
            Controls.Add(_topBar);

            var pathPanel = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(8, 4, 8, 4) };
            pathPanel.BackColor = System.Drawing.Color.FromArgb(20, 20, 30);
            _lblGamePath = new Label
            {
                Text = "Game: (not found)",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                ForeColor = System.Drawing.Color.FromArgb(170, 160, 140)
            };
            _btnFindGame = MakeButton("Browse...", 90, DockStyle.Right);
            _btnFindGame.Click += BtnFindGame_Click;
            pathPanel.Controls.Add(_lblGamePath);
            pathPanel.Controls.Add(_btnFindGame);
            Controls.Add(pathPanel);

            var actionPanel = new Panel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8, 6, 8, 6) };
            actionPanel.BackColor = System.Drawing.Color.FromArgb(14, 14, 22);

            _btnRemoveMod = MakeButton("Clean Mod Files", 140, DockStyle.Left);
            _btnRemoveMod.ForeColor = System.Drawing.Color.FromArgb(230, 160, 100);
            _btnRemoveMod.Click += BtnRemoveMod_Click;

            _btnLaunch = MakeButton("Launch & Inject", 155, DockStyle.Right);
            _btnLaunch.Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Bold);
            _btnLaunch.ForeColor = System.Drawing.Color.FromArgb(140, 220, 140);
            _btnLaunch.Click += BtnLaunch_Click;

            _btnInjectRunning = MakeButton("Inject Running Game", 165, DockStyle.Right);
            _btnInjectRunning.ForeColor = System.Drawing.Color.FromArgb(140, 195, 240);
            _btnInjectRunning.Click += BtnInjectRunning_Click;

            actionPanel.Controls.Add(_btnRemoveMod);
            actionPanel.Controls.Add(_btnInjectRunning);
            actionPanel.Controls.Add(_btnLaunch);
            Controls.Add(actionPanel);

            _lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                BackColor = System.Drawing.Color.FromArgb(8, 8, 14),
                ForeColor = System.Drawing.Color.FromArgb(140, 200, 140)
            };
            Controls.Add(_lblStatus);

            _lstLog = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = System.Drawing.Color.FromArgb(10, 10, 16),
                ForeColor = System.Drawing.Color.FromArgb(180, 170, 150),
                BorderStyle = BorderStyle.None,
                Font = new System.Drawing.Font("Consolas", 9f)
            };
            Controls.Add(_lstLog);

            _topBar.BringToFront();
            pathPanel.BringToFront();
            actionPanel.BringToFront();
            _lblStatus.SendToBack();
        }

        private Button MakeButton(string text, int width, DockStyle dock)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Dock = dock,
                FlatStyle = FlatStyle.Flat,
                BackColor = System.Drawing.Color.FromArgb(30, 28, 40),
                ForeColor = System.Drawing.Color.FromArgb(210, 200, 175)
            };
            btn.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(60, 55, 80);
            return btn;
        }

        private void TryAutoDetectGame()
        {
            string launcherDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.Combine(launcherDir, "Hollow Knight"),
                Path.Combine(launcherDir, "..", "Hollow Knight"),
                Path.Combine(launcherDir, "..", "..", "Hollow Knight"),
                Path.Combine(launcherDir, "..", "..", "..", "Hollow Knight")
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                string full = Path.GetFullPath(candidates[i]);
                if (File.Exists(Path.Combine(full, "hollow_knight.exe")))
                {
                    SetGameDir(full);
                    return;
                }
            }

            string[] steamPaths = new string[]
            {
                @"C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight",
                @"C:\Program Files\Steam\steamapps\common\Hollow Knight"
            };
            for (int i = 0; i < steamPaths.Length; i++)
            {
                if (File.Exists(Path.Combine(steamPaths[i], "hollow_knight.exe")))
                {
                    SetGameDir(steamPaths[i]);
                    return;
                }
            }

            Log("Game not auto-detected - click Browse to locate hollow_knight.exe.");
        }

        private void SetGameDir(string dir)
        {
            _gameDir = dir;
            _gameExe = Path.Combine(dir, "hollow_knight.exe");
            _lblGamePath.Text = "Game: " + _gameDir;
            SetStatus("Ready.");
            Log("Game directory: " + _gameDir);
        }

        private void BtnFindGame_Click(object sender, EventArgs e)
        {
            using (var ofd = new FolderBrowserDialog())
            {
                ofd.Description = "Select the Hollow Knight folder (containing hollow_knight.exe)";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    if (!File.Exists(Path.Combine(ofd.SelectedPath, "hollow_knight.exe")))
                    {
                        MessageBox.Show("hollow_knight.exe not found in that folder.", "Wrong folder",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    SetGameDir(ofd.SelectedPath);
                }
            }
        }

        private void BtnRemoveMod_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_gameDir) || !Directory.Exists(_gameDir)) return;

            RunInThread(delegate
            {
                string managed = Path.Combine(_gameDir, "hollow_knight_Data", "Managed");
                string modDir = Path.Combine(managed, "Mods", "HornetInHallownest");
                if (Directory.Exists(modDir))
                {
                    Directory.Delete(modDir, true);
                    Log("Deleted: " + modDir);
                }
                string modsDir = Path.Combine(managed, "Mods");
                if (Directory.Exists(modsDir) && Directory.GetFileSystemEntries(modsDir).Length == 0)
                {
                    Directory.Delete(modsDir);
                    Log("Removed empty Mods folder.");
                }
                string uc = Path.Combine(managed, "HornetInHallownest.UnityCompat.dll");
                if (File.Exists(uc)) { File.Delete(uc); Log("Removed: HornetInHallownest.UnityCompat.dll"); }
                foreach (var f in Directory.GetFiles(managed, "Silksong.*"))
                {
                    File.Delete(f);
                    Log("Removed: " + Path.GetFileName(f));
                }
                SetStatus("Mod cleanup complete.");
            });
        }

        private void BtnInjectRunning_Click(object sender, EventArgs e)
        {
            RunInThread(delegate
            {
                Process[] procs = Process.GetProcessesByName("hollow_knight");
                if (procs.Length == 0)
                {
                    Log("hollow_knight.exe is not running.");
                    SetStatus("Game not running.");
                    return;
                }
                InjectIntoProcess(procs[0]);
            });
        }

        private void BtnLaunch_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_gameExe) || !File.Exists(_gameExe))
            {
                MessageBox.Show("Please locate hollow_knight.exe first.", "No Game",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            RunInThread(delegate
            {
                Process[] existing = Process.GetProcessesByName("hollow_knight");
                Process proc;
                if (existing.Length > 0)
                {
                    proc = existing[0];
                    Log("Found running hollow_knight.exe (PID " + proc.Id + ")");
                }
                else
                {
                    Log("Launching: " + _gameExe);
                    SetStatus("Launching Hollow Knight...");
                    proc = Process.Start(new ProcessStartInfo
                    {
                        FileName = _gameExe,
                        WorkingDirectory = _gameDir,
                        UseShellExecute = true
                    });
                    if (proc == null)
                    {
                        Log("Failed to start hollow_knight.exe");
                        return;
                    }

                    // Wait for Unity + Mono runtime to initialize
                    Log("Waiting for Mono runtime to initialize...");
                    bool monoReady = false;
                    for (int attempt = 0; attempt < 60; attempt++)
                    {
                        if (proc.HasExited)
                        {
                            Log("Game exited before injection.");
                            return;
                        }
                        try
                        {
                            proc.Refresh();
                            foreach (ProcessModule m in proc.Modules)
                            {
                                if (string.Equals(m.ModuleName, "mono-2.0-bdwgc.dll", StringComparison.OrdinalIgnoreCase))
                                {
                                    monoReady = true;
                                    break;
                                }
                            }
                        }
                        catch { }

                        if (monoReady) break;
                        Thread.Sleep(500);
                    }

                    if (!monoReady)
                    {
                        Log("Timed out waiting for mono-2.0-bdwgc.dll.");
                        return;
                    }

                    // Give Unity a moment to finish creating the root domain and first scene
                    Thread.Sleep(2500);
                }

                InjectIntoProcess(proc);
            });
        }

        private void InjectIntoProcess(Process proc)
        {
            string dllPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, TOOL_DLL);
            if (!File.Exists(dllPath))
            {
                Log("Missing " + TOOL_DLL + " next to launcher.");
                SetStatus("Missing DLL.");
                return;
            }

            Log("Injecting " + TOOL_DLL + " into PID " + proc.Id + "...");
            SetStatus("Injecting...");

            string err;
            bool ok = MonoInjector.Inject(proc, dllPath, "HKPracticeTool", "Entrypoint", "Main", out err);
            if (ok)
            {
                Log("Injected successfully! Press ENTER in-game to open the Practice Map.");
                SetStatus("Injected! Press ENTER in-game.");
            }
            else
            {
                Log("Injection failed: " + err);
                SetStatus("Injection failed.");
            }
        }

        private void Log(string msg)
        {
            if (InvokeRequired) { Invoke((Action<string>)Log, msg); return; }
            _lstLog.Items.Add("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg);
            _lstLog.TopIndex = _lstLog.Items.Count - 1;
        }

        private void SetStatus(string msg)
        {
            if (InvokeRequired) { Invoke((Action<string>)SetStatus, msg); return; }
            _lblStatus.Text = "  " + msg;
        }

        private static void RunInThread(Action a)
        {
            var t = new Thread((ThreadStart)delegate
            {
                try { a(); }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }
    }
}
