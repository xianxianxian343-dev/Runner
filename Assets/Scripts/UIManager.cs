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
    }

    private void LateUpdate() => hud?.Tick();

    public void UpdateCoinText(int count)
    {
        if (hud != null) hud.Count(count);
        else if (coinText) coinText.text = count.ToString();
    }

    public void ShowGameOverUI()
    {
        hud?.root.gameObject.SetActive(false);
        if (gameOverUI) gameOverUI.SetActive(true);
    }

    public void SetPauseUI(bool show)
    {
        hud?.root.gameObject.SetActive(!show);
        if (pausePanel) pausePanel.SetActive(show);
    }

    private void OnDestroy()
    {
        hud?.Dispose();
        if (Instance == this) Instance = null;
    }
}
