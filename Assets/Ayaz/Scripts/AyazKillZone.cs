using UnityEngine;

namespace AyazAta
{
    // Зона под уровнем: упал в яму — возврат к последней ёлке-чекпоинту и минус секунды.
    public class AyazKillZone : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<AyazPlayer>() != null && AyazGame.Instance != null)
                AyazGame.Instance.FallIntoPit();
        }
    }
}
