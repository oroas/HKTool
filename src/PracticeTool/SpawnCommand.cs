using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UScene = UnityEngine.SceneManagement;

namespace HKPracticeTool
{
    public static class SpawnCommand
    {
        // Friendly name -> (scene to preload from, substring to find the GO name)
        // Scenes are loaded additively, we grab the prefab, then unload.
        private static readonly Dictionary<string, SpawnInfo> EnemyDb = new Dictionary<string, SpawnInfo>(StringComparer.OrdinalIgnoreCase)
        {
            // ── Non-boss enemies ──────────────────────────────────────────────
            { "crawlid",        new SpawnInfo("Crossroads_01",   "Crawler") },
            { "vengefly",       new SpawnInfo("Crossroads_01",   "Buzzer") },
            { "aspid",          new SpawnInfo("Crossroads_01",   "Spitter") },
            { "primal aspid",   new SpawnInfo("Mines_18",        "Super Spitter") },
            { "leaping husk",   new SpawnInfo("Crossroads_01",   "Zombie Leaper") },
            { "husk",           new SpawnInfo("Crossroads_01",   "Zombie Runner") },
            { "hornhead",       new SpawnInfo("Crossroads_04",   "Zombie Hornhead") },
            { "squit",          new SpawnInfo("Fungus1_01",      "Fly") },
            { "obble",          new SpawnInfo("Fungus2_01",      "Roller") },
            { "mosskin",        new SpawnInfo("Fungus1_01",      "Mosskin") },
            { "moss walker",    new SpawnInfo("Fungus1_01",      "Moss Walker") },
            { "hopper",         new SpawnInfo("Deepnest_East_01","Hopper") },
            { "great hopper",   new SpawnInfo("Deepnest_East_01","Giant Hopper") },
            { "mantis",         new SpawnInfo("Fungus2_17",      "Mantis") },
            { "mantis warrior", new SpawnInfo("Fungus2_17",      "Fat Fly") },
            { "belfly",         new SpawnInfo("Ruins1_01",       "Ceiling Dropper") },
            { "crystal hunter", new SpawnInfo("Mines_01",        "Crystal Flyer") },
            { "crystal crawler",new SpawnInfo("Mines_01",        "Crystallised Lazer Bug") },
            { "flukefey",       new SpawnInfo("Waterways_02",    "Fluke Fly") },
            { "flukemon",       new SpawnInfo("Waterways_02",    "Enemy Fluke") },
            { "shrumal warrior",new SpawnInfo("Fungus2_01",      "Mushroom Turret") },
            { "shrumal ogre",   new SpawnInfo("Fungus2_09",      "Mushroom Brawler") },
            { "lightseed",      new SpawnInfo("Abyss_04",        "Parasite Balloon") },
            { "glimmerback",    new SpawnInfo("Deepnest_01",     "Spider Mini") },
            { "shadow creeper", new SpawnInfo("Abyss_04",        "Lesser Mawlek") },
            { "deephunter",     new SpawnInfo("Deepnest_01",     "Big Centipede") },
            { "fool",           new SpawnInfo("GG_Colosseum_1",  "Colosseum_Armoured_Roller") },
            { "battle obble",   new SpawnInfo("GG_Colosseum_1",  "Colosseum_Flying_Sentry") },
            { "hive soldier",   new SpawnInfo("Hive_01",         "Bee") },
            { "hive guardian",  new SpawnInfo("Hive_03",         "Bee Stinger") },
            { "moss charger",   new SpawnInfo("Fungus1_09",      "Moss Charger") },
            { "gorgeous husk",  new SpawnInfo("Ruins1_31",       "Gorgeous Husk") },

            // ── Bosses (no special environment) ──────────────────────────────
            { "hornet",         new SpawnInfo("Crossroads_10",   "Hornet Boss 1") },
            { "hornet 2",       new SpawnInfo("Fungus3_23",      "Hornet Boss 2") },
            { "false knight",   new SpawnInfo("Crossroads_10",   "False Knight Dream") },
            { "broken vessel",  new SpawnInfo("Abyss_10",        "Infected Knight") },
            { "soul master",    new SpawnInfo("Ruins1_24",       "Mage Lord") },
            { "dung defender",  new SpawnInfo("Waterways_05",    "Dung Defender") },
            { "nosk",           new SpawnInfo("Deepnest_32",     "Mimic Spider") },
            { "collector",      new SpawnInfo("Ruins2_11",       "Jar Collector") },
            { "traitor lord",   new SpawnInfo("Fungus3_23",      "Mantis Traitor Lord") },
            { "failed champion",new SpawnInfo("Dream_01_False_Knight","False Knight Dream") },
            { "grimm",          new SpawnInfo("Grimm_Main_Tent", "Grimm Boss") },
            { "nightmare grimm",new SpawnInfo("Grimm_Nightmare", "Nightmare King Grimm") },
            { "flukemarm",      new SpawnInfo("Waterways_13",    "Fluke Mother") },
            { "brooding mawlek",new SpawnInfo("Crossroads_09",   "Mawlek Body") },
            { "uumuu",          new SpawnInfo("Fungus3_26",      "Electric Mage") },
            { "hive knight",    new SpawnInfo("Hive_05",         "Hive Knight") },
            { "crystal guardian",new SpawnInfo("Mines_18",       "Crystal Guardian") },
            { "enraged guardian",new SpawnInfo("Mines_32",       "Mega Crystal Bug") },
            { "gruz mother",    new SpawnInfo("Crossroads_04",   "Giant Fly") },
            { "oblobbles",      new SpawnInfo("GG_Colosseum_2",  "Oblobble") },
        };

