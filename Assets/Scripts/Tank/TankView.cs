using System;
using System.Linq;
using UnityEngine;

public class TankView : MonoBehaviour
{
    private TankController tankController;

    [Header("Tank Reference")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private MeshRenderer[] childs;
    [SerializeField] private TankHealthUI healthUI;

    [Header("Shooting")]
    [SerializeField] private Transform fireTransform;
    [SerializeField] private ShellController shellPrefab;

    [Header("Destruction")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float destroyDelete;

    [Header("Engine Audio")]
    [SerializeField] private AudioSource engineAudio;
    [SerializeField] private AudioClip drivingClip;
    [SerializeField] private AudioClip idleClip;
    [SerializeField, Range(0.0f, 1.0f)] private float engineVolume = 1.0f;

    [Header("Shooting Audio")]
    [SerializeField] private AudioSource shootingAudio;
    [SerializeField] private AudioClip chargingClip;
    [SerializeField] private AudioClip fireClip;
    [SerializeField, Range(0.0f, 1.0f)] private float fireVolume = 1.0f;

    private ParticleSystem explosionParticles;
    private AudioSource explosionAudio;

    private GameObject cam;

    public TankHealthUI HealthUI => healthUI;

    void Awake()
    {
        explosionParticles = Instantiate(explosionPrefab).GetComponent<ParticleSystem>();
        explosionAudio = explosionParticles.GetComponent<AudioSource>();
        explosionParticles.gameObject.SetActive(false);
    }

    private void SetTankTeam()
    {
        if (GetComponent<PlayerTankInput>())
        {
            tankController.GetTankModel().SetTankTeam(TankTeam.Player);
        }
        else if (GetComponent<EnemyAI>())
        {
            tankController.GetTankModel().SetTankTeam(TankTeam.Enemy);
        }
        else
        {
            Debug.LogError($"Tank team could not be identified on {gameObject.name}");
        }
    }

    public void SetTankController(TankController _tankController)
    {
        tankController = _tankController;

        SetTankTeam();
    }

    public void ChangeColor(Material color)
    {
        foreach (MeshRenderer child in childs)
        {
            child.material = color;
        }
    }

    public void PlayMovementAudio()
    {
        if (rb.velocity != Vector3.zero && engineAudio.clip != drivingClip)
        {
            engineAudio.clip = drivingClip;
            engineAudio.volume = engineVolume;
            engineAudio.Play();
        }
        else if (rb.velocity == Vector3.zero && engineAudio.clip != idleClip)
        {
            engineAudio.clip = idleClip;
            engineAudio.volume = engineVolume;
            engineAudio.Play();
        }
    }


    public void PlayChargingClip()
    {
        if (!chargingClip) return;
        shootingAudio.clip = chargingClip;
        shootingAudio.volume = fireVolume;
        shootingAudio.Play();
    }

    public void PlayFireClip()
    {
        if (!fireClip) return;
        shootingAudio.clip = fireClip;
        shootingAudio.volume = fireVolume;
        shootingAudio.Play();
    }

    public void PlayExplosion()
    {
        explosionParticles.transform.position = transform.position;
        explosionParticles.gameObject.SetActive(true);

        explosionParticles.Play();
        explosionAudio.Play();

        GameObject explosion = explosionParticles.gameObject;
        Destroy(explosion, tankController.GetTankModel().ExplosionDestroyDelay);
    }

    public void Fire(float velocity, ShellType shellType)
    {
        ShellController shellInstance = Instantiate(shellPrefab);
        shellInstance.SetShellProperties(fireTransform, velocity, shellType, tankController.GetTankModel().TankTeam);
    }

    public void DisableTank()
    {
        Collider coll = GetComponent<Collider>();
        if (coll != null)
            coll.enabled = false;

        foreach (Transform child in transform)
            child.gameObject.SetActive(false);

        Destroy(gameObject, destroyDelete);
    }

    public void SetCamera(GameObject cameraObject)
    {
        cam = cameraObject;
    }

    public void DetachCam()
    {
        if(cam != null)
            cam.transform.parent = null;
    }

    public Rigidbody GetRigidbody() => rb;

    public TankController GetTankController() => tankController;
}
