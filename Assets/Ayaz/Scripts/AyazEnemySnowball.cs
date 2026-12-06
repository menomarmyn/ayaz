using System.Collections.Generic;
using UnityEngine;

namespace AyazAta
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class AyazEnemySnowball : MonoBehaviour
    {
        static readonly List<AyazEnemySnowball> all = new List<AyazEnemySnowball>();

        public float lifetime = 4f;
        float bornAt;

        void Awake()
        {
            bornAt = Time.time;
            all.Add(this);
        }

        void OnDestroy()
        {
            all.Remove(this);
        }

        void Update()
        {
            if (Time.time - bornAt > lifetime || transform.position.y < -8f)
                Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<AyazPlayer>();
            if (player != null)
            {
                if (AyazGame.Instance != null)
                    AyazGame.Instance.HitPlayer(Mathf.Sign(player.transform.position.x - transform.position.x));
                Destroy(gameObject);
                return;
            }

            if (!other.isTrigger)
                Destroy(gameObject);
        }

        public static void Spawn(Vector2 from, Vector2 target, Sprite sprite, Material material, float size)
        {
            Vector2 d = target - from;
            float flight = Mathf.Clamp(Mathf.Abs(d.x) / 7f, 0.6f, 1.3f);
            const float gravityScale = 1.5f;
            float g = -Physics2D.gravity.y * gravityScale;
            var v = new Vector2(d.x / flight, d.y / flight + 0.5f * g * flight);

            var go = new GameObject("EnemySnowball");
            go.transform.position = from;
            go.transform.localScale = new Vector3(size, size, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (material != null) sr.sharedMaterial = material;
            sr.color = new Color(0.85f, 0.93f, 1f);
            sr.sortingOrder = 9;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = gravityScale;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.linearVelocity = v;
            rb.angularVelocity = 360f;
            go.AddComponent<AyazEnemySnowball>();
        }

        public static void ClearAll()
        {
            foreach (var b in all.ToArray())
                if (b != null) Destroy(b.gameObject);
            all.Clear();
        }
    }
}
