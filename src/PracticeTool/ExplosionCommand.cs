using System;
using UnityEngine;

namespace HKPracticeTool
{
    public static class ExplosionCommand
    {
        private static AudioClip _boomClip;

        public static void Execute()
        {
            HeroController hc = HeroController.instance;
            if (hc == null)
            {
                Logger.Log("[Explosion] HeroController is null");
                return;
            }

            Vector3 pos = hc.transform.position;

            // Try to use an existing Gas Explosion prefab from loaded resources first
            GameObject prefab = FindLoadedExplosionPrefab();
            if (prefab != null)
            {
                try
                {
                    GameObject go = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity);
                    go.SetActive(true);
                    Logger.Log("[Explosion] Spawned game explosion at " + pos);
                    return;
                }
                catch (Exception ex)
                {
                    Logger.LogError("[Explosion] Prefab instantiate failed, using fallback", ex);
                }
            }

            // Guaranteed Belfly-style explosion
            SpawnProceduralExplosion(pos);
            Logger.Log("[Explosion] Executed explosion at " + pos);
        }

        private static GameObject FindLoadedExplosionPrefab()
        {
            GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name;
                if (n.IndexOf("Gas Explosion", StringComparison.OrdinalIgnoreCase) >= 0)
                    return all[i];
            }
            return null;
        }

        private static void SpawnProceduralExplosion(Vector3 pos)
        {
            // Audio boom
            if (_boomClip == null) _boomClip = CreateBoomClip();
            AudioSource.PlayClipAtPoint(_boomClip, pos, 1f);

            // Camera shake
            if (GameCameras.instance != null && GameCameras.instance.cameraShakeFSM != null)
                GameCameras.instance.cameraShakeFSM.SendEvent("BigShake");

            // Damage all nearby enemies (50 damage like Belfly)
            Collider2D[] hits = Physics2D.OverlapCircleAll(pos, 4.5f);
            for (int i = 0; i < hits.Length; i++)
            {
                HealthManager hm = hits[i].GetComponent<HealthManager>();
                if (hm != null && !hm.isDead)
                {
                    hm.ApplyExtraDamage(50);
                }
            }

            // Visual particle burst
            GameObject fx = new GameObject("PracticeExplosionFX");
            fx.transform.position = pos;
            ParticleSystem ps = fx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = 0.45f;
            main.startSpeed = 12f;
            main.startSize = 1.2f;
            main.startColor = new Color(1f, 0.55f, 0.1f, 1f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 35) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;
            ps.Play();
            UnityEngine.Object.Destroy(fx, 1.5f);
        }

        private static AudioClip CreateBoomClip()
        {
            int sampleRate = 22050;
            int samples = (int)(sampleRate * 0.55f);
            float[] data = new float[samples];
            System.Random rng = new System.Random(42);
            float lowPass = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 7f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowPass = lowPass * 0.88f + noise * 0.12f;
                float sub = Mathf.Sin(2f * Mathf.PI * (90f * Mathf.Exp(-t * 5f)) * t);
                data[i] = Mathf.Clamp((lowPass * 2.5f + sub * 0.7f) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("PracticeBoom", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
