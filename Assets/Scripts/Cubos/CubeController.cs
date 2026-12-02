using DG.Tweening.Core.Easing;
using Monou;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CubeController : MonoBehaviour
{

    public enum CutDir
    {
        Horizontal,
        Vertical
    }

    [Header("Configuración Visual y Corte")]
    public CutDir Side = CutDir.Horizontal;
    public SpriteRenderer spriteFlecha; // SpriteRenderer hijo del cubo
    public Sprite spriteHorizontal;
    public Sprite spriteVertical;


    [Header("Movimiento")]
    public float velocidad = 15.0f;
    public float PlayerOffset = 0.5f;

    [SerializeField]
    private float distanceToPlayer, distanceToCamera;

    [Header("Tutorial y Derrota")]
    public float tutorialStopDistance = 4.0f;
    public float distanciaDerrota = 0.8f;
    public string escenaDerrota = "GameOver";

    [SerializeField]
    private bool isTutorialCube = false;
    private bool pauseTrigger = false;
    private bool yaProcesado = false;

    [Header("Puntaje")]
    public int Score = 1;

    private Transform playerTransform;
    private Transform cameraTransform;
    private Vector3 moveDirection;
    private float lifetime = 10.0f;

    public void Initialise(bool isTutorial = false, CutDir tipo = CutDir.Horizontal)
    {
        lifetime = 10.0f;
        isTutorialCube = isTutorial;
        Side = tipo;
        pauseTrigger = false;
        yaProcesado = false;

        if (spriteFlecha != null)
        {
            spriteFlecha.sprite = (Side == CutDir.Horizontal)
                ? spriteHorizontal
                : spriteVertical;
        }

        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
        else if (GameManager.Instance != null && GameManager.Instance.Player != null)
        {
            playerTransform = GameManager.Instance.Player.transform;
        }

        if (playerTransform != null)
        {
            Vector3 target = playerTransform.position + (Vector3.up * PlayerOffset);
            moveDirection = (target - transform.position).normalized;
            transform.LookAt(target);
        }
        else
        {
            moveDirection = -Vector3.forward;
        }
    }

    private void Update()
    {
        if (PauseManager.Instance != null && PauseManager.Instance.isPaused)
            return;

        transform.Translate(moveDirection * Mathf.Abs(velocidad) * Time.deltaTime, Space.World);

        if (isTutorialCube && !pauseTrigger && cameraTransform != null)
        {
            distanceToCamera = Vector3.Distance(transform.position, cameraTransform.position);

            if (distanceToCamera <= tutorialStopDistance)
            {
                pauseTrigger = true;

                if (PauseManager.Instance != null)
                {
                    PauseManager.Instance.TutorialPause();
                }
            }
        }

        if (playerTransform != null)
        {
            distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            if (distanceToPlayer <= distanciaDerrota)
            {
                ActivarDerrota();
            }
        }

        lifetime -= Time.deltaTime;
        if (lifetime < 0.0f)
        {
            ObjectPooler.EnqueueObject(this, "Cube");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.name == "Mouse_Track" || other.CompareTag("MouseTrack"))
        {
            MouseFollower follower = other.GetComponent<MouseFollower>();
            MouseFollower.SwipeDirection dir = (follower != null)
                ? follower.CurrentDirection
                : MouseFollower.SwipeDirection.None;

            ProcesarContactoMouse(dir);
        }
        else if (other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null)
        {
            ActivarDerrota();
        }
    }

    public void ProcesarContactoMouse(MouseFollower.SwipeDirection direction)
    {

        if (yaProcesado || direction == MouseFollower.SwipeDirection.None) return;

        bool NiceCut = false;

        if (Side == CutDir.Horizontal)
        {
            NiceCut = (direction == MouseFollower.SwipeDirection.Horizontal);
        }
        else if (Side == CutDir.Vertical)
        {
            NiceCut = (direction == MouseFollower.SwipeDirection.Up || direction == MouseFollower.SwipeDirection.Down);
        }

        if (NiceCut)
        {
            yaProcesado = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(Score);
            }

            // SoundManager.PlayRandomPitch("Slash");

            CortarCubo();
        }
        else
        {
            yaProcesado = true;
            ActivarDerrota();
        }
    }

    private void ActivarDerrota()
    {
        if (yaProcesado && !gameObject.activeSelf) return;
        yaProcesado = true;

        Time.timeScale = 1f;
        GameScraper.Finish(GameManager.Instance.CurrentScore); 
        SceneManager.LoadScene(escenaDerrota);
    }

    public void CortarCubo()
    {
        if (isTutorialCube)
        {
            isTutorialCube = false;
            if (PauseManager.Instance != null)
            {
                PauseManager.Instance.CompleteTutorial();
            }
        }

        ObjectPooler.EnqueueObject(this, "Cube");
    }
}
