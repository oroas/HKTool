using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HKPracticeTool
{
    public class PracticeToolController : MonoBehaviour
    {
        private float _cmdCheckTimer = 0f;
        private string _cmdPath;

        private void Awake()
        {
            Logger.Log("[PTController] Awake (headless terminal mode)");
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            Logger.Log("[PTController] Start");
        }

        private void Update()
        {
            FlyCommand.Update();

            _cmdCheckTimer += Time.unscaledDeltaTime;
            if (_cmdCheckTimer >= 0.1f)
            {
                _cmdCheckTimer = 0f;
                CheckExternalCommand();
            }
        }

        private void CheckExternalCommand()
        {
            if (_cmdPath == null)
            {
                string dir = Path.GetDirectoryName(typeof(PracticeToolController).Assembly.Location);
                _cmdPath = Path.Combine(dir, "HKPracticeTool.cmd");
            }

            if (!File.Exists(_cmdPath)) return;

            try
            {
                string cmd = File.ReadAllText(_cmdPath).Trim();
                File.Delete(_cmdPath);
                Logger.Log("[CMD] " + cmd);

                if (cmd.StartsWith("warp ", StringComparison.OrdinalIgnoreCase))
                {
                    string arg = cmd.Substring(5).Trim();
                    // Format: "sceneName|gateName"
                    string[] parts = arg.Split('|');
                    string scene = parts[0];
                    string gate = parts.Length > 1 ? parts[1] : "";
                    WarpCommand.Execute(this, scene, gate);
                }
                else if (cmd.StartsWith("maxhealth ", StringComparison.OrdinalIgnoreCase))
                {
                    int val;
                    if (int.TryParse(cmd.Substring(10).Trim(), out val))
                        HealthCommand.SetMaxHealth(val);
                }
                else if (cmd.StartsWith("health ", StringComparison.OrdinalIgnoreCase))
                {
                    int val;
                    if (int.TryParse(cmd.Substring(7).Trim(), out val))
                        HealthCommand.SetCurrentHealth(val);
                }
                else if (cmd.StartsWith("speed ", StringComparison.OrdinalIgnoreCase))
                {
                    float mult;
                    if (float.TryParse(cmd.Substring(6).Trim(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out mult))
                        SpeedCommand.Execute(mult);
                }
                else if (cmd.StartsWith("geo ", StringComparison.OrdinalIgnoreCase))
                {
                    int delta;
                    if (int.TryParse(cmd.Substring(4).Trim(), out delta))
                        GeoCommand.Execute(delta);
                }
                else if (cmd.StartsWith("spawn ", StringComparison.OrdinalIgnoreCase))
                {
                    SpawnCommand.Execute(this, cmd.Substring(6).Trim());
                }
                else if (cmd.StartsWith("give ", StringComparison.OrdinalIgnoreCase))
                {
                    GiveCommand.Execute(cmd.Substring(5).Trim());
                }
                else if (cmd.StartsWith("charm ", StringComparison.OrdinalIgnoreCase))
                {
                    CharmCommand.Execute(cmd.Substring(6).Trim());
                }
                else if (cmd.StartsWith("slash ", StringComparison.OrdinalIgnoreCase))
                {
                    float mult;
                    if (float.TryParse(cmd.Substring(6).Trim(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out mult) && mult > 0f)
                        CombatCommand.SetSlashSpeed(mult);
                }
                else if (cmd.StartsWith("reach ", StringComparison.OrdinalIgnoreCase))
                {
                    float mult;
                    if (float.TryParse(cmd.Substring(6).Trim(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out mult) && mult > 0f)
                        CombatCommand.SetReach(mult);
                }
                else if (string.Equals(cmd, "godmode", StringComparison.OrdinalIgnoreCase))
                {
                    InvincibilityCommand.Toggle();
                }
                else if (string.Equals(cmd, "bench", StringComparison.OrdinalIgnoreCase))
                {
                    BenchCommand.Execute(this);
                }
                else if (string.Equals(cmd, "die", StringComparison.OrdinalIgnoreCase))
                {
                    DieCommand.Execute();
                }
                else if (string.Equals(cmd, "explosion", StringComparison.OrdinalIgnoreCase))
                {
                    ExplosionCommand.Execute();
                }
                else if (string.Equals(cmd, "meow", StringComparison.OrdinalIgnoreCase))
                {
                    MeowCommand.Execute(this);
                }
                else if (string.Equals(cmd, "fly", StringComparison.OrdinalIgnoreCase))
                {
                    FlyCommand.Toggle();
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("[PTController] CheckExternalCommand failed", ex);
            }
        }
    }
}
