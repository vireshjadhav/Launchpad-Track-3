using UnityEngine;

public class TankModel
{
    public string tankName;
    public TankType  type;
    public ShellType shellType;
    public Material color;
    public Vector3 scale;

    private  TankTeam tankTeam;

    private float maxHealth;
    private float currentHealth;
    private float launchVelocity;
    private float movementSpeed;
    private float rotationSpeed;
    private float explosionDestroyDelay;

    private int tankPoints;

    private float maxChargeTime = 0.75f;

    private bool isDead = false;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float MaxChargeTime => maxChargeTime;
    public float LaunchVelocity => launchVelocity;
    public float MovementSpeed => movementSpeed;
    public float RotationSpeed => rotationSpeed;
    public int TankPoints => tankPoints;
    public bool IsDead => isDead;
    public float ExplosionDestroyDelay => explosionDestroyDelay;
    public TankTeam TankTeam => tankTeam;

    public TankModel(TankScriptableObject _tank)
    {
        tankName = _tank.tankName;
        movementSpeed = _tank.movementSpeed;
        rotationSpeed = _tank.rotationSpeed;
        type = _tank.tankTypes;
        shellType = _tank.shellType;
        color = _tank.color;
        maxHealth = _tank.maxHealth;
        currentHealth = _tank.maxHealth;
        launchVelocity = _tank.launchVelocity;
        scale = _tank.scale;
        tankPoints = _tank.tankPoints;
        isDead = false;
        explosionDestroyDelay = _tank.explosionDestroyDelay;
    }

    public void SetTankTeam(TankTeam team)
    {
        tankTeam = team;
    }

    public void TakeDamage(float damage)
    {
        if (isDead) 
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        if (currentHealth <= 0)
            isDead = true;
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        isDead = false;
    }

    public ShellType GetShellType() => shellType;
}
