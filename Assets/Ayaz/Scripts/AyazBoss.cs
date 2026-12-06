using UnityEngine;

namespace AyazAta
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class AyazBoss : MonoBehaviour
    {
        public int maxHealth = 6;
        public float speed = 2.2f;
        public float minX = 6f, maxX = 24f;
        public float attackInterval = 2.9f;
        public float windUp = 0.75f;
        public float hopInterval = 4.5f;
        public float stompBounce = 12f;
        public SpriteRenderer[] bodies;
        public Sprite ballSprite;
        public Material ballMaterial;

        public int Health { get; private set; }
        public bool Defeated => Health <= 0;

        Vector3 startLocal;
        float dir = -1f;
        float attackTimer, hopTimer, hurtUntil, hopStart = -1f;
        BoxCollider2D box;
        AyazPlayer player;
        Color[] baseColors;
        const float HopTime = 0.9f, HopHeight = 3.5f;

        void Awake()
        {
            box = GetComponent<BoxCollider2D>();
            startLocal = transform.localPosition;
            baseColors = new Color[bodies.Length];
            for (int i = 0; i < bodies.Length; i++) baseColors[i] = bodies[i].color;
            Health = maxHealth;
        }

        public void ResetBoss()
        {
            Health = maxHealth;
            transform.localPosition = startLocal;
            dir = -1f;
            attackTimer = 0f;
            hopTimer = 0f;
            hopStart = -1f;
            hurtUntil = 0f;
            Tint(1f, Color.white);
            gameObject.SetActive(true);
        }

        void Update()
        {
            var game = AyazGame.Instance;
            if (game == null || game.State != GameState.Playing || Defeated)
                return;
            if (player == null) player = FindFirstObjectByType<AyazPlayer>();
            if (player == null) return;

            bool angry = Health <= maxHealth / 2;
            var p = transform.localPosition;

            p.x += dir * (angry ? speed * 1.5f : speed) * Time.deltaTime;
            if (p.x > maxX) { p.x = maxX; dir = -1f; }
            if (p.x < minX) { p.x = minX; dir = 1f; }

            if (angry)
            {
                if (hopStart < 0f)
                {
                    hopTimer += Time.deltaTime;
                    if (hopTimer >= hopInterval) { hopTimer = 0f; hopStart = Time.time; }
                }
                if (hopStart >= 0f)
                {
                    float k = (Time.time - hopStart) / HopTime;
                    if (k >= 1f)
                    {
                        hopStart = -1f;
                        p.y = startLocal.y;
                        Land();
                    }
                    else
                    {
                        p.y = startLocal.y + 4f * HopHeight * k * (1f - k);
                    }
                }
            }
            transform.localPosition = p;

            float face = player.transform.position.x >= transform.position.x ? 1f : -1f;
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * face;
            transform.localScale = s;

            attackTimer += Time.deltaTime;
            bool warn = attackTimer > attackInterval - windUp;
            if (Time.time < hurtUntil)
                Tint(Mathf.Repeat(Time.time * 10f, 1f) < 0.5f ? 0.3f : 1f, Color.white);
            else
                Tint(1f, warn ? new Color(1f, 0.5f, 0.45f) : Color.white);
            if (attackTimer >= attackInterval)
            {
                attackTimer = 0f;
                Volley();
            }
        }

        Vector2 Hand => (Vector2)transform.position + new Vector2(0.8f * Mathf.Sign(transform.localScale.x), 2.8f);

        void Volley()
        {
            Vector2 target = player.transform.position + Vector3.up * 0.8f;
            for (int i = -1; i <= 1; i++)
                AyazEnemySnowball.Spawn(Hand, target + new Vector2(i * 1.8f, 0f), ballSprite, ballMaterial, 0.6f);
            AyazAudio.Play(AyazAudio.Instance?.snowball, 0.7f);
        }

        void Land()
        {
            var cam = FindFirstObjectByType<AyazCamera>();
            if (cam != null) cam.Shake(0.35f, 0.4f);
            AyazAudio.Play(AyazAudio.Instance?.stomp);
            Vector2 from = (Vector2)transform.position + Vector2.up * 1.5f;
            AyazEnemySnowball.Spawn(from, from + new Vector2(-6f, -1.5f), ballSprite, ballMaterial, 0.5f);
            AyazEnemySnowball.Spawn(from, from + new Vector2(6f, -1.5f), ballSprite, ballMaterial, 0.5f);
        }

        void Tint(float alpha, Color tint)
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                var c = baseColors[i] * tint;
                c.a = baseColors[i].a * alpha;
                bodies[i].color = c;
            }
        }

        void OnTriggerEnter2D(Collider2D other) => Touch(other);
        void OnTriggerStay2D(Collider2D other) => Touch(other);

        void Touch(Collider2D other)
        {
            var game = AyazGame.Instance;
            if (game == null || game.State != GameState.Playing || Defeated)
                return;

            var ball = other.GetComponent<AyazSnowball>();
            if (ball != null)
            {
                Destroy(ball.gameObject);
                Damage();
                return;
            }

            var pl = other.GetComponent<AyazPlayer>();
            if (pl == null)
                return;

            bool fromAbove = pl.VerticalSpeed <= 0f && other.bounds.min.y > box.bounds.center.y + 0.3f;
            if (fromAbove)
            {
                pl.Bounce(stompBounce);
                Damage();
                return;
            }
            game.HitPlayer(Mathf.Sign(pl.transform.position.x - transform.position.x));
        }

        void Damage()
        {
            if (Time.time < hurtUntil)
                return;
            Health--;
            hurtUntil = Time.time + 0.8f;
            AyazAudio.Play(AyazAudio.Instance?.hit);
            var cam = FindFirstObjectByType<AyazCamera>();
            if (cam != null) cam.Shake(0.2f, 0.25f);
            AyazFX.Flash(bodies);
            AyazFX.SnowmanBreak(box.bounds.center);
            AyazFX.HitStop(AyazFX.Instance != null ? AyazFX.Instance.hitStopHurt : 0.07f);
            if (Defeated)
            {
                AyazEnemySnowball.ClearAll();
                gameObject.SetActive(false);
            }
            AyazGame.Instance.OnBossChanged();
        }
    }
}
