using UnityEngine;

namespace HKPracticeTool
{
    public static class SpeedCommand
    {
        private static bool _hasBaseSpeeds = false;
        private static float _baseRunSpeed;
        private static float _baseRunSpeedCh;
        private static float _baseRunSpeedChCombo;
        private static float _baseWalkSpeed;

        public static void Execute(float mult)
        {
            if (HeroController.instance == null)
            {
                Logger.Log("[Speed] HeroController is null");
                return;
            }
            if (mult <= 0f) mult = 1f;

            var hc = HeroController.instance;
            if (!_hasBaseSpeeds)
            {
                _baseRunSpeed = hc.RUN_SPEED;
                _baseRunSpeedCh = hc.RUN_SPEED_CH;
                _baseRunSpeedChCombo = hc.RUN_SPEED_CH_COMBO;
                _baseWalkSpeed = hc.WALK_SPEED;
                _hasBaseSpeeds = true;
            }

            hc.RUN_SPEED = _baseRunSpeed * mult;
            hc.RUN_SPEED_CH = _baseRunSpeedCh * mult;
            hc.RUN_SPEED_CH_COMBO = _baseRunSpeedChCombo * mult;
            hc.WALK_SPEED = _baseWalkSpeed * mult;

            Logger.Log("[Speed] Set to " + mult + "x (RUN=" + hc.RUN_SPEED + ", WALK=" + hc.WALK_SPEED + ")");
        }
    }
}
