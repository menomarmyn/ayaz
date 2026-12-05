using UnityEngine;

namespace AyazAta
{
    // Ёлка-чекпоинт: герой пробежал мимо — ёлка зажглась, после падения в яму он вернётся сюда.
    public class AyazCheckpoint : MonoBehaviour
    {
        [Tooltip("Огоньки на ёлке: выключены, пока чекпоинт не взят.")]
        public GameObject lights;

        // Куда ставить героя после падения: чуть выше корня ёлки (корень стоит на земле).
        public Vector3 RespawnPoint => transform.position + Vector3.up;

        bool lit;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (lit || other.GetComponent<AyazPlayer>() == null || AyazGame.Instance == null)
                return;
            AyazGame.Instance.ReachCheckpoint(this);
        }

        public void SetLit(bool on)
        {
            lit = on;
            if (lights != null)
                lights.SetActive(on);
        }
    }
}
