using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class HintList : MonoBehaviour
{
    [SerializeField] private GameObject hintOverlay;
    [SerializeField] private TMP_Text textToFade;
    [SerializeField, Min(0.01f)] private float fadeDuration = 1f;

    private Coroutine fadeRoutine;
    private float originalAlpha;

    private void Awake()
    {
        if (textToFade != null)
            originalAlpha = textToFade.alpha;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.qKey.wasPressedThisFrame && hintOverlay != null)
        {
            bool show = !hintOverlay.activeSelf;
            hintOverlay.SetActive(show);

            if (show && textToFade != null &&
                textToFade.transform.IsChildOf(hintOverlay.transform))
            {
                if (fadeRoutine != null)
                {
                    StopCoroutine(fadeRoutine);
                    fadeRoutine = null;
                }

                textToFade.alpha = originalAlpha;
            }
        }

        if (keyboard.eKey.wasPressedThisFrame &&
            textToFade != null &&
            textToFade.isActiveAndEnabled &&
            textToFade.alpha > 0f &&
            fadeRoutine == null)
        {
            fadeRoutine = StartCoroutine(FadeText());
        }
    }

    private IEnumerator FadeText()
    {
        float startAlpha = textToFade.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            textToFade.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / fadeDuration);
        }

        textToFade.alpha = 0f;
        fadeRoutine = null;
    }
}