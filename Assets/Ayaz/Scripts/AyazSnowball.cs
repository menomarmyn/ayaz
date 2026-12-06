using System.Collections.Generic;
using UnityEngine;

namespace AyazAta
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class AyazSnowball : MonoBehaviour
    {
        static readonly List<AyazSnowball> all = new List<AyazSnowball>();

        public float speed = 8f;
        public float growPerSecond = 0.5f;
        public float maxScale = 1.6f;
        public float lifetime = 4f;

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

            float s = Mathf.Min(maxScale, transform.localScale.x + growPerSecond * Time.fixedDeltaTime);
            transform.localScale = new Vector3(s, s, 1f);

            float age = Time.time - bornAt;
            bool stuck = age > 0.2f && Mathf.Abs(transform.position.x - lastX) < 0.01f;
            lastX = transform.position.x;
            if (stuck || age > lifetime || transform.position.y < -8f)
                Destroy(gameObject);
        }

        public static void ClearAll()
        {
            foreach (var b in all.ToArray())
                if (b != null) Destroy(b.gameObject);
            all.Clear();
        }
    }
}
