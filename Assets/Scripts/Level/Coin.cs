using UnityEngine;

namespace Adventurer2D
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class Coin : MonoBehaviour
    {
        private Vector3 _startPos;
        private string _coinId;
        private bool _collected;

        private void Awake()
        {
            _startPos = transform.position;
            _coinId = $"coin_{_startPos.x:F1}_{_startPos.y:F1}";
        }

        private void Start()
        {
            if (GameState.CollectedCoinIds.Contains(_coinId))
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            transform.position = _startPos + new Vector3(0f, Mathf.Sin(Time.time * 4f + _startPos.x) * 0.12f, 0f);
            float spin = Mathf.Cos(Time.time * 5f + _startPos.x);
            transform.localScale = new Vector3(Mathf.Sign(spin) * Mathf.Max(0.15f, Mathf.Abs(spin)) * 0.48f, 0.48f, 1f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            if (other.CompareTag("Player"))
            {
                _collected = true;
                GameState.CollectedCoinIds.Add(_coinId);
                GameManager.Instance?.AddCoin(1);
                AudioManager.Instance?.PlayCoin();
                TutorialManager.Instance?.NotifyAction(TutorialManager.TutorialStep.CollectCoin);
                SpawnPop();
                gameObject.SetActive(false);
            }
        }

        private void SpawnPop()
        {
            var pop = new GameObject("CoinPop");
            pop.transform.position = transform.position;
            var sr = pop.AddComponent<SpriteRenderer>();
            sr.sprite = GetComponent<SpriteRenderer>()?.sprite;
            sr.color = new Color(1f, 0.95f, 0.4f, 0.9f);
            sr.sortingOrder = 15;
            pop.transform.localScale = Vector3.one * 0.9f;
            var rb = pop.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.up * 2.5f;
            Destroy(pop, 0.22f);
        }
    }
}
