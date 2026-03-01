using System.Collections;
using UnityEngine;

public class SpawmEntity : MonoBehaviour
{
    [SerializeField] private float minimunmSpawmTime = 1f;
    [SerializeField] private float maximumSpawmTime = 3f;
    [SerializeField] private Vector2 spawnAreaSize = new Vector2(5f, 5f);
    [SerializeField] private GameObject spawnEffectPrefab;

    public static SpawmEntity instance;
    private float spawmTime;

    // Không cần biến poolManager riêng vì đã dùng Singleton PoolManager.Instance rồi
    // private PoolManager poolManager; 

    [SerializeField] private System.Collections.Generic.List<EnemyWaveData> enemies;
    [SerializeField] private int enemiesPerSpawn = 3;

    void Awake()
    {
        // poolManager = PoolManager.Instance; // Bỏ dòng này
        SetTimeUntilSpawm();

        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject); // giữ lại khi load scene
        }
        else
        {
            Destroy(gameObject); // tránh duplicate
        }
    }

    void Update()
    {
        // Kiểm tra Game Pause hoặc Game Over ở đây nếu cần
        StartSpawm();
    }

    public void StartSpawm()
    {
        spawmTime -= Time.deltaTime;
        if (spawmTime <= 0)
        {
            for (int i = 0; i < enemiesPerSpawn; i++)
            {
                Vector2 spawnPos = GetRandomSpawnPos();
                GameObject enemyPrefab = GetRandomEnemyPrefab();
                if (enemyPrefab != null)
                {
                    StartCoroutine(SpawnWithEffect(spawnPos, enemyPrefab));
                }
            }
            SetTimeUntilSpawm();
        }
    }

    private void SetTimeUntilSpawm()
    {
        spawmTime = Random.Range(minimunmSpawmTime, maximumSpawmTime);
    }

    private Vector2 GetRandomSpawnPos()
    {
        Vector2 randomPos = new Vector2(
            Random.Range(-spawnAreaSize.x / 2, spawnAreaSize.x / 2),
            Random.Range(-spawnAreaSize.y / 2, spawnAreaSize.y / 2)
        );

        return (Vector2)transform.position + randomPos;
    }

    private GameObject GetRandomEnemyPrefab()
    {
        if (ManegerWave.instance == null) return null;

        int currentWave = ManegerWave.instance.currentWave;
        int totalWeight = 0;

        foreach (var enemyData in enemies)
        {
            totalWeight += enemyData.GetCurrentWeight(currentWave);
        }

        if (totalWeight == 0) return null;

        int randomValue = Random.Range(0, totalWeight);
        int currentWeightSum = 0;

        foreach (var enemyData in enemies)
        {
            int weight = enemyData.GetCurrentWeight(currentWave);
            if (weight > 0)
            {
                currentWeightSum += weight;
                if (randomValue < currentWeightSum)
                {
                    return enemyData.enemyPrefab;
                }
            }
        }
        return null;
    }

    private IEnumerator SpawnWithEffect(Vector2 position, GameObject enemyPrefab)
    {
        GameObject SpawnEffect = null;

        // Bước 1: Tạo hiệu ứng (nếu có prefab)
        if (spawnEffectPrefab != null && PoolManager.Instance != null)
        {
            SpawnEffect = PoolManager.Instance.Get(spawnEffectPrefab);
            SpawnEffect.transform.position = position;
            SpawnEffect.transform.rotation = Quaternion.identity;
        }

        // Bước 2: Chờ 2 giây
        yield return new WaitForSeconds(2f);

        // Bước 3: Xóa hiệu ứng (QUAN TRỌNG: Kiểm tra null)
        // Nếu SpawnEffect != null và PoolManager còn tồn tại thì mới Despawn
        if (SpawnEffect != null && PoolManager.Instance != null)
        {
            PoolManager.Instance.Despawn(SpawnEffect);
        }

        // Bước 4: Sinh quái
        if (PoolManager.Instance != null)
        {
            GameObject enemy = PoolManager.Instance.Get(enemyPrefab);
            if (enemy != null) // Kiểm tra thêm cho chắc
            {
                // Reset lại trạng thái enemy nếu cần (máu, state...)
                GameManager.addEnemy(enemy);
                enemy.transform.position = position;
                enemy.transform.rotation = Quaternion.identity;
            }
        }
        else
        {
            // Trường hợp PoolManager bị destroy (ví dụ chuyển scene)
            Debug.LogWarning("PoolManager is NULL! Cannot spawn enemy.");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, spawnAreaSize);
    }

    public void StopSpawm()
    {
        this.enabled = false;
    }
}