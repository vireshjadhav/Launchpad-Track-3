using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SpawnPointScriptableObject", menuName = "ScriptableObject/NewSpawnPointScriptableObject")]
public class SpawnPointsScriptableObject     : ScriptableObject
{
    public List<GameObject> spawnPoints;
}
