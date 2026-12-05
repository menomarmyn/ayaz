using UnityEngine;

namespace AyazAta
{
    // Шанырак в конце уровня. Закрыт (тусклый), пока не собраны все подарки.
    // Открыт (яркий) — герой дошёл до него, значит победа.
    public class AyazGoal : MonoBehaviour
    {
        public Color closedColor = new Color(0.45f, 0.4f, 0.3f);
        public Color openColor = new Color(1f, 0.82f, 0.25f);

        SpriteRenderer sr;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        public void SetOpen(bool open)
        {
            if (sr != null)
                sr.color = open ? openColor : closedColor;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            // Игра сама проверит, все ли подарки собраны.
            if (other.GetComponent<AyazPlayer>() != null && AyazGame.Instance != null)
                AyazGame.Instance.Win();
        }
    }
}
