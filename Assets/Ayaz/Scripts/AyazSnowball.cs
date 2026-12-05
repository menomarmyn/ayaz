using System.Collections.Generic;
using UnityEngine;

namespace AyazAta
{
    // Снежок, который покатил герой. Катится по земле, растёт по пути и сбивает снеговиков
    // (в том числе ледяных, на которых нельзя прыгать). Упёрся в стену, упал в яму
    // или прокатился несколько секунд — исчезает.
    [RequireComponent(typeof(Rigidbody2D))]
    public class AyazSnowball : MonoBehaviour
    {
        static readonly List<AyazSnowball> all = new List<AyazSnowball>();

        public float speed = 8f;
        [Tooltip("На сколько растёт размер за секунду качения.")]
        public float growPerSecond = 0.5f;
        public float maxScale = 1.6f;
        public float lifetime = 4f;

        // Направление: -1 влево, 1 вправо. Задаёт герой при запуске.
        public float dir = 1f;

        Rigidbody2D rb;
        float bornAt;
        float lastX;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            bornAt = Time.time;
            lastX = transform.position.x;
            all.Add(this);
        }

        void OnDestroy()
        {
            all.Remove(this);
        }

        void FixedUpdate()
        {
            rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y);
            rb.angularVelocity = -dir * 540f;

            // Растёт, пока катится.
            float s = Mathf.Min(maxScale, transform.localScale.x + growPerSecond * Time.fixedDeltaTime);
            transform.localScale = new Vector3(s, s, 1f);

            float age = Time.time - bornAt;
            bool stuck = age > 0.2f && Mathf.Abs(transform.position.x - lastX) < 0.01f;   // упёрся в стену
            lastX = transform.position.x;
            if (stuck || age > lifetime || transform.position.y < -8f)
                Destroy(gameObject);
        }

        // Убрать все снежки (при перезапуске уровня).
        public static void ClearAll()
        {
            foreach (var b in all.ToArray())
                if (b != null) Destroy(b.gameObject);
            all.Clear();
        }
    }
}
