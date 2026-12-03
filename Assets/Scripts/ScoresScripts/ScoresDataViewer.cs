using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ScoresDataViewer : MonoBehaviour
{
    [Serializable]
    public class ScoreEntry
    {
        public string alias;
        public int score;
    }

    [Serializable]
    private class ScoreEntryListWrapper
    {
        public List<ScoreEntry> entries = new List<ScoreEntry>();
    }

    private const string SavedScoresKey = "SavedScoresList_v1";

    [Header("Referencias UI")]
    public TextMeshProUGUI leaderboardText;
    public Button backButton;

    [Header("Scroll (Opcional)")]
    public ScrollRect leaderboardScrollRect;
    public Slider optionalSlider;

    [Header("Escena y Fade")]
    public string mainMenuSceneName = "MainMenu";
    public float fadeOutDuration = 0.5f;
    public Image fallbackFadeImage;

    private bool isTransitioning = false;
    private bool isSyncingSlider = false;
    private List<ScoreEntry> entries = new List<ScoreEntry>();

    private void Start()
    {
        Time.timeScale = 1f;

        if (backButton != null)
        {
            backButton.onClick.AddListener(BackToMainMenu);
        }

        SetupScrollListeners();
        LoadAndSortScores();
        RefreshLeaderboardUI();
    }

    private void SetupScrollListeners()
    {
        if (leaderboardScrollRect != null && optionalSlider != null)
        {
            leaderboardScrollRect.onValueChanged.AddListener(OnScrollRectChanged);
            optionalSlider.onValueChanged.AddListener(OnSliderChanged);
        }
    }

    private void OnScrollRectChanged(Vector2 normalizedPos)
    {
        if (optionalSlider == null || isSyncingSlider) return;

        isSyncingSlider = true;
        optionalSlider.value = normalizedPos.y;
        isSyncingSlider = false;
    }

    private void OnSliderChanged(float value)
    {
        if (leaderboardScrollRect == null || isSyncingSlider) return;

        isSyncingSlider = true;
        leaderboardScrollRect.verticalNormalizedPosition = Mathf.Clamp01(value);
        isSyncingSlider = false;
    }

    private void LoadAndSortScores()
    {
        entries.Clear();
        string json = PlayerPrefs.GetString(SavedScoresKey, "");

        if (!string.IsNullOrEmpty(json))
        {
            ScoreEntryListWrapper wrapper = JsonUtility.FromJson<ScoreEntryListWrapper>(json);
            if (wrapper != null && wrapper.entries != null)
            {
                entries = wrapper.entries;
            }
        }

        entries.Sort((a, b) => b.score.CompareTo(a.score));
    }

    private void RefreshLeaderboardUI()
    {
        if (leaderboardText == null) return;

        if (entries.Count == 0)
        {
            leaderboardText.text = "No datta saved.";
            return;
        }

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < entries.Count; i++)
        {
            sb.AppendLine($"{i + 1}. {entries[i].alias}  -  {entries[i].score}");
        }

        leaderboardText.text = sb.ToString();

        if (leaderboardScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            leaderboardScrollRect.verticalNormalizedPosition = 1f;
        }

        if (optionalSlider != null)
        {
            isSyncingSlider = true;
            optionalSlider.value = 1f;
            isSyncingSlider = false;
        }
    }

    public void BackToMainMenu()
    {
        if (isTransitioning) return;
        isTransitioning = true;

        if (backButton != null)
        {
            backButton.interactable = false;
        }

        Fader fader = FindFirstObjectByType<Fader>();
        if (fader != null && fader.fadeImage != null)
        {
            fader.fadeTime = fadeOutDuration;
            fader.onFadeInEvent.RemoveAllListeners();
            fader.onFadeInEvent.AddListener(() => SceneManager.LoadScene(mainMenuSceneName));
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
                .OnComplete(() => SceneManager.LoadScene(mainMenuSceneName));
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}