using UnityEngine;

/// <summary>主页演奏湖畔主题，跑道按区域混合三支乐队。动作、委托和翻页各有提示音。</summary>
public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("场景音源")]
    public AudioSource BGM;
    public AudioSource ad;
    [Header("跑道配乐与委托")]
    [Tooltip("主页用于试听。跑道直接使用 BGM 已绑定的蒙德城曲目。")]
    public AudioClip town;
    public AudioClip grove, belfry;
    public AudioClip questStart, questHit, questDone, questPerfect;
    [Header("星币与动作")]
    public AudioClip coin, leap, tumble, soar, silk, arrive;
    [Header("道具")]
    public AudioClip feather, shield, twins, shatter;

    [Header("手记与出发")]
    public AudioClip pageOpen, pageClose, depart;
    private AudioSource paper;
    private WindAlbum album;
    private float titleVolume, departure = 1;
    private float musicGain;
    public float MusicVolume { get; private set; }
    private CoinChimes stars;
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
        musicGain = MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SettingsManager.MUSIC_KEY,1));
        if (BGM && BGM.clip && (!ambience || !ambience.route))
        {
            // 开场前应用上次的配乐音量，避免静音玩家重返主页听见一小段前奏。
            titleVolume = BGM.volume;
            BGM.volume = titleVolume * musicGain;
            album = new WindAlbum(BGM, town, grove, belfry);
        }
    }

    private void Start()
    {
        if (BGM && BGM.clip && ambience && ambience.route && grove && belfry)
        {
            score = new WindScore(BGM, grove, belfry, ambience.route);
            if (paused) score.SetPaused(true);
        }
        if (ad && coin && ambience && ambience.route) stars = new CoinChimes(ad,coin,BGM);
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

    public void SetMusicVolume(float value) => MusicVolume = Mathf.Clamp01(value);

    public bool Listen(WindTune tune) => album != null && album.Select(tune);

    private void LateUpdate()
    {
        if (paused) return;
        // 独立的配乐增益不改变翻页、动作和环境声。滑块大幅跳动时也留一道短渐变。
        musicGain = Mathf.MoveTowards(musicGain, MusicVolume, Time.unscaledDeltaTime * 14);
        album?.Mix(titleVolume * musicGain * departure);
        score?.Mix(musicGain);
    }

    private void Play(AudioClip sample,float volume)
    {
        if (ad && sample && !paused) ad.PlayOneShot(sample, volume);
    }

    public void PlayCoin()
    {
        if (paused) return;
        stars?.Pick();
    }

    public void Jump() => Play(leap,.238f);
    public void Roll() => Play(tumble,.228f);
    private void Outfit() => Play(silk,.36f);
    private void Wings() => Play(soar,.453f);
    private void Dash() => Play(soar,.32f);
    public void BeginCommission() => Play(questStart,.32f);
    public void Stamp() => Play(questHit,.23f);
    public void CompleteCommission(bool perfect) => Play(perfect ? questPerfect : questDone,perfect ? .35f : .33f);
    public void Impact() => Play(shatter,.22f);
    private void Break() => Play(shatter,.40f);

    private void Pickup(TreasureKind kind)
    {
        switch (kind)
        {
            case TreasureKind.WindFeather: Play(feather,.386f); break;
            case TreasureKind.CrystalWard: Play(shield,.398f); break;
            case TreasureKind.TwinStars: Play(twins,.382f); break;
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
        // 试听刚关闭就出发时，切曲和加载的淡出可以同时工作。
        if (album == null && BGM) titleVolume = BGM.volume;
        if (ambience) ambience.FadeAway();
        InterfaceCue(depart,.29f);
    }

    public void DepartureProgress(float progress)
    {
        // 让乐声跟着进度条淡出。读盘慢或等待激活时，音乐也能保持到行程接近就绪。
        float t = Mathf.InverseLerp(.04f,.94f,progress);
        departure = 1 - Mathf.SmoothStep(0,1,t);
        if (album == null && BGM) BGM.volume = titleVolume * departure;
    }

    public void Finish(bool crossedLine=false)
    {
        if (ambience) ambience.Finish();
        if (score != null) score.Finish();
        else if (album != null) departure = .42f;
        else if (BGM) BGM.volume *= .42f;
        if (crossedLine) Play(questPerfect,.4f);
        else Play(arrive,.45f);
    }

    public void SetPaused(bool state)
    {
        if (paused == state) return;
        TurnPage(state);
        paused = state;
        if (ambience) ambience.SetPaused(state);
        if (score != null) score.SetPaused(state);
        else if (album != null) album.SetPaused(state);
        else if (BGM)
        {
            if (state) BGM.Pause();
            else BGM.UnPause();
        }
        stars?.SetPaused(state);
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
