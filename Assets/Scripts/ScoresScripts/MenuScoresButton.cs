using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuScoresButton : MonoBehaviour
{
    [Tooltip("Nombre exacto de la escena donde se consultan los récords")]
    public string scoresDataSceneName = "ScoresData";

    [Tooltip("Duración del fade out antes de cambiar de escena")]
    public float fadeOutDuration = 0.5f;

    [Tooltip("Imagen de respaldo si no hay un Fader activo en el menú")]
    public Image fallbackFadeImage;

    private bool isTransitioning = false;

    public void OpenScoresData()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        Time.timeScale = 1f;

        Fader fader = FindFirstObjectByType<Fader>();
        if (fader != null && fader.fadeImage != null)
        {
            fader.fadeTime = fadeOutDuration;
            fader.onFadeInEvent.RemoveAllListeners();
            fader.onFadeInEvent.AddListener(() => SceneManager.LoadScene(scoresDataSceneName));
            fader.FadeIn();
        }
        else if (fallbackFadeImage != null)
        {
            fallbackFadeImage.DOKill();
            fallbackFadeImage.raycastTarget = true;
            Color c = fallbackFadeImage.color;
            c.a = 0f;
            fallbackFadeImage.color = c;
            fallbackFadeImage.DOFade(1f, fadeOutDuration)
                .SetUpdate(true)
                .OnComplete(() => SceneManager.LoadScene(scoresDataSceneName));
        }
        else
        {
            SceneManager.LoadScene(scoresDataSceneName);
        }
    }
}