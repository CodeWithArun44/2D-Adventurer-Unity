using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Adventurer2D
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public int Coins { get; private set; }
        public int Deaths { get; private set; }
        public float ElapsedTime { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool IsVictory { get; private set; }

        public Vector3 CurrentCheckpoint { get; private set; }
        public int CurrentAreaIndex { get; private set; }

        public event Action<int> OnCoinsChanged;
        public event Action<int, int> OnHealthChanged;
        public event Action<int, int> OnPowerChanged;
        public event Action<bool> OnPauseChanged;
        public event Action OnPlayerDied;
        public event Action OnVictory;

        private bool _timerRunning;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (_timerRunning && !IsPaused && !IsGameOver && !IsVictory)
            {
                ElapsedTime += Time.deltaTime;
            }
        }

        public void StartNewGame()
        {
            GameState.Reset();
            Coins = 0;
            Deaths = 0;
            ElapsedTime = 0f;
            IsPaused = false;
            IsGameOver = false;
            IsVictory = false;
            CurrentCheckpoint = GameState.CheckpointPos;
            CurrentAreaIndex = 0;
            Time.timeScale = 1f;
            _timerRunning = true;
            SceneManager.LoadScene("Game");
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            IsGameOver = false;
            IsVictory = false;
            _timerRunning = false;
            SceneManager.LoadScene("MainMenu");
        }

        public void AddCoin(int amount = 1)
        {
            Coins += amount;
            GameState.Coins = Coins;
            OnCoinsChanged?.Invoke(Coins);
        }

        public void NotifyHealthChanged(int current, int max)
        {
            OnHealthChanged?.Invoke(current, max);
        }

        public bool TryConsumePowerCharge()
        {
            if (GameState.PowerCharges <= 0) return false;
            GameState.PowerCharges--;
            OnPowerChanged?.Invoke(GameState.PowerCharges, GameState.PowerKillProgress);
            return true;
        }

        public void AddPowerKill()
        {
            if (GameState.PowerCharges >= 3) return;
            GameState.PowerKillProgress++;
            if (GameState.PowerKillProgress >= 2)
            {
                GameState.PowerKillProgress = 0;
                GameState.PowerCharges = Mathf.Min(3, GameState.PowerCharges + 1);
            }
            OnPowerChanged?.Invoke(GameState.PowerCharges, GameState.PowerKillProgress);
        }

        public void SetCheckpoint(Vector3 pos, int areaIndex)
        {
            CurrentCheckpoint = pos;
            GameState.HasCheckpoint = true;
            GameState.CheckpointPos = pos;
            if (areaIndex > CurrentAreaIndex)
            {
                CurrentAreaIndex = areaIndex;
                GameState.AreaIndex = areaIndex;
            }
        }

        public void TogglePause()
        {
            if (IsGameOver || IsVictory) return;
            SetPaused(!IsPaused);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            OnPauseChanged?.Invoke(paused);
        }

        public void TriggerPlayerDeath()
        {
            if (IsGameOver || IsVictory) return;
            Deaths++;
            GameState.Deaths = Deaths;
            GameState.ElapsedTime = ElapsedTime;
            IsGameOver = true;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayMusic(AudioManager.MusicTrack.SadRetry);
            OnPlayerDied?.Invoke();
        }

        public void RetryFromCheckpoint()
        {
            IsGameOver = false;
            IsPaused = false;
            Time.timeScale = 1f;
            Coins = GameState.Coins;
            Deaths = GameState.Deaths;
            ElapsedTime = GameState.ElapsedTime;
            CurrentCheckpoint = GameState.CheckpointPos;
            CurrentAreaIndex = GameState.AreaIndex;
            if (CurrentAreaIndex >= 4)
            {
                GameState.PowerCharges = 3;
                GameState.PowerKillProgress = 0;
            }
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void TriggerVictory()
        {
            if (IsVictory) return;
            IsVictory = true;
            _timerRunning = false;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayMusic(AudioManager.MusicTrack.Victory);
            OnVictory?.Invoke();
        }
    }
}
