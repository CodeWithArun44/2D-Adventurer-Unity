using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace Adventurer2D
{
    public class MainMenuUI : MonoBehaviour
    {
        public Transform titleContainer;
        public GameObject controlsPanel;
        public Button playButton;
        public Button controlsButton;
        public Button quitButton;
        public Button closeControlsButton;

        [Header("Intro Settings")]
        public float panDuration = 2.5f;
        public float skyStartY = 8f;
        public float groundEndY = 0f;

        private readonly List<RectTransform> _letters = new List<RectTransform>();
        private readonly List<Vector2> _basePositions = new List<Vector2>();
        private CanvasGroup _playGroup;
        private Camera _cam;
        private float _introTime;
        private bool _introSkipped;

        private void Start()
        {
            Time.timeScale = 1f;
            AudioManager.Instance?.PlayMusic(AudioManager.MusicTrack.Adventure);

            _cam = Camera.main;
            if (_cam != null)
            {
                _cam.transform.position = new Vector3(_cam.transform.position.x, skyStartY, -10f);
            }

            if (titleContainer != null)
            {
                for (int i = 0; i < titleContainer.childCount; i++)
                {
                    var rt = titleContainer.GetChild(i).GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        _letters.Add(rt);
                        _basePositions.Add(rt.anchoredPosition);
                    }
                }
            }

            if (playButton != null)
            {
                _playGroup = playButton.GetComponent<CanvasGroup>();
                if (_playGroup == null) _playGroup = playButton.gameObject.AddComponent<CanvasGroup>();
                _playGroup.alpha = 1f;
                playButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); GameManager.Instance?.StartNewGame(); });
            }
            if (controlsButton != null) controlsButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); if (controlsPanel != null) controlsPanel.SetActive(true); });
            if (closeControlsButton != null) closeControlsButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); if (controlsPanel != null) controlsPanel.SetActive(false); });
            if (quitButton != null) quitButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); Application.Quit(); });

            if (controlsPanel != null) controlsPanel.SetActive(false);

            CartoonTextStyle.ApplyAllInScene();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _introTime += dt;

            // Enter starts the game immediately; any other key skips the intro pan
            if (Keyboard.current != null)
            {
                if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
                {
                    AudioManager.Instance?.PlayButton();
                    GameManager.Instance?.StartNewGame();
                    return;
                }
                if (!_introSkipped && _introTime < panDuration && Keyboard.current.anyKey.wasPressedThisFrame)
                {
                    _introSkipped = true;
                    _introTime = panDuration;
                }
            }

            // Smooth camera pan from high sky down to forest ground
            if (_cam != null)
            {
                float panT = Mathf.Clamp01(_introTime / panDuration);
                float eased = 1f - Mathf.Pow(1f - panT, 3f);
                float y = Mathf.Lerp(skyStartY, groundEndY, eased);
                _cam.transform.position = new Vector3(_cam.transform.position.x, y, -10f);
            }

            // Gentle float on title letters (visible on frame 1)
            for (int i = 0; i < _letters.Count; i++)
            {
                float floatY = Mathf.Sin(Time.unscaledTime * 3.8f - i * 0.45f) * 10f;
                _letters[i].anchoredPosition = _basePositions[i] + new Vector2(0f, floatY);
            }

            // Play button gently pulses
            if (playButton != null)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.2f) * 0.045f;
                playButton.transform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        private static float EaseOutBounce(float t)
        {
            const float n1 = 7.5625f;
            const float d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) return n1 * (t -= 1.5f / d1) * t + 0.75f;
            if (t < 2.5f / d1) return n1 * (t -= 2.25f / d1) * t + 0.9375f;
            return n1 * (t -= 2.625f / d1) * t + 0.984375f;
        }
    }
}
