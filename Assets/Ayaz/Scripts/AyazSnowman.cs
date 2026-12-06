using UnityEngine;

namespace AyazAta
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class AyazSnowman : MonoBehaviour
    {
        public bool spiky;
        public float speed = 2f;
        public float patrolDistance = 3f;
        public float stompBounce = 10f;

        [Header("Метатель")]
        public bool thrower;
        public float throwInterval = 2.2f;
        public float throwRange = 11f;
        public float windUp = 0.45f;
        public Sprite ballSprite;
        public Material ballMaterial;
        public SpriteRenderer body;

        Vector3 startPos;
        float dir = 1f;
        BoxCollider2D box;

        void Awake()
        {
            startPos = transform.position;
            box = GetComponent<BoxCollider2D>();
        }

        void Update()
        {
            if (AyazGame.Instance != null && AyazGame.Instance.State != GameState.Playing)
                return;

            if (thrower)
            {
                UpdateThrower();
                return;
            }

            var p = transform.position;
            p.x += dir * speed * Time.deltaTime;

            if (p.x > startPos.x + patrolDistance) { p.x = startPos.x + patrolDistance; dir = -1f; }
            if (p.x < startPos.x - patrolDistance) { p.x = startPos.x - patrolDistance; dir = 1f; }
            transform.position = p;

            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * dir;
            transform.localScale = s;
        }

        void OnTriggerEnter2D(Collider2D other) => Touch(other);
        void OnTriggerStay2D(Collider2D other) => Touch(other);

        void Touch(Collider2D other)
        {
            if (AyazGame.Instance == null || AyazGame.Instance.State != GameState.Playing)
                return;

            if (other.GetComponent<AyazSnowball>() != null)
            {
                AyazAudio.Play(AyazAudio.Instance?.stomp);
                gameObject.SetActive(false);
                return;
            }

            var player = other.GetComponent<AyazPlayer>();
            if (player == null)
                return;

            bool fromAbove = player.VerticalSpeed <= 0f && other.bounds.min.y > box.bounds.center.y;
            if (fromAbove && !spiky)
            {
                player.Bounce(stompBounce);
                AyazAudio.Play(AyazAudio.Instance?.stomp);
                gameObject.SetActive(false);
                return;
            }

            float side = Mathf.Sign(player.transform.position.x - transform.position.x);
            AyazGame.Instance.HitPlayer(side);
        }

        AyazPlayer player;
        float throwTimer;
        static readonly Color warnColor = new Color(1f, 0.55f, 0.45f);

        void UpdateThrower()
        {
            if (player == null)
                player = FindFirstObjectByType<AyazPlayer>();
            if (player == null)
                return;

            Vector2 to = player.transform.position - transform.position;

            float face = to.x >= 0f ? 1f : -1f;
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * face;
            transform.localScale = s;

            if (to.magnitude > throwRange)
            {
                throwTimer = 0f;
                if (body != null) body.color = Color.white;
                return;
            }

            throwTimer += Time.deltaTime;

            if (body != null)
                body.color = throwTimer > throwInterval - windUp ? warnColor : Color.white;
            if (throwTimer >= throwInterval)
            {
                throwTimer = 0f;
                Throw(player.transform.position + Vector3.up * 0.8f);
            }
        }

        void Throw(Vector2 target)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(0.5f * Mathf.Sign(transform.localScale.x), 1.5f);
            AyazEnemySnowball.Spawn(from, target, ballSprite, ballMaterial, 0.45f);
            AyazAudio.Play(AyazAudio.Instance?.snowball, 0.5f);
        }

        public void ResetSnowman()
        {
            transform.position = startPos;
            dir = 1f;
            throwTimer = 0f;
            if (body != null) body.color = Color.white;
            gameObject.SetActive(true);
        }
    }
}