        // scene -> (enemy name -> cached prefab GO)
        private static readonly Dictionary<string, GameObject> _prefabCache = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        private static bool _isPreloading = false;

        public static void Execute(MonoBehaviour host, string query)
        {
            if (HeroController.instance == null)
            {
                Logger.Log("[Spawn] HeroController is null");
                return;
            }

            SpawnInfo info;
            if (!EnemyDb.TryGetValue(query, out info))
            {
                Logger.Log("[Spawn] Unknown enemy: '" + query + "'. Type 'help spawn' for the list.");
                return;
            }

            // Already have prefab cached?
            GameObject prefab;
            if (_prefabCache.TryGetValue(query, out prefab) && prefab != null)
            {
                DoSpawn(prefab, query);
                return;
            }

            // Need to preload
            if (!_isPreloading)
            {
                host.StartCoroutine(PreloadAndSpawn(host, query, info));
            }
            else
            {
                Logger.Log("[Spawn] Already preloading, please wait a moment and try again.");
            }
        }

        private static IEnumerator PreloadAndSpawn(MonoBehaviour host, string query, SpawnInfo info)
        {
            _isPreloading = true;
            Logger.Log("[Spawn] Preloading scene '" + info.Scene + "' to find '" + info.GoSubstring + "'...");

            // Check if that scene is already loaded
            bool wasAlreadyLoaded = UScene.SceneManager.GetSceneByName(info.Scene).isLoaded;
            Color savedAmbient = RenderSettings.ambientLight;
            float savedAmbientIntensity = RenderSettings.ambientIntensity;

            UnityEngine.AsyncOperation op = null;
            if (!wasAlreadyLoaded)
            {
                op = UScene.SceneManager.LoadSceneAsync(info.Scene, UScene.LoadSceneMode.Additive);
                op.allowSceneActivation = true;
                while (!op.isDone) yield return null;
            }

            // Find the enemy GO in the loaded scene
            UScene.Scene loadedScene = UScene.SceneManager.GetSceneByName(info.Scene);
            GameObject found = FindInScene(loadedScene, info.GoSubstring);

            if (found != null)
            {
                // Clone it as a prefab before unloading the scene
                // We parent to DontDestroyOnLoad so it survives the scene unload
                GameObject cached = UnityEngine.Object.Instantiate(found);
                cached.name = found.name + "_PracticePrefab";
                UnityEngine.Object.DontDestroyOnLoad(cached);
                cached.SetActive(false);
                _prefabCache[query] = cached;
                Logger.Log("[Spawn] Cached prefab '" + found.name + "' from scene '" + info.Scene + "'");
            }
            else
            {
                Logger.Log("[Spawn] Could not find '" + info.GoSubstring + "' in scene '" + info.Scene + "'");
            }

            // Unload scene if we loaded it, then revert atmosphere
            if (!wasAlreadyLoaded && op != null)
            {
                yield return UScene.SceneManager.UnloadSceneAsync(info.Scene);
                RenderSettings.ambientLight = savedAmbient;
                RenderSettings.ambientIntensity = savedAmbientIntensity;
                if (GameManager.instance != null && GameManager.instance.sm != null)
                {
                    SceneManager.SetLighting(GameManager.instance.sm.defaultColor, GameManager.instance.sm.defaultIntensity);
                }
            }

            _isPreloading = false;

            // Now actually spawn
            if (_prefabCache.ContainsKey(query) && _prefabCache[query] != null)
            {
                DoSpawn(_prefabCache[query], query);
            }
        }

        private static GameObject FindInScene(UScene.Scene scene, string substring)
        {
            string lower = substring.ToLowerInvariant();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                GameObject result = FindInChildren(root, lower);
                if (result != null) return result;
            }
            return null;
        }

        private static GameObject FindInChildren(GameObject go, string lower)
        {
            if (go == null) return null;

            // Must have HealthManager, not be boss if we decided to block bosses
            if (go.name.ToLowerInvariant().Contains(lower))
            {
                if (go.GetComponent<HealthManager>() != null)
                    return go;
            }

            for (int i = 0; i < go.transform.childCount; i++)
            {
                GameObject result = FindInChildren(go.transform.GetChild(i).gameObject, lower);
                if (result != null) return result;
            }
            return null;
        }

        private static void DoSpawn(GameObject prefab, string name)
        {
            if (HeroController.instance == null) return;

            Vector3 heroPos = HeroController.instance.transform.position;
            float facing = HeroController.instance.cState.facingRight ? 1f : -1f;
            Vector3 spawnPos = new Vector3(heroPos.x + facing * 4f, heroPos.y + 1f, 0f);

            try
            {
                GameObject spawned = UnityEngine.Object.Instantiate(prefab, spawnPos, Quaternion.identity);
                spawned.name = prefab.name.Replace("_PracticePrefab", "");
                spawned.SetActive(true);

                // Restore health on the clone
                HealthManager hm = spawned.GetComponent<HealthManager>();
                if (hm != null)
                {
                    HealthManager srcHm = prefab.GetComponent<HealthManager>();
                    if (srcHm != null) hm.hp = srcHm.hp;
                }

                Logger.Log("[Spawn] Spawned '" + spawned.name + "' at " + spawnPos);
            }
            catch (Exception ex)
            {
                Logger.LogError("[Spawn] Instantiate failed for '" + name + "'", ex);
            }
        }

        private struct SpawnInfo
        {
            public string Scene;
            public string GoSubstring;
            public SpawnInfo(string scene, string goSubstring)
            {
                Scene = scene;
                GoSubstring = goSubstring;
            }
        }
    }
}
