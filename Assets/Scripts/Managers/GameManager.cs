using System.Collections.Generic;
using DG.Tweening;
using Monou;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("UI Components")]
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI HScoreText;

    [Header("Score Info")]
    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }

    [Header("Lives System")]
    public int maxLives = 3;
    public int CurrentLives { get; private set; }
    public string defeatSceneName = "GameOver";

    [Header("Fade a Derrota")]
    public float defeatFadeDuration = 0.5f;
    public Image defeatFadeImage;

    public PlayerController Player;
    public CubeController cubePrefab;
    public CubeController cube1Prefab;
    public BombController bombPrefab;
    public int bombPoolSize = 10;

    [SerializeField] private float timeToAccelerateCubes = 10f;
    [SerializeField] private float timerToAccelerateCubes = 0;

    private List<CubeGenerator> cubeGenerators = new List<CubeGenerator>();
    private bool isFadingToDefeat = false;

    public static GameManager Instance => m_instance;
    private static GameManager m_instance;
    public int LastRunScore { get; private set; }

    private void Awake()
    {
        if (m_instance == null)
        {
            m_instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else if (m_instance != this)
        {
            if (m_instance.cubePrefab == null && cubePrefab != null)
                m_instance.cubePrefab = cubePrefab;
            if (m_instance.cube1Prefab == null && cube1Prefab != null)
                m_instance.cube1Prefab = cube1Prefab;
            if (m_instance.bombPrefab == null && bombPrefab != null)
                m_instance.bombPrefab = bombPrefab;

            Destroy(gameObject);
            return;
        }

        HighScore = PlayerPrefs.GetInt("HighScore", 0);
        SetupPool();
        timerToAccelerateCubes = 0;
    }

    private void Start()
    {
        ResetScore();
        ResetLives();
    }

    private void SetupPool()
    {
        if (cubePrefab != null)
            ObjectPooler.SetupPool(cubePrefab, 10, "Cube");

        if (cube1Prefab != null)
            ObjectPooler.SetupPool(cube1Prefab, 10, "Cube 1");

        if (bombPrefab != null)
            ObjectPooler.SetupPool(bombPrefab, bombPoolSize, "Cube 3");
    }

    public void AddScore(int points)
    {
        if (isFadingToDefeat) return;

        CurrentScore += points;
        GameScraper.Advance(CurrentScore);
        ReflectScore(CurrentScore);

        if (CurrentScore > HighScore)
        {
            HighScore = Mathf.FloorToInt(CurrentScore);
            PlayerPrefs.SetInt("HighScore", HighScore);
            ReflectHScore(HighScore);
        }
    }

    public void ResetScore()
    {
        CurrentScore = 0;
        ReflectScore(CurrentScore);
        ReflectHScore(HighScore);
    }

    public void ResetLives()
    {
        isFadingToDefeat = false;
        Time.timeScale = 1f;
        CurrentLives = maxLives;

        if (CameraDamageFeedback.Instance != null)
        {
            CameraDamageFeedback.Instance.ResetFeedback();
        }
    }

    public void LoseLife(string sceneOnDefeat = null)
    {
        if (CurrentLives <= 0 || isFadingToDefeat) return;

        CurrentLives--;

        if (CameraDamageFeedback.Instance != null)
        {
            CameraDamageFeedback.Instance.PlayDamageFeedback(CurrentLives, maxLives);
        }

        if (CurrentLives <= 0)
        {
            isFadingToDefeat = true;
            string targetScene = string.IsNullOrEmpty(sceneOnDefeat) ? defeatSceneName : sceneOnDefeat;

            Fader fader = FindFirstObjectByType<Fader>();
            if (fader != null && fader.fadeImage != null)
            {
                fader.fadeTime = defeatFadeDuration;
                fader.onFadeInEvent.RemoveAllListeners();
                fader.onFadeInEvent.AddListener(() => CargarEscenaDerrota(targetScene));
                fader.FadeIn();
            }
            else if (defeatFadeImage != null)
            {
                defeatFadeImage.DOKill();
                defeatFadeImage.raycastTarget = true;
                Color c = defeatFadeImage.color;
                c.a = 0f;
                defeatFadeImage.color = c;
                defeatFadeImage.DOFade(1f, defeatFadeDuration)
                    .SetUpdate(true)
                    .OnComplete(() => CargarEscenaDerrota(targetScene));
            }
            else
            {
                CargarEscenaDerrota(targetScene);
            }
        }
    }

    private void CargarEscenaDerrota(string targetScene)
    {
        Time.timeScale = 1f;
        GameScraper.Finish(CurrentScore);
        LastRunScore = CurrentScore;
        PlayerPrefs.SetInt("LastScore", LastRunScore);
        PlayerPrefs.Save();
        SceneManager.LoadScene(targetScene);
    }

    public void ReflectScore(float scoreToDisplay)
    {
        if (ScoreText != null)
            ScoreText.text = "Score: " + scoreToDisplay.ToString("0");
    }

    public void ReflectHScore(int hScoreToDisplay)
    {
        if (HScoreText != null)
            HScoreText.text = "High Score: " + hScoreToDisplay.ToString("0");
    }

    void Update()
    {
        if (isFadingToDefeat) return;
        CubeTimer();
    }

    private void CubeTimer()
    {
        if (PauseManager.Instance != null && PauseManager.Instance.isPaused)
            return;

        if (cubeGenerators == null || cubeGenerators.Count == 0)
            return;

        timerToAccelerateCubes += Time.deltaTime;

        if (timerToAccelerateCubes >= timeToAccelerateCubes)
        {
            for (int i = 0; i < cubeGenerators.Count; i++)
            {
                if (cubeGenerators[i] != null)
                {
                    cubeGenerators[i].DecreaseSpawnTime();
                }
            }

            timerToAccelerateCubes = 0;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isFadingToDefeat = false;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            Player = player;
        }

        cubeGenerators.Clear();
        CubeGenerator[] foundGenerators = FindObjectsByType<CubeGenerator>(FindObjectsSortMode.None);
        foreach (var gen in foundGenerators)
        {
            if (!cubeGenerators.Contains(gen))
            {
                cubeGenerators.Add(gen);
            }
        }

        timerToAccelerateCubes = 0;

        ResetScore();
        ResetLives();
        SetupPool();
    }
}
