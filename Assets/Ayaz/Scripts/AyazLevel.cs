using UnityEngine;

namespace AyazAta
{
    public class AyazLevel : MonoBehaviour
    {
        public string title = "ALMATY";
        public string subtitle = "";
        public float timeLimit = 150f;
        public Color sky = new Color(0.03f, 0.05f, 0.14f);
        public Transform playerStart;
        public AyazGift[] gifts;
        public AyazGoal goal;
        public AyazSnowman[] snowmen;
        public AyazCheckpoint[] checkpoints;
        public AyazBoss boss;
    }
}
