using UnityEngine;
using UnityEngine.InputSystem;

namespace AyazAta
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class AyazPlayer : MonoBehaviour
    {
        [Header("Бег")]
        public float moveSpeed = 7f;
        public float iceAcceleration = 9f;

        [Header("Прыжок")]
        public float jumpSpeed = 15f;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.12f;
        [Range(0f, 1f)] public float jumpCut = 0.5f;

        [Header("Снег")]
        public float maxSnow = 5f;
        public float snowRegen = 1f;
        public float blockCost = 1f;
        public float snowballCost = 1f;
        public Sprite blockSprite;
        public Sprite snowballSprite;
        public Material spriteMaterial;

        [Header("Удар врага")]
        public float invulnerableTime = 1.4f;
        public float stunTime = 0.2f;
        public Vector2 knockbackSpeed = new Vector2(6f, 8f);

        public bool ControlsEnabled { get; set; }
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public float VerticalSpeed => rb.linearVelocity.y;
        public float Snow { get; private set; }
        public bool IsGrounded => Grounded;
        public float HorizontalSpeed => rb.linearVelocity.x;
        public SpriteRenderer[] Renderers => renderers;

        Rigidbody2D rb;
        Collider2D body;
        SpriteRenderer[] renderers;
        float moveInput;
        float facing = 1f;
        bool groundedThisStep, onSnowThisStep, onIceThisStep;
        bool onSnow, onIce;
        float lastGroundedTime = -10f;
        float lastJumpPressTime = -10f;
        float invulnerableUntil = -10f;
        float stunUntil = -10f;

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
            bool visible = !IsInvulnerable || Mathf.Repeat(Time.time * 12f, 1f) < 0.5f;
            foreach (var r in renderers)
                r.enabled = visible;

            var kb = Keyboard.current;
            if (!ControlsEnabled || Time.time < stunUntil)
            {
                moveInput = 0f;
                return;
            }

            bool k = kb != null;
            moveInput = 0f;
            if ((k && (kb.aKey.isPressed || kb.leftArrowKey.isPressed)) || AyazTouch.Left) moveInput -= 1f;
            if ((k && (kb.dKey.isPressed || kb.rightArrowKey.isPressed)) || AyazTouch.Right) moveInput += 1f;
            if (moveInput != 0f) facing = Mathf.Sign(moveInput);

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

            if (jumpUp && rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCut);

            bool wantsJump = Time.time - lastJumpPressTime <= jumpBuffer;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            if (wantsJump && canJump)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed);
                AyazAudio.Play(AyazAudio.Instance?.jump, 0.6f);
                lastJumpPressTime = -10f;
                lastGroundedTime = -10f;
                onGroundNow = false;
            }
        }

        void FixedUpdate()
        {
            if (Time.time >= stunUntil)
            {
                float target = moveInput * moveSpeed + WindPush();
                float vx = onIce
                    ? Mathf.MoveTowards(rb.linearVelocity.x, target, iceAcceleration * Time.fixedDeltaTime)
                    : target;
                rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            }

            CheckGround();

            onSnow = onSnowThisStep;
            onIce = onIceThisStep;
            groundedThisStep = onSnowThisStep = onIceThisStep = false;

            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * facing;
            transform.localScale = s;
        }

        static readonly RaycastHit2D[] windHits = new RaycastHit2D[8];

        float WindPush()
        {
            float wind = AyazBuran.Wind;
            if (wind == 0f)
                return 0f;
            Bounds b = body.bounds;
            Vector2 origin = new Vector2(b.center.x, b.min.y + 0.4f);
            int n = Physics2D.RaycastNonAlloc(origin, new Vector2(-Mathf.Sign(wind), 0f), windHits, 3f);
            for (int k = 0; k < n; k++)
            {
                var c = windHits[k].collider;
                if (c != null && !c.isTrigger && c != body && c.attachedRigidbody != rb)
                    return 0f;
            }
            return wind;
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
                Snow += blockCost;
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
            AyazFX.SnowPuff(center + Vector2.down * 0.4f);
        }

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
            Physics2D.IgnoreCollision(col, body);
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

        public void Bounce(float speed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, speed);
            lastGroundedTime = -10f;
            onGroundNow = false;
        }

        public void Knockback(float side)
        {
            rb.linearVelocity = new Vector2(side * knockbackSpeed.x, knockbackSpeed.y);
            stunUntil = Time.time + stunTime;
            invulnerableUntil = Time.time + invulnerableTime;
            moveInput = 0f;
        }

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
