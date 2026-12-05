using UnityEngine;

namespace AyazAta
{
    // Салют при победе: каждые полсекунды взрыв разноцветных искр в случайном месте неба над шаныраком.
    [RequireComponent(typeof(ParticleSystem))]
    public class AyazFireworks : MonoBehaviour
    {
        public float interval = 0.5f;
        public int sparksPerBurst = 70;
        [Tooltip("В каком прямоугольнике вокруг центра появляются взрывы.")]
        public Vector2 area = new Vector2(10f, 4f);

        static readonly Color[] colors =
        {
            new Color(1f, 0.85f, 0.3f),
            new Color(1f, 0.35f, 0.35f),
            new Color(0.45f, 0.8f, 1f),
            new Color(0.6f, 1f, 0.55f),
            new Color(1f, 0.55f, 0.95f),
        };

        ParticleSystem ps;
        Vector3 center;
        bool playing;
        float nextBurst;

        void Awake()
        {
            ps = GetComponent<ParticleSystem>();
        }

        // Начать салют с центром в точке center.
        public void Play(Vector3 at)
        {
            center = at;
            playing = true;
            nextBurst = 0f;
            ps.Play();   // без Play выпущенные искры не двигаются
        }

        public void Stop()
        {
            playing = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void Update()
        {
            if (!playing || Time.time < nextBurst)
                return;
            nextBurst = Time.time + interval;

            var pos = center + new Vector3(Random.Range(-area.x, area.x) * 0.5f, Random.Range(-area.y, area.y) * 0.5f, 0f);
            var color = colors[Random.Range(0, colors.Length)];
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < sparksPerBurst; i++)
            {
                // Искры разлетаются по кругу с разной скоростью.
                float angle = Random.value * Mathf.PI * 2f;
                float speed = Random.Range(2f, 6f);
                p.position = pos;
                p.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed;
                p.startColor = color;
                p.startSize = Random.Range(0.08f, 0.18f);
                p.startLifetime = Random.Range(0.8f, 1.6f);
                ps.Emit(p, 1);
            }
        }
    }
}
