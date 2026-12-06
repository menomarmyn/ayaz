using UnityEngine;

namespace AyazAta
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class AyazSnowman : MonoBehaviour
    {
        public bool spiky;
        public float speed = 2f;
        public float patrolDistance = 3f;
        public float stompBounce = 10f;

        [Header("Метатель")]
        public bool thrower;
        public float throwInterval = 1.9f;
        public float throwRange = 10f;
        public float windUp = 0.55f;
        public Sprite ballSprite;
        public Material ballMaterial;
        public SpriteRenderer body;

        [Header("Анимация")]
        public Transform visual;
        public Transform heldBall;
        public Sprite[] walkFrames;
        public Sprite[] idleFrames;
        public Sprite[] throwFrames;

        Vector3 startPos;
        float dir = 1f;
        BoxCollider2D box;
        SpriteRenderer[] renderers;
        Vector3 heldBallHome;
        float animTime;
        float lungeUntil = -10f;
        bool windUpPlayed;

        void Awake()
        {
            startPos = transform.position;
            box = GetComponent<BoxCollider2D>();
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            if (heldBall != null) heldBallHome = heldBall.localPosition;
        }

        void Update()
        {
            if (AyazGame.Instance != null && AyazGame.Instance.State != GameState.Playing)
                return;

            animTime += Time.deltaTime;

            if (thrower)
            {
                UpdateThrower();
                return;
            }

            var p = transform.position;
            p.x += dir * speed * Time.deltaTime;

            if (p.x > startPos.x + patrolDistance) { p.x = startPos.x + patrolDistance; dir = -1f; }
            if (p.x < startPos.x - patrolDistance) { p.x = startPos.x - patrolDistance; dir = 1f; }
            transform.position = p;

            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * dir;
            transform.localScale = s;

            float step = animTime * speed * 4.5f;
            Pose(Mathf.Abs(Mathf.Sin(step)) * 0.06f, Mathf.Sin(step) * 3f, 1f + Mathf.Abs(Mathf.Cos(step)) * 0.03f);
            Frame(walkFrames, animTime * speed * 3f);
        }

        void Frame(Sprite[] frames, float t)
        {
            if (body == null || frames == null || frames.Length == 0)
                return;
            body.sprite = frames[Mathf.FloorToInt(Mathf.Repeat(t, frames.Length))];
        }

        void Pose(float lift, float angle, float squash)
        {
            if (visual == null)
                return;
            visual.localPosition = new Vector3(0f, lift, 0f);
            visual.localRotation = Quaternion.Euler(0f, 0f, angle);
            visual.localScale = new Vector3(1f / squash, squash, 1f);
        }

        void OnTriggerEnter2D(Collider2D other) => Touch(other);
        void OnTriggerStay2D(Collider2D other) => Touch(other);

        void Touch(Collider2D other)
        {
            if (AyazGame.Instance == null || AyazGame.Instance.State != GameState.Playing)
                return;

            if (other.GetComponent<AyazSnowball>() != null)
            {
                Break();
                return;
            }

            var player = other.GetComponent<AyazPlayer>();
            if (player == null)
                return;

            bool fromAbove = player.VerticalSpeed <= 0f && other.bounds.min.y > box.bounds.center.y;
            if (fromAbove && !spiky)
            {
                player.Bounce(stompBounce);
                Break();
                AyazFX.HitStop(AyazFX.Instance != null ? AyazFX.Instance.hitStopStomp : 0.05f);
                return;
            }

            float side = Mathf.Sign(player.transform.position.x - transform.position.x);
            AyazGame.Instance.HitPlayer(side);
        }

        void Break()
        {
            AyazAudio.Play(AyazAudio.Instance?.stomp);
            AyazFX.SnowmanBreak(transform.position + Vector3.up * 0.9f);
            var cam = AyazGame.Instance != null ? AyazGame.Instance.cameraFollow : null;
            if (cam != null) cam.Shake(0.12f, 0.15f);
            AyazFX.SetFlash(renderers, 0f);
            var pl = FindAnyObjectByType<AyazPlayer>();
            float side = pl != null ? Mathf.Sign(transform.position.x - pl.transform.position.x) : 1f;
            AyazFX.Shatter(renderers, side);
            gameObject.SetActive(false);
        }

        AyazPlayer player;
        float throwTimer;
        static readonly Color warnColor = new Color(1f, 0.55f, 0.45f);

        void UpdateThrower()
        {
            if (player == null)
                player = FindFirstObjectByType<AyazPlayer>();
            if (player == null)
                return;

            Vector2 to = player.transform.position - transform.position;

            float face = to.x >= 0f ? 1f : -1f;
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * face;
            transform.localScale = s;

            if (to.magnitude > throwRange)
            {
                throwTimer = 0f;
                windUpPlayed = false;
                if (body != null) body.color = Color.white;
                AyazFX.SetFlash(renderers, 0f);
                Idle();
                return;
            }

            throwTimer += Time.deltaTime;
            float windStart = throwInterval - windUp;

            if (throwTimer > windStart)
            {
                if (!windUpPlayed)
                {
                    windUpPlayed = true;
                    AyazAudio.Play(AyazAudio.Instance?.windUp, 0.7f);
                }
                float k = Mathf.Clamp01((throwTimer - windStart) / windUp);
                bool blink = Mathf.Repeat(animTime * 14f, 1f) < 0.5f;
                AyazFX.SetFlash(renderers, blink ? 0.75f : 0.15f);
                if (body != null) body.color = warnColor;
                Pose(0f, 8f * k, 1f - 0.06f * k);
                if (throwFrames != null && throwFrames.Length > 0) body.sprite = throwFrames[0];
                if (heldBall != null) heldBall.localPosition = heldBallHome + new Vector3(-0.35f * k, 0.55f * k, 0f);
            }
            else
            {
                if (body != null) body.color = Color.white;
                AyazFX.SetFlash(renderers, 0f);
                if (Time.time < lungeUntil)
                {
                    float k = (lungeUntil - Time.time) / 0.25f;
                    Pose(0f, -8f * k, 1f + 0.05f * k);
                    if (throwFrames != null && throwFrames.Length > 2) body.sprite = k > 0.5f ? throwFrames[1] : throwFrames[2];
                    if (heldBall != null) heldBall.gameObject.SetActive(k < 0.3f);
                }
                else
                {
                    Idle();
                }
            }

            if (throwTimer >= throwInterval)
            {
                throwTimer = 0f;
                windUpPlayed = false;
                Throw(player.transform.position + Vector3.up * 0.8f);
                lungeUntil = Time.time + 0.25f;
            }
        }

        void Idle()
        {
            float b = Mathf.Sin(animTime * 3f);
            Pose(0f, b * 1.5f, 1f + b * 0.02f);
            Frame(idleFrames, animTime * 2f);
            if (heldBall != null)
            {
                heldBall.gameObject.SetActive(true);
                heldBall.localPosition = heldBallHome;
            }
        }

        void Throw(Vector2 target)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(0.5f * Mathf.Sign(transform.localScale.x), 1.5f);
            AyazEnemySnowball.Spawn(from, target, ballSprite, ballMaterial, 0.45f);
            AyazAudio.Play(AyazAudio.Instance?.snowball, 0.5f);
        }

        public void ResetSnowman()
        {
            transform.position = startPos;
            dir = 1f;
            throwTimer = 0f;
            windUpPlayed = false;
            lungeUntil = -10f;
            if (body != null) body.color = Color.white;
            AyazFX.SetFlash(renderers, 0f);
            Pose(0f, 0f, 1f);
            if (heldBall != null)
            {
                heldBall.localPosition = heldBallHome;
                heldBall.gameObject.SetActive(true);
            }
            gameObject.SetActive(true);
        }
    }
}
