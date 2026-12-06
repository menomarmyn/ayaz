using UnityEngine;

namespace AyazAta
{
    public class AyazGoal : MonoBehaviour
    {
        public Color closedColor = new Color(0.3f, 0.2f, 0.12f);
        public Color openColor = new Color(1f, 0.8f, 0.35f);
        public SpriteRenderer door;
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
            if (other.GetComponent<AyazPlayer>() != null && AyazGame.Instance != null)
                AyazGame.Instance.Win();
        }
    }
}
