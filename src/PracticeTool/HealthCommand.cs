using UnityEngine;

namespace HKPracticeTool
{
    public static class HealthCommand
    {
        public static void SetMaxHealth(int targetMax)
        {
            if (HeroController.instance == null || PlayerData.instance == null)
            {
                Logger.Log("[Health] Cannot set max health: null instance");
                return;
            }

            if (targetMax < 1) targetMax = 1;

            // Raise the cap so the game allows our value
            if (targetMax > PlayerData.instance.maxHealthCap)
                PlayerData.instance.maxHealthCap = targetMax;

            PlayerData.instance.maxHealthBase = targetMax;
            PlayerData.instance.maxHealth = targetMax;

            if (PlayerData.instance.health > targetMax)
                PlayerData.instance.health = targetMax;
            if (PlayerData.instance.health < 1)
                PlayerData.instance.health = 1;

            PlayerData.instance.prevHealth = PlayerData.instance.health;
            HeroController.instance.MaxHealth();

            // Force HUD rebuild
            RefreshHealthHUD();

            Logger.Log("[Health] Max health set to " + targetMax + " (health=" + PlayerData.instance.health + ")");
        }

        public static void SetCurrentHealth(int value)
        {
            if (HeroController.instance == null || PlayerData.instance == null)
            {
                Logger.Log("[Health] Cannot set health: null instance");
                return;
            }

            int max = PlayerData.instance.maxHealth;
            if (value > max) value = max;
            if (value < 0) value = 0;

            PlayerData.instance.health = value;
            PlayerData.instance.prevHealth = value;

            // Force HUD rebuild
            RefreshHealthHUD();

            Logger.Log("[Health] Health set to " + value + " / " + max);
        }

        private static void RefreshHealthHUD()
        {
            // Toggle the HUD canvas to force mask icons to rebuild
            if (GameCameras.instance != null && GameCameras.instance.hudCanvas != null)
            {
                GameObject hud = GameCameras.instance.hudCanvas.gameObject;
                hud.SetActive(false);
                hud.SetActive(true);
            }

            HeroController.instance.CharmUpdate();
            EventRegister.SendEvent("HERO HEALED FULL");
        }
    }
}
