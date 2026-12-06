using UnityEngine;
using UnityEngine.EventSystems;

namespace AyazAta
{
    public class AyazUIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public float hoverScale = 1.06f;
        public float pressScale = 0.95f;

        bool hover, press;
        Vector3 baseScale = Vector3.one;

        void Awake()
        {
            baseScale = transform.localScale;
        }

        void OnDisable()
        {
            hover = press = false;
            transform.localScale = baseScale;
        }

        void Update()
        {
            float target = press ? pressScale : hover ? hoverScale : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }

        public void OnPointerEnter(PointerEventData e)
        {
            hover = true;
            AyazAudio.Play(AyazAudio.Instance?.tick, 0.25f);
        }

        public void OnPointerExit(PointerEventData e) { hover = false; press = false; }
        public void OnPointerDown(PointerEventData e) { press = true; }
        public void OnPointerUp(PointerEventData e) { press = false; }
        public void OnSelect(BaseEventData e) { hover = true; }
        public void OnDeselect(BaseEventData e) { hover = false; }
    }
}
