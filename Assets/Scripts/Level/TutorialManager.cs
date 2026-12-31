using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace Adventurer2D
{
    public class TutorialManager : MonoBehaviour
    {
        public static TutorialManager Instance { get; private set; }

        public enum TutorialStep
        {
            Move,
            Jump,
            DoubleJump,
            ShootDummy,
            Dash,
            CollectCoin,
            UseShield,
            Done
        }

        public GameObject tutorialGate;
        public TextMeshProUGUI promptText;

        private TutorialStep _currentStep = TutorialStep.Move;
        private readonly HashSet<TutorialStep> _completedSteps = new HashSet<TutorialStep>();

        private void Awake()
        {
            Instance = this;
            if (GameState.TutorialDone)
            {
                CompleteTutorial();
            }
            else
            {
                UpdatePrompt();
            }
        }

        private void Update()
        {
            if (_currentStep == TutorialStep.Done) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.tKey.wasPressedThisFrame)
            {
                CompleteTutorial();
                return;
            }

            if (_currentStep == TutorialStep.Move && (kb.aKey.isPressed || kb.dKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed))
            {
                NotifyAction(TutorialStep.Move);
            }
            else if (_currentStep == TutorialStep.Jump && kb.spaceKey.wasPressedThisFrame)
            {
                NotifyAction(TutorialStep.Jump);
            }
        }

        public void NotifyAction(TutorialStep step)
        {
            if (_currentStep == TutorialStep.Done) return;

            _completedSteps.Add(step);

            // Advance past the current step and any subsequent steps already completed out of order
            while (_currentStep != TutorialStep.Done && _completedSteps.Contains(_currentStep))
            {
                _currentStep = (TutorialStep)((int)_currentStep + 1);
            }

            if (_currentStep == TutorialStep.Done)
            {
                CompleteTutorial();
            }
            else
            {
                UpdatePrompt();
            }
        }

        private void CompleteTutorial()
        {
            _currentStep = TutorialStep.Done;
            GameState.TutorialDone = true;
            if (tutorialGate != null) tutorialGate.SetActive(false);
            if (promptText != null)
            {
                SetBannerActive(true);
                promptText.text = "<color=#6BFF8A>Tutorial Complete!</color>";
                StartCoroutine(HideAfterDelay(2f));
            }
        }

        private void SetBannerActive(bool active)
        {
            if (promptText == null) return;
            if (promptText.transform.parent != null && promptText.transform.parent.name == "TutorialBox")
                promptText.transform.parent.gameObject.SetActive(active);
            else
                promptText.gameObject.SetActive(active);
        }

        private System.Collections.IEnumerator HideAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            SetBannerActive(false);
        }

        private void UpdatePrompt()
        {
            if (promptText == null) return;
            SetBannerActive(true);
            string body = _currentStep switch
            {
                TutorialStep.Move => "Tutorial 1/7: Press <color=#FFD93D>A/D</color> or <color=#FFD93D>Arrows</color> to Move",
                TutorialStep.Jump => "Tutorial 2/7: Press <color=#FFD93D>SPACE</color> to Jump",
                TutorialStep.DoubleJump => "Tutorial 3/7: Press <color=#FFD93D>SPACE</color> again in mid-air to Double Jump!",
                TutorialStep.ShootDummy => "Tutorial 4/7: Hold <color=#FFD93D>J</color> or <color=#FFD93D>Left Click</color> to Cast Fireball",
                TutorialStep.Dash => "Tutorial 5/7: Press <color=#FFD93D>SHIFT</color> to Dash across the gap",
                TutorialStep.CollectCoin => "Tutorial 6/7: Collect a <color=#FFD93D>Gold Coin</color>!",
                TutorialStep.UseShield => "Tutorial 7/7: Press <color=#FFD93D>Q</color> to activate your <color=#5CE1FF>Shield</color>!",
                _ => ""
            };
            promptText.text = $"{body}\n<size=65%>Skip Tutorial (T)</size>";
        }
    }
}
