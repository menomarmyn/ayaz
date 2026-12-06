using UnityEngine;

namespace AyazAta
{
    public class AyazCheckpoint : MonoBehaviour
    {
        public GameObject lights;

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
