using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SpawnPointTwoScriptableObject", menuName = "ScriptableObject/NewSpawnPointTwoScriptableObject")]
public class SpawnPointsScriptableObject : ScriptableObject
{
    public List<Vector3> points = new List<Vector3>();
}
