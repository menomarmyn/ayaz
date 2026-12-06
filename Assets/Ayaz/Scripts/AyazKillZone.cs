using UnityEngine;

namespace AyazAta
{
    public class AyazKillZone : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<AyazPlayer>() != null && AyazGame.Instance != null)
                AyazGame.Instance.FallIntoPit();
        }
    }
}
