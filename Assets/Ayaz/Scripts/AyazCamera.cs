using UnityEngine;

namespace AyazAta
{
    // Камера плавно следует за героем, чуть впереди и выше.
    public class AyazCamera : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset = new Vector2(3f, 1.5f);
        [Tooltip("Чем больше, тем быстрее камера догоняет героя.")]
        public float smooth = 6f;
        [Tooltip("Ниже этой высоты камера не опускается (не показывает пустоту под уровнем).")]
        public float minY = 1f;

        void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 wanted = new Vector3(
                target.position.x + offset.x,
                Mathf.Max(target.position.y + offset.y, minY),
                transform.position.z);

            // Сглаживание, не зависящее от частоты кадров. Считаем от позиции без тряски.
            float t = 1f - Mathf.Exp(-smooth * Time.deltaTime);
            followPos = Vector3.Lerp(followPos, wanted, t);

            // Тряска: случайный сдвиг, который затухает к концу.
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

        // Сразу встать над героем без плавного полёта (новый уровень, перезапуск).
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

        // Тряхнуть камеру: amount — сила в юнитах, duration — сколько секунд.
        public void Shake(float amount, float duration)
        {
            shakeAmount = amount;
            shakeDuration = duration;
            shakeUntil = Time.time + duration;
        }
    }
}
