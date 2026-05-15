using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyManager : Singleton<EnemyManager>
{
    public GameObject RandomEnemy => enemyList.Count == 0 ? null : enemyList[Random.Range(0, enemyList.Count)];
    public int WaveNumber => waveNumber;
    public float TimeBetweenWaves => timeBetweenWaves;
    [SerializeField] bool spawnEnemy = true;
    [SerializeField] GameObject[] enemyPrefabs;
    [SerializeField] GameObject bossPrefab;
    [SerializeField] int bossWaveNumber;
    [SerializeField] float timeBetweenSpawns = 1f;
    [SerializeField] float timeBetweenWaves = 1f;
    [SerializeField] int minEnemyAmount = 5;
    [SerializeField] int maxEnemyAmount = 10;
    [SerializeField] GameObject waveUI;
    [SerializeField] Canvas BossCanvas;
    int waveNumber = 1;
    int enemyAmount;

    List<GameObject> enemyList;

    WaitForSeconds waitForSeconds;
    WaitForSeconds waitTimeBetweenWaves;
    WaitUntil waitUntilNoEnemy;

    protected override void Awake()
    {
        base.Awake();
        enemyList = new List<GameObject>();
        waitForSeconds = new WaitForSeconds(timeBetweenSpawns);
        waitTimeBetweenWaves = new WaitForSeconds(timeBetweenWaves);
        waitUntilNoEnemy = new WaitUntil(() => enemyList.Count == 0);
    }

    IEnumerator Start()
    {
        while (spawnEnemy && GameManager.GameState != GameState.GameOver)
        {

            waveUI.SetActive(true);
            yield return waitTimeBetweenWaves;
            
            waveUI.SetActive(false);
            yield return StartCoroutine(RandomlySpawnCoroutine());
        }
    }

    IEnumerator RandomlySpawnCoroutine()
    {
        if (waveNumber % bossWaveNumber == 0)
        {
            BossCanvas.enabled = true;
            var boss = PoolManager.Release(bossPrefab);
            enemyList.Add(boss);
        }
        else
        {
            BossCanvas.enabled = false;
            enemyAmount = Mathf.Clamp(enemyAmount, minEnemyAmount + maxEnemyAmount / bossWaveNumber, maxEnemyAmount);
            for (int i = 0; i < enemyAmount; i++)
            {
                var enemy = PoolManager.Release(enemyPrefabs[Random.Range(0, enemyPrefabs.Length)]);
                enemyList.Add(enemy);
                yield return waitForSeconds;
            }
        }

        yield return waitUntilNoEnemy;

        waveNumber++;
   }

    public void RemoveFromList(GameObject enemy) => enemyList.Remove(enemy);
}