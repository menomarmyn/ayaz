using UnityEngine;

namespace AyazAta
{
    public class AyazGift : MonoBehaviour
    {
        public bool isBonus;

        public float bobHeight = 0.15f;
        public float bobSpeed = 3f;

        [Header("Выпавший подарок")]
        public float dropTime = 3f;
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

                float k = Mathf.Clamp01(t / 0.35f);
                basePos = Vector3.Lerp(dropFrom, dropTo, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                SetVisible(Mathf.Repeat(t * 8f, 1f) < 0.6f);
                if (t >= dropTime)
                    ReturnHome();
            }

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
            AyazFX.GiftSparkle(transform.position);
            gameObject.SetActive(false);
        }

        public void Drop(Vector3 from, float side)
        {
            dropFrom = from;
            dropTo = from + new Vector3(side * 1.5f, 1.5f, 0f);
            basePos = from;
            dropped = true;
            droppedAt = Time.time;
            gameObject.SetActive(true);
        }

        void ReturnHome()
        {
            dropped = false;
            basePos = homePos;
            SetVisible(true);
        }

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
