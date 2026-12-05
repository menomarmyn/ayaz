using UnityEngine;

namespace AyazAta
{
    // Подарок: покачивается на месте, герой касается — подарок собран.
    // Если героя ударили, собранный подарок вылетает из мешка и мигает:
    // успел подобрать — ничего не потерял, не успел — подарок вернулся на своё место на уровне.
    public class AyazGift : MonoBehaviour
    {
        [Tooltip("Бонусный подарок: для открытия шанырака не нужен, даёт звезду.")]
        public bool isBonus;

        [Tooltip("Насколько высоко подарок покачивается вверх-вниз.")]
        public float bobHeight = 0.15f;
        public float bobSpeed = 3f;

        [Header("Выпавший подарок")]
        [Tooltip("Сколько секунд выпавший подарок мигает, прежде чем вернуться на место.")]
        public float dropTime = 3f;
        [Tooltip("Сколько секунд после выпадения его нельзя подобрать (чтобы не схватить сразу же).")]
        public float pickupDelay = 0.5f;

        Vector3 homePos;
        Vector3 basePos;
        bool dropped;
        float droppedAt;
        Vector3 dropFrom, dropTo;
        SpriteRenderer[] renderers;

        void Awake()
        {
            homePos = transform.position;
            basePos = homePos;
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        void Update()
        {
            if (dropped)
            {
                float t = Time.time - droppedAt;
                // Вылет дугой за 0.35 секунды, потом висит на месте и мигает.
                float k = Mathf.Clamp01(t / 0.35f);
                basePos = Vector3.Lerp(dropFrom, dropTo, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                SetVisible(Mathf.Repeat(t * 8f, 1f) < 0.6f);
                if (t >= dropTime)
                    ReturnHome();
            }

            // Сдвиг фазы по x, чтобы подарки качались не все одновременно.
            float y = Mathf.Sin(Time.time * bobSpeed + homePos.x) * bobHeight;
            transform.position = basePos + new Vector3(0f, y, 0f);
        }

        void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
        void OnTriggerStay2D(Collider2D other) => TryCollect(other);

        void TryCollect(Collider2D other)
        {
            if (other.GetComponent<AyazPlayer>() == null || AyazGame.Instance == null)
                return;
            if (dropped && Time.time - droppedAt < pickupDelay)
                return;
            if (!AyazGame.Instance.CollectGift(this))
                return;
            dropped = false;
            SetVisible(true);
            gameObject.SetActive(false);
        }

        // Подарок вылетает из мешка героя: from — где герой, side — куда лететь (-1 влево, 1 вправо).
        public void Drop(Vector3 from, float side)
        {
            dropFrom = from;
            dropTo = from + new Vector3(side * 1.5f, 1.5f, 0f);
            basePos = from;
            dropped = true;
            droppedAt = Time.time;
            gameObject.SetActive(true);
        }

        // Не успели подобрать — подарок снова лежит на своём месте на уровне.
        void ReturnHome()
        {
            dropped = false;
            basePos = homePos;
            SetVisible(true);
        }

        // Вернуть подарок на уровень (при перезапуске).
        public void ResetGift()
        {
            ReturnHome();
            transform.position = homePos;
            gameObject.SetActive(true);
        }

        void SetVisible(bool visible)
        {
            foreach (var r in renderers)
                r.enabled = visible;
        }
    }
}
