using UnityEngine;

namespace AyazAta
{
    public class AyazUIPulse : MonoBehaviour
    {
        public float scale = 0.03f;
        public float bob = 8f;
        public float speed = 1.6f;

        RectTransform rt;
        Vector2 basePos;

        void Awake()
        {
            rt = GetComponent<RectTransform>();
            basePos = rt.anchoredPosition;
        }

        void Update()
        {
            float t = Time.unscaledTime * speed;
            rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Sin(t) * bob);
            float s = 1f + Mathf.Sin(t * 1.3f) * scale;
            rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
