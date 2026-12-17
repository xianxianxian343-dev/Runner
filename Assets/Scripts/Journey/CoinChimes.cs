using UnityEngine;

/// <summary>连续星币沿当下的和弦奏出一串琉璃音。得分直接结算，铃声始终随拾取触发。</summary>
internal sealed class CoinChimes
{
    // 左右手依次上行到最高音，再回落。停顿超过半秒就从低音重新起句。
    private static readonly int[] Phrase = { 0, 1, 2, 3, 2, 1 };
    private readonly AudioSource[] voices = new AudioSource[5];
    private readonly AudioSource clock;
    private readonly float gain;
    private int next, step;
    private double last = -1;

    public CoinChimes(AudioSource effects, AudioClip note, AudioSource music)
    {
        gain = effects.volume;
        clock = music;
        // 最低的升 F 播放约 0.365 秒。五路轮流承接余音，调音时不会改变上一枚的音高。
        for (int i = 0; i < voices.Length; ++i)
        {
            var source = effects.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.outputAudioMixerGroup = effects.outputAudioMixerGroup;
            source.clip = note;
            voices[i] = source;
        }
    }

    internal static int Interval(int samples, int frequency, int step)
    {
        // 两拍换一组音。三地共用采样位置，静音、跨区和循环时仍可读到同一份分谱。
        long elapsed = (long)samples * CoinNotes.BeatsPerMinute;
        int bar = (int)(elapsed / (120L * frequency) % CoinNotes.ChordCount);
        return CoinNotes.Notes[bar*4 + Phrase[step%Phrase.Length]];
    }

    public void Pick()
    {
        // 引风之羽、冲刺会在同一物理步带回多枚。只合并极密的声音，连续段适当收弱。
        double now = Time.timeAsDouble;
        double gap = now - last;
        if (gap < .076) return;
        if (gap > .52) step = 0;
        last = now;
        int shift = clock && clock.clip ? Interval(clock.timeSamples,clock.clip.frequency,step) : 0;
        var voice = voices[next];
        voice.pitch = Mathf.Pow(2,shift / 12f);
        voice.volume = gain * (gap > .32 ? .245f : gap > .14 ? .204f : .162f);
        voice.Play();
        next = (next + 1) % voices.Length;
        step = (step + 1) % Phrase.Length;
    }

    public void SetPaused(bool pause)
    {
        foreach (var voice in voices)
            if (pause) voice.Pause();
            else voice.UnPause();
    }
}
