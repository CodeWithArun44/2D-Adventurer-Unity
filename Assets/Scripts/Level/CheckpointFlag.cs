using UnityEngine;

namespace Adventurer2D
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class CheckpointFlag : MonoBehaviour
    {
        public int areaIndex = 1;
        private bool _activated;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activated || !other.CompareTag("Player")) return;
            _activated = true;
            GameManager.Instance?.SetCheckpoint(transform.position + Vector3.up * 0.5f, areaIndex);
            AudioManager.Instance?.PlayCheckpoint();
            if (_sr != null) _sr.color = new Color(0.3f, 1f, 0.4f, 1f);
        }
    }
}
