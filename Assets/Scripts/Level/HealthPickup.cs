using UnityEngine;

namespace Adventurer2D
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class HealthPickup : MonoBehaviour
    {
        public int healAmount = 2;
        private Vector3 _startPos;

        private void Awake()
        {
            _startPos = transform.position;
        }

        private void Update()
        {
            transform.position = _startPos + new Vector3(0f, Mathf.Sin(Time.time * 3.5f + _startPos.x) * 0.1f, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerController>(out var player))
            {
                if (player.CurrentHealth >= player.maxHealth) return; // stays in place if health is full
                player.Heal(healAmount);
                AudioManager.Instance?.PlayCoin();
                gameObject.SetActive(false);
            }
        }
    }
}
