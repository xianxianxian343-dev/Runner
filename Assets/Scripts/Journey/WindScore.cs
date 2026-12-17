using UnityEngine;

/// <summary>
/// 三地共用一个小节时钟。三条分轨都是 48 小节，主旋律、低音和拍点对齐。
/// 换区只推音量，不重播前奏，哪怕连续冲刺也能保持同一拍。
/// </summary>
public sealed class WindScore
{
    // 取自三组母带叠加的实测响度。Tools/Score/verify.py 会连同音轨一起核对。
    private const float CityForest = .18f;
    private const float ForestRuins = .13f;
    private const float RuinsCity = .16f;

    private readonly AudioSource[] bands;
    private readonly TrackManager route;
    private readonly float gain;
    private float envelope, target = 1;
    private double startTime;
    private bool paused, pending;

    public WindScore(AudioSource town, AudioClip grove, AudioClip tower, TrackManager route)
    {
        this.route = route;
        gain = town.volume;
        // 顺序与 TrackManager.District 一致，复用场景里原来的配乐音源。
        bands = new[] { town, AddVoice(town,grove), AddVoice(town,tower) };
        foreach (var band in bands)
        {
            band.loop = true;
            band.volume = 0;
            band.spatialBlend = 0;
            band.priority = 32;
        }
        Schedule();
    }

    private static AudioSource AddVoice(AudioSource main, AudioClip clip)
    {
        var source = main.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = main.outputAudioMixerGroup;
        source.clip = clip;
        return source;
    }

    private void Schedule()
    {
        // 由音频线程在同一个采样点起拍，避开加载首段跑道的主线程耗时。
        startTime = AudioSettings.dspTime + .14;
        foreach (var band in bands) band.PlayScheduled(startTime);
    }

    private static float SharedPower(TrackManager.District first, TrackManager.District second)
    {
        // 接缝两侧顺序不影响结果。单区播放保持原电平。
        if (first == second) return 1f;
        if (first != TrackManager.District.Ruins && second != TrackManager.District.Ruins)
            return CityForest;
        return first == TrackManager.District.City || second == TrackManager.District.City
            ? RuinsCity : ForestRuins;
    }

    public void Mix(float musicGain = 1f)
    {
        if (paused || !route) return;
        envelope = Mathf.MoveTowards(envelope,target,Time.unscaledDeltaTime * 2.4f);
        route.Surroundings(11, out var from, out var to, out float progress);
        float b = Mathf.SmoothStep(0,1,progress);
        float a = 1 - b;
        // 低音、部分竖琴和鼓点同相，其他声部独立。用每一对的共享能量补偿中点，
        // 只调增益，保持静音分轨和星币取音所用的采样位置同步向前。
        float power = a*a + b*b + 2f*a*b*SharedPower(from,to);
        float volume = gain * musicGain * envelope / Mathf.Sqrt(power);
        for (int i=0; i<bands.Length; i++)
        {
            float weight = (i == (int)from ? a : 0) + (i == (int)to ? b : 0);
            float level = volume * weight;
            if (!Mathf.Approximately(bands[i].volume,level)) bands[i].volume = level;
        }
    }

    public void Finish() => target = .42f;

    public void SetPaused(bool state)
    {
        if (paused == state) return;
        paused = state;
        if (paused)
        {
            // 起跑立刻暂停时，尚未执行的 DSP 预约需取消。恢复后一起重新预约。
            pending = AudioSettings.dspTime < startTime;
            foreach (var band in bands)
                if (pending) band.Stop();
                else band.Pause();
        }
        else if (pending) Schedule();
        else foreach (var band in bands) band.UnPause();
    }
}
