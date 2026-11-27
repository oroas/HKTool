using System;
using System.Reflection;

namespace HKPracticeTool
{
    public static class Entrypoint
    {
        public static void Main()
        {
            try
            {
                Logger.Init();
                Logger.Log("[HKPracticeTool] Entrypoint.Main() called - bootstrapping...");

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
