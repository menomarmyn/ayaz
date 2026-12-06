using UnityEngine;
using UnityEngine.InputSystem;

namespace AyazAta
{
    // Аяз Ата: бег, прыжок и снег.
    // Управление: A/D или стрелки — бег, Space / W / стрелка вверх — прыжок,
    // E или Shift — построить снежный блок, X или J — покатить снежок.
    // Снег — ресурс: тратится на блоки и снежки, пополняется, пока бежишь по снегу.
    [RequireComponent(typeof(Rigidbody2D))]
    public class AyazPlayer : MonoBehaviour
    {
        [Header("Бег")]
        public float moveSpeed = 7f;
        [Tooltip("Разгон и торможение на льду (единиц скорости в секунду). Меньше — скользче.")]
        public float iceAcceleration = 9f;

        [Header("Прыжок")]
        [Tooltip("Скорость отрыва. 15 при гравитации 3.5 даёт прыжок примерно на 3.3 юнита.")]
        public float jumpSpeed = 15f;
        [Tooltip("Сколько секунд после схода с края ещё можно прыгнуть.")]
        public float coyoteTime = 0.1f;
        [Tooltip("Сколько секунд помним нажатие прыжка до приземления.")]
        public float jumpBuffer = 0.12f;
        [Tooltip("Во сколько раз гасим скорость вверх, если кнопку отпустили рано (короткий прыжок).")]
        [Range(0f, 1f)] public float jumpCut = 0.5f;

        [Header("Снег")]
        public float maxSnow = 5f;
        [Tooltip("Сколько снега в секунду даёт бег по снегу.")]
        public float snowRegen = 0.8f;
        public float blockCost = 1f;
        public float snowballCost = 1f;
        [Tooltip("Спрайт снежного блока (квадрат).")]
        public Sprite blockSprite;
        [Tooltip("Спрайт снежка (круг).")]
        public Sprite snowballSprite;
        public Material spriteMaterial;

        [Header("Удар врага")]
        [Tooltip("Сколько секунд после удара герой неуязвим и мигает.")]
        public float invulnerableTime = 1.2f;
        [Tooltip("Сколько секунд после удара управление не слушается (герой отлетает).")]
        public float stunTime = 0.2f;
        public Vector2 knockbackSpeed = new Vector2(6f, 8f);

        // Игра включает управление, когда начинается уровень.
        public bool ControlsEnabled { get; set; }
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public float VerticalSpeed => rb.linearVelocity.y;
        public float Snow { get; private set; }
        public bool IsGrounded => Grounded;
        public float HorizontalSpeed => rb.linearVelocity.x;

        Rigidbody2D rb;
        Collider2D body;   // капсула: не цепляется за стыки блоков
        SpriteRenderer[] renderers;
        float moveInput;
        float facing = 1f;
        bool groundedThisStep, onSnowThisStep, onIceThisStep;
        bool onSnow, onIce;
        float lastGroundedTime = -10f;
        float lastJumpPressTime = -10f;
        float invulnerableUntil = -10f;
        float stunUntil = -10f;

        // На земле: проверка прямоугольником под ногами, а не по касаниям.
        bool onGroundNow;
        bool Grounded => onGroundNow;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            body = GetComponent<Collider2D>();
            renderers = GetComponentsInChildren<SpriteRenderer>();
            Snow = maxSnow;
        }

        void Update()
        {
            // Мигание во время неуязвимости.
            bool visible = !IsInvulnerable || Mathf.Repeat(Time.time * 12f, 1f) < 0.5f;
            foreach (var r in renderers)
                r.enabled = visible;

            var kb = Keyboard.current;
            if (!ControlsEnabled || Time.time < stunUntil)
            {
                moveInput = 0f;
                return;
            }

            // Клавиатура (может не быть на телефоне) + экранные кнопки.
            bool k = kb != null;
            moveInput = 0f;
            if ((k && (kb.aKey.isPressed || kb.leftArrowKey.isPressed)) || AyazTouch.Left) moveInput -= 1f;
            if ((k && (kb.dKey.isPressed || kb.rightArrowKey.isPressed)) || AyazTouch.Right) moveInput += 1f;
            if (moveInput != 0f) facing = Mathf.Sign(moveInput);

            // Бег по снегу пополняет запас снега.
            if (onSnow && moveInput != 0f)
                Snow = Mathf.Min(maxSnow, Snow + snowRegen * Time.deltaTime);

            if ((k && (kb.eKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame)) || AyazTouch.Build)
                TryBuild();
            if ((k && (kb.xKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame)) || AyazTouch.Roll)
                TryRoll();

            bool jumpDown = (k && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || AyazTouch.JumpDown;
            bool jumpUp = (k && (kb.spaceKey.wasReleasedThisFrame || kb.wKey.wasReleasedThisFrame || kb.upArrowKey.wasReleasedThisFrame)) || AyazTouch.JumpUp;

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
                AyazAudio.Play(AyazAudio.Instance?.jump, 0.6f);
                lastJumpPressTime = -10f;
                lastGroundedTime = -10f;   // Чтобы не прыгнуть второй раз в воздухе.
                onGroundNow = false;
            }
        }

