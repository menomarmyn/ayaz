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

            // Сглаживание, не зависящее от частоты кадров.
            float t = 1f - Mathf.Exp(-smooth * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, wanted, t);
        }
    }
}
