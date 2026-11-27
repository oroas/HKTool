namespace HKPracticeTool
{
    public static class InvincibilityCommand
    {
        public static void Toggle()
        {
            if (HeroController.instance == null)
            {
                Logger.Log("[Godmode] HeroController is null");
                return;
            }

            bool current = HeroController.instance.cState.invulnerable;
            HeroController.instance.cState.invulnerable = !current;

            string state = !current ? "ON" : "OFF";
            Logger.Log("[Godmode] Invincibility " + state);
        }
    }
}
