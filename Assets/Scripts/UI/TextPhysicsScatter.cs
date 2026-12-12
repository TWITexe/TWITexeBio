using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class TextPhysicsScatter : MonoBehaviour
{
    [Header("Тексты для рассыпания")]
    public TMP_Text[] targets;

    [Header("Время")]
    public float delay = 3f;
    public float duration = 1.6f;
    public float randomDelay = 0.15f;

    [Header("Физика")]
    public float gravity = 1000f;
    public float horizontalSpeed = 160f;
    public float upwardSpeed = 180f;
    public float rotationSpeed = 300f;

    private class Letter
    {
        public int materialIndex;
        public int vertexIndex;

        public Vector3[] vertices = new Vector3[4];
        public Color32[] colors = new Color32[4];

        public Vector3 center;
        public Vector3 velocity;

        public float rotation;
        public float delay;
    }

    private class TextData
    {
        public TMP_Text text;
        public List<Letter> letters = new List<Letter>();
    }

    public event System.Action Completed;

    public void Scatter()
    {
        ResetScatter();
        StartCoroutine(ScatterRoutine());
    }

    public void ResetScatter()
    {
        StopAllCoroutines();

        foreach (TMP_Text text in targets)
        {
            if (text != null && text.isActiveAndEnabled)
                text.ForceMeshUpdate();
        }
    }

    private IEnumerator ScatterRoutine()
    {
        yield return new WaitForSecondsRealtime(delay);

        List<TextData> texts = new List<TextData>();

        // Собираем данные каждого символа
        foreach (TMP_Text text in targets)
        {
            if (text == null || !text.isActiveAndEnabled)
                continue;

            text.ForceMeshUpdate();

            TextData data = new TextData();
            data.text = text;

            for (int i = 0;
                 i < text.textInfo.characterCount; i++)
            {
                var character =
                    text.textInfo.characterInfo[i];

                if (!character.isVisible)
                    continue;

                Letter letter = new Letter();

                letter.materialIndex =
                    character.materialReferenceIndex;

                letter.vertexIndex =
                    character.vertexIndex;

                var mesh = text.textInfo.meshInfo[
                    letter.materialIndex
                ];

                for (int j = 0; j < 4; j++)
                {
                    int index = letter.vertexIndex + j;

                    letter.vertices[j] =
                        mesh.vertices[index];

                    letter.colors[j] =
                        mesh.colors32[index];

                    letter.center += letter.vertices[j];
                }

                letter.center /= 4f;

                // Случайная скорость каждого символа
                letter.velocity = new Vector3(
                    Random.Range(
                        -horizontalSpeed,
                        horizontalSpeed
                    ),
                    Random.Range(0f, upwardSpeed),
                    0f
                );

                letter.rotation = Random.Range(
                    -rotationSpeed,
                    rotationSpeed
                );

                letter.delay = Random.Range(
                    0f, randomDelay
                );

                data.letters.Add(letter);
            }

            texts.Add(data);
        }

        float elapsed = 0f;

        // Анимация физики
        while (elapsed < duration + randomDelay)
        {
            elapsed += Time.unscaledDeltaTime;

            foreach (TextData data in texts)
            {
                if (data.text == null)
                    continue;

                foreach (Letter letter in data.letters)
                {
                    float t = Mathf.Clamp(
                        elapsed - letter.delay,
                        0f,
                        duration
                    );

                    // Движение под действием гравитации
                    Vector3 offset =
                        letter.velocity * t;

                    offset.y -= 0.5f * gravity * t * t;

                    // Вращение символа
                    Quaternion rotation =
                        Quaternion.Euler(
                            0f,
                            0f,
                            letter.rotation * t
                        );

                    // Исчезновение в конце падения
                    //float fade = 1f - Mathf.InverseLerp(
                    //    duration * 0.7f,
                    //    duration,
                    //    t
                    //);
                    float fade = 1f;

                    var mesh = data.text.textInfo.meshInfo[
                        letter.materialIndex
                    ];

                    for (int j = 0; j < 4; j++)
                    {
                        int index =
                            letter.vertexIndex + j;

                        Vector3 relative =
                            letter.vertices[j]
                            - letter.center;

                        mesh.vertices[index] =
                            letter.center
                            + rotation * relative
                            + offset;

                        Color32 color = letter.colors[j];

                        color.a = (byte)(
                            color.a * fade
                        );

                        mesh.colors32[index] = color;
                    }
                }

                //data.text.UpdateVertexData(
                //    TMP_VertexDataUpdateFlags.Vertices |
                //    TMP_VertexDataUpdateFlags.Colors32
                //);
                data.text.UpdateVertexData(
                TMP_VertexDataUpdateFlags.Vertices
                );

            }

            yield return null;
        }
        Completed?.Invoke();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }
}