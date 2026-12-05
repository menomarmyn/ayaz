using UnityEngine;
using UnityEngine.InputSystem;

namespace AyazAta
{
    // Аяз Ата: бег влево-вправо и прыжок.
    // Управление: A/D или стрелки — бег, Space / W / стрелка вверх — прыжок.
    [RequireComponent(typeof(Rigidbody2D))]
    public class AyazPlayer : MonoBehaviour
    {
        [Header("Бег")]
        public float moveSpeed = 7f;

        [Header("Прыжок")]
        [Tooltip("Скорость отрыва. 15 при гравитации 3.5 даёт прыжок примерно на 3.3 юнита.")]
        public float jumpSpeed = 15f;
        [Tooltip("Сколько секунд после схода с края ещё можно прыгнуть.")]
        public float coyoteTime = 0.1f;
        [Tooltip("Сколько секунд помним нажатие прыжка до приземления.")]
        public float jumpBuffer = 0.12f;
        [Tooltip("Во сколько раз гасим скорость вверх, если кнопку отпустили рано (короткий прыжок).")]
        [Range(0f, 1f)] public float jumpCut = 0.5f;

        [Header("Удар врага")]
        [Tooltip("Сколько секунд после удара герой неуязвим и мигает.")]
        public float invulnerableTime = 1.2f;
        [Tooltip("Сколько секунд после удара управление не слушается (герой отлетает).")]
        public float stunTime = 0.3f;
        public Vector2 knockbackSpeed = new Vector2(6f, 7f);

        // Игра включает управление, когда начинается уровень.
        public bool ControlsEnabled { get; set; }
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public float VerticalSpeed => rb.linearVelocity.y;

        Rigidbody2D rb;
        SpriteRenderer[] renderers;
        float invulnerableUntil = -10f;
        float stunUntil = -10f;
        float moveInput;
        bool groundedThisStep;
        float lastGroundedTime = -10f;
        float lastJumpPressTime = -10f;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            renderers = GetComponentsInChildren<SpriteRenderer>();
        }

        void Update()
        {
            // Мигание во время неуязвимости.
            bool visible = !IsInvulnerable || Mathf.Repeat(Time.time * 12f, 1f) < 0.5f;
            foreach (var r in renderers)
                r.enabled = visible;

            var kb = Keyboard.current;
            if (kb == null || !ControlsEnabled || Time.time < stunUntil)
            {
                moveInput = 0f;
                return;
            }

            moveInput = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput += 1f;

            bool jumpDown = kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            bool jumpUp = kb.spaceKey.wasReleasedThisFrame || kb.wKey.wasReleasedThisFrame || kb.upArrowKey.wasReleasedThisFrame;

            if (jumpDown)
                lastJumpPressTime = Time.time;

            // Отпустил кнопку на взлёте — прыжок получается ниже.
            if (jumpUp && rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCut);

            bool wantsJump = Time.time - lastJumpPressTime <= jumpBuffer;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            if (wantsJump && canJump)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed);
                lastJumpPressTime = -10f;
                lastGroundedTime = -10f;   // Чтобы не прыгнуть второй раз в воздухе.
            }
        }

        void FixedUpdate()
        {
            // Пока герой отлетает от удара, скорость по x не трогаем.
            if (Time.time >= stunUntil)
                rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);

            // Стоим на земле, если на прошлом шаге физики было касание снизу.
            if (groundedThisStep)
                lastGroundedTime = Time.time;
            groundedThisStep = false;

            // Разворот спрайта по направлению бега.
            if (moveInput != 0f)
            {
                var s = transform.localScale;
                s.x = Mathf.Abs(s.x) * Mathf.Sign(moveInput);
                transform.localScale = s;
            }
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.5f)
                {
                    groundedThisStep = true;
                    return;
                }
            }
        }

        // Отскок вверх, когда прыгнул на врага.
        public void Bounce(float speed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, speed);
            lastGroundedTime = -10f;
        }

        // Удар врага: отлетает в сторону side (-1 влево, 1 вправо) и мигает.
        public void Knockback(float side)
        {
            rb.linearVelocity = new Vector2(side * knockbackSpeed.x, knockbackSpeed.y);
            stunUntil = Time.time + stunTime;
            invulnerableUntil = Time.time + invulnerableTime;
            moveInput = 0f;
        }

        // Вернуть героя на старт (для перезапуска без перезагрузки сцены).
        public void ResetTo(Vector3 position)
        {
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            moveInput = 0f;
            stunUntil = -10f;
            invulnerableUntil = -10f;
        }
    }
}
