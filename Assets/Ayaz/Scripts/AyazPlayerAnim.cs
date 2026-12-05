using UnityEngine;

namespace AyazAta
{
    // Покадровая анимация героя: стоит, бежит, летит вверх, падает.
    // Кадры — отдельные спрайты, скрипт просто подставляет нужный по времени.
    [RequireComponent(typeof(AyazPlayer))]
    public class AyazPlayerAnim : MonoBehaviour
    {
        public SpriteRenderer target;
        public Sprite[] idle;
        public Sprite[] run;
        public Sprite jumpUp;
        public Sprite jumpFall;
        public float idleFps = 10f;
        public float runFps = 16f;

        AyazPlayer player;

        void Awake()
        {
            player = GetComponent<AyazPlayer>();
        }

        void Update()
        {
            if (target == null)
                return;

            Sprite frame;
            if (!player.IsGrounded)
                frame = player.VerticalSpeed > 0f ? jumpUp : jumpFall;
            else if (Mathf.Abs(player.HorizontalSpeed) > 0.5f)
                frame = Pick(run, runFps);
            else
                frame = Pick(idle, idleFps);

            if (frame != null)
                target.sprite = frame;
        }

        static Sprite Pick(Sprite[] frames, float fps)
        {
            if (frames == null || frames.Length == 0)
                return null;
            int i = Mathf.FloorToInt(Time.time * fps) % frames.Length;
            return frames[i];
        }
    }
}
