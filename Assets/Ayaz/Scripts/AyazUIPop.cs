using System.Collections;
using UnityEngine;

namespace AyazAta
{
    public class AyazUIPop : MonoBehaviour
    {
        public float delay;
        public float duration = 0.28f;
        public float from = 0.8f;

        CanvasGroup group;

        void OnEnable()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            StopAllCoroutines();
            StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            group.alpha = 0f;
            transform.localScale = Vector3.one * from;
            for (float t = 0f; t < delay; t += Time.unscaledDeltaTime)
                yield return null;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
            {
                float k = t - 1f;
                float back = 1f + 2.2f * k * k * k + 1.2f * k * k;
                float s = Mathf.LerpUnclamped(from, 1f, back);
                transform.localScale = new Vector3(s, s, 1f);
                group.alpha = Mathf.Clamp01(t * 2f);
                yield return null;
            }
            transform.localScale = Vector3.one;
            group.alpha = 1f;
        }
    }
}
