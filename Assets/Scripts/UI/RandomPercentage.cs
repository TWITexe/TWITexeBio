using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class RandomPercentage : MonoBehaviour
{
    [Header("Числа")]
    public int minValue = 10;
    public int maxValue = 114;
    public int finalValue = 114;
    public float changeInterval = 0.05f;

    [Header("Плавная остановка")]
    public float slowdownDuration = 2.5f;
    public float finalInterval = 0.45f;

    [Header("Подсказка")]
    public GameObject hintObject;
    public float hintDelay = 7f;

    [Header("Финальное мигание")]
    public int finalBlinkCount = 3;
    public float finalBlinkInterval = 0.08f;
    public float revealDelay = 1.5f;

    [Header("Появление второго текста")]
    public TMP_Text resultText;
    public float moveUpDistance = 35f;
    public float resultMoveDistance = 40f;
    public float revealDuration = 0.65f;

    [Header("Появление ссылки")]
    public Button linkButton;
    public float linkDelay = 2f;
    public float linkMoveDistance = 35f;
    public float linkRevealDuration = 0.7f;

    [Header("Адрес ссылки")]
    public string websiteURL;

    private TMP_Text text;
    private RectTransform numberRect;

    private Vector2 numberStartPosition;
    private Vector2 resultFinalPosition;

    private CanvasGroup linkCanvasGroup;
    private RectTransform linkRect;
    private Vector2 linkFinalPosition;

    private float startTime;
    private float slowdownStart;
    private float nextChange;

    private bool isRolling;
    private bool isSlowing;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
        numberRect = GetComponent<RectTransform>();

        numberStartPosition = numberRect.anchoredPosition;

        if (resultText != null)
        {
            resultFinalPosition =
                resultText.rectTransform.anchoredPosition;
        }

        if (linkButton != null)
        {
            linkRect =
                linkButton.GetComponent<RectTransform>();

            linkFinalPosition = linkRect.anchoredPosition;

            linkCanvasGroup =
                linkButton.GetComponent<CanvasGroup>();

            if (linkCanvasGroup == null)
            {
                linkCanvasGroup = linkButton.gameObject
                    .AddComponent<CanvasGroup>();
            }
        }

        text.enabled = false;

        HideHint();
        ResetResultText();
        ResetLink();
    }

    public void StartRolling()
    {
        StopAllCoroutines();
        GetComponent<TextPhysicsScatter>()?.ResetScatter();

        numberRect.anchoredPosition = numberStartPosition;

        text.enabled = true;
        text.alpha = 1f;

        isRolling = true;
        isSlowing = false;

        startTime = Time.unscaledTime;
        nextChange = startTime;

        HideHint();
        ResetResultText();
        ResetLink();
    }

    private void Update()
    {
        if (!isRolling)
            return;

        float now = Time.unscaledTime;

        // Ожидание нажатия
        if (!isSlowing)
        {
            if (ScreenPressed())
            {
                isSlowing = true;
                slowdownStart = now;

                HideHint();
            }
            else if (now - startTime >= hintDelay)
            {
                if (hintObject != null)
                    hintObject.SetActive(true);
            }
        }

        float interval = changeInterval;

        // Плавное замедление чисел
        if (isSlowing)
        {
            float progress = Mathf.Clamp01(
                (now - slowdownStart) /
                Mathf.Max(0.01f, slowdownDuration)
            );

            if (progress >= 1f)
            {
                isRolling = false;
                isSlowing = false;

                StartCoroutine(FinalAnimation());

                return;
            }

            interval = Mathf.Lerp(
                changeInterval,
                finalInterval,
                progress * progress
            );
        }

        // Смена случайных чисел
        if (now >= nextChange)
        {
            int number = Random.Range(
                minValue, maxValue + 1
            );

            text.text = number + "%";

            nextChange = now + interval;
        }
    }

    private IEnumerator FinalAnimation()
    {
        text.text = finalValue + "%";
        text.alpha = 1f;

        // Тройное мигание 114%
        for (int i = 0; i < finalBlinkCount; i++)
        {
            yield return new WaitForSecondsRealtime(
                finalBlinkInterval
            );

            text.alpha = 0f;

            yield return new WaitForSecondsRealtime(
                finalBlinkInterval
            );

            text.alpha = 1f;
        }

        // Пауза перед подъёмом числа
        yield return new WaitForSecondsRealtime(revealDelay);

        Vector2 numberEndPosition =
            numberStartPosition +
            Vector2.up * moveUpDistance;

        Vector2 resultStartPosition =
            resultFinalPosition +
            Vector2.up * resultMoveDistance;

        if (resultText != null)
        {
            resultText.rectTransform.anchoredPosition =
                resultStartPosition;

            resultText.alpha = 0f;
            resultText.gameObject.SetActive(true);
        }

        float elapsed = 0f;

        // Подъём числа и появление второго текста
        while (elapsed < revealDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / revealDuration
            );

            float smooth = 1f - Mathf.Pow(
                1f - progress, 3f
            );

            numberRect.anchoredPosition = Vector2.Lerp(
                numberStartPosition,
                numberEndPosition,
                smooth
            );

            if (resultText != null)
            {
                resultText.rectTransform.anchoredPosition =
                    Vector2.Lerp(
                        resultStartPosition,
                        resultFinalPosition,
                        smooth
                    );

                resultText.alpha = smooth;
            }

            yield return null;
        }

        numberRect.anchoredPosition = numberEndPosition;

        if (resultText != null)
        {
            resultText.rectTransform.anchoredPosition =
                resultFinalPosition;

            resultText.alpha = 1f;
        }

        // Запуск появления ссылки
        yield return StartCoroutine(RevealLink());

        // Ждём 1.5 секунды после окончания всех анимаций
        yield return new WaitForSecondsRealtime(1.5f);

        // Ожидаем нажатия на экран
        while (!ScreenPressed())
        {
            yield return null;
        }

        // Запускаем физическое рассыпание
        GetComponent<TextPhysicsScatter>()?.Scatter();
    }

    private IEnumerator RevealLink()
    {
        if (linkButton == null || linkCanvasGroup == null)
            yield break;

        // Пауза после предыдущей анимации
        yield return new WaitForSecondsRealtime(linkDelay);

        Vector2 linkStartPosition =
            linkFinalPosition +
            Vector2.down * linkMoveDistance;

        linkRect.anchoredPosition = linkStartPosition;

        linkCanvasGroup.alpha = 0f;
        linkCanvasGroup.blocksRaycasts = false;
        linkButton.interactable = false;

        linkButton.gameObject.SetActive(true);

        float elapsed = 0f;

        // Плавное появление ссылки снизу
        while (elapsed < linkRevealDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / linkRevealDuration
            );

            float smooth = 1f - Mathf.Pow(
                1f - progress, 3f
            );

            linkRect.anchoredPosition = Vector2.Lerp(
                linkStartPosition,
                linkFinalPosition,
                smooth
            );

            linkCanvasGroup.alpha = smooth;

            yield return null;
        }

        linkRect.anchoredPosition = linkFinalPosition;

        linkCanvasGroup.alpha = 1f;

        // Разрешаем нажатие после появления
        linkCanvasGroup.blocksRaycasts = true;
        linkButton.interactable = true;
    }

    private void ResetResultText()
    {
        if (resultText == null)
            return;

        resultText.alpha = 0f;

        resultText.rectTransform.anchoredPosition =
            resultFinalPosition;

        resultText.gameObject.SetActive(false);
    }

    private void ResetLink()
    {
        if (linkButton == null || linkCanvasGroup == null)
            return;

        linkCanvasGroup.alpha = 0f;
        linkCanvasGroup.blocksRaycasts = false;

        linkButton.interactable = false;

        linkRect.anchoredPosition = linkFinalPosition;

        linkButton.gameObject.SetActive(false);
    }

    private void HideHint()
    {
        if (hintObject != null)
            hintObject.SetActive(false);
    }

    public void OpenWebsite()
    {
        if (!string.IsNullOrWhiteSpace(websiteURL))
            Application.OpenURL(websiteURL);
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        isRolling = false;
        isSlowing = false;
    }

    private bool ScreenPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return
            (Mouse.current != null &&
             Mouse.current.leftButton.wasPressedThisFrame)
            ||
            (Touchscreen.current != null &&
             Touchscreen.current.primaryTouch.press
             .wasPressedThisFrame);

#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0) ||
            (Input.touchCount > 0 &&
             Input.GetTouch(0).phase == TouchPhase.Began);
#else
        return false;
#endif
    }
}