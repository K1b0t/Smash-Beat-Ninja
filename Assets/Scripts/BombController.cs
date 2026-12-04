using DG.Tweening;
using Monou;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BombController : MonoBehaviour
{
    [Header("Pool")]
    public string poolKey = "Cube 3";

    [Header("Movimiento en Z")]
    public float velocidad = 15.0f;
    [Tooltip("True = avanza hacia -Z (hacia el jugador/cámara). False = avanza hacia +Z.")]
    public bool moveAlongNegativeZ = true;

    [Header("Tiempo de Vida")]
    [Tooltip("Segundos antes de volver al ObjectPooler si nadie la activa")]
    public float lifetime = 20.0f;

    [Header("Activación / Derrota")]
    public string escenaDerrota = "GameOver";
    [Tooltip("Efecto visual al explotar/activarse")]
    public float flyBackDuration = 0.22f;
    public float flyBackDistance = 4.0f;
    public float flyBackSpinSpeed = 540f;
    public float fadeDuration = 0.22f;

    private float remainingLifetime;
    private bool yaProcesado = false;
    private bool isExiting = false;

    private Renderer[] cachedRenderers;
    private Tween moveTween;
    private Tween rotateTween;
    private Tween[] fadeTweens;

    private void Awake()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
    }

    public void Initialise(string key = null)
    {
        KillActiveTweens();

        if (!string.IsNullOrEmpty(key))
        {
            poolKey = key;
        }

        remainingLifetime = lifetime;
        yaProcesado = false;
        isExiting = false;
        transform.localScale = Vector3.one;

        SetAllRenderersAlpha(1f);
    }

    private void Update()
    {
        if (PauseManager.Instance != null && PauseManager.Instance.isPaused)
            return;

        if (isExiting)
            return;

        float zDir = moveAlongNegativeZ ? -1f : 1f;
        Vector3 zStep = new Vector3(0f, 0f, zDir * Mathf.Abs(velocidad) * Time.deltaTime);
        transform.position += zStep;

        remainingLifetime -= Time.deltaTime;
        if (remainingLifetime <= 0f)
        {
            ReturnToPool();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isExiting || yaProcesado) return;

        if (other.gameObject.name == "Mouse_Track" || other.CompareTag("MouseTrack"))
        {
            ActivarBomba();
        }
        else if (other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null)
        {
            // No hace daño al jugador: simplemente vuelve al pool
            ReturnToPool();
        }
    }

    public void ProcesarContactoMouse(MouseFollower.SwipeDirection direction)
    {
        if (isExiting || yaProcesado) return;
        ActivarBomba();
    }

    public void ActivarBomba()
    {
        if (yaProcesado || isExiting) return;
        yaProcesado = true;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayRandomPitch("Explosion", 0.9f, 1.1f);
        }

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

        IniciarAnimacionSalida();
    }

    private void IniciarAnimacionSalida()
    {
        if (isExiting) return;
        isExiting = true;

        KillActiveTweens();

        float zDir = moveAlongNegativeZ ? -1f : 1f;
        Vector3 backDir = new Vector3(0f, 0f, -zDir);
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
            ReturnToPool();
        }).SetUpdate(true);
    }

    private void StartFadeOut()
    {
        if (cachedRenderers == null || cachedRenderers.Length == 0) return;

        fadeTweens = new Tween[cachedRenderers.Length];

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer rend = cachedRenderers[i];
            if (rend == null || rend is SpriteRenderer) continue;

            if (rend.material != null && rend.material.HasProperty("_Color"))
            {
                Color c = rend.material.color;
                c.a = 1f;
                rend.material.color = c;
                fadeTweens[i] = rend.material.DOFade(0f, fadeDuration).SetUpdate(true);
            }
            else if (rend.material != null && rend.material.HasProperty("_BaseColor"))
            {
                Color c = rend.material.GetColor("_BaseColor");
                c.a = 1f;
                rend.material.SetColor("_BaseColor", c);
                fadeTweens[i] = rend.material.DOFade(0f, fadeDuration).SetUpdate(true);
            }
        }
    }

    private void SetAllRenderersAlpha(float alpha)
    {
        if (cachedRenderers == null) return;

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer rend = cachedRenderers[i];
            if (rend == null || rend is SpriteRenderer) continue;

            if (rend.material != null && rend.material.HasProperty("_Color"))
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

    private void ReturnToPool()
    {
        KillActiveTweens();
        isExiting = false;
        yaProcesado = false;
        SetAllRenderersAlpha(1f);
        ObjectPooler.EnqueueObject(this, poolKey);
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