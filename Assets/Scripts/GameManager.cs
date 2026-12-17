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
    public TimeTrialRun Trial { get; private set; }
    public bool Practicing => Exercise!=Commission.None;
    public int Seals => Trial!=null ? Trial.Award : Practicing ? 0 : Coins / FestivalLedger.Rate + (Journey?.SecuredBonus ?? 0);
    private bool leaving, settled;
    private int panelChanged=-1;
    // 键盘、滑动和屏幕按钮统一在 UI 处理完后读取。暂停或继续的这一帧不扣能、不移动。
    public bool AcceptsControls => !leaving && !isGameOver && !isPaused &&
        panelChanged!=Time.frameCount && Trial?.Finished!=true;

    private void Awake()
    {
        Instance = this;
        Ledger = FestivalLedger.Load();
        Exercise = PracticeTicket.Enter();
        int course=PracticeTicket.EnterTrial();
        Time.timeScale = 1;
        Application.targetFrameRate = 120;
        AudioListener.volume = PlayerPrefs.GetFloat(SettingsManager.VOLUME_KEY,1);
        Player = FindObjectOfType<PlayerControlScript>();
        if (Player)
        {
            Blessings = Player.GetComponent<WindBlessings>();
            if (course>=0) Trial=new TimeTrialRun(course,Ledger.TrialRecord(course),Player.transform.position);
            Journey = new CommissionRun(Ledger,Player,transform,Exercise,Trial);
        }
        BestCoins = PlayerPrefs.GetInt(SettingsManager.HIGH_SCORE_KEY);
        BestMetres = PlayerPrefs.GetInt(BestDistanceKey);
    }

    private void Start()
    {
        // 首帧 HUD 尚无绘制深度，射线还无法区分技能按钮与道路。等首屏显示后再读取操作。
        panelChanged=Time.frameCount;
        if (Trial!=null)
        {
            // 竞速起点统一装备，尊重玩家选择的翼色。信物和正式委托进度只在无尽旅程生效。
            Blessings.GrantWard();
            Player.Glider.Dye(Ledger.Wing);
            Player.Glider.ChargeAtLeast(RunnerGlide.RushCost);
        }
        else if (Player) WindGoods.Prepare(Ledger,Blessings,Player.Glider);
        UIManager.Instance.UpdateCoinText(Coins);
    }

    private void Update()
    {
        // 物理碰撞可以先于本帧 Update 打开结算。只接受面板显示之后的快捷键。
        if (leaving || panelChanged==Time.frameCount) return;
        if (Trial!=null && Trial.Finished && !isGameOver)
        {
            if (Trial.Coast>=1) GameOver();
            return;
        }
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
        if (isPaused || isGameOver || leaving || Trial?.Finished==true) return;
        panelChanged=Time.frameCount;
        isPaused = true;
        Time.timeScale = 0;
        if (AudioManager.Instance) AudioManager.Instance.SetPaused(true);
        UIManager.Instance.SetPauseUI(true);
    }

    public void ResumeGame()
    {
        if (!isPaused || isGameOver || leaving) return;
        panelChanged=Time.frameCount;
        isPaused = false;
        Time.timeScale = 1;
        if (AudioManager.Instance) AudioManager.Instance.SetPaused(false);
        UIManager.Instance.SetPauseUI(false);
    }

    public void AddCoin(Vector3 position)
    {
        if (isGameOver || isPaused || leaving || Trial?.Finished==true) return;
        // 竞速不计星币分数，星辉改为加倍充能。无尽模式的双倍得分与逐风充能互不影响。
        int value=Blessings ? Blessings.Multiplier : 1;
        if (Trial==null)
        {
            Coins+=value;
            UIManager.Instance.UpdateCoinText(Coins);
        }
        if (Player && Player.Glider) Player.Glider.Collect(Trial!=null ? value : Journey?.Gifts?.Charge ?? 1);
        if (AudioManager.Instance) AudioManager.Instance.PlayCoin();
        if (EffectManager.Instance) EffectManager.Instance.PlayCoinEffect(position);
    }

    /// <summary>撞散路障额外得两枚星币，不为下一次能力充能。</summary>
    public void AddImpact(Vector3 position)
    {
        if (isGameOver || isPaused || leaving) return;
        if (Trial==null)
        {
            Coins+=2;
            UIManager.Instance.UpdateCoinText(Coins);
        }
        if (EffectManager.Instance) EffectManager.Instance.PlayCoinEffect(position);
        if (AudioManager.Instance) AudioManager.Instance.Impact();
    }

    public void GameOver()
    {
        if (isGameOver || isPaused || leaving) return;
        panelChanged=Time.frameCount;
        isGameOver = true;
        SaveRecords();
        if (AudioManager.Instance)
        {
            AudioManager.Instance.Finish(Trial!=null && Trial.Finished);
        }
        UIManager.Instance.ShowGameOverUI();
    }

    public void RestartGame() => Leave("Game1");
    public void ReturnToStartScene() => Leave("StartScene");

    private void Leave(string scene)
    {
        if (leaving) return;
        leaving = true;
        SaveRecords();
        if (Trial!=null)
        {
            if (scene=="Game1") PracticeTicket.Launch(Commission.None,Trial.Index);
            else PracticeTicket.BookmarkTrial(Trial.Index);
        }
        else if (Practicing)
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
        if (settled) return;
        settled = true;
        Journey?.SettleOnExit();
        if (Practicing) return;
        if (Trial!=null)
        {
            Trial.Settle(Ledger);
            return;
        }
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
