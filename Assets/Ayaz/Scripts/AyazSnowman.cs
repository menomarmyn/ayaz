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

        // Вернуть снеговика на место (при перезапуске).
        public void ResetSnowman()
        {
            transform.position = startPos;
            dir = 1f;
            gameObject.SetActive(true);
        }
    }
}
