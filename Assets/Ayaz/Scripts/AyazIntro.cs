using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AyazAta
{
    public class AyazIntro : MonoBehaviour
    {
        [Serializable]
        public class Slide
        {
            [TextArea] public string text;
            public RectTransform art;
        }

        public Slide[] slides;
        public TextMeshProUGUI body;
        public CanvasGroup group;
        public TextMeshProUGUI hint;

        const string SeenKey = "ayaz_intro_seen";
        Action done;

        public static bool Seen => PlayerPrefs.GetInt(SeenKey, 0) == 1;

        public void Show(Action onDone)
        {
            done = onDone;
            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        public void Skip()
        {
            StopAllCoroutines();
            Finish();
        }

        bool Pressed()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) return true;
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) return true;
            var t = Touchscreen.current;
            return t != null && t.primaryTouch.press.wasPressedThisFrame;
        }

        IEnumerator Run()
        {
            for (int i = 0; i < slides.Length; i++)
            {
                foreach (var s in slides) if (s.art != null) s.art.gameObject.SetActive(false);
                var art = slides[i].art;
                if (art != null) art.gameObject.SetActive(true);
                string full = AyazLoc.T(slides[i].text);
                body.text = full;
                body.maxVisibleCharacters = 0;
                if (hint != null) hint.alpha = 0f;
                for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
                {
                    group.alpha = Mathf.Max(group.alpha, t / 0.35f);
                    yield return null;
                }
                group.alpha = 1f;
                float k = 0f;
                int shown = 0;
                yield return null;
                while (shown < full.Length)
                {
                    k += Time.unscaledDeltaTime * 45f;
                    int next = Mathf.Min(full.Length, Mathf.FloorToInt(k));
                    if (next != shown && next % 3 == 0) AyazAudio.Play(AyazAudio.Instance?.tick, 0.12f);
                    shown = next;
                    body.maxVisibleCharacters = shown;
                    if (art != null)
                    {
                        float z = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 0.8f);
                        art.localScale = new Vector3(z, z, 1f);
                    }
                    if (Pressed()) { shown = full.Length; body.maxVisibleCharacters = shown; yield return null; break; }
                    yield return null;
                }
                if (hint != null) hint.alpha = 1f;
                while (!Pressed())
                {
                    if (art != null)
                    {
                        float z = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 0.8f);
                        art.localScale = new Vector3(z, z, 1f);
                    }
                    if (hint != null) hint.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                    yield return null;
                }
                yield return null;
            }
            Finish();
        }

        void Finish()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            gameObject.SetActive(false);
            var d = done;
            done = null;
            d?.Invoke();
        }
    }
}
