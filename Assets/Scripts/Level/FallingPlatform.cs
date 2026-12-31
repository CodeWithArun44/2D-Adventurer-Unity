using System.Collections;
using UnityEngine;

namespace Adventurer2D
{
    public class FallingPlatform : MonoBehaviour
    {
        public float fallDelay = 0.55f;
        public float respawnDelay = 2.5f;

        private Vector3 _startPos;
        private bool _triggered;
        private Collider2D _col;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _startPos = transform.position;
            _col = GetComponent<Collider2D>();
            _sr = GetComponent<SpriteRenderer>();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!_triggered && collision.collider.CompareTag("Player"))
            {
                StartCoroutine(FallRoutine());
            }
        }

        private IEnumerator FallRoutine()
        {
            _triggered = true;
            float t = 0f;
            while (t < fallDelay)
            {
                transform.position = _startPos + new Vector3(Random.Range(-0.06f, 0.06f), 0f, 0f);
                t += Time.deltaTime;
                yield return null;
            }

            _col.enabled = false;
            if (_sr != null) _sr.enabled = false;

            yield return new WaitForSeconds(respawnDelay);

            transform.position = _startPos;
            _col.enabled = true;
            if (_sr != null) _sr.enabled = true;
            _triggered = false;
        }
    }
}
