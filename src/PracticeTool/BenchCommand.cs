using System;
using System.Collections;
using UnityEngine;

namespace HKPracticeTool
{
    public static class BenchCommand
    {
        private static bool _watcherRunning = false;

        public static void Execute(MonoBehaviour host)
        {
            HeroController hc = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            if (hc == null || pd == null)
            {
                Logger.Log("[Bench] HeroController or PlayerData is null");
                return;
            }

            if (pd.atBench)
            {
                ExitBench(hc, pd);
                Logger.Log("[Bench] Exited bluetooth bench mode");
                return;
            }

            // Heal to full like resting at a bench without changing respawnScene/respawnMarkerName
            hc.MaxHealth();
            EventRegister.SendEvent("HERO HEALED FULL");

            // Enable bench charm-editing mode
            pd.SetBool("atBench", true);
            hc.NearBench(true);

            // Open the native inventory FSM so charms can be swapped immediately
            if (GameManager.instance != null && GameManager.instance.inventoryFSM != null)
            {
                GameManager.instance.inventoryFSM.SendEvent("OPEN");
            }

            if (!_watcherRunning && host != null)
            {
                host.StartCoroutine(WatchInventoryClose());
            }

            Logger.Log("[Bench] Bluetooth bench active (healed + charm editing unlocked, respawn unchanged)");
        }

        private static IEnumerator WatchInventoryClose()
        {
            _watcherRunning = true;
            PlayMakerFSM inv = GameManager.instance != null ? GameManager.instance.inventoryFSM : null;

            if (inv != null)
            {
                // Wait briefly for inventory to enter an open state
                float wait = 0f;
                while (wait < 1.0f && inv.ActiveStateName == "Closed")
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }

                // Wait until player closes the inventory
                while (inv != null && inv.ActiveStateName != "Closed")
                {
                    yield return null;
                }

                HeroController hc = HeroController.instance;
                PlayerData pd = PlayerData.instance;
                if (hc != null && pd != null && pd.atBench)
                {
                    ExitBench(hc, pd);
                    Logger.Log("[Bench] Inventory closed, bluetooth bench deactivated");
                }
            }

            _watcherRunning = false;
        }

        private static void ExitBench(HeroController hc, PlayerData pd)
        {
            pd.SetBool("atBench", false);
            hc.NearBench(false);
            hc.CharmUpdate();
        }
    }
}
