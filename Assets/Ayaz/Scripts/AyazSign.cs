using TMPro;
using UnityEngine;

namespace AyazAta
{
    public class AyazSign : MonoBehaviour
    {
        public float showDistance = 9f;
        public SpriteRenderer plate;
        public TMP_Text label;

        Transform player;
        float alpha = -1f;
        Color plateColor;

        void Awake()
        {
            if (plate != null) plateColor = plate.color;
        }

        void Start()
        {
            AyazLoc.Changed += Fit;
            Fit();
        }

        void OnDestroy()
        {
            AyazLoc.Changed -= Fit;
        }

        void Fit()
        {
            if (label == null || plate == null)
                return;
            label.ForceMeshUpdate();
            var b = label.textBounds.size;
            plate.size = new Vector2(b.x + 1.1f, b.y + 0.8f);
            plate.transform.localPosition = label.textBounds.center;
        }

        void Update()
        {
            if (player == null)
            {
                var p = FindAnyObjectByType<AyazPlayer>();
                if (p == null) return;
                player = p.transform;
            }
            float d = Mathf.Abs(player.position.x - transform.position.x);
            float target = d < showDistance ? 1f : 0.25f;
            alpha = alpha < 0f ? target : Mathf.MoveTowards(alpha, target, Time.deltaTime * 3f);
            if (plate != null) { var c = plateColor; c.a *= alpha; plate.color = c; }
            if (label != null) label.alpha = alpha;
            float s = 0.92f + 0.08f * alpha;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
