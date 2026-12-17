using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>管理一局的状态、得分以及场景跳转。星币纪录沿用旧工程的存档键。</summary>
public sealed class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public const string BestDistanceKey = "Traveler.BestMetres.v1";

    public bool isGameOver { get; private set; }
    public bool isPaused { get; private set; }
    public int Coins { get; private set; }
    public int Metres => Player ? Mathf.FloorToInt(Player.Distance) : 0;
    public int BestCoins { get; private set; }
    public int BestMetres { get; private set; }
    public bool NewRecord { get; private set; }
    public PlayerControlScript Player { get; private set; }
    public WindBlessings Blessings { get; private set; }
    public FestivalLedger Ledger { get; private set; }
    public CommissionRun Journey { get; private set; }
    public Commission Exercise { get; private set; }
    public bool Practicing => Exercise!=Commission.None;
    public int Seals => Practicing ? 0 : Coins / FestivalLedger.Rate + (Journey?.Bonus ?? 0);
    private bool leaving, settled;

    private void Awake()
    {
        Instance = this;
        Ledger = FestivalLedger.Load();
        Exercise = PracticeTicket.Enter();
        Time.timeScale = 1;
        Application.targetFrameRate = 120;
        AudioListener.volume = PlayerPrefs.GetFloat(SettingsManager.VOLUME_KEY,1);
        Player = FindObjectOfType<PlayerControlScript>();
        if (Player)
        {
            Blessings = Player.GetComponent<WindBlessings>();
            Journey = new CommissionRun(Ledger,Player,transform,Exercise);
        }
        BestCoins = PlayerPrefs.GetInt(SettingsManager.HIGH_SCORE_KEY);
        BestMetres = PlayerPrefs.GetInt(BestDistanceKey);
    }

    private void Start()
    {
        if (Player) WindGoods.Prepare(Ledger,Blessings,Player.Glider);
        UIManager.Instance.UpdateCoinText(Coins);
    }

    private void Update()
    {
        if (leaving) return;
        if (Practicing && !isPaused && !isGameOver && Journey.Done && Journey.Position>=90)
        {
            GameOver();
            return;
        }
        if (isGameOver || isPaused)
        {
            if (Input.GetKeyDown(KeyCode.R)) { RestartGame(); return; }
            // 结算、暂停都能直接回到衣装页。暂停时 Esc 仍然只负责继续。
            if (Input.GetKeyDown(KeyCode.H) || (isGameOver && Input.GetKeyDown(KeyCode.Escape)))
            {
                ReturnToStartScene();
                return;
            }
        }
        if (!isGameOver && Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) ResumeGame();
            else PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isPaused || isGameOver || leaving) return;
        isPaused = true;
        Time.timeScale = 0;
        if (AudioManager.Instance) AudioManager.Instance.SetPaused(true);
        UIManager.Instance.SetPauseUI(true);
    }

    public void ResumeGame()
    {
        if (!isPaused || isGameOver || leaving) return;
        isPaused = false;
        Time.timeScale = 1;
        if (AudioManager.Instance) AudioManager.Instance.SetPaused(false);
        UIManager.Instance.SetPauseUI(false);
    }

    public void AddCoin(Vector3 position)
    {
        if (isGameOver || isPaused || leaving) return;
        // 直接拾取与风羽吸取走同一条结算路径，双倍只算一次。
        Coins += Blessings ? Blessings.Multiplier : 1;
        if (Player && Player.Glider) Player.Glider.Collect(Journey?.Gifts?.Charge ?? 1);
        UIManager.Instance.UpdateCoinText(Coins);
        if (AudioManager.Instance) AudioManager.Instance.PlayCoin();
        if (EffectManager.Instance) EffectManager.Instance.PlayCoinEffect(position);
    }

    /// <summary>撞散路障额外得两枚星币，不为下一次能力充能。</summary>
    public void AddImpact(Vector3 position)
    {
        if (isGameOver || isPaused || leaving) return;
        Coins+=2;
        UIManager.Instance.UpdateCoinText(Coins);
        if (EffectManager.Instance) EffectManager.Instance.PlayCoinEffect(position);
        if (AudioManager.Instance) AudioManager.Instance.Impact();
    }

    public void GameOver()
    {
        if (isGameOver || isPaused || leaving) return;
        isGameOver = true;
        SaveRecords();
        if (AudioManager.Instance) AudioManager.Instance.Finish();
        UIManager.Instance.ShowGameOverUI();
    }

    public void RestartGame() => Leave("Game1");
    public void ReturnToStartScene() => Leave("StartScene");

    private void Leave(string scene)
    {
        if (leaving) return;
        leaving = true;
        SaveRecords();
        if (Practicing)
        {
            if (scene=="Game1") PracticeTicket.Launch(Exercise);
            else PracticeTicket.Bookmark(Exercise);
        }
        Time.timeScale = 1;
        SceneManager.LoadScene(scene);
    }

    private void OnApplicationQuit()
    {
        if (Instance == this) SaveRecords();
    }

    private void SaveRecords()
    {
        // 失败、重开、返回主页或退出程序均结束本局。即使未破纪录也结算，且只入账一次。
        if (settled || Practicing) return;
        settled = true;
        Ledger.Deposit(Seals);
        if (Coins <= BestCoins && Metres <= BestMetres) return;
        NewRecord = true;
        BestCoins = Mathf.Max(BestCoins,Coins);
        BestMetres = Mathf.Max(BestMetres,Metres);
        PlayerPrefs.SetInt(SettingsManager.HIGH_SCORE_KEY,BestCoins);
        PlayerPrefs.SetInt(BestDistanceKey,BestMetres);
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && !Application.isBatchMode && Player && UIManager.Instance) PauseGame();
    }

    private void LateUpdate()
    {
        if (!isGameOver && !isPaused && !leaving) Journey?.Draw();
    }

    private void OnDestroy()
    {
        Journey?.Release();
        if (Instance == this) Instance = null;
    }
}
