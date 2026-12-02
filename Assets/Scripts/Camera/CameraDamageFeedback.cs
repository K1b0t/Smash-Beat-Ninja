using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class CameraDamageFeedback : MonoBehaviour
{
    public static CameraDamageFeedback Instance { get; private set; }

    [Header("Temblor de Cámara (Daño)")]
    public float shakeDuration = 0.25f;
    public float shakeStrength = 0.35f;
    public int shakeVibrato = 20;

    [Header("Vista Nublada (Daño - UI Overlay)")]
    [Tooltip("Imagen semitransparente de niebla/viñeta que cubre la pantalla al perder vida.")]
    public Image hazeOverlayImage;
    [Tooltip("Alpha máximo cuando queda 1 sola vida (ej. 0.55 = 55%).")]
    [Range(0f, 1f)] public float maxHazeAlpha = 0.55f;
    public float hazeFadeDuration = 0.35f;

    [Header("Feedback Corte Bueno (Pulso Sutil + Micro-Temblor)")]
    [Tooltip("Imagen sutil en el Canvas que aparece brevemente al cortar bien un cubo.")]
    public Image goodCutOverlayImage;
    [Tooltip("Intensidad máxima sutil del pulso al cortar bien (ej. 0.15 = 15%).")]
    [Range(0f, 1f)] public float goodCutPeakAlpha = 0.15f;
    public float goodCutFadeInTime = 0.06f;
    public float goodCutFadeOutTime = 0.18f;

    [Tooltip("Duración del micro-temblor al cortar bien.")]
    public float goodCutShakeDuration = 0.09f;
    [Tooltip("Fuerza del micro-temblor al cortar bien (mantén un valor bajo para que sea sutil).")]
    public float goodCutShakeStrength = 0.08f;
    public int goodCutShakeVibrato = 12;

    private Vector3 initialLocalPos;
    private bool isShakingDamage = false;
    private Tween damageShakeTween;
    private Tween goodCutShakeTween;
    private Tween hazeTween;
    private Tween goodCutTween;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        initialLocalPos = transform.localPosition;
        ResetFeedback();
    }

    public void PlayGoodCutFeedback()
    {
        // 1. Micro-temblor sutil (solo si no está ocurriendo un temblor mayor de daño)
        if (!isShakingDamage && goodCutShakeStrength > 0f && goodCutShakeDuration > 0f)
        {
            goodCutShakeTween?.Kill();
            transform.localPosition = initialLocalPos;
            goodCutShakeTween = transform
                .DOShakePosition(goodCutShakeDuration, goodCutShakeStrength, goodCutShakeVibrato)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (!isShakingDamage)
                    {
                        transform.localPosition = initialLocalPos;
                    }
                });
        }

        // 2. Pulso sutil de la imagen del canvas
        if (goodCutOverlayImage == null) return;

        goodCutTween?.Kill();

        Color c = goodCutOverlayImage.color;
        c.a = 0f;
        goodCutOverlayImage.color = c;

        goodCutTween = goodCutOverlayImage
            .DOFade(goodCutPeakAlpha, goodCutFadeInTime)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (goodCutOverlayImage != null)
                {
                    goodCutTween = goodCutOverlayImage
                        .DOFade(0f, goodCutFadeOutTime)
                        .SetUpdate(true);
                }
            });
    }

    public void PlayDamageFeedback(int remainingLives, int maxLives)
    {
        isShakingDamage = true;
        goodCutShakeTween?.Kill();
        damageShakeTween?.Kill();
        transform.localPosition = initialLocalPos;

        damageShakeTween = transform
            .DOShakePosition(shakeDuration, shakeStrength, shakeVibrato)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                isShakingDamage = false;
                transform.localPosition = initialLocalPos;
            });

        if (hazeOverlayImage != null && maxLives > 0)
        {
            int lostLives = Mathf.Clamp(maxLives - remainingLives, 0, maxLives);
            float targetAlpha = lostLives == 0
                ? 0f
                : Mathf.Lerp(0f, maxHazeAlpha, (float)lostLives / (maxLives - 1));

            hazeTween?.Kill();
            hazeTween = hazeOverlayImage.DOFade(targetAlpha, hazeFadeDuration).SetUpdate(true);
        }
    }

    public void ResetFeedback()
    {
        isShakingDamage = false;
        damageShakeTween?.Kill();
        goodCutShakeTween?.Kill();
        hazeTween?.Kill();
        goodCutTween?.Kill();
        transform.localPosition = initialLocalPos;

        if (hazeOverlayImage != null)
        {
            Color c = hazeOverlayImage.color;
            c.a = 0f;
            hazeOverlayImage.color = c;
        }

        if (goodCutOverlayImage != null)
        {
            Color c = goodCutOverlayImage.color;
            c.a = 0f;
            goodCutOverlayImage.color = c;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}