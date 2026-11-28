using System;
using UnityEngine;

namespace HKPracticeTool
{
    public static class MeowCommand
    {
        private static AudioClip _meowClip;

        public static void Execute(MonoBehaviour host)
        {
            HeroController hc = HeroController.instance;
            if (hc == null)
            {
                Logger.Log("[Meow] HeroController is null");
                return;
            }

            if (_meowClip == null)
                _meowClip = CreateMeowClip();

            AudioSource.PlayClipAtPoint(_meowClip, hc.transform.position, 1f);
            SpawnCommand.SpawnAtHero(host, "crawlid", 100, 0.8f);
            Logger.Log("[Meow] Meow! Spawning 100 crawlers onto player");
        }

        private static AudioClip CreateMeowClip()
        {
            int sampleRate = 22050;
            int samples = (int)(sampleRate * 0.48f);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                // Pitch contour: rises from 580Hz to 920Hz then drops to 460Hz
                float freq = t < 0.35f
                    ? Mathf.Lerp(580f, 920f, t / 0.35f)
                    : Mathf.Lerp(920f, 460f, (t - 0.35f) / 0.65f);

                // Amplitude envelope with smooth attack and decay
                float attack = Mathf.Clamp01(t / 0.08f);
                float decay = Mathf.Clamp01((1f - t) / 0.25f);
                float env = attack * decay;

                phase += 2f * Mathf.PI * freq / sampleRate;
                // Fundamental + 2nd and 3rd harmonics for a cat-like vocal timbre
                float wave = Mathf.Sin(phase) * 0.6f
                           + Mathf.Sin(phase * 2f) * 0.28f
                           + Mathf.Sin(phase * 3f) * 0.12f;
                data[i] = Mathf.Clamp(wave * env * 0.85f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("PracticeMeow", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
