using UnityEngine;

/// <summary>主页演奏湖畔主题，跑道按区域混合三支乐队。动作、委托和翻页各有提示音。</summary>
public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("场景音源")]
    public AudioSource BGM;
    public AudioSource ad;
    [Header("跑道配乐与委托")]
    public AudioClip grove, belfry;
    public AudioClip questStart, questHit, questDone, questPerfect;
    [Header("星币与动作")]
    public AudioClip coin, leap, tumble, soar, silk, arrive;
    [Header("道具")]
    public AudioClip feather, shield, twins, shatter;

    [Header("手记与出发")]
    public AudioClip pageOpen, pageClose, depart;
    private AudioSource paper;
    private float titleVolume;
    private float lastCoin = -1;
    private TravelerWardrobe wardrobe;
    private WindBlessings effects;
    private RunnerGlide glider;
    private bool paused;
    private WindSoundscape ambience;
    private WindScore score;

    private void Awake()
    {
        Instance = this;
        ambience = GetComponent<WindSoundscape>();
        // 暂停时保留动作音效原播放位置。翻页使用单独通道，音量仍经过全局音量设置。
        paper = gameObject.AddComponent<AudioSource>();
        paper.playOnAwake = false;
        paper.spatialBlend = 0;
        AudioListener.volume = PlayerPrefs.GetFloat(SettingsManager.VOLUME_KEY,1);
    }

    private void Start()
    {
        if (BGM && BGM.clip && ambience && ambience.route && grove && belfry)
        {
            score = new WindScore(BGM, grove, belfry, ambience.route);
            if (paused) score.SetPaused(true);
        }
        wardrobe = FindObjectOfType<TravelerWardrobe>();
        if (wardrobe) wardrobe.Changed += Outfit;
        glider = FindObjectOfType<RunnerGlide>();
        if (glider)
        {
            glider.Launched += Wings;
            glider.Rushed += Dash;
        }
        effects = FindObjectOfType<WindBlessings>();
        if (effects)
        {
            effects.Picked += Pickup;
            effects.Shattered += Break;
        }
    }

    private void LateUpdate() => score?.Mix();

    private void Play(AudioClip sample,float volume)
    {
        if (ad && sample && !paused) ad.PlayOneShot(sample, volume);
    }

    public void PlayCoin()
    {
        // 引风之羽可能一帧吸来数枚星币。只合并提示音，分数和粒子仍逐枚结算。
        if (Time.time - lastCoin < .063f) return;
        lastCoin = Time.time;
        Play(coin,.32f);
    }

    public void Jump() => Play(leap,.30f);
    public void Roll() => Play(tumble,.29f);
    private void Outfit() => Play(silk,.36f);
    private void Wings() => Play(soar,.56f);
    private void Dash() => Play(soar,.37f);
    public void BeginCommission() => Play(questStart,.32f);
    public void Stamp() => Play(questHit,.23f);
    public void CompleteCommission(bool perfect) => Play(perfect ? questPerfect : questDone,perfect ? .35f : .33f);
    public void Impact() => Play(shatter,.22f);
    private void Break() => Play(shatter,.40f);

    private void Pickup(TreasureKind kind)
    {
        switch (kind)
        {
            case TreasureKind.WindFeather: Play(feather,.49f); break;
            case TreasureKind.CrystalWard: Play(shield,.47f); break;
            case TreasureKind.TwinStars: Play(twins,.46f); break;
        }
    }

    public void Trade(bool purchased) => InterfaceCue(purchased ? twins : silk,purchased ? .30f : .22f);
    public void TurnPage(bool opening) => InterfaceCue(opening ? pageOpen : pageClose, .21f);

    private void InterfaceCue(AudioClip clip, float volume)
    {
        if (!clip) return;
        // 连续开合时只保留最后一次反馈，避免叠出一串过响的铃声。
        paper.clip = clip;
        paper.volume = volume;
        paper.Play();
    }

    public void BeginDeparture()
    {
        titleVolume = BGM ? BGM.volume : 0;
        if (ambience) ambience.FadeAway();
        InterfaceCue(depart,.29f);
    }

    public void DepartureProgress(float progress)
    {
        // 让乐声跟着进度条淡出。读盘慢或等待激活时，音乐也能保持到行程接近就绪。
        float t = Mathf.InverseLerp(.04f,.94f,progress);
        if (BGM) BGM.volume = titleVolume * (1-Mathf.SmoothStep(0,1,t));
    }

    public void Finish()
    {
        if (ambience) ambience.Finish();
        if (score != null) score.Finish();
        else if (BGM) BGM.volume *= .42f;
        Play(arrive,.45f);
    }

    public void SetPaused(bool state)
    {
        if (paused == state) return;
        TurnPage(state);
        paused = state;
        if (ambience) ambience.SetPaused(state);
        if (score != null) score.SetPaused(state);
        else if (BGM)
        {
            if (state) BGM.Pause();
            else BGM.UnPause();
        }
        if (!ad) return;
        if (state) ad.Pause();
        else ad.UnPause();
    }

    private void OnDestroy()
    {
        if (wardrobe) wardrobe.Changed -= Outfit;
        if (glider)
        {
            glider.Launched -= Wings;
            glider.Rushed -= Dash;
        }
        if (effects)
        {
            effects.Picked -= Pickup;
            effects.Shattered -= Break;
        }
        if (Instance == this) Instance = null;
    }
}
