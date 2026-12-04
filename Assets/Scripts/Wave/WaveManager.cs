using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public enum WaveState
{
    Idle,
    Spawning,
    Waiting,
    Interval,
    Completed
}

public class WaveManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TankView tankView;
    [SerializeField] private WaveScriptableObject waveSO;
    [SerializeField] private SpawnPointsScriptableObject spawnPointsSO;
    [SerializeField] private Vector3 defaultSpawnPosition;

    private bool waveProcessed = false;
    private bool playerDefeated = false;
    private bool hasSpawnedEnemies = false; 
    private bool allEnemiesDefeated = false;
    private bool waveTimerExpiredNaturally = false;
    
    private CancellationTokenSource runCts;
    private CancellationTokenSource currentWaveCts;

    private PlayerTankInput playerTankInput;

    private List<WaveData> waveDatas;
    private List<EnemyAI> enemies;

    private WaveState currentState;

    public WaveState CurrentState => currentState;

    void Start()
    {
        waveProcessed = false;
        playerDefeated = false;
        allEnemiesDefeated = false;
        hasSpawnedEnemies = false;

        currentState = WaveState.Idle ;
        enemies = new List<EnemyAI>();
    }

    private void Update()
    {
        if (!playerTankInput)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                playerTankInput = player.GetComponent<PlayerTankInput>();
        }
        else if (playerTankInput != null && playerTankInput.IsDead() && !playerDefeated)
        {
            playerDefeated = true;
            runCts?.Cancel();
        }

        switch (currentState)
        {
            case WaveState.Idle:
                break;
            case WaveState.Spawning:
                 //OnDisplayUI.UpdateWaveText(currentState); Update Text
                 //OnDisplayUI.UpdateCounterTime()  Update timer
                break;
            case WaveState.Waiting:
                if (hasSpawnedEnemies && !allEnemiesDefeated && CheckAllEnemyDead())
                {
                    allEnemiesDefeated = true;
                    enemies.Clear();
                    currentWaveCts?.Cancel();
                    //OnDisplayUI.UpdateWaveText(currentState, waveSO.waveTimer); Update Text
                }
                break;
            case WaveState.Interval:
                //OnDisplayUI.UpdateWaveText(currentState); Update Text
                //OnDisplayUI.UpdateIntervalCounter() Update timerInterval
                break;
            case WaveState.Completed:
                //OnDisplayUI.DisplayGameWon(); 
                break;
        }
    }

    public async Task LoadWaveDataForMapAsync(int mapId)
    {
        if (waveProcessed) return;

        if (waveSO == null)
        {
            Debug.LogError("Wave ScriptableObject is missing.");
            return;
        }

        if (waveSO.MapWaveDatas == null || waveSO.MapWaveDatas.Count == 0)
        {
            Debug.LogError("Map wave data is empty.");
            return;
        }

        var mapData = waveSO.MapWaveDatas.Find(t => t.MapID == mapId);
        
        if (mapData == null)
        {
            Debug.LogError($"No wave data for map {mapId}");
            return;
        }

        if (mapData.WaveDatas == null || mapData.WaveDatas.Count == 0)
        {
            Debug.LogError($"No waves configured for map {mapId}.");
            return;
        }

        waveProcessed = true;
        playerDefeated = false;
        waveDatas = mapData.WaveDatas;

        runCts = new CancellationTokenSource();

        try
        {
            await StartEnemyWaves(runCts.Token);
        }
        catch (OperationCanceledException) 
        {
            if(playerDefeated)
            {
                //OnDisplayUI.DisplayGameLose();
                currentState = WaveState.Idle;
            }
            Debug.Log("Wave operation cancelled.");
        }
        finally
        {
            runCts?.Dispose();
            runCts = null;

            currentWaveCts = null;
            waveProcessed = false;
        }
    }

    private async Task StartEnemyWaves(CancellationToken token)
    {
        for (int index = 0; index < waveDatas.Count; index++)
        {
            token.ThrowIfCancellationRequested();

            waveTimerExpiredNaturally = false;

            using CancellationTokenSource waveCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            currentWaveCts = waveCts;

            try
            {
                float waveStart = Time.realtimeSinceStartup;

                currentState = WaveState.Spawning;

                hasSpawnedEnemies = await SpawnWave(waveDatas[index], waveCts.Token);

                if (!hasSpawnedEnemies)
                {
                    Debug.LogError($"Failed to spawn wave {index + 1}");

                    allEnemiesDefeated = false;
                    currentState = WaveState.Idle;
                    return;
                }

                currentState = WaveState.Waiting;

                float elapse = Time.realtimeSinceStartup - waveStart;
                float remainingTime = Mathf.Max(0.0f, waveSO.waveTimer - elapse);

                try
                {
                    await Task.Delay(Mathf.RoundToInt(remainingTime * 1000), waveCts.Token);
                    waveTimerExpiredNaturally = true;
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    Debug.Log("All enemies defeated. Moving to the next wave.");
                    currentState = WaveState.Interval;
                }
            }
            finally
            {
                currentWaveCts = null;

                if(waveTimerExpiredNaturally && !token.IsCancellationRequested)
                {
                    CleanUpRemainingEnemies();
                }
            }

            if (index < waveDatas.Count - 1)
            {
                currentState = WaveState.Interval;
                await Task.Delay(Mathf.RoundToInt(waveSO.waveInterval * 1000), token);
            }
        }
        currentState = WaveState.Completed;
    }
    
   
    private async Task<bool> SpawnWave(WaveData wave, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        allEnemiesDefeated = false;
        hasSpawnedEnemies = false;

        enemies.Clear();

        if (tankView == null)
        {
            Debug.LogError("TankView reference is missing.");
            return false;
        }

        if(spawnPointsSO == null || spawnPointsSO.spawnPoints == null || spawnPointsSO.spawnPoints.Count == 0)
        {
            Debug.LogError("No Spawn Points Configured.");
            return false;
        }

        if(wave.TankTypes == null || wave.TankTypes.Count == 0)
        {
            Debug.LogError("No tanks configured for this wave.");
            return false;
        }

        int count = spawnPointsSO.spawnPoints.Count;
        int prevIndex = -1;
        int index = 0;

        for(int i = 0; i< wave.TankTypes.Count; i++) 
        {
            token.ThrowIfCancellationRequested();

            TankScriptableObject tank = wave.TankTypes[i];

            if (tank == null)
            {
                Debug.LogWarning($"Tank Configuration missing at index {i}");
                continue;
            }

            index = UnityEngine.Random.Range(0, count);

            if (count > 1 && prevIndex == index)
            {
                index = (index + UnityEngine.Random.Range(1, count)) % count;
            }
            
            prevIndex = index;

            Vector3 spawnPosition;

            if (spawnPointsSO.spawnPoints[index] == null)
            {
                Debug.LogWarning($"Spawn point at index {index} is missing. Spawn Position Set to Default!");
                spawnPosition = defaultSpawnPosition;
            }
            else
            {
                spawnPosition = spawnPointsSO.spawnPoints[index].transform.position;
            }

            TankController tankController = new TankController(new TankModel(tank), tankView, spawnPosition);

            EnemyAI enemy = tankController.GetTankView().GetComponent<EnemyAI>();

            if (enemy != null)
            {
                enemies.Add(enemy);
            }
            else
            { 
                Debug.LogWarning("Spawned tank does not have EnemyAI.");
            }

            if (i < wave.TankTypes.Count - 1)
            {
                await Task.Delay(Mathf.RoundToInt(waveSO.SpawnRate * 1000), token);
            }
        }

        return enemies.Count > 0;
    }

    private bool CheckAllEnemyDead()
    {
        if (enemies == null || enemies.Count == 0)
            return false;

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null && !enemy.IsDead)
            {
                return false;
            }
        }
        return true;
    }

    private void CleanUpRemainingEnemies()
    {
        if(enemies == null) return;

        foreach (var enemy in enemies)
        {
            if (enemy == null || enemy.IsDead) continue;

            if (playerTankInput != null)
            {
                playerTankInput.UpdateScore(enemy.DeductPointsToPlayer());
            }
            enemy.SelfKill();
        }

        enemies.Clear();
    }

    private void OnDestroy()
    {
        runCts?.Cancel();
        enemies?.Clear();
        enemies = null;
    }
}