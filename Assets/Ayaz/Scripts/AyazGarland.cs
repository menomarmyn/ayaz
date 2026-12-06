using System.Collections.Generic;
using UnityEngine;

namespace AyazAta
{
    public class AyazGarland : MonoBehaviour
    {
        public float stepTime = 0.3f;
        public bool aurora;

        readonly List<SpriteRenderer> bulbs = new List<SpriteRenderer>();
        readonly List<Color> colors = new List<Color>();
        readonly List<SpriteRenderer> waves = new List<SpriteRenderer>();
        readonly List<Color> waveColors = new List<Color>();

        void Start()
        {
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.name == "Bulb") { bulbs.Add(r); colors.Add(r.color); }
                else if (r.name == "Aurora") { waves.Add(r); waveColors.Add(r.color); }
            }
        }

        void Update()
        {
            int step = Mathf.FloorToInt(Time.time / stepTime);
            for (int i = 0; i < bulbs.Count; i++)
            {
                bool dim = (i + step) % 3 == 0;
                var c = colors[i];
                bulbs[i].color = dim ? new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, c.a) : c;
            }
            for (int i = 0; i < waves.Count; i++)
            {
                var c = waveColors[i];
                c.a *= 0.55f + 0.45f * Mathf.Sin(Time.time * 0.7f + i * 1.3f);
                waves[i].color = c;
                var p = waves[i].transform.localPosition;
                p.y += Mathf.Sin(Time.time * 0.5f + i) * 0.002f;
                waves[i].transform.localPosition = p;
            }
        }
    }
}
