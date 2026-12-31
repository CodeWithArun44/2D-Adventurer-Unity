using UnityEngine;

namespace Adventurer2D
{
    public class BossTrigger : MonoBehaviour
    {
        public BossController boss;
        private bool _triggered;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || !other.CompareTag("Player")) return;
            _triggered = true;
            boss?.ActivateBoss();
        }
    }
}
