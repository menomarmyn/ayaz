using UnityEngine;

namespace AyazAta
{
    // Слой фона, который сдвигается медленнее камеры — так появляется глубина.
    // factor = 1: слой стоит на месте относительно камеры (очень далеко, как звёзды).
    // factor = 0: слой движется как обычный уровень.
    public class AyazParallax : MonoBehaviour
    {
        [Range(0f, 1f)] public float factorX = 0.5f;
        [Range(0f, 1f)] public float factorY = 0.8f;
        [Tooltip("Где стоит камера, когда слой на своём месте (старт уровня). Задаёт сборщик сцены.")]
        public Vector2 anchor;
        public bool useAnchor;

        Transform cam;
        Vector3 startPos;
        Vector3 camStart;

        void Start()
        {
            if (Camera.main == null)
                return;
            cam = Camera.main.transform;
            startPos = transform.position;
            camStart = useAnchor ? (Vector3)anchor : cam.position;
        }

        void LateUpdate()
        {
            if (cam == null)
                return;
            Vector3 d = cam.position - camStart;
            transform.position = startPos + new Vector3(d.x * factorX, d.y * factorY, 0f);
        }
    }
}
