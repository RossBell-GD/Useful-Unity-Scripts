/*
 * This script requires the LeanTween Library,
 * Available at: https://assetstore.unity.com/packages/tools/animation/leantween-3595
 * Version Built on: 2.51
 * Attach this script to any UI elements and use the built in methods to show & hide when needed.
 */


using UnityEngine;
using UnityEngine.Events;
using System;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class UIAnimator : MonoBehaviour
{
    [Header("Animation Events")]
    [SerializeField] private UnityEvent onEntranceFinished = new UnityEvent();

    public enum LoopType
    {
        None,
        Pulse,
        Float,
        Shake,
        Spin,
        Fade
    }

    [System.Serializable]
    public class TransitionSettings
    {
        public bool fade = true;
        public bool move = false;
        public bool scale = true;
        public bool rotate = false;

        [Header("Transform Settings")]
        public Vector2 positionOffset = new Vector2(0, -100);
        public Vector3 scaleMultiplier = Vector3.one * 0.8f;
        public float rotationOffset = 0f;

        [Range(0f, 1f)]
        public float hiddenAlpha = 0f;

        [Header("Timing")]
        [Min(0.01f)] public float duration = 0.3f;
        [Min(0f)] public float delay = 0f;
        public LeanTweenType ease = LeanTweenType.easeOutQuad;
    }

    [System.Serializable]
    public class LoopSettings
    {
        public LoopType type = LoopType.None;

        [Min(0.01f)] public float duration = 1f;
        [Min(0f)] public float delay = 0f;

        public Vector2 positionOffset = new Vector2(0, 10);
        public float scaleMultiplier = 1.05f;
        public float rotationAmount = 10f;

        [Range(0f, 1f)]
        public float targetAlpha = 0.5f;

        public LeanTweenType ease = LeanTweenType.easeInOutSine;
    }

    [Header("General Settings")]
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool ignoreTimeScale = true;
    [SerializeField] private bool disableAfterExit = true;

    [Header("Entrance Animation")]
    [SerializeField] private TransitionSettings entrance = new();

    [Header("Exit Animation")]
    [SerializeField] private TransitionSettings exit = new();

    [Header("Loop Animation")]
    [SerializeField] private LoopSettings loop = new();

    private RectTransform rect;
    private CanvasGroup canvasGroup;

    private Vector2 originalPosition;
    private Vector3 originalScale;
    private Quaternion originalRotation;
    private float originalAlpha;

    private bool originalInteractable;
    private bool originalBlocksRaycasts;

    private int tweenID = -1;
    private bool isVisible;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        CaptureOriginalState();
        isVisible = true;
    }

    private void OnEnable()
    {
        if (playOnEnable)
            PlayEntrance();
    }

    private void OnDisable()
    {
        StopAnimation();
        ResetToOriginal();
        isVisible = false;
    }

    // Store the element's default appearance.
    public void CaptureOriginalState()
    {
        originalPosition = rect.anchoredPosition;
        originalScale = rect.localScale;
        originalRotation = rect.localRotation;
        originalAlpha = canvasGroup.alpha;

        originalInteractable = canvasGroup.interactable;
        originalBlocksRaycasts = canvasGroup.blocksRaycasts;
    }

    // Show the UI element.
    public void Show()
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);

            if (playOnEnable)
                return;
        }

        PlayEntrance();
    }
    public void PlayExit(Action onComplete = null)
    {
        StopAnimation();

        isVisible = false;

        SetInteraction(false);

        AnimateTransition(exit, false, onComplete);
    }

    public void PlayExitAnimationOnly()
    {
        StopAnimation();

        AnimateTransition(exit, false, animationOnly: true);
    }

    public void Hide()
    {
        Hide(null);
    }

    public void Hide(Action onComplete)
    {
        if (gameObject.activeInHierarchy)
            PlayExit(onComplete);
    }

    public void Toggle()
    {
        if (isVisible && gameObject.activeSelf)
            Hide();
        else
            Show();
    }

    // Entrance animation.
    public void PlayEntrance()
    {
        StopAnimation();
        ResetToOriginal();

        isVisible = true;

        if (entrance.move)
            rect.anchoredPosition =
                originalPosition + entrance.positionOffset;

        if (entrance.scale)
            rect.localScale =
                Vector3.Scale(originalScale, entrance.scaleMultiplier);

        if (entrance.rotate)
            rect.localRotation = originalRotation *
                Quaternion.Euler(0, 0, entrance.rotationOffset);

        if (entrance.fade)
            canvasGroup.alpha = entrance.hiddenAlpha;

        SetInteraction(false);

        AnimateTransition(entrance, true);
    }

    private void AnimateTransition(
        TransitionSettings settings,
        bool showing,
        Action onComplete = null,
        bool animationOnly = false)
    {
        Vector2 startPosition = rect.anchoredPosition;
        Vector3 startScale = rect.localScale;
        Quaternion startRotation = rect.localRotation;
        float startAlpha = canvasGroup.alpha;

        Vector2 targetPosition = showing || !settings.move
            ? originalPosition
            : originalPosition + settings.positionOffset;

        Vector3 targetScale = showing || !settings.scale
            ? originalScale
            : Vector3.Scale(
                originalScale, settings.scaleMultiplier);

        Quaternion targetRotation = showing || !settings.rotate
            ? originalRotation
            : originalRotation *
                Quaternion.Euler(0, 0, settings.rotationOffset);

        float targetAlpha = showing || !settings.fade
            ? originalAlpha
            : settings.hiddenAlpha;

        // Preserve unused properties during exit.
        if (!showing)
        {
            if (!settings.move)
                targetPosition = startPosition;

            if (!settings.scale)
                targetScale = startScale;

            if (!settings.rotate)
                targetRotation = startRotation;

            if (!settings.fade)
                targetAlpha = startAlpha;
        }

        tweenID = LeanTween.value(
            gameObject,
            0f,
            1f,
            Mathf.Max(0.01f, settings.duration)
        )
        .setDelay(settings.delay)
        .setEase(settings.ease)
        .setIgnoreTimeScale(ignoreTimeScale)
        .setOnUpdate((float t) =>
        {
            rect.anchoredPosition = Vector2.LerpUnclamped(
                startPosition, targetPosition, t);

            rect.localScale = Vector3.LerpUnclamped(
                startScale, targetScale, t);

            rect.localRotation = Quaternion.SlerpUnclamped(
                startRotation, targetRotation, t);

            canvasGroup.alpha = Mathf.Clamp01(
                Mathf.LerpUnclamped(startAlpha, targetAlpha, t));
        })
        .setOnComplete(() =>
        {
            tweenID = -1;

            if (animationOnly)
            {
                onComplete?.Invoke();
                return;
            }

            if (showing)
            {
                ResetToOriginal();
                SetInteraction(true);
                PlayLoop();

                onEntranceFinished?.Invoke();
            }
            else
            {
                if (disableAfterExit)
                    gameObject.SetActive(false);

                onComplete?.Invoke();
            }
        }).id;
    }

    // Continuous animation.
    public void PlayLoop()
    {
        StopAnimation();
        ResetToOriginal();

        if (loop.type == LoopType.None)
            return;

        LTDescr tween = LeanTween.value(
            gameObject,
            0f,
            1f,
            Mathf.Max(0.01f, loop.duration)
        )
        .setDelay(loop.delay)
        .setIgnoreTimeScale(ignoreTimeScale)
        .setOnUpdate((float t) =>
        {
            switch (loop.type)
            {
                case LoopType.Pulse:

                    rect.localScale = Vector3.LerpUnclamped(
                        originalScale,
                        originalScale * loop.scaleMultiplier,
                        t);
                    break;

                case LoopType.Float:

                    rect.anchoredPosition = Vector2.LerpUnclamped(
                        originalPosition,
                        originalPosition + loop.positionOffset,
                        t);
                    break;

                case LoopType.Shake:

                    rect.anchoredPosition = originalPosition +
                        loop.positionOffset *
                        Mathf.Sin(t * Mathf.PI * 6f);
                    break;

                case LoopType.Spin:

                    rect.localRotation = originalRotation *
                        Quaternion.Euler(0, 0, t * 360f);
                    break;

                case LoopType.Fade:

                    canvasGroup.alpha = Mathf.Lerp(
                        originalAlpha,
                        loop.targetAlpha,
                        t);
                    break;
            }
        });

        if (loop.type == LoopType.Spin ||
            loop.type == LoopType.Shake)
        {
            tween.setEase(LeanTweenType.linear);
            tween.setLoopClamp();
        }
        else
        {
            tween.setEase(loop.ease);
            tween.setLoopPingPong();
        }

        tweenID = tween.id;
    }

    public void StopAnimation()
    {
        if (tweenID != -1)
        {
            LeanTween.cancel(tweenID);
            tweenID = -1;
        }
    }

    public void StopLoop()
    {
        StopAnimation();
        ResetToOriginal();
    }

    public void ResetToOriginal()
    {
        rect.anchoredPosition = originalPosition;
        rect.localScale = originalScale;
        rect.localRotation = originalRotation;
        canvasGroup.alpha = originalAlpha;
    }

    private void SetInteraction(bool enabled)
    {
        canvasGroup.interactable =
            enabled && originalInteractable;

        canvasGroup.blocksRaycasts =
            enabled && originalBlocksRaycasts;
    }
}