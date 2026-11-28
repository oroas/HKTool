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
        private static readonly string[] SlashFields = { "normalSlash", "alternateSlash", "upSlash", "downSlash", "wallSlash" };
        private static readonly Vector3[] _baseSlashScales = new Vector3[5];

        public static void SetReach(float mult)
        {
            HeroController hc = HeroController.instance;
            if (hc == null) { Logger.Log("[Reach] HeroController null"); return; }

            if (!_reachBaseCached)
            {
                _baseNailRange = PlayerData.instance.nailRange;
                for (int i = 0; i < SlashFields.Length; i++)
                {
                    NailSlash ns = GetField<NailSlash>(hc, SlashFields[i]);
                    _baseSlashScales[i] = ns != null ? ns.scale : Vector3.one;
                }
                _reachBaseCached = true;
            }

            PlayerData.instance.SetInt("nailRange", (int)(_baseNailRange * mult));

            for (int i = 0; i < SlashFields.Length; i++)
            {
                NailSlash ns = GetField<NailSlash>(hc, SlashFields[i]);
                if (ns != null)
                {
                    Vector3 b = _baseSlashScales[i];
                    Vector3 scaled = new Vector3(b.x * mult, b.y * mult, b.z);
                    ns.scale = scaled;
                    ns.transform.localScale = scaled;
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
