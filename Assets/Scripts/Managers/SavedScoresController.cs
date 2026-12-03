using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SavedScoresController : MonoBehaviour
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
    public TextMeshProUGUI currentScoreText;
    public TMP_InputField aliasInputField;
    public TextMeshProUGUI validationMessageText;
    public TextMeshProUGUI leaderboardText;
    public Button saveAndContinueButton;

    [Header("Scroll (Opcional)")]
    public ScrollRect leaderboardScrollRect;
    public Slider optionalSlider;

    [Header("Reglas de Alias y Escenas")]
    [Min(1)] public int minAliasLength = 3;
    [Min(1)] public int maxAliasLength = 4;
    [Min(1)] public int maxStoredEntries = 10;
    public string mainMenuSceneName = "MainMenu";

    [Header("Fade Out al Continuar")]
    public float fadeOutDuration = 0.5f;
    public Image fallbackFadeImage;

    private int scoreToSave = 0;
    private bool isSavingAndFading = false;
    private bool isSyncingSlider = false;
    private List<ScoreEntry> entries = new List<ScoreEntry>();

    private void Start()
    {
        Time.timeScale = 1f;

        if (GameManager.Instance != null && GameManager.Instance.LastRunScore > 0)
        {
            scoreToSave = GameManager.Instance.LastRunScore;
        }
        else
        {
            scoreToSave = PlayerPrefs.GetInt("LastScore", 0);
        }

        if (currentScoreText != null)
        {
            currentScoreText.text = "Score: " + scoreToSave;
        }

        if (aliasInputField != null)
        {
            aliasInputField.characterLimit = maxAliasLength;
            aliasInputField.onValueChanged.AddListener(OnAliasChanged);
        }

        if (validationMessageText != null)
        {
            validationMessageText.text = $"Choose Alias from {minAliasLength} to {maxAliasLength} characters.";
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

    private void OnAliasChanged(string newText)
    {
        if (aliasInputField == null) return;

        string upper = newText.ToUpper();
        if (aliasInputField.text != upper)
        {
            aliasInputField.SetTextWithoutNotify(upper);
        }

        if (validationMessageText != null)
        {
            int len = upper.Trim().Length;
            if (len < minAliasLength)
            {
                validationMessageText.text = $"Min {minAliasLength}, max {maxAliasLength} Letters.";
            }
            else
            {
                validationMessageText.text = "All g0od";
            }
        }
    }

    public void OnSaveAndContinueClicked()
    {
        if (isSavingAndFading) return;

        string rawAlias = aliasInputField != null ? aliasInputField.text.Trim().ToUpper() : "";

        if (rawAlias.Length < minAliasLength || rawAlias.Length > maxAliasLength)
        {
            if (validationMessageText != null)
            {
                validationMessageText.text = $"At least {minAliasLength} & {maxAliasLength} characters.";
            }
            return;
        }

        isSavingAndFading = true;
        if (saveAndContinueButton != null)
        {
            saveAndContinueButton.interactable = false;
        }

        entries.Add(new ScoreEntry
        {
            alias = rawAlias,
            score = scoreToSave
        });

        SortAndTrimEntries();
        SaveScoresToPrefs();
        RefreshLeaderboardUI();

        FadeOutAndLoadMenu();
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

        SortAndTrimEntries();
    }

    private void SortAndTrimEntries()
    {
        // Ordenar del puntaje más alto al más bajo
        entries.Sort((a, b) => b.score.CompareTo(a.score));

        if (entries.Count > maxStoredEntries)
        {
            entries.RemoveRange(maxStoredEntries, entries.Count - maxStoredEntries);
        }
    }

    private void SaveScoresToPrefs()
    {
        ScoreEntryListWrapper wrapper = new ScoreEntryListWrapper { entries = entries };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(SavedScoresKey, json);
        PlayerPrefs.Save();
    }

    private void RefreshLeaderboardUI()
    {
        if (leaderboardText == null) return;

        if (entries.Count == 0)
        {
            leaderboardText.text = "No datta saved.";
            return;
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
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

    private void FadeOutAndLoadMenu()
    {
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