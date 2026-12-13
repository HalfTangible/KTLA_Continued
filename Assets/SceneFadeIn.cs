using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SceneFadeIn : MonoBehaviour
{
    public Image fadeOverlay;   // Black full-screen image in SampleScene
    public float fadeDuration = 1f;

    private void Start()
    {
        if (fadeOverlay != null)
        {
            StartCoroutine(FadeIn());
        }
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        Color color = fadeOverlay.color;
        color.a = 1f;
        fadeOverlay.color = color;

        // Unscaled so a reload cannot leave the overlay stuck if timeScale is 0.
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            color.a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            fadeOverlay.color = color;
            yield return null;
        }

        color.a = 0f;
        fadeOverlay.color = color;
        fadeOverlay.raycastTarget = false;
    }
}