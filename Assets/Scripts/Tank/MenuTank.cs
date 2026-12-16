using System;
using UnityEngine;

public class MenuTank : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 10.0f;
    [SerializeField] private MeshRenderer[] meshes;
    [SerializeField] private TankScriptableObjectList list;

    TankScriptableObject selectTank;
    private float rotation;

    void Start()
    {
        rotation = transform.rotation.y;
    }

    // Update is called once per frame
    void Update()
    {
        rotation += Time.deltaTime * rotationSpeed;
        transform.rotation = Quaternion.Euler(0, rotation, 0);
    }

    public void SetMenuTankColor(TankType type)
    {
        if (list == null)
        {
            Debug.LogError("Tank Scriptable Object List is not found!");
            return;
        }

        if (meshes == null)
        {
            Debug.LogError("Mesh Renderer is not set!");
            return;
        }

        foreach (var tank in list.tanks)
        {
            if (type == tank.tankTypes)
                selectTank = tank;
        }

        if (selectTank == null)
        {
            Debug.LogError("Tank is not selected!");
            return;
        }

        foreach (var mesh in meshes)
        {
            mesh.material = selectTank.color;
        }
    }
}
