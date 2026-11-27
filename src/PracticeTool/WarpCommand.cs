using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UScene = UnityEngine.SceneManagement;

namespace HKPracticeTool
{
    public static class WarpCommand
    {
        // Maps scene name -> preferred entry gate for a natural entrance feel
        private static readonly Dictionary<string, string> PreferredGates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Town",             "door_sly" },
            { "Crossroads_01",   "left1" },
            { "Fungus1_01",      "left1" },
            { "Fungus3_01",      "left1" },
            { "Fungus2_01",      "left1" },
            { "Ruins1_01",       "left1" },
            { "Mines_01",        "left1" },
            { "RestingGrounds_02","left1" },
            { "Waterways_01",    "top1" },
            { "Abyss_04",        "left1" },
            { "Deepnest_East_01","left1" },
            { "Deepnest_01",     "left1" },
            { "Fungus3_34",      "left1" },
            { "Cliffs_01",       "left1" },
            { "White_Palace_01", "left1" },
            { "GG_Atrium",       "door1" },
            { "Abyss_06_Core",   "left1" },
            { "Hive_01",         "left1" }
        };

        private static bool _isLoading = false;

        public static void Execute(MonoBehaviour host, string sceneName, string gateName)
        {
            if (_isLoading || string.IsNullOrEmpty(sceneName))
            {
                Logger.Log("[Warp] Ignored: loading=" + _isLoading + " scene=" + sceneName);
                return;
            }

            if (GameManager.instance == null)
            {
                Logger.Log("[Warp] GameManager.instance is null");
                return;
            }

            if (GameManager.instance.IsInSceneTransition)
            {
                Logger.Log("[Warp] Ignored: already transitioning");
                return;
            }

            // Pick the best gate
            if (string.IsNullOrEmpty(gateName))
            {
                if (!PreferredGates.TryGetValue(sceneName, out gateName))
                    gateName = "";
            }

            string currentScene = UScene.SceneManager.GetActiveScene().name;
            Logger.Log("[Warp] " + currentScene + " -> " + sceneName + " (gate=" + gateName + ")");

            _isLoading = true;
            UScene.SceneManager.sceneLoaded += OnSceneLoaded;

            var info = new GameManager.SceneLoadInfo
            {
                SceneName = sceneName,
                EntryGateName = gateName,
                EntryDelay = 0f,
                Visualization = GameManager.SceneLoadVisualizations.Default,
                AlwaysUnloadUnusedAssets = false,
                WaitForSceneTransitionCameraFade = true,
                PreventCameraFadeOut = false
            };

            try
            {
                GameManager.instance.BeginSceneTransition(info);
                host.StartCoroutine(TimeoutGuard(sceneName));
            }
            catch (Exception ex)
            {
                _isLoading = false;
                UScene.SceneManager.sceneLoaded -= OnSceneLoaded;
                Logger.LogError("[Warp] BeginSceneTransition failed", ex);
            }
        }

        private static void OnSceneLoaded(UScene.Scene scene, UScene.LoadSceneMode mode)
        {
            if (!_isLoading) return;

            Logger.Log("[Warp] Scene loaded: " + scene.name);
            _isLoading = false;
            UScene.SceneManager.sceneLoaded -= OnSceneLoaded;

            // Fix up entry gate if the one we requested doesn't exist
            if (GameManager.instance != null &&
                TransitionPoint.TransitionPoints != null &&
                TransitionPoint.TransitionPoints.Count > 0)
            {
                string gate = GameManager.instance.entryGateName;
                bool found = false;
                for (int i = 0; i < TransitionPoint.TransitionPoints.Count; i++)
                {
                    if (string.Equals(TransitionPoint.TransitionPoints[i].name, gate, StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    string fallback = TransitionPoint.TransitionPoints[0].name;
                    GameManager.instance.entryGateName = fallback;
                    Logger.Log("[Warp] Gate '" + gate + "' missing; using '" + fallback + "'");
                }
            }
        }

        private static IEnumerator TimeoutGuard(string sceneName)
        {
            float elapsed = 0f;
            while (_isLoading && elapsed < 10f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            if (_isLoading)
            {
                Logger.Log("[Warp] WARNING: Timed out loading " + sceneName + ", forcing recovery");
                _isLoading = false;
                UScene.SceneManager.sceneLoaded -= OnSceneLoaded;

                try
                {
                    if (GameManager.instance != null)
                    {
                        GameManager.instance.FadeSceneIn();
                        GameManager.instance.SetState(GlobalEnums.GameState.PLAYING);
                    }
                    if (GameCameras.instance != null && GameCameras.instance.cameraFadeFSM != null)
                        GameCameras.instance.cameraFadeFSM.SendEvent("FADE IN");
                    if (HeroController.instance != null)
                        HeroController.instance.RegainControl();
                }
                catch (Exception ex)
                {
                    Logger.LogError("[Warp] Recovery failed", ex);
                }
            }
        }
    }
}
