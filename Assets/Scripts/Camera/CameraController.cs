using UnityEngine;

public class CameraController : MonoBehaviour
{
    private static CameraController instance;
    public static CameraController Instance { get { return instance; } }

    private PlayerTankInput player;

    [SerializeField] private Vector3 offset = new Vector3(0.0f, 0.0f, 0.0f);
    [SerializeField] private Vector3 targetRot = new Vector3(0.0f, 0.0f, 0.0f);
    [SerializeField] private Vector3 menuTankOff = new Vector3(25.0f, 3.0f, 23.0f);
    [SerializeField] private Vector3 menuTankRot = new Vector3(0.0f, 0.0f, 0.0f);

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LateUpdate()
    {
        if (player != null && !player.IsDead())
        {
            Vector3 desiredPosition = player.transform.position + offset;
            transform.rotation = Quaternion.Euler(targetRot);
            transform.position = desiredPosition;
        }
        else
        {
            transform.position = menuTankOff;
            transform.rotation = Quaternion.Euler(menuTankRot);
        }
    }

    public void SetTarget(PlayerTankInput target)
    {
        player = target;
    }


}
