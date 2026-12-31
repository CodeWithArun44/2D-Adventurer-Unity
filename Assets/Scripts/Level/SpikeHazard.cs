using UnityEngine;

namespace Adventurer2D
{
    public class SpikeHazard : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerController>(out var player))
            {
                player.TakeDamage(1);
            }
        }
    }
}
