using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Adventurer2D
{
    public class GameHUD : MonoBehaviour
    {
        [Header("HUD")]
        public RectTransform healthFillRect;
        public List<Image> powerChargeFills = new List<Image>();
        public TextMeshProUGUI coinsText;

        [Header("Boss Bar")]
        public GameObject bossBarRoot;
        public Image bossFill;
        public TextMeshProUGUI bossPhaseText;

        [Header("Panels")]
        public GameObject pausePanel;
        public GameObject retryPanel;
        public GameObject victoryPanel;

        [Header("Pause Sliders")]
        public Slider masterSlider;
        public Slider musicSlider;
        public Slider sfxSlider;
        public Button resumeButton;
        public Button pauseMenuButton;

        [Header("Retry")]
        public Button retryButton;
        public Button retryMenuButton;

        [Header("Victory")]
        public TextMeshProUGUI victoryStatsText;
        public RectTransform cheeringHeroRect;
        public Button playAgainButton;
        public Button victoryMenuButton;

        private BossController _boss;
        private float _coinPopTimer;
        private float _retryAnimTime;

        private void Start()
        {
            if (GameManager.Instance == null)
            {
                var gm = new GameObject("GameManager");
                gm.AddComponent<GameManager>();
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCoinsChanged += UpdateCoins;
                GameManager.Instance.OnHealthChanged += UpdateHealth;
                GameManager.Instance.OnPowerChanged += UpdatePowerCharges;
                GameManager.Instance.OnPauseChanged += OnPauseChanged;
                GameManager.Instance.OnPlayerDied += OnPlayerDied;
                GameManager.Instance.OnVictory += OnVictory;

                UpdateCoins(GameManager.Instance.Coins);
                UpdatePowerCharges(GameState.PowerCharges, GameState.PowerKillProgress);
            }

            _boss = FindFirstObjectByType<BossController>();
            if (_boss != null)
            {
                _boss.OnBossActiveChanged += active => { if (bossBarRoot != null) bossBarRoot.SetActive(active); };
                _boss.OnBossHealthChanged += UpdateBossBar;
            }
            if (bossBarRoot != null) bossBarRoot.SetActive(false);

            if (pausePanel != null) pausePanel.SetActive(false);
            if (retryPanel != null) retryPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);

            SetupButtonsAndSliders();
            CartoonTextStyle.ApplyAllInScene();
            AudioManager.Instance?.PlayMusic(AudioManager.MusicTrack.Adventure);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCoinsChanged -= UpdateCoins;
                GameManager.Instance.OnHealthChanged -= UpdateHealth;
                GameManager.Instance.OnPowerChanged -= UpdatePowerCharges;
                GameManager.Instance.OnPauseChanged -= OnPauseChanged;
                GameManager.Instance.OnPlayerDied -= OnPlayerDied;
                GameManager.Instance.OnVictory -= OnVictory;
            }
        }

        private void Update()
        {
            if (victoryPanel != null && victoryPanel.activeSelf && cheeringHeroRect != null)
            {
                float bounce = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 12f;
                cheeringHeroRect.anchoredPosition = new Vector2(0f, 110f + bounce);
            }
            if (_coinPopTimer > 0f && coinsText != null)
            {
                _coinPopTimer -= Time.unscaledDeltaTime;
                float s = 1f + Mathf.Clamp01(_coinPopTimer / 0.16f) * 0.25f;
                coinsText.transform.localScale = new Vector3(s, s, 1f);
            }
            if (retryPanel != null && retryPanel.activeSelf)
            {
                _retryAnimTime += Time.unscaledDeltaTime;
                if (retryButton != null)
                {
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.8f) * 0.04f;
                    retryButton.transform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }
        }

        private void SetupButtonsAndSliders()
        {
            if (AudioManager.Instance != null)
            {
                if (masterSlider != null) { masterSlider.value = AudioManager.Instance.MasterVolume; masterSlider.onValueChanged.AddListener(AudioManager.Instance.SetMasterVolume); }
                if (musicSlider != null) { musicSlider.value = AudioManager.Instance.MusicVolume; musicSlider.onValueChanged.AddListener(AudioManager.Instance.SetMusicVolume); }
                if (sfxSlider != null) { sfxSlider.value = AudioManager.Instance.SfxVolume; sfxSlider.onValueChanged.AddListener(AudioManager.Instance.SetSfxVolume); }
            }

            if (resumeButton != null) resumeButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); GameManager.Instance?.SetPaused(false); });
            if (pauseMenuButton != null) pauseMenuButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); GameManager.Instance?.ReturnToMainMenu(); });

            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); if (retryPanel != null) retryPanel.SetActive(false); GameManager.Instance?.RetryFromCheckpoint(); });
            }
            if (retryMenuButton != null) retryMenuButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); GameManager.Instance?.ReturnToMainMenu(); });

            if (playAgainButton != null) playAgainButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); GameManager.Instance?.StartNewGame(); });
            if (victoryMenuButton != null) victoryMenuButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); GameManager.Instance?.ReturnToMainMenu(); });
        }

        private void UpdateCoins(int coins)
        {
            if (coinsText != null)
            {
                coinsText.text = $"<color=#FFD93D>Coins: {coins}</color>";
                _coinPopTimer = 0.16f;
            }
        }

        private void UpdateHealth(int current, int max)
        {
            if (healthFillRect != null && max > 0)
            {
                float t = Mathf.Clamp01((float)current / max);
                healthFillRect.anchorMax = new Vector2(t, 1f);
                var img = healthFillRect.GetComponent<Image>();
                if (img != null)
                {
                    img.color = t > 0.5f
                        ? Color.Lerp(new Color(1f, 0.85f, 0.15f), new Color(0.2f, 0.9f, 0.3f), (t - 0.5f) * 2f)
                        : Color.Lerp(new Color(0.95f, 0.2f, 0.2f), new Color(1f, 0.85f, 0.15f), t * 2f);
                }
            }
        }

        private void UpdatePowerCharges(int charges, int killProgress)
        {
            for (int i = 0; i < powerChargeFills.Count; i++)
            {
                if (powerChargeFills[i] == null) continue;
                if (i < charges) powerChargeFills[i].fillAmount = 1f;
                else if (i == charges && killProgress > 0) powerChargeFills[i].fillAmount = 0.5f;
                else powerChargeFills[i].fillAmount = 0f;
            }
        }

        private void UpdateBossBar(int current, int max, int phase)
        {
            if (bossFill != null) bossFill.fillAmount = Mathf.Clamp01((float)current / max);
            if (bossPhaseText != null)
            {
                string title = phase switch
                {
                    1 => "OVERLORD - THE HUNTER",
                    2 => "OVERLORD - THE SUMMONER",
                    3 => "OVERLORD - THE INFERNO",
                    _ => "OVERLORD"
                };
                bossPhaseText.text = title;
            }
        }

        private void OnPauseChanged(bool paused)
        {
            if (pausePanel != null) pausePanel.SetActive(paused);
        }

        private void OnPlayerDied()
        {
            if (TutorialManager.Instance != null && TutorialManager.Instance.promptText != null)
            {
                if (TutorialManager.Instance.promptText.transform.parent != null && TutorialManager.Instance.promptText.transform.parent.name == "TutorialBox")
                    TutorialManager.Instance.promptText.transform.parent.gameObject.SetActive(false);
                else
                    TutorialManager.Instance.promptText.gameObject.SetActive(false);
            }
            _retryAnimTime = 0f;
            if (retryPanel != null) retryPanel.SetActive(true);
        }

        private void OnVictory()
        {
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (TutorialManager.Instance != null && TutorialManager.Instance.promptText != null)
            {
                if (TutorialManager.Instance.promptText.transform.parent != null && TutorialManager.Instance.promptText.transform.parent.name == "TutorialBox")
                    TutorialManager.Instance.promptText.transform.parent.gameObject.SetActive(false);
                else
                    TutorialManager.Instance.promptText.gameObject.SetActive(false);
            }
            if (victoryPanel != null) victoryPanel.SetActive(false);
            StartCoroutine(VictoryAndCreditsRoutine());
        }

        private System.Collections.IEnumerator VictoryAndCreditsRoutine()
        {
            var overlayGo = new GameObject("VictoryCreditsOverlay");
            var canvas = overlayGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var cs = overlayGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            // Solid black screen
            var bgGo = new GameObject("BlackBG");
            bgGo.transform.SetParent(overlayGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = Color.black;
            bgImg.rectTransform.anchorMin = Vector2.zero;
            bgImg.rectTransform.anchorMax = Vector2.one;
            bgImg.rectTransform.sizeDelta = Vector2.zero;

            // Centered bold yellow "VICTORY"
            var vicGo = new GameObject("VictoryTitle");
            vicGo.transform.SetParent(overlayGo.transform, false);
            var vicTmp = vicGo.AddComponent<TextMeshProUGUI>();
            vicTmp.text = "VICTORY";
            vicTmp.fontSize = 150;
            vicTmp.fontStyle = FontStyles.Bold;
            vicTmp.alignment = TextAlignmentOptions.Center;
            vicTmp.color = new Color(1f, 0.85f, 0.2f, 1f);
            if (CartoonTextStyle.HeadingFont != null) vicTmp.font = CartoonTextStyle.HeadingFont;
            vicTmp.rectTransform.sizeDelta = new Vector2(1400f, 240f);

            // Pop-in animation for VICTORY
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.5f);
                float s = Mathf.Lerp(0.4f, 1f, 1f - Mathf.Pow(1f - u, 3f));
                vicTmp.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            vicTmp.transform.localScale = Vector3.one;

            // Hold for 5 seconds
            yield return new WaitForSecondsRealtime(5f);

            // Fade out VICTORY
            t = 0f;
            while (t < 0.6f)
            {
                t += Time.unscaledDeltaTime;
                vicTmp.alpha = 1f - Mathf.Clamp01(t / 0.6f);
                yield return null;
            }
            vicGo.SetActive(false);

            // Stylish animated end credits: "developed by Arunkumar N"
            var credGo = new GameObject("EndCreditsText");
            credGo.transform.SetParent(overlayGo.transform, false);
            var credTmp = credGo.AddComponent<TextMeshProUGUI>();
            credTmp.text = "<size=56%><color=#5CE1FF>developed by</color></size>\n<color=#FFD93D>Arunkumar N</color>";
            credTmp.fontSize = 96;
            credTmp.fontStyle = FontStyles.Bold;
            credTmp.alignment = TextAlignmentOptions.Center;
            credTmp.lineSpacing = 22f;
            if (CartoonTextStyle.HeadingFont != null) credTmp.font = CartoonTextStyle.HeadingFont;
            credTmp.rectTransform.sizeDelta = new Vector2(1500f, 340f);
            credTmp.alpha = 0f;

            t = 0f;
            Vector2 startPos = new Vector2(0f, -120f);
            while (t < 0.9f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.9f);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                credTmp.alpha = ease;
                credTmp.rectTransform.anchoredPosition = Vector2.Lerp(startPos, Vector2.zero, ease);
                float s = Mathf.Lerp(0.85f, 1f, ease);
                credTmp.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            // Gentle floating shimmer
            while (true)
            {
                float y = Mathf.Sin(Time.unscaledTime * 2.2f) * 12f;
                credTmp.rectTransform.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
        }
    }
}
