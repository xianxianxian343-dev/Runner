using UnityEngine;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
    [Header("设置弹窗 UI 引用")]
    public GameObject settingsPanel;
    public Slider volumeSlider;
    public Text volumeValueText;
    public Text highScoreText;
    [System.NonSerialized] public Slider musicSlider;
    [System.NonSerialized] public Text musicValueText;

    // 旧存档的总音量和记录保持原键。配乐是独立的相对音量，不重复乘总音量。
    public const string VOLUME_KEY = "MasterVolume";
    public const string MUSIC_KEY = "Windrise.Music.v1";
    public const string HIGH_SCORE_KEY = "HighScore";

    internal event System.Action<WindTune, bool> TuneChanged;
    private WindTune selection;
    private bool silent;

    private void Start()
    {
        Application.targetFrameRate = 60;
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VOLUME_KEY, 1f));
        SyncControls();
    }

    // 主页会在 Start 中重建控件，打开时再同步一次。读取设置不会回写偏好。
    internal void SyncControls()
    {
        float master = AudioListener.volume;
        float music = Mathf.Clamp01(PlayerPrefs.GetFloat(MUSIC_KEY, 1f));
        if (volumeSlider) volumeSlider.SetValueWithoutNotify(master);
        if (musicSlider) musicSlider.SetValueWithoutNotify(music);
        if (volumeValueText) volumeValueText.text = Percent(master);
        if (musicValueText) musicValueText.text = Percent(music);
        if (highScoreText) highScoreText.text = "历史最高分：" + PlayerPrefs.GetInt(HIGH_SCORE_KEY, 0);
    }

    public void OpenSettingsPanel()
    {
        settingsPanel.SetActive(true);
        SyncControls();
        SelectTune(WindTune.Morning);
    }

    public void CloseSettingsPanel()
    {
        // 只保存音量。试听选择不带进下一局，也不覆盖主页曲目。
        if (AudioManager.Instance) AudioManager.Instance.Listen(WindTune.Morning);
        settingsPanel.SetActive(false);
        PlayerPrefs.Save();
    }

    public void OnVolumeChanged(float value)
    {
        // 让滑轨、百分比和真正的静音状态一致。读取历史音量时仍保留原值。
        value = Mathf.Round(Mathf.Clamp01(value)*100f)*.01f;
        if (volumeSlider) volumeSlider.SetValueWithoutNotify(value);
        AudioListener.volume = value;
        if (volumeValueText) volumeValueText.text = Percent(value);
        PlayerPrefs.SetFloat(VOLUME_KEY, value);
        ShowSelection();
    }

    public void OnMusicChanged(float value)
    {
        value = Mathf.Round(Mathf.Clamp01(value)*100f)*.01f;
        if (musicSlider) musicSlider.SetValueWithoutNotify(value);
        if (AudioManager.Instance) AudioManager.Instance.SetMusicVolume(value);
        if (musicValueText) musicValueText.text = Percent(value);
        PlayerPrefs.SetFloat(MUSIC_KEY, value);
        ShowSelection();
    }

    internal void SelectTune(WindTune tune)
    {
        var audio = AudioManager.Instance;
        if (!settingsPanel.activeSelf || !audio || !audio.Listen(tune)) return;
        selection = tune;
        ShowSelection(true);
    }

    private void ShowSelection(bool changed = false)
    {
        // 连续拖动滑杆时，只在进出静音状态时重绘曲目卡。
        bool muted = AudioListener.volume <= 0 || (musicSlider && musicSlider.value <= 0);
        if (!changed && silent == muted) return;
        silent = muted;
        TuneChanged?.Invoke(selection, silent);
    }

    private void Update()
    {
        if (!settingsPanel || !settingsPanel.activeSelf) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectTune(WindTune.Morning);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectTune(WindTune.Town);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectTune(WindTune.Grove);
        else if (Input.GetKeyDown(KeyCode.Alpha4)) SelectTune(WindTune.Belfry);
    }

    private static string Percent(float volume) => (volume>0 && volume<.005f ? "<1" : Mathf.RoundToInt(volume*100).ToString())+"%";
}
