using System.Collections.Generic;
using UnityEngine;

namespace AyazAta
{
    public class AyazSnowBlock : MonoBehaviour
    {
        static readonly List<AyazSnowBlock> all = new List<AyazSnowBlock>();

        public float lifetime = 5f;
        public float meltTime = 1.5f;

        float bornAt;
        SpriteRenderer sr;
        Color baseColor;

        void Awake()
        {
            bornAt = Time.time;
            sr = GetComponent<SpriteRenderer>();
            if (sr != null) baseColor = sr.color;
            all.Add(this);
        }

        void OnDestroy()
        {
            all.Remove(this);
        }

        void Update()
        {
            float age = Time.time - bornAt;
            if (age >= lifetime)
            {
                AyazFX.Melt(transform.position);
                Destroy(gameObject);
                return;
            }

            if (sr != null && age > lifetime - meltTime)
            {
                float k = (lifetime - age) / meltTime;
                bool blink = Mathf.Repeat(age * 6f, 1f) < 0.5f;
                var c = baseColor;
                c.a = blink ? Mathf.Lerp(0.3f, 1f, k) : Mathf.Lerp(0.15f, 0.8f, k);
                sr.color = c;
            }
        }

        public static void ClearAll()
        {
            foreach (var b in all.ToArray())
                if (b != null) Destroy(b.gameObject);
            all.Clear();
        }
    }
}
