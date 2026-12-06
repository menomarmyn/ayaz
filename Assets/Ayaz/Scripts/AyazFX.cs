using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AyazAta
{
    public class AyazFX : MonoBehaviour
    {
        public static AyazFX Instance { get; private set; }

        public Material particleMaterial;
        public Material popupMaterial;
        public TMPro.TMP_FontAsset popupFont;
        public float hitStopHurt = 0.07f;
        public float hitStopStomp = 0.05f;
        public float flashHold = 0.07f;
        public float flashFade = 0.08f;

        [Header("Post")]
        public Volume postVolume;
        public Camera postCamera;
        public float minFps = 40f;
        public float fpsCheckTime = 4f;

        static readonly int FlashId = Shader.PropertyToID("_FlashAmount");
        static MaterialPropertyBlock block;
        bool frozen;

        static bool Paused => AyazGame.Instance != null && AyazGame.Instance.Paused;

        float fpsTime;
        int fpsFrames;
        bool fpsChecked;

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            if (fpsChecked || postVolume == null)
                return;
            if (AyazGame.Instance == null || AyazGame.Instance.State != GameState.Playing || Time.timeScale == 0f)
                return;
            fpsTime += Time.unscaledDeltaTime;
            fpsFrames++;
            if (fpsTime < fpsCheckTime)
                return;
            fpsChecked = true;
            if (fpsFrames / fpsTime < minFps)
                SetPost(false);
        }

        public void SetPost(bool on)
        {
            if (postVolume != null) postVolume.enabled = on;
            if (postCamera != null)
            {
                var data = postCamera.GetComponent<UniversalAdditionalCameraData>();
                if (data != null) data.renderPostProcessing = on;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnDisable()
        {
            if (frozen)
            {
                frozen = false;
                Time.timeScale = Paused ? 0f : 1f;
            }
        }

        public static void HitStop(float seconds)
        {
            if (Instance == null || Instance.frozen || Time.timeScale == 0f || seconds <= 0f)
                return;
            Instance.StartCoroutine(Instance.Freeze(seconds));
        }

        IEnumerator Freeze(float seconds)
        {
            frozen = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(seconds);
            frozen = false;
            Time.timeScale = Paused ? 0f : 1f;
        }

        public static void Flash(SpriteRenderer[] renderers)
        {
            if (Instance == null || renderers == null)
                return;
            Instance.StartCoroutine(Instance.FlashRoutine(renderers));
        }

        IEnumerator FlashRoutine(SpriteRenderer[] renderers)
        {
            SetFlash(renderers, 1f);
            yield return new WaitForSecondsRealtime(flashHold);
            for (float t = 0f; t < flashFade; t += Time.unscaledDeltaTime)
            {
                SetFlash(renderers, 1f - t / flashFade);
                yield return null;
            }
            SetFlash(renderers, 0f);
        }

        public static void SetFlash(SpriteRenderer[] renderers, float amount)
        {
            if (renderers == null)
                return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetFloat(FlashId, amount);
                r.SetPropertyBlock(block);
            }
        }

        public static void Popup(Vector3 pos, string text, Color color)
        {
            if (Instance == null)
                return;
            var go = new GameObject("Popup");
            go.transform.position = pos;
            var t = go.AddComponent<TMPro.TextMeshPro>();
            if (Instance.popupFont != null) t.font = Instance.popupFont;
            if (Instance.popupMaterial != null) t.fontSharedMaterial = Instance.popupMaterial;
            t.text = text;
            t.fontSize = 6f;
            t.fontStyle = TMPro.FontStyles.Bold;
            t.alignment = TMPro.TextAlignmentOptions.Center;
            t.color = color;
            t.sortingOrder = 40;
            t.rectTransform.sizeDelta = new Vector2(8f, 2f);
            Instance.StartCoroutine(Instance.PopupRoutine(go.transform, t));
        }

        IEnumerator PopupRoutine(Transform tr, TMPro.TextMeshPro t)
        {
            Vector3 start = tr.position;
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.9f)
            {
                if (tr == null) yield break;
                float s = k < 0.15f ? Mathf.Lerp(0.3f, 1.25f, k / 0.15f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((k - 0.15f) / 0.15f));
                tr.localScale = new Vector3(s, s, 1f);
                tr.position = start + Vector3.up * (1.6f * (1f - (1f - k) * (1f - k)));
                t.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                yield return null;
            }
            if (tr != null) Destroy(tr.gameObject);
        }

        public static void Punch(Transform tr)
        {
            if (Instance == null || tr == null)
                return;
            Instance.StartCoroutine(Instance.PunchRoutine(tr));
        }

        IEnumerator PunchRoutine(Transform tr)
        {
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.35f)
            {
                float s = 1f + 0.25f * Mathf.Sin(k * Mathf.PI) * (1f - k);
                tr.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            tr.localScale = Vector3.one;
        }

        public static void Shatter(SpriteRenderer[] parts, float side)
        {
            if (Instance == null || parts == null)
                return;
            foreach (var p in parts)
            {
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                var go = new GameObject("Piece");
                go.transform.SetPositionAndRotation(p.transform.position, p.transform.rotation);
                go.transform.localScale = p.transform.lossyScale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = p.sprite;
                sr.color = p.color;
                sr.sharedMaterial = p.sharedMaterial;
                sr.sortingOrder = p.sortingOrder;
                sr.flipX = p.flipX;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 2.5f;
                rb.linearVelocity = new Vector2(side * Random.Range(1.5f, 5f) + Random.Range(-2f, 2f), Random.Range(4f, 9f));
                rb.angularVelocity = Random.Range(-540f, 540f);
                Instance.StartCoroutine(Instance.FadeAndDie(sr, 1.1f));
            }
        }

        IEnumerator FadeAndDie(SpriteRenderer sr, float life)
        {
            Color c = sr.color;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                if (sr == null) yield break;
                c.a = t < life * 0.6f ? 1f : 1f - (t - life * 0.6f) / (life * 0.4f);
                sr.color = c;
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
        }

        public static void GiftSparkle(Vector3 pos)
        {
            Burst(pos, new Color(1f, 0.3f, 0.35f), new Color(0.4f, 1f, 0.5f), 14, 6f, 0.22f, 0.7f, 1.2f, false);
            Burst(pos, new Color(1f, 0.85f, 0.3f), new Color(1f, 1f, 1f), 16, 4.5f, 0.22f, 0.5f, -0.2f, false);
        }

        public static void SnowPuff(Vector3 pos)
        {
            Burst(pos, new Color(0.95f, 0.97f, 1f), new Color(0.75f, 0.88f, 1f), 12, 2.5f, 0.3f, 0.45f, 0.3f, true);
        }

        public static void Melt(Vector3 pos)
        {
            Burst(pos, new Color(0.6f, 0.85f, 1f, 0.9f), new Color(0.9f, 0.97f, 1f, 0.9f), 10, 1.6f, 0.18f, 0.6f, 1.6f, false);
        }

        public static void SnowmanBreak(Vector3 pos)
        {
            Burst(pos, Color.white, new Color(0.8f, 0.9f, 1f), 24, 6f, 0.35f, 0.7f, 2f, false);
            Burst(pos + Vector3.up * 0.4f, new Color(1f, 0.55f, 0.15f), new Color(0.2f, 0.2f, 0.25f), 6, 4f, 0.2f, 0.6f, 2f, true);
        }

        public static void HurtSpark(Vector3 pos)
        {
            Burst(pos, new Color(1f, 0.35f, 0.35f), new Color(1f, 0.85f, 0.85f), 12, 5f, 0.2f, 0.4f, 1f, false);
        }

        public static void Burst(Vector3 pos, Color a, Color b, int count, float speed, float size, float life, float gravity, bool upward)
        {
            if (Instance == null)
                return;
            var go = new GameObject("FX");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.radius = 0.2f;
            if (upward)
            {
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.rotation = new Vector3(-90f, 0f, 0f);
            }
            else
                shape.shapeType = ParticleSystemShapeType.Sphere;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Instance.particleMaterial;
            r.sortingOrder = 25;
            ps.Play();
        }
    }
}
