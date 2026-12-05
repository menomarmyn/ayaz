using UnityEngine;

namespace AyazAta
{
    // Зона под уровнем: упал в пропасть — поражение.
    public class AyazKillZone : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<AyazPlayer>() != null && AyazGame.Instance != null)
                AyazGame.Instance.Lose("YOU FELL\nINTO THE SNOW");
        }
    }
}
