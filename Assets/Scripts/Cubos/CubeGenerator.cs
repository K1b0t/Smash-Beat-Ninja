using UnityEngine;

public class CubeGenerator : MonoBehaviour
{
    public CubeController cube;
    public float spawnTimer = 1.0f;

    [SerializeField, Range(0, 1)]
    private float spawnTimerDecreasePercent = 0.25f;

    [SerializeField, Range(0, 1)]
    private float minSpawnTimer = 0.2f;

    private float decreaseFactor;
    private float timer = 0.0f;
    private bool firstCubeSpawned = false;

    [SerializeField]
    private float radius = 50;

    [Header("Configuración de Bombas")]
    public float puntosParaBombas = 100f;
    [Range(0f, 1f)]
    public float probabilidadBomba = 0.25f;

    void Start()
    {
        decreaseFactor = spawnTimer * spawnTimerDecreasePercent;
    }

    void Update()
    {
        if (PauseManager.Instance != null && PauseManager.Instance.isPaused)
            return;

        timer += Time.deltaTime;

        if (timer >= spawnTimer)
        {
            SpawnCube();
            timer = 0.0f;
        }
    }

    public void DecreaseSpawnTime()
    {
        spawnTimer -= decreaseFactor;
        spawnTimer = Mathf.Clamp(spawnTimer, minSpawnTimer, float.MaxValue);
    }

    void SpawnCube()
    {
        bool isTutorial = !firstCubeSpawned;
        firstCubeSpawned = true;
        bool esBomba = false;

        CubeController.CutDir tipoElegido = isTutorial
            ? CubeController.CutDir.Horizontal
            : (Random.value > 0.5f ? CubeController.CutDir.Horizontal : CubeController.CutDir.Vertical);

        string poolKey = (tipoElegido == CubeController.CutDir.Vertical) ? "Cube 1" : "Cube";

        CubeController instance = ObjectPooler.DequeueObject<CubeController>(poolKey);
        if (instance == null) return;

        Vector3 randomPos = (Random.insideUnitSphere * radius) + transform.position;
        Vector3 spawnPos = new Vector3(randomPos.x, randomPos.y, transform.position.z);

        instance.transform.position = spawnPos;
        instance.transform.rotation = transform.rotation;


        // Comprobamos si ya tienes 100 o más puntos para poder generar bombas
        if (!isTutorial && GameManager.Instance != null && GameManager.Instance.CurrentScore >= puntosParaBombas)
        {
            esBomba = (Random.value <= probabilidadBomba);
        }

        instance.Initialise(isTutorial, tipoElegido, poolKey, esBomba);
        instance.gameObject.SetActive(true);

    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
