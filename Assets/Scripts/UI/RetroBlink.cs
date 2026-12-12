using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;

[RequireComponent(typeof(CanvasGroup))]
public class RetroBlink : MonoBehaviour
{

    [Header("Мигание")]
    public int blinkCount = 5;
    public float blinkInterval = 0.12f;

    [Header("Исчезновение")]
    public float disappearDelay = 1.5f;
    public float letterInterval = 0.08f;

    [Header("События")]
    public UnityEvent onAnimationComplete;

    private CanvasGroup canvasGroup;
    private TMP_Text text;

    private void OnEnable()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        text = GetComponent<TMP_Text>();

        canvasGroup.alpha = 1;
        text.ForceMeshUpdate();

        StartCoroutine(AnimateText());
    }

    private IEnumerator AnimateText()
    {
        float startTime = Time.realtimeSinceStartup;

        // Мигание текста
        for (int i = 0; i < blinkCount; i++)
        {
            canvasGroup.alpha = 0;
            yield return new WaitForSecondsRealtime(blinkInterval);

            canvasGroup.alpha = 1;
            yield return new WaitForSecondsRealtime(blinkInterval);
        }

        // Ожидание до начала исчезновения
        float remaining = disappearDelay -
            (Time.realtimeSinceStartup - startTime);

        if (remaining > 0)
            yield return new WaitForSecondsRealtime(remaining);

        text.ForceMeshUpdate();

        // Собираем все видимые буквы
        List<int> letters = new List<int>();

        for (int i = 0; i < text.textInfo.characterCount; i++)
        {
            if (text.textInfo.characterInfo[i].isVisible)
                letters.Add(i);
        }

        // Перемешиваем порядок букв
        for (int i = letters.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            int temp = letters[i];
            letters[i] = letters[randomIndex];
            letters[randomIndex] = temp;
        }

        // Скрываем буквы в случайном порядке
        foreach (int i in letters)
        {
            var character = text.textInfo.characterInfo[i];

            int materialIndex = character.materialReferenceIndex;
            int vertexIndex = character.vertexIndex;

            Color32[] colors =
                text.textInfo.meshInfo[materialIndex].colors32;

            for (int j = 0; j < 4; j++)
            {
                colors[vertexIndex + j].a = 0;
            }

            text.UpdateVertexData(
                TMP_VertexDataUpdateFlags.Colors32);

            yield return new WaitForSecondsRealtime(letterInterval);
        }
        onAnimationComplete?.Invoke();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }
}
