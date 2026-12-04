using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName ="WaveScriptableObject", menuName ="ScriptableObject/NewWaveScriptableObject")]
public class WaveScriptableObject : ScriptableObject
{
    public float SpawnRate;             //Seconds between two enemy spawns
    public float waveTimer;
    public float waveInterval;          //Seconds between two waves
    public List<MapWaveData> MapWaveDatas;
}

[System.Serializable]
public class MapWaveData
{
    public int MapID;
    public List<WaveData> WaveDatas;
}
