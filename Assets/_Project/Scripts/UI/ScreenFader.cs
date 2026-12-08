using System;
using System.Collections;
using OrestesGame.Interaction;
using OrestesGame.Player;
using UnityEngine;

namespace OrestesGame.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        [Header("Fade Timing")]
        [Tooltip("Duration in seconds for each FadeOut / FadeIn phase.")]
        [Min(0.05f)]
        [SerializeField] private float _fadeDuration = 0.45f;

        [Tooltip("Brief pause in seconds while the screen is completely black.")]
        [Min(0f)]
        [SerializeField] private float _holdBlackDuration = 0.1f;

        [Tooltip("If enabled, the scene starts black and fades in automatically.")]
        [SerializeField] private bool _fadeInOnStart;

        [Header("Player Lock References")]
        [Tooltip("PlayerMovement25D on Player_Orestes.")]
        [SerializeField] private PlayerMovement25D _playerMovement;

        [Tooltip("PlayerInteractor on Player_Orestes.")]
        [SerializeField] private PlayerInteractor _playerInteractor;

        private CanvasGroup _canvasGroup;
        private Coroutine _activeRoutine;
        private bool _isTransitioning;

        public bool IsTransitioning => _isTransitioning;

        public event Action OnFadeOutStarted;
        public event Action OnFadeOutCompleted;
        public event Action OnFadeInCompleted;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            SetFadeAlpha(_fadeInOnStart ? 1f : 0f);
        }

        private void Start()
        {
            if (_fadeInOnStart)
            {
                _activeRoutine = StartCoroutine(FadeInOnStartRoutine());
            }
        }

        /// <summary>
        /// Locks player control, fades to black, executes midpoint action, then fades back in.
        /// </summary>
        public bool PlayTransition(Action onScreenBlack, bool unlockPlayerOnComplete = true)
        {
            if (_isTransitioning)
            {
                return false;
            }

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }

            _activeRoutine = StartCoroutine(TransitionRoutine(onScreenBlack, unlockPlayerOnComplete));
            return true;
        }

        private IEnumerator FadeInOnStartRoutine()
        {
            _isTransitioning = true;
            SetPlayerControlLocked(true);

            yield return FadeRoutine(1f, 0f);

            // Delay interaction unlock by one frame to prevent accidental immediate re-trigger
            yield return null;
            SetPlayerControlLocked(false);

            _isTransitioning = false;
            _activeRoutine = null;
            OnFadeInCompleted?.Invoke();
        }

        private IEnumerator TransitionRoutine(Action onScreenBlack, bool unlockPlayerOnComplete)
        {
            _isTransitioning = true;
            SetPlayerControlLocked(true);
            OnFadeOutStarted?.Invoke();

            yield return FadeRoutine(_canvasGroup.alpha, 1f);
            OnFadeOutCompleted?.Invoke();

            onScreenBlack?.Invoke();

            if (_holdBlackDuration > 0f)
            {
                float holdTimer = 0f;
                while (holdTimer < _holdBlackDuration)
                {
                    holdTimer += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            yield return FadeRoutine(1f, 0f);

            if (unlockPlayerOnComplete)
            {
                yield return null;
                SetPlayerControlLocked(false);
            }

            _isTransitioning = false;
            _activeRoutine = null;
            OnFadeInCompleted?.Invoke();
        }

        private IEnumerator FadeRoutine(float startAlpha, float targetAlpha)
        {
            float elapsed = 0f;
            SetFadeAlpha(startAlpha);

            while (elapsed < _fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / _fadeDuration);
                SetFadeAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));
                yield return null;
            }

            SetFadeAlpha(targetAlpha);
        }

        private void SetFadeAlpha(float alpha)
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.alpha = alpha;
            bool isBlocking = alpha > 0.01f;
            _canvasGroup.blocksRaycasts = isBlocking;
            _canvasGroup.interactable = false;
        }

        private void SetPlayerControlLocked(bool isLocked)
        {
            if (_playerMovement != null)
            {
                _playerMovement.SetMovementEnabled(!isLocked);
            }

            if (_playerInteractor != null)
            {
                _playerInteractor.SetInteractionEnabled(!isLocked);
            }
        }
    }
}