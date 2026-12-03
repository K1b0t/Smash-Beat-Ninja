using TMPro;
using UnityEngine;

public class LoseScreenScoreUI : MonoBehaviour
{
    [Header("UI de Puntaje")]
    [Tooltip("Texto TMP donde se mostrará el Score obtenido en esta partida")]
    public TextMeshProUGUI finalScoreText;

    [Tooltip("Prefijo antes del número")]
    public string prefix = "Score: ";

    private void Start()
    {
        int scoreToShow = 0;

        if (GameManager.Instance != null && GameManager.Instance.LastRunScore > 0)
        {
            scoreToShow = GameManager.Instance.LastRunScore;
        }
        else
        {
            scoreToShow = PlayerPrefs.GetInt("LastScore", 0);
        }

        if (finalScoreText != null)
        {
            finalScoreText.text = prefix + scoreToShow;
        }
    }
}