        void FixedUpdate()
        {
            // Пока герой отлетает от удара, скорость по x не трогаем.
            if (Time.time >= stunUntil)
            {
                float target = moveInput * moveSpeed;
                float vx = onIce
                    ? Mathf.MoveTowards(rb.linearVelocity.x, target, iceAcceleration * Time.fixedDeltaTime)  // лёд: скользим
                    : target;                                                                                // снег: сразу
                rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            }

            // Земля под ногами — небольшим прямоугольником у ног.
            CheckGround();
            // Снег или лёд — по касаниям с прошлого шага физики.
            onSnow = onSnowThisStep;
            onIce = onIceThisStep;
            groundedThisStep = onSnowThisStep = onIceThisStep = false;

            // Разворот спрайта по направлению взгляда.
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * facing;
            transform.localScale = s;
        }

        static readonly Collider2D[] groundHits = new Collider2D[8];

        void CheckGround()
        {
            Bounds b = body.bounds;
            Vector2 feet = new Vector2(b.center.x, b.min.y);
            var filter = new ContactFilter2D { useTriggers = false };
            int n = Physics2D.OverlapBox(feet, new Vector2(b.size.x * 0.9f, 0.12f), 0f, filter, groundHits);
            bool hit = false;
            for (int i = 0; i < n; i++)
                if (groundHits[i] != body && groundHits[i].attachedRigidbody != rb) { hit = true; break; }

            onGroundNow = hit && rb.linearVelocity.y <= 0.1f;
            if (onGroundNow)
                lastGroundedTime = Time.time;
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y <= 0.5f)
                    continue;
                groundedThisStep = true;
                var surface = collision.collider.GetComponent<AyazSurface>();
                if (surface != null)
                {
                    if (surface.icy) onIceThisStep = true;
                    else onSnowThisStep = true;
                }
                return;
            }
        }

        // ---------- Снег ----------

        // Построить снежный блок.
        // На земле — вплотную впереди на уровне ног (так строится мост через яму),
        // а если там занято — на ступеньку выше (так строится лестница).
        // В прыжке — прямо под ногами (можно подняться выше, чем прыгаешь).
        void TryBuild()
        {
            if (!SpendSnow(blockCost))
                return;

            Bounds b = body.bounds;
            Vector2 center;
            if (Grounded)
            {
                float x = transform.position.x + facing * (b.extents.x + 0.5f + 0.02f);
                center = new Vector2(x, b.min.y - 0.5f);
                if (IsOccupied(center))
                    center += Vector2.up;
            }
            else
            {
                center = new Vector2(transform.position.x, b.min.y - 0.52f);
            }

            if (IsOccupied(center))
            {
                Snow += blockCost;   // некуда ставить — снег не тратим
                return;
            }

            var go = new GameObject("SnowBlock");
            go.transform.position = center;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = blockSprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = new Color(0.97f, 0.98f, 1f);
            sr.sortingOrder = 4;
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<AyazSnowBlock>();
            AyazAudio.Play(AyazAudio.Instance?.build);
        }

        // Покатить снежок в сторону взгляда.
        void TryRoll()
        {
            if (!SpendSnow(snowballCost))
                return;

            Bounds b = body.bounds;
            var go = new GameObject("Snowball");
            go.transform.position = new Vector3(transform.position.x + facing * (b.extents.x + 0.4f), b.min.y + 0.4f, 0f);
            go.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = snowballSprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = Color.white;
            sr.sortingOrder = 9;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            Physics2D.IgnoreCollision(col, body);   // снежок не толкает самого героя
            var ballRb = go.AddComponent<Rigidbody2D>();
            ballRb.gravityScale = 3f;
            ballRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var ball = go.AddComponent<AyazSnowball>();
            ball.dir = facing;
            AyazAudio.Play(AyazAudio.Instance?.snowball);
        }

        bool SpendSnow(float cost)
        {
            if (Snow < cost)
            {
                if (AyazGame.Instance != null)
                    AyazGame.Instance.ShowWarn("NO SNOW! RUN ON SNOW TO GET MORE");
                AyazAudio.Play(AyazAudio.Instance?.noSnow, 0.6f);
                return false;
            }
            Snow -= cost;
            return true;
        }

        // Занято ли место под блок чем-то твёрдым (земля, платформа, другой блок, сам герой).
        bool IsOccupied(Vector2 center)
        {
            foreach (var c in Physics2D.OverlapBoxAll(center, new Vector2(0.9f, 0.9f), 0f))
                if (!c.isTrigger)
                    return true;
            return false;
        }

        public void RefillSnow()
        {
            Snow = maxSnow;
        }

        // ---------- Удары и перезапуск ----------

        // Отскок вверх, когда прыгнул на врага.
        public void Bounce(float speed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, speed);
            lastGroundedTime = -10f;
            onGroundNow = false;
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
