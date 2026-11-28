using System;
using System.Collections.Generic;
using UnityEngine;
using UScene = UnityEngine.SceneManagement;

namespace HKPracticeTool
{
    public static class BenchCommand
    {
        // Scene prefix / area -> (bench scene, bench marker name)
        private static readonly Dictionary<string, string> AreaBenches = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Tutorial",       "Town|RestBench" },
            { "Town",           "Town|RestBench" },
            { "Crossroads",     "Crossroads_47|RestBench" },
            { "Fungus1",        "Fungus1_16_alt|RestBench" },
            { "Fungus2",        "Fungus2_02|RestBench" },
            { "Fungus3",        "Fungus3_archive|RestBench" },
            { "Ruins1",         "Ruins1_02|RestBench" },
            { "Ruins2",         "Ruins2_08|RestBench" },
            { "Mines",          "Mines_04|RestBench" },
            { "RestingGrounds", "RestingGrounds_09|RestBench" },
            { "Waterways",      "Waterways_02|RestBench" },
            { "Abyss",          "Abyss_18|RestBench" },
            { "Deepnest_East",  "Deepnest_East_06|RestBench" },
            { "Deepnest",       "Deepnest_14|RestBench" },
            { "Cliffs",         "Cliffs_02|RestBench" },
            { "White_Palace",   "White_Palace_01|RestBench" },
            { "GG",             "GG_Atrium|RestBench" },
            { "Hive",           "Hive_01|RestBench" },
            { "Grimm",          "Town|RestBench" },
            { "Dream",          "RestingGrounds_09|RestBench" }
        };

        public static void Execute(MonoBehaviour host)
        {
            HeroController hc = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            GameManager gm = GameManager.instance;
            if (hc == null || pd == null || gm == null)
            {
                Logger.Log("[Bench] Game instances not ready");
                return;
            }

            string currentScene = UScene.SceneManager.GetActiveScene().name;
            string targetScene = null;
            string targetMarker = "RestBench";

            // 1. Check if there is a RestBench in the current scene
            RestBench[] benches = UnityEngine.Object.FindObjectsOfType<RestBench>();
            if (benches != null && benches.Length > 0)
            {
                RestBench nearest = benches[0];
                float bestDist = Vector3.SqrMagnitude(benches[0].transform.position - hc.transform.position);
                for (int i = 1; i < benches.Length; i++)
                {
                    float d = Vector3.SqrMagnitude(benches[i].transform.position - hc.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        nearest = benches[i];
                    }
                }
                targetScene = currentScene;
                targetMarker = nearest.gameObject.name;
            }
            else
            {
                // 2. Match current scene prefix to nearest area bench
                foreach (var kv in AreaBenches)
                {
                    if (currentScene.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        string[] parts = kv.Value.Split('|');
                        targetScene = parts[0];
                        targetMarker = parts[1];
                        break;
                    }
                }

                // 3. Fallback to current respawn bench (if it's an actual bench) or Dirtmouth
                if (string.IsNullOrEmpty(targetScene))
                {
                    if (!string.IsNullOrEmpty(pd.respawnScene) &&
                        !string.Equals(pd.respawnMarkerName, "Death Respawn Marker", StringComparison.OrdinalIgnoreCase))
                    {
                        targetScene = pd.respawnScene;
                        targetMarker = string.IsNullOrEmpty(pd.respawnMarkerName) ? "RestBench" : pd.respawnMarkerName;
                    }
                    else
                    {
                        targetScene = "Town";
                        targetMarker = "RestBench";
                    }
                }
            }

            pd.SetString("respawnScene", targetScene);
            pd.SetString("respawnMarkerName", targetMarker);
            pd.SetInt("respawnType", 1);

            Logger.Log("[Bench] Warping to bench in " + targetScene + " (" + targetMarker + ")");
            gm.ReadyForRespawn(false);
        }
    }
}
