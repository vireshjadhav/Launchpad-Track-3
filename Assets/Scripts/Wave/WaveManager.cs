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

    // Runtime references
    private PlayerTankInput playerTankInput;
    private List<WaveData> waveDatas;
    private List<EnemyAI> enemies;

    // State
    private WaveState currentState;
    public WaveState CurrentState => currentState;

    // Timers
    private float intervalTimeRemain = 10.0f;
    private float waitingTimeRemain = 0.0f;
    private bool isIntervalTimerRunning = false;
    private bool isWaitingTimerRunning = false;

    // Wave progress flags
    private bool waveProcessed = false;
    private bool hasSpawnedEnemies = false;
    private bool allEnemiesDefeated = false;
    private bool waveTimerExpiredNaturally = false;

    // Player / game-end flags
    private bool playerDefeated = false;
    private bool hasAllShellsExploded = false;

    // Async control
    private CancellationTokenSource runCts;
    private CancellationTokenSource currentWaveCts;

    private int prevScore = -1;

    void Start()
    {
        waveProcessed = false;
        playerDefeated = false;
        allEnemiesDefeated = false;
        hasSpawnedEnemies = false;
        hasAllShellsExploded = false;

        currentState = WaveState.Idle;
        enemies = new List<EnemyAI>();

        if (waveSO != null)
        {
            intervalTimeRemain = waveSO.waveInterval;
            waitingTimeRemain = waveSO.waveTimer;
        }
        else
        {
            Debug.LogError("Wave Scriptable Object is missing."); 
        }
    }

    private void Update()
    {
        HandlePlayerReference();
        HandlePlayerDefeat();

        switch (currentState)
        {
            case WaveState.Idle:
                break;

            case WaveState.Spawning:
            case WaveState.Waiting:
                StartWaitingTimer();
                if (hasSpawnedEnemies && !allEnemiesDefeated && CheckAllEnemyDead())
                {
                    allEnemiesDefeated = true;
                    enemies.Clear();
                    currentWaveCts?.Cancel();
                }
                break;

            case WaveState.Interval:
                StartIntervalTimer();
                break;

            case WaveState.Completed:
                UpdatePlayerScore();
                break;
        }
    }

    private void UpdatePlayerScore()
    {
        if (playerTankInput != null)
        {
            int currentScore = playerTankInput.Score;

            if (prevScore == currentScore)
                return;

            MainMenuUI.Instance.UpdateScore(playerTankInput.Score);
            MainMenuUI.Instance.UpdateWinScore(playerTankInput.Score);
            prevScore = playerTankInput.Score;
        }
    }

    public async Task LoadWaveDataForMapAsync(int mapId)
    {
        Debug.Log($"[Restart] old ref id = {(playerTankInput != null ? playerTankInput.GetInstanceID().ToString() : "null")}");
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

        MainMenuUI.Instance.UpdateWaveNumber(waveDatas[0].WaveID, waveDatas[waveDatas.Count - 1].WaveID);

        runCts = new CancellationTokenSource();

        try
        {
            await StartEnemyWaves(runCts.Token);
        }
        catch (OperationCanceledException) 
        {
            if (playerDefeated)
            {
                SetWaveState(WaveState.Idle);
                if (playerTankInput == null)
                {
                    Debug.LogError($"Player dose not found!");
                    return;
                }
                else
                {
                    MainMenuUI.Instance.UpdateLoseScore(playerTankInput.Score);
                    Debug.Log($"Current Player Score: {playerTankInput.Score}");
                    MainMenuUI.Instance.SetActiveGameLosePanel();
                }
            }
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

            intervalTimeRemain = waveSO.waveInterval;
            isIntervalTimerRunning = true;

            SetWaveState(WaveState.Interval);

            await Task.Delay(Mathf.RoundToInt(waveSO.waveInterval * 1000), token);
            isIntervalTimerRunning = false;

            using CancellationTokenSource waveCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            currentWaveCts = waveCts;

            try
            {
                float waveStart = Time.realtimeSinceStartup;

                MainMenuUI.Instance.UpdateWaveNumber(waveDatas[index].WaveID, waveDatas[waveDatas.Count - 1].WaveID);

                SetWaveState(WaveState.Spawning);

                waitingTimeRemain = waveSO.waveTimer;
                isWaitingTimerRunning = true;

                hasSpawnedEnemies = await SpawnWave(waveDatas[index], waveCts.Token);

                if (!hasSpawnedEnemies)
                {
                    Debug.LogError($"Failed to spawn wave {index + 1}");

                    allEnemiesDefeated = false;
                    SetWaveState(WaveState.Idle);
                    return;
                }

                SetWaveState(WaveState.Waiting);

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
                    isWaitingTimerRunning = false;
                    SetWaveState(WaveState.Interval);
                }
            }
            finally
            {
                currentWaveCts = null;

                if (waveTimerExpiredNaturally && !token.IsCancellationRequested)
                {
                    CleanUpRemainingEnemies();
                }
            }
        }
        SetWaveState(WaveState.Completed);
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

        if (spawnPointsSO == null || spawnPointsSO.points == null || spawnPointsSO.points.Count == 0)
        {
            Debug.LogError("No Spawn Points Configured.");
            return false;
        }

        if (wave.TankTypes == null || wave.TankTypes.Count == 0)
        {
            Debug.LogError("No tanks configured for this wave.");
            return false;
        }

        int count = spawnPointsSO.points.Count;
        int prevIndex = -1;
        int index = 0;

        for (int i = 0; i < wave.TankTypes.Count; i++)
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

            if (spawnPointsSO.points[index] == null)
            {
                Debug.LogWarning($"Spawn point at index {index} is missing. Spawn Position Set to Default!");
                spawnPosition = defaultSpawnPosition;
            }
            else
            {
                spawnPosition = spawnPointsSO.points[index];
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


    private void HandlePlayerReference()
    {
        if (playerTankInput != null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        playerTankInput = player.GetComponent<PlayerTankInput>();
        Debug.Log($"[Ref] Assigned player id = {playerTankInput.GetInstanceID()} frame = {Time.frameCount}");
    }

    private void HandlePlayerDefeat()
    {
        if (playerTankInput == null || !playerTankInput.IsDead() || playerDefeated)
            return;

        Debug.Log($"[Defeat] id={playerTankInput.GetInstanceID()} dead = {playerTankInput.IsDead()} frame = {Time.frameCount}", playerTankInput);
        playerDefeated = true;

        ExplodeRemainingShells();

        runCts?.Cancel();
    }

    private void ExplodeRemainingShells()
    {
        if (hasAllShellsExploded)
            return;

        ShellController[] shells = FindObjectsOfType<ShellController>();

        foreach (ShellController shell in shells)
        {
            if (shell != null)
            {
                shell.Explode();
            }
        }
        hasAllShellsExploded = true;
    }

    private void SetWaveState(WaveState newState)
    {
        if(currentState == newState) return;

        currentState = newState;

        MainMenuUI ui = MainMenuUI.Instance;

        if (ui == null)
            return;

        ui.UpdateWaveStateText(currentState);
        ui.ActiveInvteralTimerPanel(currentState);

        if (currentState == WaveState.Completed)
        {
            ui.SetActiveGameWonPanel();
            Debug.Log("Game Won Panel Activated");
            if (playerTankInput == null)
            {
                Debug.LogError($"Player dose not found!");
                return;
            }
            else
            {
                ui.UpdateWinScore(playerTankInput.Score);
                Debug.Log($"Current Player Score: {playerTankInput.Score}");
            }
        }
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


    public void ResetGame()
    {
        runCts?.Cancel();

        if (playerTankInput != null)
        {
            playerTankInput.KillPlayer();
            playerTankInput = null;
        }

        if (enemies != null)
        {
            foreach(var  enemy in enemies)
            {
                if(enemy != null && !enemy.IsDead)
                {
                    enemy.SelfKill();
                }
            }

            enemies = null;
        }

        waveProcessed = false;
        playerDefeated = false;
        allEnemiesDefeated = false;
        hasSpawnedEnemies = false;
        hasAllShellsExploded = false;

        SetWaveState(WaveState.Idle);
        enemies = new List<EnemyAI>();
    }


    private void StartIntervalTimer()
    {
        if (!isIntervalTimerRunning)
        {
            intervalTimeRemain = waveSO.waveInterval;
            return;
        }

        intervalTimeRemain -= Time.deltaTime;
        intervalTimeRemain = MathF.Max(0, intervalTimeRemain);

        MainMenuUI.Instance.UpdateIntervalCounter(intervalTimeRemain);

        if (intervalTimeRemain == 0)
        {
            isIntervalTimerRunning = false;
        }
    }

    private void StartWaitingTimer()
    {
        if (!isWaitingTimerRunning)
        {
            waitingTimeRemain = waveSO.waveTimer;
            return;
        }

        waitingTimeRemain -= Time.deltaTime;
        waitingTimeRemain = MathF.Max(0, waitingTimeRemain);

        MainMenuUI.Instance.UpdateWaitingTimeCounter(waitingTimeRemain);

        if(waitingTimeRemain == 0)
        {
            isWaitingTimerRunning = false;
        }
    }

    private void OnDestroy()
    {
        runCts?.Cancel();
        enemies?.Clear();
        enemies = null;
    }
}