using System;
using System.Reflection;
using UnityEngine;

namespace HKPracticeTool
{
    public static class CombatCommand
    {
        // ── Slash speed ──────────────────────────────────────────────────────
        private static bool _slashBaseCached = false;
        private static float _baseAttackDuration;
        private static float _baseAttackDurationCh;
        private static float _baseAttackCooldown;
        private static float _baseAttackCooldownCh;
        private static float _baseAttackRecovery;
        private static float _baseAltAttackReset;

        public static void SetSlashSpeed(float mult)
        {
            HeroController hc = HeroController.instance;
            if (hc == null) { Logger.Log("[Slash] HeroController null"); return; }

            if (!_slashBaseCached)
            {
                _baseAttackDuration    = GetField<float>(hc, "ATTACK_DURATION");
                _baseAttackDurationCh  = GetField<float>(hc, "ATTACK_DURATION_CH");
                _baseAttackCooldown    = GetField<float>(hc, "ATTACK_COOLDOWN_TIME");
                _baseAttackCooldownCh  = GetField<float>(hc, "ATTACK_COOLDOWN_TIME_CH");
                _baseAttackRecovery    = GetField<float>(hc, "ATTACK_RECOVERY_TIME");
                _baseAltAttackReset    = GetField<float>(hc, "ALT_ATTACK_RESET");
                _slashBaseCached = true;
            }

            float inv = 1f / mult;
            SetField(hc, "ATTACK_DURATION",         _baseAttackDuration    * inv);
            SetField(hc, "ATTACK_DURATION_CH",       _baseAttackDurationCh  * inv);
            SetField(hc, "ATTACK_COOLDOWN_TIME",     _baseAttackCooldown    * inv);
            SetField(hc, "ATTACK_COOLDOWN_TIME_CH",  _baseAttackCooldownCh  * inv);
            SetField(hc, "ATTACK_RECOVERY_TIME",     _baseAttackRecovery    * inv);
            SetField(hc, "ALT_ATTACK_RESET",         _baseAltAttackReset    * inv);
            Logger.Log("[Slash] Set slash speed to " + mult + "x");
        }

        // ── Reach ────────────────────────────────────────────────────────────
        private static bool _reachBaseCached = false;
        private static int _baseNailRange;
        private static Vector3 _baseNailScale;

        public static void SetReach(float mult)
        {
            HeroController hc = HeroController.instance;
            if (hc == null) { Logger.Log("[Reach] HeroController null"); return; }

            if (!_reachBaseCached)
            {
                _baseNailRange = PlayerData.instance.nailRange;
                NailSlash ns = GetField<NailSlash>(hc, "normalSlash");
                _baseNailScale = ns != null ? ns.transform.localScale : Vector3.one;
                _reachBaseCached = true;
            }

            PlayerData.instance.SetInt("nailRange", (int)(_baseNailRange * mult));

            string[] slashes = { "normalSlash", "alternateSlash", "upSlash", "downSlash", "wallSlash" };
            foreach (string s in slashes)
            {
                NailSlash ns = GetField<NailSlash>(hc, s);
                if (ns != null)
                {
                    ns.transform.localScale = new Vector3(
                        _baseNailScale.x * mult,
                        _baseNailScale.y * mult,
                        _baseNailScale.z);
                }
            }

            Logger.Log("[Reach] Set reach to " + mult + "x");
        }

        // ── Reflection helpers ───────────────────────────────────────────────
        private static T GetField<T>(object obj, string name)
        {
            FieldInfo fi = obj.GetType().GetField(name,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fi == null) return default(T);
            object val = fi.GetValue(obj);
            if (val is T) return (T)val;
            return default(T);
        }

        private static void SetField(object obj, string name, object value)
        {
            FieldInfo fi = obj.GetType().GetField(name,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fi != null) fi.SetValue(obj, value);
        }
    }
}
