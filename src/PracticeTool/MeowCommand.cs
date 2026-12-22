using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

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

            if (_meowClip != null)
            {
                AudioSource.PlayClipAtPoint(_meowClip, hc.transform.position, 1f);
            }
            else if (host != null)
            {
                host.StartCoroutine(LoadAndPlayMeow(hc.transform.position));
            }
            else
            {
                _meowClip = CreateMeowClip();
                AudioSource.PlayClipAtPoint(_meowClip, hc.transform.position, 1f);
            }

            SpawnCommand.SpawnAtHero(host, "crawlid", 100, 0.8f);
            Logger.Log("[Meow] Meow! Spawning 100 crawlers onto player");
        }

        private static IEnumerator LoadAndPlayMeow(Vector3 pos)
        {
            string dir = Path.GetDirectoryName(typeof(MeowCommand).Assembly.Location);
            string path = Path.Combine(dir, "meow-1.mp3");
            if (!File.Exists(path))
                path = Path.GetFullPath(Path.Combine(dir, "..\\meow-1.mp3"));

            if (File.Exists(path))
            {
                string uri = new Uri(path).AbsoluteUri;
                using (UnityWebRequest uwr = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
                {
                    yield return uwr.SendWebRequest();
                    if (uwr.result == UnityWebRequest.Result.Success)
                    {
                        _meowClip = DownloadHandlerAudioClip.GetContent(uwr);
                    }
                }
            }

            if (_meowClip == null)
                _meowClip = CreateMeowClip();

            Vector3 playPos = HeroController.instance != null ? HeroController.instance.transform.position : pos;
            AudioSource.PlayClipAtPoint(_meowClip, playPos, 1f);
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
                float freq = t < 0.35f
                    ? Mathf.Lerp(580f, 920f, t / 0.35f)
                    : Mathf.Lerp(920f, 460f, (t - 0.35f) / 0.65f);

                float attack = Mathf.Clamp01(t / 0.08f);
                float decay = Mathf.Clamp01((1f - t) / 0.25f);
                float env = attack * decay;

                phase += 2f * Mathf.PI * freq / sampleRate;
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
