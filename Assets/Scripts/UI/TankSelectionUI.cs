using UnityEngine;
using UnityEngine.UI;

public class TankSelectionUI : MonoBehaviour
{
    [SerializeField] private Button greenTankButton;
    [SerializeField] private Button redTankButton;
    [SerializeField] private Button blueTankButton;
    [SerializeField] private Button yellowTankButton;
    [SerializeField] private TankSpawner tankSpawner;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private Transform tankSpawn;

    // Start is called before the first frame update
    void Start()
    {
        if (greenTankButton != null)
            greenTankButton.onClick.AddListener(GreenTankSelection);

        if (redTankButton != null)
            redTankButton.onClick.AddListener(RedTankSelection);

        if (blueTankButton != null)
            blueTankButton.onClick.AddListener(BlueTankSelection);

        if (yellowTankButton != null)
            yellowTankButton.onClick.AddListener(YellowTankSelection);
    }

    private void GreenTankSelection()
    {
        tankSpawner.CreateTank(TankType.GreenTank, tankSpawn.position);
        this.gameObject.SetActive(false);
        waveManager.LoadWaveDataForMapAsync(0);
    }
    private void RedTankSelection()
    {
        tankSpawner.CreateTank(TankType.RedTank, tankSpawn.position);
        this.gameObject.SetActive(false);
        waveManager.LoadWaveDataForMapAsync(0);
    }
    private void BlueTankSelection()
    {
        tankSpawner.CreateTank(TankType.BlueTank, tankSpawn.position);
        this.gameObject.SetActive(false);
        waveManager.LoadWaveDataForMapAsync(0);
    }
    private void YellowTankSelection()
    {
        tankSpawner.CreateTank(TankType.YellowTank, tankSpawn.position);
        this.gameObject.SetActive(false);
        waveManager.LoadWaveDataForMapAsync(0);
    }

    private void OnDestroy()
    {
        if (greenTankButton != null)
            greenTankButton.onClick.RemoveListener(GreenTankSelection);

        if (redTankButton != null)
            redTankButton.onClick.RemoveListener(RedTankSelection);

        if (blueTankButton != null)
            blueTankButton.onClick.RemoveListener(BlueTankSelection);

        if (yellowTankButton != null)
            yellowTankButton.onClick.RemoveListener(YellowTankSelection);
    }
}
