using UnityEngine;

namespace AyazAta
{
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
        Vector3 baseScale;
        bool wasGrounded = true;
        float squash, stretch;

        void Awake()
        {
            player = GetComponent<AyazPlayer>();
            if (target != null) baseScale = target.transform.localScale;
        }

        void LateUpdate()
        {
            if (target == null)
                return;
            bool g = player.IsGrounded;
            if (g && !wasGrounded) squash = 1f;
            if (!g && wasGrounded && player.VerticalSpeed > 0.1f) stretch = 1f;
            wasGrounded = g;
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 6f);
            stretch = Mathf.MoveTowards(stretch, 0f, Time.deltaTime * 4f);
            float sx = 1f + 0.2f * squash - 0.12f * stretch;
            float sy = 1f - 0.18f * squash + 0.14f * stretch;
            var s = target.transform.localScale;
            target.transform.localScale = new Vector3(Mathf.Sign(s.x == 0f ? 1f : s.x) * Mathf.Abs(baseScale.x) * sx, baseScale.y * sy, baseScale.z);
            float run = g ? Mathf.Clamp(player.HorizontalSpeed / 7f, -1f, 1f) : 0f;
            target.transform.localRotation = Quaternion.Euler(0f, 0f, -run * 5f);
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
