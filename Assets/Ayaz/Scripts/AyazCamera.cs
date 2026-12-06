using UnityEngine;

namespace AyazAta
{
    public class AyazCamera : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset = new Vector2(3f, 1.5f);
        public float smooth = 6f;
        public float minY = 1f;

        void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 wanted = new Vector3(
                target.position.x + offset.x,
                Mathf.Max(target.position.y + offset.y, minY),
                transform.position.z);

            float t = 1f - Mathf.Exp(-smooth * Time.deltaTime);
            followPos = Vector3.Lerp(followPos, wanted, t);

            Vector3 shake = Vector3.zero;
            if (Time.time < shakeUntil)
            {
                float k = (shakeUntil - Time.time) / shakeDuration;
                shake = (Vector3)(Random.insideUnitCircle * shakeAmount * k);
            }
            transform.position = followPos + shake;
        }

        Vector3 followPos;
        float shakeUntil, shakeDuration = 1f, shakeAmount;

        void Start()
        {
            followPos = transform.position;
        }

        public void Snap()
        {
            if (target == null)
                return;
            followPos = new Vector3(
                target.position.x + offset.x,
                Mathf.Max(target.position.y + offset.y, minY),
                transform.position.z);
            transform.position = followPos;
            shakeUntil = 0f;
        }

        public void Shake(float amount, float duration)
        {
            shakeAmount = amount;
            shakeDuration = duration;
            shakeUntil = Time.time + duration;
        }
    }
}
