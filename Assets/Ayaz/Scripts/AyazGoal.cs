using UnityEngine;

namespace AyazAta
{
    // Шанырак (юрта) в конце уровня. Закрыт — дверь тёмная, пока не собраны все подарки.
    // Открыт — в двери тёплый свет. Герой дошёл до открытой юрты — победа.
    public class AyazGoal : MonoBehaviour
    {
        public Color closedColor = new Color(0.3f, 0.2f, 0.12f);
        public Color openColor = new Color(1f, 0.8f, 0.35f);
        [Tooltip("Дверь юрты: меняет цвет. Если не задана — красится сам объект.")]
        public SpriteRenderer door;
        [Tooltip("Свечение вокруг двери: включается, когда юрта открыта.")]
        public GameObject glow;

        public void SetOpen(bool open)
        {
            var sr = door != null ? door : GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.color = open ? openColor : closedColor;
            if (glow != null)
                glow.SetActive(open);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            // Игра сама проверит, все ли подарки собраны.
            if (other.GetComponent<AyazPlayer>() != null && AyazGame.Instance != null)
                AyazGame.Instance.Win();
        }
    }
}
