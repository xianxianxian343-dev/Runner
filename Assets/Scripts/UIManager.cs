using UnityEngine;
using UnityEngine.UI;

/// <summary>保留场景原有的 UI 接口，跑动 HUD 和两个弹层互斥。</summary>
public sealed class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }
    public Text coinText;
    public GameObject gameOverUI;
    public GameObject pausePanel;
    private WindHud hud;
    private WindPanels panels;

    private void Awake()
    {
        Instance = this;
        var player = FindObjectOfType<PlayerControlScript>();
        if (!player || !coinText) return;
        Canvas canvas = coinText.canvas;
        canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1;
        var ui = new WindUI(coinText.font);
        coinText.gameObject.SetActive(false);
        hud = new WindHud(canvas.transform,ui,player);
        coinText = hud.coins;
        panels = new WindPanels(canvas.transform,ui,player);
        gameOverUI.SetActive(false);
        pausePanel.SetActive(false);
    }

    private void LateUpdate()
    {
        hud?.Tick();
        panels?.Animate();
    }

    public void UpdateCoinText(int count)
    {
        if (hud != null) hud.Count(count);
        else if (coinText) coinText.text = count.ToString();
    }

    // 跑道回收由 TrackManager 管理。只在玩家实际进入新区时调用，避免预载提前报幕。
    public void EnterRegion(string name) => hud?.EnterRegion(name);

    public void ShowGameOverUI()
    {
        hud?.root.gameObject.SetActive(false);
        if (panels != null) panels.Open(true);
        else if (gameOverUI) gameOverUI.SetActive(true);
    }

    public void SetPauseUI(bool show)
    {
        hud?.root.gameObject.SetActive(!show);
        if (panels == null) { if (pausePanel) pausePanel.SetActive(show); return; }
        if (show) panels.Open(false);
        else panels.view.SetActive(false);
    }

    private void OnDestroy()
    {
        hud?.Dispose();
        if (Instance == this) Instance = null;
    }
}
