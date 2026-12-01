using System.Collections;
using UnityEngine;

/// <summary>
/// Smoothly fades a fullscreen black overlay from opaque to transparent when a gameplay scene loads.
/// </summary>
public class GameplayFadeIn : MonoBehaviour
{
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeDuration = 0.85f;

    private IEnumerator Start()
    {
        GameAudioSettings.EnsureLoaded();

        if (fadeGroup == null) yield break;

        fadeGroup.gameObject.SetActive(true);
        fadeGroup.alpha = 1f;
        fadeGroup.blocksRaycasts = false;

        float elapsed = 0f;
        float dur = Mathf.Max(0.05f, fadeDuration);
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeGroup.alpha = 1f - Mathf.Clamp01(elapsed / dur);
            yield return null;
        }

        fadeGroup.alpha = 0f;
        fadeGroup.gameObject.SetActive(false);
    }
}
