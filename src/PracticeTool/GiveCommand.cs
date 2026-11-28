using System;
using System.Collections.Generic;
using UnityEngine;

namespace HKPracticeTool
{
    public static class GiveCommand
    {
        private static readonly Dictionary<string, Action<string[]>> Items =
            new Dictionary<string, Action<string[]>>(StringComparer.OrdinalIgnoreCase)
        {
            // Movement abilities
            { "dash",         _ => { SetBool("hasDash", true); SetBool("canDash", true); } },
            { "walljump",     _ => { SetBool("hasWalljump", true); SetBool("canWallJump", true); } },
            { "doublejump",   _ => { SetBool("hasDoubleJump", true); } },
            { "superdash",    _ => { SetBool("hasSuperDash", true); SetBool("canSuperDash", true); } },
            { "shadowdash",   _ => { SetBool("hasShadowDash", true); SetBool("canShadowDash", true); } },
            { "acidarmour",   _ => { SetBool("hasAcidArmour", true); } },

            // Dream abilities
            { "dreamnail",    _ => { SetBool("hasDreamNail", true); } },
            { "dreamgate",    _ => { SetBool("hasDreamGate", true); } },

            // Nail arts
            { "cyclone",      _ => { SetBool("hasCyclone", true); SetBool("hasNailArt", true); CheckAllNailArts(); } },
            { "dashslash",    _ => { SetBool("hasDashSlash", true); SetBool("hasNailArt", true); CheckAllNailArts(); } },
            { "greatslash",   _ => { SetBool("hasUpwardSlash", true); SetBool("hasNailArt", true); CheckAllNailArts(); } },

            // Misc abilities
            { "kingsbrand",   _ => { SetBool("hasKingsBrand", true); } },
            { "lantern",      _ => { SetBool("hasLantern", true); } },
            { "trampass",     _ => { SetBool("hasTramPass", true); } },
            { "ismastoken",   _ => { SetBool("hasIsmaTear", true); } },
            { "xunflower",    _ => { SetBool("hasXunFlower", true); } },
            { "godfinder",    _ => { SetBool("hasGodfinder", true); } },

            // Keys
            { "simplekey",     args => AddInt("simpleKeys", ParseCount(args)) },
            { "citykey",       _ => SetBool("hasCityKey", true) },
            { "lovekey",       _ => SetBool("hasLoveKey", true) },
            { "slykey",        _ => SetBool("hasSlykey", true) },
            { "spakey",        _ => SetBool("hasSpaKey", true) },
            { "waterwayskey",  _ => SetBool("hasWaterwaysKey", true) },
            { "whitekey",      _ => SetBool("hasWhiteKey", true) },
            { "menderkey",     _ => SetBool("hasMenderKey", true) },

            // Collectibles (optional count)
            { "paleore",       args => AddInt("ore", ParseCount(args)) },
            { "egg",           args => AddInt("rancidEggs", ParseCount(args)) },
            { "journal",       args => AddInt("trinket1", ParseCount(args)) },
            { "seal",          args => AddInt("trinket2", ParseCount(args)) },
            { "idol",          args => AddInt("trinket3", ParseCount(args)) },
            { "arcaneegg",     args => AddInt("trinket4", ParseCount(args)) },

            // Nail upgrades
            { "nailupgrade",   args => { int n = Math.Min(4, ParseCount(args)); SetInt("nailSmithUpgrades", n); UpdateNailDamage(n); } },

            // Void Heart (all three fragments, full royalCharmState)
            { "voidheart",     _ => { SetBool("gotQueenFragment", true); SetBool("gotKingFragment", true); SetInt("royalCharmState", 4); } },

            // Maps & misc
            { "map",           _ => SetBool("hasMap", true) },

            // Soul (adds 33 soul = 1 bar)
            { "soul",          args => { var hc = HeroController.instance; if (hc != null) hc.AddMPCharge(33 * ParseCount(args)); } },
        };

        public static void Execute(string arg)
        {
            if (string.IsNullOrEmpty(arg))
            {
                Logger.Log("[Give] Usage: give <item> [amount]");
                return;
            }

            string[] parts = arg.Split(new char[]{' '}, 2);
            string key = parts[0];
            string[] rest = parts.Length > 1 ? parts[1].Split(' ') : new string[0];

            Action<string[]> action;
            if (Items.TryGetValue(key, out action))
            {
                try { action(rest); Logger.Log("[Give] Gave: " + arg); }
                catch (Exception ex) { Logger.LogError("[Give] Failed to give '" + arg + "'", ex); }
            }
            else
            {
                Logger.Log("[Give] Unknown item: '" + key + "'");
            }
        }

        private static int ParseCount(string[] args)
        {
            int n;
            return (args.Length > 0 && int.TryParse(args[0], out n) && n > 0) ? n : 1;
        }

        private static PlayerData PD { get { return PlayerData.instance; } }

        private static void SetBool(string field, bool val)
        {
            PD.SetBool(field, val);
        }

        private static void SetInt(string field, int val)
        {
            PD.SetInt(field, val);
        }

        private static void AddInt(string field, int amount)
        {
            int cur = PD.GetInt(field);
            PD.SetInt(field, cur + amount);
        }

        private static void CheckAllNailArts()
        {
            if (PD.GetBool("hasCyclone") && PD.GetBool("hasDashSlash") && PD.GetBool("hasUpwardSlash"))
                SetBool("hasAllNailArts", true);
        }

        private static void UpdateNailDamage(int upgrades)
        {
            int[] dmg = { 5, 9, 13, 17, 21 };
            PD.SetInt("nailDamage", dmg[Math.Min(upgrades, 4)]);
            PlayMakerFSM.BroadcastEvent("UPDATE NAIL DAMAGE");
        }
    }
}
