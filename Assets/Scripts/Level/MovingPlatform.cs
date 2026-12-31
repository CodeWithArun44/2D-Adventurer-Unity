using UnityEngine;

namespace Adventurer2D
{
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 moveOffset = new Vector3(4f, 0f, 0f);
        public float speed = 0.2f;

        private Vector3 _startPos;
        private Vector3 _prevPos;

        private void Awake()
        {
            _startPos = transform.position;
            _prevPos = _startPos;
        }

        private void FixedUpdate()
        {
            float t = Mathf.PingPong(Time.time * speed, 1f);
            Vector3 nextPos = Vector3.Lerp(_startPos, _startPos + moveOffset, t);
            Vector3 delta = nextPos - _prevPos;
            transform.position = nextPos;
            _prevPos = nextPos;
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Player"))
            {
                collision.transform.SetParent(transform);
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Player") && collision.transform.parent == transform)
            {
                collision.transform.SetParent(null);
            }
        }
    }
}
