using DG.Tweening;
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

    private SoundManager soundManager;

    [Header("Configuración Visual y Corte")]
    public CutDir Side = CutDir.Horizontal;
    public SpriteRenderer spriteFlecha; // SpriteRenderer hijo del cubo
    public Sprite spriteHorizontal;
    public Sprite spriteVertical;

    [Header("Tolerancia de Corte")]
    [Tooltip("Permite cortes hacia arriba y diagonales ascendentes en aliens verticales")]
    public bool allowUpwardDiagonalOnVertical = true;

    [Tooltip("Ventana en segundos para reutilizar la última dirección válida si el trazo pasa a None justo al impactar")]
    public float directionGraceWindow = 0.08f;

    [Header("Efecto al Salir / Morir (Volar Hacia Atrás + Fade)")]
    public float flyBackDuration = 0.22f;
    public float flyBackDistance = 4.0f;
    public float flyBackSpinSpeed = 540f;

    [Tooltip("Duración del desvanecimiento gradual al desaparecer")]
    public float fadeDuration = 0.22f;

    [Tooltip("Alpha inicial al empezar a desvanecerse (1 = opaco)")]
    [Range(0f, 1f)] public float fadeStartAlpha = 1f;

    [Tooltip("Alpha final al terminar de desvanecerse (0 = transparente para desaparecer)")]
    [Range(0f, 1f)] public float fadeEndAlpha = 0f;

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
    private bool isExiting = false;
    private string poolKey = "Cube";

    private MouseFollower.SwipeDirection lastValidDirection = MouseFollower.SwipeDirection.None;
    private float lastDirectionTime = -10f;

    [Header("Puntaje")]
    public int Score = 1;

    [Header("Zona de Corte")]
    [Tooltip("Distancia máxima respecto al jugador/cámara a partir de la cual se permite cortar el cubo")]
    public float cutThresholdDistance = 5.0f;//distancia mínima en la que se puede cortar el cubo
    private bool canCutCube = false; // bool que guarda si el cubo es cortable o no.

    [Header("Configuración de Bomba")]
    public bool isBomb = false;
    public GameObject NormalCube; // Arrastra aquí la malla/objeto visual del cubo normal
    public GameObject BombCube;      // Arrastra aquí la malla/objeto visual de la bomba (esfera negra/mecha)


    private Transform playerTransform;
    private Transform cameraTransform;
    private Vector3 moveDirection;
    private float lifetime = 10.0f;

    private Renderer[] cachedRenderers;
    private Tween moveTween;
    private Tween rotateTween;
    private Tween[] fadeTweens;

    private void Awake()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        soundManager = GetComponent<SoundManager>();

    }

    public void Initialise(bool isTutorial = false, CutDir tipo = CutDir.Horizontal, string key = "Cube", bool spawnAsBomb = false)
    {
        KillActiveTweens();

        lifetime = 10.0f;
        isTutorialCube = isTutorial;
        isBomb = spawnAsBomb; // <-- ESTA LÍNEA FALTABA
        Side = tipo;
        poolKey = string.IsNullOrEmpty(key) ? "Cube" : key;
        pauseTrigger = false;
        yaProcesado = false;
        isExiting = false;
        lastValidDirection = MouseFollower.SwipeDirection.None;
        lastDirectionTime = -10f;
        transform.localScale = Vector3.one;

        SetAllRenderersAlpha(1f);

        canCutCube = false;

        // Alternamos el aspecto visual entre Cubo normal y Bomba
        if (NormalCube != null) NormalCube.SetActive(!isBomb);
        if (BombCube != null) BombCube.SetActive(isBomb);

        if (spriteFlecha != null)
        {
            // Si es bomba ocultamos la flecha de dirección
            spriteFlecha.gameObject.SetActive(!isBomb);

            if (!isBomb)
            {
                spriteFlecha.sprite = (Side == CutDir.Horizontal)
                    ? spriteHorizontal
                    : spriteVertical;

                Color c = spriteFlecha.color;
                c.a = 0.35f;
                spriteFlecha.color = c;
            }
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
        if (spriteFlecha != null)
        {
            Color c = spriteFlecha.color;
            c.a = 0.35f;
            spriteFlecha.color = c;
        }
    }

    private void Update()
    {
        if (PauseManager.Instance != null && PauseManager.Instance.isPaused)
            return;

        if (isExiting)
            return;

        transform.Translate(moveDirection * Mathf.Abs(velocidad) * Time.deltaTime, Space.World);

        if (isTutorialCube && !pauseTrigger && cameraTransform != null)
        {
            distanceToCamera = Vector3.Distance(transform.position, cameraTransform.position);

            if (distanceToCamera <= tutorialStopDistance)
            {
                pauseTrigger = true;
                canCutCube = true;

                if (spriteFlecha != null)
                {
                    Color c = spriteFlecha.color;
                    c.a = 1f;
                    spriteFlecha.color = c;
                }

                if (PauseManager.Instance != null)
                {
                    PauseManager.Instance.TutorialPause();
                }
            }
        }

        if (playerTransform != null)
        {
            distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

            if (!isBomb && !canCutCube && distanceToPlayer <= cutThresholdDistance)
            {
                canCutCube = true;
                if (spriteFlecha != null)
                {
                    Color c = spriteFlecha.color;
                    c.a = 1f;
                    spriteFlecha.color = c;
                }
            }

            if (distanceToPlayer <= distanciaDerrota)
            {
                if (isBomb)
                {
                    // La bomba pasó sin que la cortaras: desaparece sin hacer daño
                    ObjectPooler.EnqueueObject(this, poolKey);
                }
                else
                {
                    RegistrarFallo(withExitAnimation: false);
                }
            }
        }

        lifetime -= Time.deltaTime;
        if (lifetime < 0.0f)
        {
            ObjectPooler.EnqueueObject(this, poolKey);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isExiting) return;

        if (other.gameObject.name == "Mouse_Track" || other.CompareTag("MouseTrack"))
        {
            if (isBomb)
            {
                ExplotarBomba();
                return;
            }

            MouseFollower follower = other.GetComponent<MouseFollower>();
            MouseFollower.SwipeDirection dir = (follower != null)
                ? follower.CurrentDirection
                : MouseFollower.SwipeDirection.None;

            ProcesarContactoMouse(dir);
        }
        else if (other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null)
        {
            if (isBomb)
            {
                ObjectPooler.EnqueueObject(this, poolKey);
            }
            else
            {
                RegistrarFallo(withExitAnimation: false);
            }
        }
    }

    private bool IsVerticalOrUpwardDiagonal(MouseFollower.SwipeDirection direction)
    {
        if (direction == MouseFollower.SwipeDirection.Up || direction == MouseFollower.SwipeDirection.Down)
        {
            return true;
        }

        if (allowUpwardDiagonalOnVertical)
        {
            string dirName = direction.ToString();
            if (dirName.Contains("Up") || dirName.Contains("Vertical"))
            {
                return true;
            }
        }

        return false;
    }

    public void ProcesarContactoMouse(MouseFollower.SwipeDirection direction)
    {
        // Si es bomba y el Raycast de MouseFollower la toca, explota inmediatamente
        if (isBomb)
        {
            ExplotarBomba();
            return;
        }

        if (!canCutCube || yaProcesado || isExiting) return;
        MouseFollower.SwipeDirection effectiveDirection = direction;

        if (direction != MouseFollower.SwipeDirection.None)
        {
            lastValidDirection = direction;
            lastDirectionTime = Time.unscaledTime;
        }
        else if ((Time.unscaledTime - lastDirectionTime) <= directionGraceWindow && lastValidDirection != MouseFollower.SwipeDirection.None)
        {
            effectiveDirection = lastValidDirection;
        }
        else
        {
            return;
        }

        bool NiceCut = false;

        if (Side == CutDir.Horizontal)
        {
            NiceCut = (effectiveDirection == MouseFollower.SwipeDirection.Horizontal);
        }
        else if (Side == CutDir.Vertical)
        {
            NiceCut = IsVerticalOrUpwardDiagonal(effectiveDirection);
        }

        if (NiceCut)
        {
            yaProcesado = true;


            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(Score);
            }

            if (CameraDamageFeedback.Instance != null)
            {
                CameraDamageFeedback.Instance.PlayGoodCutFeedback();
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayRandomPitch("Slash", 0.9f, 1.15f);
            }

            CortarCubo();
        }
        else
        {
            // Swing erróneo: resta vida pero también hace la animación de retroceso + fade out
            RegistrarFallo(withExitAnimation: true);
        }
    }

    private void ExplotarBomba()
    {
        if (yaProcesado || isExiting) return;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayRandomPitch("Explosion", 0.9f, 1.1f); // Opcional: agrega un sonido "Explosion" al SoundManager
        }

        RegistrarFallo(withExitAnimation: true);
    }

    private void RegistrarFallo(bool withExitAnimation = false)
    {
        if (yaProcesado || isExiting) return;
        yaProcesado = true;

        CompletarTutorialSiAplica();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoseLife(escenaDerrota);
        }
        else
        {
            Time.timeScale = 1f;
            GameScraper.Finish(0);
            SceneManager.LoadScene(escenaDerrota);
        }

        if (withExitAnimation)
        {
            IniciarAnimacionSalida();
        }
        else
        {
            ObjectPooler.EnqueueObject(this, poolKey);
        }
    }

    public void CortarCubo()
    {
        if (isExiting) return;
        yaProcesado = true;

        CompletarTutorialSiAplica();
        IniciarAnimacionSalida();
    }

    private void CompletarTutorialSiAplica()
    {
        if (isTutorialCube)
        {
            isTutorialCube = false;
            if (PauseManager.Instance != null)
            {
                PauseManager.Instance.CompleteTutorial();
            }
        }
    }

    private void IniciarAnimacionSalida()
    {
        if (isExiting) return;
        isExiting = true;

        KillActiveTweens();

        Vector3 backDir = moveDirection.sqrMagnitude > 0.001f
            ? -moveDirection.normalized
            : -transform.forward;

        Vector3 targetPos = transform.position + backDir * flyBackDistance;
        Vector3 spinEuler = new Vector3(
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f)
        ).normalized * (flyBackSpinSpeed * flyBackDuration);

        moveTween = transform.DOMove(targetPos, flyBackDuration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true);

        rotateTween = transform.DORotate(spinEuler, flyBackDuration, RotateMode.LocalAxisAdd)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true);

        StartFadeOut();

        float totalWaitTime = Mathf.Max(flyBackDuration, fadeDuration);
        DOVirtual.DelayedCall(totalWaitTime, () =>
        {
            isExiting = false;
            SetAllRenderersAlpha(1f);
            ObjectPooler.EnqueueObject(this, poolKey);
        }).SetUpdate(true);
    }

    private void StartFadeOut()
    {
        if (cachedRenderers == null || cachedRenderers.Length == 0) return;

        fadeTweens = new Tween[cachedRenderers.Length];

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer rend = cachedRenderers[i];
            if (rend == null) continue;

            if (rend is SpriteRenderer sr)
            {
                Color c = sr.color;
                c.a = fadeStartAlpha;
                sr.color = c;
                fadeTweens[i] = sr.DOFade(fadeEndAlpha, fadeDuration).SetUpdate(true);
            }
            else if (rend.material != null && rend.material.HasProperty("_Color"))
            {
                Color c = rend.material.color;
                c.a = fadeStartAlpha;
                rend.material.color = c;
                fadeTweens[i] = rend.material.DOFade(fadeEndAlpha, fadeDuration).SetUpdate(true);
            }
            else if (rend.material != null && rend.material.HasProperty("_BaseColor"))
            {
                Color c = rend.material.GetColor("_BaseColor");
                c.a = fadeStartAlpha;
                rend.material.SetColor("_BaseColor", c);
                fadeTweens[i] = rend.material.DOFade(fadeEndAlpha, fadeDuration).SetUpdate(true);
            }
        }
    }

    private void SetAllRenderersAlpha(float alpha)
    {
        if (cachedRenderers == null) return;

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer rend = cachedRenderers[i];
            if (rend == null) continue;

            if (rend is SpriteRenderer sr)
            {
                Color c = sr.color;
                c.a = alpha;
                sr.color = c;
            }
            else if (rend.material != null && rend.material.HasProperty("_Color"))
            {
                Color c = rend.material.color;
                c.a = alpha;
                rend.material.color = c;
            }
            else if (rend.material != null && rend.material.HasProperty("_BaseColor"))
            {
                Color c = rend.material.GetColor("_BaseColor");
                c.a = alpha;
                rend.material.SetColor("_BaseColor", c);
            }
        }
    }

    private void KillActiveTweens()
    {
        moveTween?.Kill();
        rotateTween?.Kill();

        if (fadeTweens != null)
        {
            for (int i = 0; i < fadeTweens.Length; i++)
            {
                fadeTweens[i]?.Kill();
            }
        }
    }

    private void OnDisable()
    {
        KillActiveTweens();
    }
}
