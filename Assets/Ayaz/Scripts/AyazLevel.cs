using UnityEngine;

namespace AyazAta
{
    // Один город-уровень: где стартует герой, сколько времени, подарки, враги, ёлки и юрта.
    // Все уровни лежат в одной сцене; включён только текущий (его фон и объекты).
    public class AyazLevel : MonoBehaviour
    {
        [Tooltip("Название на экране, латиницей: ALMATY, KARAGANDA, ASTANA.")]
        public string title = "ALMATY";
        [Tooltip("Строка под названием при входе в уровень.")]
        public string subtitle = "";
        [Tooltip("Сколько секунд до полуночи даётся на этот город.")]
        public float timeLimit = 150f;
        public Transform playerStart;
        public AyazGift[] gifts;
        public AyazGoal goal;
        public AyazSnowman[] snowmen;
        public AyazCheckpoint[] checkpoints;
    }
}
