using UnityEngine;

namespace AyazAta
{
    // Подарок: покачивается на месте, герой касается — подарок собран.
    public class AyazGift : MonoBehaviour
    {
        [Tooltip("Насколько высоко подарок покачивается вверх-вниз.")]
        public float bobHeight = 0.15f;
        public float bobSpeed = 3f;

        Vector3 startPos;

        void Awake()
        {
            startPos = transform.position;
        }

        void Update()
        {
            // Сдвиг фазы по x, чтобы подарки качались не все одновременно.
            float y = Mathf.Sin(Time.time * bobSpeed + startPos.x) * bobHeight;
            transform.position = startPos + new Vector3(0f, y, 0f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<AyazPlayer>() == null || AyazGame.Instance == null)
                return;
            if (AyazGame.Instance.CollectGift())
                gameObject.SetActive(false);
        }

        // Вернуть подарок на уровень (при перезапуске).
        public void ResetGift()
        {
            transform.position = startPos;
            gameObject.SetActive(true);
        }
    }
}
