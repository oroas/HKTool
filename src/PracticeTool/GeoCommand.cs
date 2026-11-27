using UnityEngine;

namespace HKPracticeTool
{
    public static class GeoCommand
    {
        public static void Execute(int delta)
        {
            if (HeroController.instance == null || PlayerData.instance == null)
            {
                Logger.Log("[Geo] Null instance");
                return;
            }

            if (delta > 0)
            {
                HeroController.instance.AddGeo(delta);
            }
            else if (delta < 0)
            {
                int remove = Mathf.Min(-delta, PlayerData.instance.geo);
                if (remove > 0) HeroController.instance.TakeGeo(remove);
            }

            Logger.Log("[Geo] Changed by " + delta + " (total=" + PlayerData.instance.geo + ")");
        }
    }
}
