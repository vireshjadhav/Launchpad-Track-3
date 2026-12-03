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

public enum EnemyType
{
    SmallTank,
    MediumTank,
    LargeTank,
    GaintTank
}
public class WaveManager : MonoBehaviour
{
    [SerializeField] private TankView tankView;
    [SerializeField] private WaveScriptableObject waveSO;
    [SerializeField] private SpawnPointsScriptableObject spawnPointsSO;

    private bool waveStarted = false;
    private List<WaveData> waveDatas;
    private  CancellationTokenSource cancellation;
    private PlayerTankInput playerTankInput;

    private WaveState currentState;

    public WaveState CurrentState => currentState;

    void Start()
    {
        waveStarted = false;
        currentState = WaveState.Idle ;
    }

    private void Update()
    {

        if (!playerTankInput)
        {
            playerTankInput = GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerTankInput>();
        }
        else if ( playerTankInput.IsDead())
        {
            cancellation?.Cancel();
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
                //CheckAllEnemyAlive();
                //OnDisplayUI.UpdateWaveText(currentState, waveSO.waveTimer); Update Text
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

    public async void LoadWaveDataForMapAsync(int mapId)
    {
        if (waveStarted) return;

        var mapData = waveSO.MapWaveDatas.Find(t => t.MapID == mapId);
        if (mapData == null)
        {
            Debug.LogError($"No wave data for map {mapId}");
            return;
        }

        cancellation = new CancellationTokenSource();

        waveStarted = true;
        waveDatas = mapData.WaveDatas;

        try
        {
            await StartEnemyWave(cancellation.Token);
        }
        catch (OperationCanceledException) 
        {
            //OnDisplayUI.DisplayGameLose();
            currentState = WaveState.Idle;
            Debug.LogError("Wave Operation Stoped!");
        }
        finally
        {
            cancellation?.Dispose();
            cancellation = null;
        }
    }

    private async Task StartEnemyWave(CancellationToken token)
    {
        for (int index = 0; index < waveDatas.Count; index++)
        {
            float waveStart = Time.realtimeSinceStartup;
            
            currentState = WaveState.Spawning;
            await SpawnWave(waveDatas[index], token);

            token.ThrowIfCancellationRequested();

            currentState = WaveState.Waiting;

            float elapse = Time.realtimeSinceStartup - waveStart;
            float remainingTime = Mathf.Max(0.0f, waveSO.waveTimer - elapse);
            await Task.Delay(Mathf.RoundToInt(remainingTime * 1000), token);

            token.ThrowIfCancellationRequested();

            if (index < waveDatas.Count - 1)
            {
                currentState = WaveState.Interval;
                await Task.Delay(Mathf.RoundToInt(waveSO.waveInterval * 1000), token);

                token.ThrowIfCancellationRequested();
            }
        }

        currentState = WaveState.Completed;
    }

    private async Task SpawnWave(WaveData wave, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if(spawnPointsSO == null || spawnPointsSO.spawnPoints == null || spawnPointsSO.spawnPoints.Count == 0)
        {
            Debug.LogError("No Spawn Points Configured.");
            return;
        }

        int count = spawnPointsSO.spawnPoints.Count;
        int prevIndex = -1;
        int index = 0;

        for(int i = 0; i< wave.TankTypes.Count; i++) 
        {
            token.ThrowIfCancellationRequested();

            TankScriptableObject tank = wave.TankTypes[i];

            index = UnityEngine.Random.Range(0, count);
            if (count > 1)
            {
                while (prevIndex == index) index = UnityEngine.Random.Range(0, count);

            }
            
            prevIndex = index;

            Vector3 spawnPosition = spawnPointsSO.spawnPoints[index].transform.position;
            new TankController(new TankModel(tank), tankView, spawnPosition);

            if (i < wave.TankTypes.Count - 1)
            {
                await Task.Delay(Mathf.RoundToInt(waveSO.SpawnRate * 1000), token);
            }
        }
    }

    private void OnDestroy()
    {
        cancellation?.Cancel();
    }
}