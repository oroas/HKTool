// HK Practice Tool - Doorstop Entrypoint
// Loaded by Unity Doorstop (winhttp.dll proxy) before the game's own code runs.
// Runs inside the game's Mono runtime - has full access to all Unity/game types.

using System;
using System.Reflection;

namespace HKPracticeTool
{
    /// <summary>
    /// Unity Doorstop calls Entrypoint.Main() before any game code runs.
    /// We bootstrap a persistent GameObject here.
    /// </summary>
    public static class Entrypoint
    {
        public static void Main()
        {
            try
            {
                Logger.Init();
                Logger.Log("[HKPracticeTool] Entrypoint.Main() called - bootstrapping...");

                // Create a persistent root GameObject to host our MonoBehaviour
                var go = new UnityEngine.GameObject("HKPracticeToolRoot");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<PracticeToolController>();

                Logger.Log("[HKPracticeTool] Bootstrap complete.");
            }
            catch (Exception ex)
            {
                Logger.Log("[HKPracticeTool] FATAL: " + ex);
            }
        }
    }
}
