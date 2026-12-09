using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance;

    [Header("Tutorial")]
    public GameObject tutorialText;

    [Header("Menú de Pausa")]
    public GameObject pauseMenu;
    public KeyCode pauseKey = KeyCode.Escape;
    public string mainMenuSceneName = "MainMenu"; 

    public bool isPaused { get; private set; }
    public bool isMenuPaused { get; private set; } 
    public bool firstCube { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        if (tutorialText != null)
        {
            tutorialText.SetActive(false);
        }
    }

    private void Update()
    {
        
        if (firstCube) return;

        if (Input.GetKeyDown(pauseKey))
        {
            if (isMenuPaused)
            {
                UnpauseGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        isMenuPaused = true;
        Time.timeScale = 0f;

        if (pauseMenu != null)
        {
            pauseMenu.SetActive(true);
        }

    }

    public void UnpauseGame()
    {
        isPaused = false;
        isMenuPaused = false;
        firstCube = false;
        Time.timeScale = 1f;

        if (pauseMenu != null)
        {
            pauseMenu.SetActive(false);
        }

    }

    public void ReturnToMainMenu()
    {

        isPaused = false;
        isMenuPaused = false;
        firstCube = false;
        Time.timeScale = 1f;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void TutorialPause()
    {
        isPaused = true;
        isMenuPaused = false;
        firstCube = true;
        Time.timeScale = 1f;

        if (tutorialText != null)
        {
            tutorialText.SetActive(true);
        }

        Debug.Log("Corta el cubooooo");
    }

    public void CompleteTutorial()
    {
        if (firstCube)
        {
            UnpauseGame();
            Debug.Log("Empieza el genocido");
        }

        if (tutorialText != null)
        {
            tutorialText.SetActive(false);
        }
    }
}
