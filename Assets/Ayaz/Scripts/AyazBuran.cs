using UnityEngine;

namespace AyazAta
{
    public class AyazBuran : MonoBehaviour
    {
        public static float Wind { get; private set; }

        public float calm = 5f;
        public float gust = 3.5f;
        public float warnTime = 1.2f;
        public float strength = 6f;

        float timer;
        float dir = -1f;
        bool blowing, warned;
        ParticleSystem snow;
        float baseRate;
        ParticleSystem.MinMaxCurve baseVelX;

        void OnEnable()
        {
            timer = 0f;
            blowing = warned = false;
            Wind = 0f;
            if (snow == null)
            {
                var go = GameObject.Find("Snowfall");
                if (go != null)
                {
                    snow = go.GetComponent<ParticleSystem>();
                    baseRate = snow.emission.rateOverTime.constant;
                    baseVelX = snow.velocityOverLifetime.x;
                }
            }
        }

        void OnDisable()
        {
            Stop();
        }

        void Update()
        {
            var game = AyazGame.Instance;
            var level = GetComponent<AyazLevel>();
            bool fight = game != null && game.State == GameState.Playing
                         && (level == null || level.boss == null || !level.boss.Defeated);
            if (!fight)
            {
                if (blowing || Wind != 0f) Stop();
                timer = 0f;
                warned = false;
                return;
            }

            timer += Time.deltaTime;
            if (!blowing)
            {
                if (!warned && timer >= calm - warnTime)
                {
                    warned = true;
                    dir = Random.value < 0.5f ? -1f : 1f;
                    game.ShowWarn("BURAN! HIDE BEHIND A SNOW BLOCK (E)");
                }
                if (timer >= calm)
                {
                    timer = 0f;
                    blowing = true;
                    Wind = dir * strength;
                    AyazAudio.SetWind(3f);
                    if (snow != null)
                    {
                        var em = snow.emission;
                        em.rateOverTime = baseRate * 6f;
                        var vel = snow.velocityOverLifetime;
                        vel.x = new ParticleSystem.MinMaxCurve(dir * 14f, dir * 22f);
                    }
                }
            }
            else if (timer >= gust)
            {
                timer = 0f;
                warned = false;
                Stop();
            }
        }

        void Stop()
        {
            blowing = false;
            Wind = 0f;
            AyazAudio.SetWind(1f);
            if (snow != null)
            {
                var em = snow.emission;
                em.rateOverTime = baseRate;
                var vel = snow.velocityOverLifetime;
                vel.x = baseVelX;
            }
        }
    }
}
