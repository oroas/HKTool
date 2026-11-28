using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKPracticeTool
{
    public static class CharmCommand
    {
        private static readonly Dictionary<string, int> CharmIds =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "gathering swarm",     1 }, { "wayward compass",    2 }, { "grubsong",            3 },
            { "stalwart shell",      4 }, { "baldur shell",       5 }, { "fury of the fallen",  6 },
            { "quick focus",         7 }, { "lifeblood heart",    8 }, { "lifeblood core",      9 },
            { "defender's crest",   10 }, { "defenders crest",   10 }, { "flukenest",          11 },
            { "thorns of agony",    12 }, { "mark of pride",     13 }, { "steady body",        14 },
            { "heavy blow",         15 }, { "sharp shadow",      16 }, { "spore shroom",       17 },
            { "longnail",           18 }, { "long nail",         18 }, { "shaman stone",       19 },
            { "soul catcher",       20 }, { "soul eater",        21 }, { "glowing womb",       22 },
            { "fragile heart",      23 }, { "unbreakable heart", 23 },
            { "fragile greed",      24 }, { "unbreakable greed", 24 },
            { "fragile strength",   25 }, { "unbreakable strength", 25 },
            { "nailmaster's glory", 26 }, { "nailmasters glory", 26 },
            { "joni's blessing",    27 }, { "jonis blessing",    27 }, { "shape of unn",       28 },
            { "hiveblood",          29 }, { "dream wielder",     30 }, { "dashmaster",         31 },
            { "quick slash",        32 }, { "spell twister",     33 }, { "deep focus",         34 },
            { "grubberfly's elegy", 35 }, { "grubberflys elegy", 35 },
            { "kingsoul",           36 }, { "void heart",        36 }, { "sprintmaster",       37 },
            { "dreamshield",        38 }, { "weaversong",        39 },
            { "grimmchild",         40 }, { "carefree melody",   40 }
        };

        public static void Execute(string arg)
        {
            if (string.IsNullOrEmpty(arg))
            {
                Logger.Log("[Charm] Usage: charm give|equip|unequip <name|all>");
                return;
            }

            string[] parts = arg.Split(new char[] { ' ' }, 2);
            string sub = parts[0];
            string rest = parts.Length > 1 ? parts[1].Trim() : "";

            if (string.Equals(sub, "give", StringComparison.OrdinalIgnoreCase))
                ApplyAll(rest, Give);
            else if (string.Equals(sub, "equip", StringComparison.OrdinalIgnoreCase))
                ApplyAll(rest, Equip);
            else if (string.Equals(sub, "unequip", StringComparison.OrdinalIgnoreCase))
                ApplyAll(rest, Unequip);
            else
            {
                Logger.Log("[Charm] Unknown subcommand '" + sub + "'. Use: give, equip, unequip");
                return;
            }

            Refresh();
        }

        private static void ApplyAll(string name, Action<int> fn)
        {
            if (string.Equals(name, "all", StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 1; i <= 40; i++) fn(i);
            }
            else
            {
                int id = Resolve(name);
                if (id < 1) Logger.Log("[Charm] Unknown charm: '" + name + "'");
                else fn(id);
            }
        }

        private static int Resolve(string name)
        {
            int id;
            if (CharmIds.TryGetValue(name, out id)) return id;
            if (int.TryParse(name, out id) && id >= 1 && id <= 40) return id;
            return -1;
        }

        private static PlayerData PD { get { return PlayerData.instance; } }

        private static void Give(int id)
        {
            if (!PD.GetBool("gotCharm_" + id))
            {
                PD.SetBool("gotCharm_" + id, true);
                PD.SetInt("charmsOwned", PD.GetInt("charmsOwned") + 1);
            }
            PD.SetBool("hasCharm", true);
        }

        private static void Equip(int id)
        {
            Give(id);
            if (id == 36 && PD.GetInt("royalCharmState") < 3)
                PD.SetInt("royalCharmState", 4);
            PD.SetBool("equippedCharm_" + id, true);
            var list = PD.equippedCharms;
            if (list != null && !list.Contains(id)) list.Add(id);
            RecalcSlotsFilled();
        }

        private static void Unequip(int id)
        {
            PD.SetBool("equippedCharm_" + id, false);
            var list = PD.equippedCharms;
            if (list != null) list.Remove(id);
            RecalcSlotsFilled();
        }

        private static void RecalcSlotsFilled()
        {
            int filled = 0;
            for (int i = 1; i <= 40; i++)
            {
                if (PD.GetBool("equippedCharm_" + i))
                    filled += PD.GetInt("charmCost_" + i);
            }
            PD.SetInt("charmSlotsFilled", filled);
        }

        private static void Refresh()
        {
            try
            {
                HeroController hc = HeroController.instance;
                if (hc == null) return;

                PD.SetBool("canOvercharm", true);
                if (PD.GetInt("charmSlotsFilled") > PD.GetInt("charmSlots"))
                    PD.SetInt("charmSlots", PD.GetInt("charmSlotsFilled"));
                PD.SetBool("overcharmed", false);
                hc.CharmUpdate();
                EventRegister.SendEvent("CHARM INDICATOR CHECK");
            }
            catch (Exception ex)
            {
                Logger.LogError("[Charm] Refresh failed", ex);
            }
        }
    }
}
