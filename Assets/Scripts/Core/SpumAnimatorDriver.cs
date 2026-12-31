using UnityEngine;

namespace Adventurer2D
{
    public class SpumAnimatorDriver : MonoBehaviour
    {
        private SPUM_Prefabs _spum;
        private PlayerState _currentState = (PlayerState)(-1);
        private float _actionLockTimer;

        private void Awake()
        {
            _spum = GetComponentInChildren<SPUM_Prefabs>();
        }

        private void Start()
        {
            if (_spum != null && _spum._anim != null)
            {
                _spum.OverrideControllerInit();
                PlayIdle();
            }
        }

        private void Update()
        {
            if (_actionLockTimer > 0f)
            {
                _actionLockTimer -= Time.deltaTime;
            }
        }

        public void PlayIdle()
        {
            if (_actionLockTimer > 0f || _currentState == PlayerState.IDLE) return;
            Play(PlayerState.IDLE);
        }

        public void PlayMove()
        {
            if (_actionLockTimer > 0f || _currentState == PlayerState.MOVE) return;
            Play(PlayerState.MOVE);
        }

        public void PlayAttack(float lockDuration = 0.22f)
        {
            _actionLockTimer = lockDuration;
            Play(PlayerState.ATTACK);
        }

        public void PlayHurt(float lockDuration = 0.25f)
        {
            _actionLockTimer = lockDuration;
            Play(PlayerState.DAMAGED);
        }

        public void PlayDeath()
        {
            _actionLockTimer = 2f;
            Play(PlayerState.DEATH);
        }

        private void Play(PlayerState state)
        {
            if (_spum == null || _spum._anim == null) return;
            string key = state.ToString();
            if (_spum.StateAnimationPairs == null || !_spum.StateAnimationPairs.ContainsKey(key) || _spum.StateAnimationPairs[key].Count == 0)
                return;
            _currentState = state;
            _spum.PlayAnimation(state, 0);
        }
    }
}
