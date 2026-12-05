using UnityEngine;

namespace AyazAta
{
    // Злой снеговик (заколдованный Жалмауыз кемпір): ходит туда-сюда по земле.
    // Обычный: прыгнул сверху — рассыпается. Коснулся сбоку — удар.
    // Ледяной (spiky, сосульки на голове): прыгать на него нельзя — это тоже удар. Только обходить.
    [RequireComponent(typeof(BoxCollider2D))]
    public class AyazSnowman : MonoBehaviour
    {
        [Tooltip("Ледяной снеговик с сосульками: на него нельзя прыгать.")]
        public bool spiky;
        public float speed = 2f;
        [Tooltip("На сколько юнитов от старта ходит влево и вправо.")]
        public float patrolDistance = 3f;
        public float stompBounce = 10f;

        [Header("Метатель")]
        [Tooltip("Стоит на месте и кидает снежки по дуге в героя.")]
        public bool thrower;
        public float throwInterval = 2.2f;
        [Tooltip("Ближе этого расстояния начинает кидать.")]
        public float throwRange = 11f;
        [Tooltip("Сколько секунд снеговик краснеет перед броском — предупреждение.")]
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
            // Дошёл до края маршрута — разворот.
            if (p.x > startPos.x + patrolDistance) { p.x = startPos.x + patrolDistance; dir = -1f; }
            if (p.x < startPos.x - patrolDistance) { p.x = startPos.x - patrolDistance; dir = 1f; }
            transform.position = p;

            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * dir;
            transform.localScale = s;
        }

        // Stay — чтобы снеговик снова ударил, если герой так и стоит в нём после мигания.
        void OnTriggerEnter2D(Collider2D other) => Touch(other);
        void OnTriggerStay2D(Collider2D other) => Touch(other);

        void Touch(Collider2D other)
        {
            if (AyazGame.Instance == null || AyazGame.Instance.State != GameState.Playing)
                return;

            // Снежок сбивает любого снеговика, даже ледяного, и катится дальше.
            if (other.GetComponent<AyazSnowball>() != null)
            {
                AyazAudio.Play(AyazAudio.Instance?.stomp);
                gameObject.SetActive(false);
                return;
            }

            var player = other.GetComponent<AyazPlayer>();
            if (player == null)
                return;

            // Сверху: герой падает и его ноги выше середины снеговика.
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
            // Смотрит на героя.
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
            // Перед броском краснеет — у героя есть время спрятаться за блок или отпрыгнуть.
            if (body != null)
                body.color = throwTimer > throwInterval - windUp ? warnColor : Color.white;
            if (throwTimer >= throwInterval)
            {
                throwTimer = 0f;
                Throw(player.transform.position + Vector3.up * 0.8f);
            }
        }

        // Бросок по дуге: снежок прилетает в точку, где герой стоял в момент броска.
        void Throw(Vector2 target)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(0.5f * Mathf.Sign(transform.localScale.x), 1.5f);
            Vector2 d = target - from;
            float flight = Mathf.Clamp(Mathf.Abs(d.x) / 7f, 0.6f, 1.3f);
            const float gravityScale = 1.5f;
            float g = -Physics2D.gravity.y * gravityScale;
            var v = new Vector2(d.x / flight, d.y / flight + 0.5f * g * flight);

            var go = new GameObject("EnemySnowball");
            go.transform.position = from;
            go.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ballSprite;
            if (ballMaterial != null) sr.sharedMaterial = ballMaterial;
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
            AyazAudio.Play(AyazAudio.Instance?.snowball, 0.5f);
        }

        // Вернуть снеговика на место (при перезапуске).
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
