using UnityEngine;

namespace AyazAta
{
    // Злой снеговик (слуга Жалмауыз кемпір): ходит туда-сюда по земле.
    // Прыгнул сверху — снеговик рассыпается. Коснулся сбоку — минус секунды до полуночи.
    [RequireComponent(typeof(BoxCollider2D))]
    public class AyazSnowman : MonoBehaviour
    {
        public float speed = 2f;
        [Tooltip("На сколько юнитов от старта ходит влево и вправо.")]
        public float patrolDistance = 3f;
        [Tooltip("Сколько секунд отнимает касание.")]
        public float timePenalty = 10f;
        public float stompBounce = 10f;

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

        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<AyazPlayer>();
            if (player == null || AyazGame.Instance == null || AyazGame.Instance.State != GameState.Playing)
                return;

            // Сверху: герой падает и его ноги выше середины снеговика.
            bool fromAbove = player.VerticalSpeed <= 0f && other.bounds.min.y > box.bounds.center.y;
            if (fromAbove)
            {
                player.Bounce(stompBounce);
                gameObject.SetActive(false);
                return;
            }

            if (player.IsInvulnerable)
                return;
            float side = Mathf.Sign(player.transform.position.x - transform.position.x);
            player.Knockback(side);
            AyazGame.Instance.Penalty(timePenalty);
        }

        // Вернуть снеговика на место (при перезапуске).
        public void ResetSnowman()
        {
            transform.position = startPos;
            dir = 1f;
            gameObject.SetActive(true);
        }
    }
}
