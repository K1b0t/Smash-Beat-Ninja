using UnityEngine;
using UnityEngine.SceneManagement;

public class LoseSaveButton : MonoBehaviour
{
    [Tooltip("Nombre exacto de la escena donde se guarda y muestra el puntaje")]
    public string savedScoresSceneName = "SavedScores";

    public void GoToSaveScoreScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(savedScoresSceneName);
    }
}