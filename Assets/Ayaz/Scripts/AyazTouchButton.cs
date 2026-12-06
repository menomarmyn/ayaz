using UnityEngine;
using UnityEngine.EventSystems;

namespace AyazAta
{
    // Что сейчас нажато на экранных кнопках (телефон / планшет). Герой читает это вместе с клавиатурой.
    public static class AyazTouch
    {
        public static bool Left, Right, Jump;
        static int jumpDownFrame = -1, jumpUpFrame = -1, buildFrame = -1, rollFrame = -1;

        public static bool JumpDown => jumpDownFrame == Time.frameCount;
        public static bool JumpUp => jumpUpFrame == Time.frameCount;
        public static bool Build => buildFrame == Time.frameCount;
        public static bool Roll => rollFrame == Time.frameCount;

        // Нажатие засчитывается в следующем кадре: кнопка ловит палец до Update героя или после — неважно.
        public static void Press(AyazTouchButton.Kind kind)
        {
            int f = Time.frameCount + 1;
            switch (kind)
            {
                case AyazTouchButton.Kind.Left: Left = true; break;
                case AyazTouchButton.Kind.Right: Right = true; break;
                case AyazTouchButton.Kind.Jump: Jump = true; jumpDownFrame = f; break;
                case AyazTouchButton.Kind.Build: buildFrame = f; break;
                case AyazTouchButton.Kind.Roll: rollFrame = f; break;
                case AyazTouchButton.Kind.Pause:
                    if (AyazGame.Instance != null) AyazGame.Instance.Pause();
                    break;
            }
        }

        public static void Release(AyazTouchButton.Kind kind)
        {
            switch (kind)
            {
                case AyazTouchButton.Kind.Left: Left = false; break;
                case AyazTouchButton.Kind.Right: Right = false; break;
                case AyazTouchButton.Kind.Jump:
                    if (Jump) jumpUpFrame = Time.frameCount + 1;
                    Jump = false;
                    break;
            }
        }

        public static void ReleaseAll()
        {
            Left = Right = Jump = false;
        }
    }

    // Экранная кнопка: держишь — нажата, отпустил или увёл палец — отпущена.
    public class AyazTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum Kind { Left, Right, Jump, Build, Roll, Pause }
        public Kind kind;

        bool held;

        public void OnPointerDown(PointerEventData e)
        {
            held = true;
            AyazTouch.Press(kind);
        }

        public void OnPointerUp(PointerEventData e) => Up();
        public void OnPointerExit(PointerEventData e) => Up();

        void OnDisable() => Up();

        void Up()
        {
            if (!held) return;
            held = false;
            AyazTouch.Release(kind);
        }
    }
}
