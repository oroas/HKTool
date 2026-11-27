using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKPracticeTool
{
    public static class SpawnCommand
    {
        // Name alias -> known HK GameObject name substrings
        private static readonly Dictionary<string, string> EnemyAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "crawlid",        "Crawler" },
            { "vengefly",       "Buzzer" },
            { "tikitik",        "Climber" },
            { "aspid",          "Spitter" },
            { "primal aspid",   "Super Spitter" },
            { "husk",           "Zombie Runner" },
            { "leaping husk",   "Zombie Leaper" },
            { "hornhead",       "Zombie Hornhead" },
            { "mosskin",        "Moss Knight" },
            { "squit",          "Colosseum_Flying_Sentry" },
            { "hopper",         "Hopper" },
            { "great hopper",   "Giant Hopper" },
            { "mantis",         "Mantis" },
            { "shrumal",        "Mushroom Turret" },
            { "fluke",          "Fluke Fly" },
            { "fool",           "Colosseum_Armoured_Roller" },
            { "belfly",         "Ceiling Dropper" },
            { "crystal hunter", "Crystal Flyer" },
            { "sporg",          "Fungus Flyer" },
            { "duranda",        "Orange Scuttler" }
        };

        private static readonly string[] BossKeywords = new string[]
        {
            "boss", "hornet", "grimm", "radiance", "hollow_knight", "mantis lord",
            "mega moss", "soul master", "soul tyrant", "dung defender", "white defender",
            "broken vessel", "lost kin", "watcher", "uumuu", "nosk", "traitor lord",
            "collector", "false knight", "failed champion", "mawlek", "gruz mother",
            "crystal guardian", "enraged guardian", "flukemarm", "hive knight", "zote",
            "sheo", "oro", "mato", "nailmasters", "sly", "pure vessel", "markoth",
            "gorb", "xero", "no eyes", "galien", "marmu", "elder hu", "oblobble",
            "god tamer", "paintmaster", "nailsage"
        };

        public static void Execute(string query)
        {
            if (HeroController.instance == null)
            {
                Logger.Log("[Spawn] HeroController is null");
                return;
            }

            string q = query.ToLowerInvariant();
            if (IsBoss(q))
            {
                Logger.Log("[Spawn] Blocked boss: '" + query + "'");
                return;
            }

            // Resolve alias to actual GO name substring
            string goSearch;
            if (!EnemyAliases.TryGetValue(query, out goSearch))
                goSearch = query;

            // Search active scene first, then all loaded objects
            HealthManager match = FindEnemy(goSearch);
            if (match == null)
            {
                Logger.Log("[Spawn] No enemy found matching '" + query + "' (searched for '" + goSearch + "')");
                return;
            }

            Vector3 heroPos = HeroController.instance.transform.position;
            float facing = HeroController.instance.cState.facingRight ? 1f : -1f;
            Vector3 spawnPos = new Vector3(heroPos.x + facing * 4f, heroPos.y + 1f, heroPos.z);

            try
            {
                GameObject spawned = UnityEngine.Object.Instantiate(match.gameObject, spawnPos, Quaternion.identity);
                spawned.SetActive(true);

                // Reset health on the clone
                var hm = spawned.GetComponent<HealthManager>();
                if (hm != null) hm.hp = match.hp;

                Logger.Log("[Spawn] Spawned '" + match.gameObject.name + "' at " + spawnPos);
            }
            catch (Exception ex)
            {
                Logger.LogError("[Spawn] Instantiate failed for '" + match.gameObject.name + "'", ex);
            }
        }

        private static HealthManager FindEnemy(string search)
        {
            string lower = search.ToLowerInvariant();

            // First try active objects in scene
            HealthManager[] active = UnityEngine.Object.FindObjectsOfType<HealthManager>();
            for (int i = 0; i < active.Length; i++)
            {
                if (active[i] == null || active[i].gameObject == null) continue;
                string name = active[i].gameObject.name.ToLowerInvariant();
                if (IsBoss(name)) continue;
                if (name.Contains(lower)) return active[i];
            }

            // Fall back to all loaded (including inactive)
            HealthManager[] all = Resources.FindObjectsOfTypeAll<HealthManager>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || all[i].gameObject == null) continue;
                string name = all[i].gameObject.name.ToLowerInvariant();
                if (IsBoss(name)) continue;
                if (name.Contains(lower)) return all[i];
            }

            return null;
        }

        private static bool IsBoss(string lower)
        {
            for (int i = 0; i < BossKeywords.Length; i++)
            {
                if (lower.Contains(BossKeywords[i])) return true;
            }
            return false;
        }
    }
}
