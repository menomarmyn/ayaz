using System.Collections.Generic;
using UnityEngine;

namespace AyazAta
{
    // Снежный блок, который построил герой. Стоит несколько секунд, потом тает:
    // в конце мигает и становится прозрачным, затем исчезает.
    public class AyazSnowBlock : MonoBehaviour
    {
        static readonly List<AyazSnowBlock> all = new List<AyazSnowBlock>();

        [Tooltip("Сколько секунд блок живёт.")]
        public float lifetime = 5f;
        [Tooltip("Последние столько секунд блок заметно тает (мигает и бледнеет).")]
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
                Destroy(gameObject);
                return;
            }

            if (sr != null && age > lifetime - meltTime)
            {
                float k = (lifetime - age) / meltTime;              // 1 -> 0 по мере таяния
                bool blink = Mathf.Repeat(age * 6f, 1f) < 0.5f;
                var c = baseColor;
                c.a = blink ? Mathf.Lerp(0.3f, 1f, k) : Mathf.Lerp(0.15f, 0.8f, k);
                sr.color = c;
            }
        }

        // Убрать все блоки (при перезапуске уровня).
        public static void ClearAll()
        {
            foreach (var b in all.ToArray())
                if (b != null) Destroy(b.gameObject);
            all.Clear();
        }
    }
}
