using System;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    private static MainMenuUI instance;
    public static MainMenuUI Instance { get { return instance; } }

    [Header("Main Menu")]
    [SerializeField] private GameObject startMenuPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private Button audioButton;
    [SerializeField] private Button quitButton;

    [Header("Tank Selection")]
    [SerializeField] private Button greenTankButton;
    [SerializeField] private Button redTankButton;
    [SerializeField] private Button blueTankButton;
    [SerializeField] private Button yellowTankButton;
    [SerializeField] private GameObject menuTankPrefab;
    [SerializeField] private Vector3 menuTankPos;

    [Header("Audio Settings")]
    [SerializeField] private GameObject musicPanel;
    [SerializeField] private AudioMixer gameMixer;
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectSlider;
    [SerializeField] private Button backButton;

    [Header("Game Progress")]
    [SerializeField] private GameObject gameProgressPanel;
    [SerializeField] private GameObject intervalPanel;
    [SerializeField] private TextMeshProUGUI currentWaveText;
    [SerializeField] private TextMeshProUGUI waveStatusText;
    [SerializeField] private TextMeshProUGUI waveTimeText;
    [SerializeField] private TextMeshProUGUI intervalTimeText;
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("Game Won")]
    [SerializeField] private GameObject gameWonPanel;
    [SerializeField] private TextMeshProUGUI wonScoreText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button audioButton2;
    [SerializeField] private Button quitButton2;

    [Header("Game Lose")]
    [SerializeField] private GameObject gameLosePanel;
    [SerializeField] private TextMeshProUGUI loseScoreText;
    [SerializeField] private Button restartButton2;
    [SerializeField] private Button audioButton3;
    [SerializeField] private Button quitButton3;

    [Header("Game References")]
    [SerializeField] private TankSpawner tankSpawner;
    [SerializeField] private Transform tankSpawn;
    [SerializeField] private WaveManager waveManager;

    private TankType selectedTank = TankType.GreenTank;
    private MenuTank menuTank;
    private GameObject previousPanel;

    private float masterVolume = 1.0f;
    private float musicVolume = 1.0f;
    private float effectVolume = 1.0f;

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

        if (startButton != null)
            startButton.onClick.AddListener(StartGame);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);

        if (quitButton2 != null)
            quitButton2.onClick.AddListener(QuitGame);

        if (quitButton3 != null)
            quitButton3.onClick.AddListener(QuitGame);
        
        if (backButton != null)
            backButton.onClick.AddListener(CloseAudioPanel);

        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);

        if (restartButton2 != null)
            restartButton2.onClick.AddListener(RestartGame);

        if (startMenuPanel != null)
            startMenuPanel.SetActive(true);

        if (gameProgressPanel != null)
            gameProgressPanel.SetActive(false);

        if(musicPanel != null)
            musicPanel.SetActive(false);

        if(gameWonPanel != null)
            gameWonPanel.SetActive(false);

        if(gameLosePanel != null) 
            gameLosePanel.SetActive(false);

        if(intervalPanel != null) 
            intervalPanel.SetActive(false);

        if (audioButton != null)
            audioButton.onClick.AddListener(() => SetActiveAudioPanel(startMenuPanel));

        if (audioButton2 != null)
            audioButton2.onClick.AddListener(() => SetActiveAudioPanel(gameWonPanel));

        if (audioButton3 != null)
            audioButton3.onClick.AddListener(() => SetActiveAudioPanel(gameLosePanel));

        if (menuTankPrefab != null)
            Instantiate(menuTankPrefab, menuTankPos, Quaternion.identity);

        if (masterSlider != null)
            masterSlider.onValueChanged.AddListener(OnMasterVolumeChange);

        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(OnMusicVolumeChange);
        
        if (effectSlider != null)
            effectSlider.onValueChanged.AddListener(OnEffectVolumeChange);

        if(gameMixer == null)
        {
            Debug.LogError("Game audio Mixer could not be found!");
            return;
        }

        menuTank = GameObject.FindAnyObjectByType<MenuTank>();

        if (menuTank != null)
        {
            menuTank.SetMenuTankColor(selectedTank);
        }
    }

    private void StartGame()
    {
        if (menuTank == null)
        {
            Debug.LogError("Menu tank does not found!");
            return;
        }
        Destroy(menuTank.gameObject);

        tankSpawner.CreateTank(selectedTank, tankSpawn.position);
        startMenuPanel.SetActive(false);
        gameProgressPanel.SetActive(true);
        gameWonPanel.SetActive(false);
        gameLosePanel.SetActive(false);
        musicPanel.SetActive(false);

        waveManager.LoadWaveDataForMapAsync(0);
    }

    private void RestartGame()
    {
        Debug.Log("Restart Button Pressed.");
        waveManager.ResetGame();

        startMenuPanel.SetActive(false);
        gameProgressPanel.SetActive(true);
        gameWonPanel.SetActive(false);
        gameLosePanel.SetActive(false);
        musicPanel.SetActive(false);

        tankSpawner.CreateTank(selectedTank, tankSpawn.position);
        waveManager.LoadWaveDataForMapAsync(0);
    }

    private void SetActiveAudioPanel(GameObject fromPanel)
    {
        previousPanel = fromPanel;

        fromPanel.SetActive(false);
        musicPanel.SetActive(true);
    }

    public void SetActiveGameWonPanel()
    {
        startMenuPanel.SetActive(false);
        gameProgressPanel.SetActive(false);
        gameWonPanel.SetActive(true);
        gameLosePanel.SetActive(false);
        musicPanel.SetActive(false);
    }

    public void SetActiveGameLosePanel()
    {
        startMenuPanel.SetActive(false);
        gameProgressPanel.SetActive(false);
        gameWonPanel.SetActive(false);
        gameLosePanel.SetActive(true);
        musicPanel.SetActive(false);
    }

    private void CloseAudioPanel()
    {
        musicPanel.SetActive(false);

        if(previousPanel  != null)
        {
            previousPanel.SetActive(true);
        }

        previousPanel = null;
    }

    private void GreenTankSelection()
    {
        selectedTank = TankType.GreenTank;
        SetMenuTankColor();
    }

    private void RedTankSelection()
    {
        selectedTank = TankType.RedTank;
        SetMenuTankColor();
    }

    private void BlueTankSelection()
    {
        selectedTank = TankType.BlueTank;
        SetMenuTankColor();
    }

    private void YellowTankSelection()
    {
        selectedTank = TankType.YellowTank;
        SetMenuTankColor();
    }

    private void SetMenuTankColor()
    {
        if(menuTank == null)
        {
            Debug.LogError("menuTank does not found!");
            return;
        }

        menuTank.SetMenuTankColor(selectedTank);
    }

    public void UpdateWaveStateText(WaveState currentState)
    {
        switch (currentState)
        {
            case WaveState.Idle:
                waveStatusText.text = $"Wave Status : {currentState}";
                break;
            case WaveState.Interval:
                waveStatusText.text = $"Wave Status : {currentState}";
                break;
            case WaveState.Spawning:
                waveStatusText.text = $"Wave Status : {currentState}";
                break;
            case WaveState.Waiting:
                waveStatusText.text = $"Wave Status : {currentState}";
                break;
            case WaveState.Completed:
                waveStatusText.text = $"Wave Status : {currentState}";
                break;
        }
    }

    public void ActiveInvteralTimerPanel(WaveState wave)
    {
        if (intervalPanel == null)
        {
            Debug.LogError($"{intervalPanel} can not be found!");
            return;
        }
        if (wave == WaveState.Interval)
            intervalPanel.SetActive(true);
        else
            intervalPanel.SetActive(false);
    }

    public void UpdateIntervalCounter(float seconds)
    {
        if (intervalTimeText == null)
        {
            Debug.LogError("intervalTimeText could not be found!");
            return;
        }

        int s = Mathf.CeilToInt(seconds);
        intervalTimeText.text = $"Next Wave In {s / 60:00}:{s % 60:00}";
    }

    public void UpdateWaitingTimeCounter(float seconds)
    {
        if (waveTimeText == null)
        {
            Debug.LogError("Wave Time Text could not be found!");
            return;
        }
            
        int s = Mathf.CeilToInt(seconds);
        waveTimeText.text = $"Remaining Time  {s / 60:00}:{s % 60:00}";
    }

    public void UpdateScore(int score)
    {

        if(scoreText == null)
        {
            Debug.LogError("Score Text could not be found!");
            return;
        }

        scoreText.text = $"Score : {score:000}";
    }

    public void UpdateWaveNumber(int wave, int totalWave)
    {
        if(currentWaveText == null)
        {
            Debug.LogError("Current Wave Text could not be found!");
            return;
        }

        currentWaveText.text = $"Current Wave : {wave} / {totalWave}";
    }

    public void UpdateLoseScore(int score)
    {
        if (loseScoreText == null)
        {
            Debug.LogError("Lose Score Text could not be found!");
            return;
        }
        loseScoreText.text = $"Score : {score:000}";
    }

    public void UpdateWinScore(int score)
    {
        if (wonScoreText == null)
        {
            Debug.LogError("Won Score Text could not be found!");
            return;
        }
        wonScoreText.text = $"Score : {score:000}";
    }

    private void OnMasterVolumeChange(float value)
    {
        masterVolume = value;
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);
        if (gameMixer != null)
        {
            gameMixer.SetFloat("MasterVolume", MathF.Log10(masterVolume) * 20);
        }
    }

    private void OnMusicVolumeChange(float value)
    {
        musicVolume = value;
        PlayerPrefs.SetFloat("MusicVolume", musicVolume);

        if (gameMixer != null)
        {
            gameMixer.SetFloat("MusicVolume", MathF.Log10(musicVolume) * 20);
        }
    }

    private void OnEffectVolumeChange(float value)
    {
        effectVolume = value;
        PlayerPrefs.SetFloat("EffectVolume", effectVolume);

        if(gameMixer != null)
        {
            gameMixer.SetFloat("EffectVolume", MathF.Log10(effectVolume) * 20);
        }
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        if(instance == this)
            instance = null;

        if (greenTankButton != null)
            greenTankButton.onClick.RemoveListener(GreenTankSelection);

        if (redTankButton != null)
            redTankButton.onClick.RemoveListener(RedTankSelection);

        if (blueTankButton != null)
            blueTankButton.onClick.RemoveListener(BlueTankSelection);

        if (yellowTankButton != null)
            yellowTankButton.onClick.RemoveListener(YellowTankSelection);

        if (startButton != null)
            startButton.onClick.RemoveListener(StartGame);

        if (quitButton != null)
            quitButton.onClick.RemoveListener(QuitGame);

        if (quitButton2 != null)
            quitButton2.onClick.RemoveListener(QuitGame);

        if (quitButton3 != null)
            quitButton3.onClick.RemoveListener(QuitGame);

        if (backButton != null)
            backButton.onClick.RemoveListener(CloseAudioPanel);

        if (audioButton != null)
            audioButton.onClick.RemoveListener(()=>SetActiveAudioPanel(startMenuPanel));
        
        if (audioButton2 != null)
            audioButton2.onClick.RemoveListener(()=>SetActiveAudioPanel(gameWonPanel));
        
        if (audioButton3 != null)
            audioButton3.onClick.RemoveListener(()=>SetActiveAudioPanel(gameLosePanel));

        if (restartButton != null)
            restartButton.onClick.RemoveListener(RestartGame);

        if (restartButton2 != null)
            restartButton2.onClick.RemoveListener(RestartGame);

        if (masterSlider != null)
            masterSlider.onValueChanged.RemoveListener(OnMasterVolumeChange);

        if (musicSlider != null)
            musicSlider.onValueChanged.RemoveListener(OnMusicVolumeChange);

        if (effectSlider != null)
            effectSlider.onValueChanged.RemoveListener(OnEffectVolumeChange);
    }
}
