using System.Collections.Generic;
using UnityEngine;

namespace AyazAta
{
    // Снежок, который бросил снеговик-метатель. Летит по дуге.
    // Попал в героя — удар. Попал в землю, стену или снежный блок — рассыпается
    // (поэтому блок, поставленный на E, работает как щит).
    [RequireComponent(typeof(Rigidbody2D))]
    public class AyazEnemySnowball : MonoBehaviour
    {
        static readonly List<AyazEnemySnowball> all = new List<AyazEnemySnowball>();

        public float lifetime = 4f;
        float bornAt;

        void Awake()
        {
            bornAt = Time.time;
            all.Add(this);
        }

        void OnDestroy()
        {
            all.Remove(this);
        }

        void Update()
        {
            if (Time.time - bornAt > lifetime || transform.position.y < -8f)
                Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<AyazPlayer>();
            if (player != null)
            {
                if (AyazGame.Instance != null)
                    AyazGame.Instance.HitPlayer(Mathf.Sign(player.transform.position.x - transform.position.x));
                Destroy(gameObject);
                return;
            }
            // Твёрдое (земля, стена, снежный блок, снежок героя) — рассыпается. Триггеры (подарки, снеговики) — пролетает.
            if (!other.isTrigger)
                Destroy(gameObject);
        }

        // Убрать все снежки (при перезапуске уровня).
        public static void ClearAll()
        {
            foreach (var b in all.ToArray())
                if (b != null) Destroy(b.gameObject);
            all.Clear();
        }
    }
}
