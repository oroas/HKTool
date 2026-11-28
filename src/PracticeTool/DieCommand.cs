using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace HKPracticeTool
{
    public static class DieCommand
    {
        public static void Execute()
        {
            HeroController hc = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            if (hc == null || pd == null)
            {
                Logger.Log("[Die] HeroController or PlayerData is null");
                return;
            }

            try
            {
                hc.cState.invulnerable = false;
                pd.SetInt("health", 0);
                MethodInfo mi = typeof(HeroController).GetMethod("Die",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (mi != null)
                {
                    hc.StartCoroutine((IEnumerator)mi.Invoke(hc, null));
                    Logger.Log("[Die] Killed player");
                }
                else
                {
                    hc.TakeDamage(hc.gameObject, GlobalEnums.CollisionSide.other, 9999, 1);
                    Logger.Log("[Die] Applied fatal damage");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("[Die] Failed to kill player", ex);
            }
        }
    }
}
