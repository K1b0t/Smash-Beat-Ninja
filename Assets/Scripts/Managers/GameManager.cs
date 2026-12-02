using System.Collections.Generic;
using Monou;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("UI Components")]
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI HScoreText;

    [Header("Score Info")]
    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }

    public PlayerController Player;
    public CubeController cubePrefab;

    [SerializeField] private float timeToAccelerateCubes = 10f; 
    [SerializeField] private float timerToAccelerateCubes = 0;


    private List<CubeGenerator> cubeGenerators = new List<CubeGenerator>();

    public static GameManager Instance => m_instance;
    private static GameManager m_instance;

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
    }

    private void SetupPool()
    {
        ObjectPooler.SetupPool(cubePrefab, 10, "Cube");
    }

    public void AddScore(int points)
    {
        CurrentScore += points;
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
        SetupPool();
    }
}
