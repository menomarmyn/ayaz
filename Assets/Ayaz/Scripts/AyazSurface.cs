using UnityEngine;

namespace AyazAta
{
    // Чем покрыта земля под ногами героя.
    // Снег (icy = false): бег по нему пополняет запас снега.
    // Лёд (icy = true): скользко, снега не даёт.
    public class AyazSurface : MonoBehaviour
    {
        public bool icy;
    }
}
