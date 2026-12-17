using UnityEngine;

// 首项沿用标题页音源，其余三项和游戏内的区域顺序一致。
public enum WindTune { Morning, Town, Grove, Belfry }

/// <summary>
/// 标题页试听席。主页始终持有《湖边的晨信》，离开它时暂停，回来后原位续播。
/// 三首跑道乐曲共用一个试听音源，频繁点选也不会叠音或增加音源数量。
/// </summary>
public sealed class WindAlbum
{
    private readonly AudioSource home, preview;
    private readonly AudioClip[] tunes;
    private WindTune current, requested;
    private float envelope = 1;

    private AudioSource Playing => current == WindTune.Morning ? home : preview;

    public WindAlbum(AudioSource home, AudioClip town, AudioClip grove, AudioClip belfry)
    {
        this.home = home;
        tunes = new[] { home.clip, town, grove, belfry };
        preview = home.gameObject.AddComponent<AudioSource>();
        preview.playOnAwake = false;
        preview.outputAudioMixerGroup = home.outputAudioMixerGroup;
        preview.loop = true;
        preview.spatialBlend = 0;
        preview.volume = 0;
    }

    public bool Select(WindTune tune)
    {
        if ((uint)tune >= tunes.Length || !tunes[(int)tune]) return false;
        requested = tune;
        return true;
    }

    public void Mix(float gain)
    {
        // 淡出途中只记最后的选择。点回正在播放的曲目时直接淡入，保留进度。
        float delta = Mathf.Min(Time.unscaledDeltaTime, .05f);
        envelope = Mathf.MoveTowards(envelope, current == requested ? 1 : 0, delta / .16f);
        var source = Playing;
        float level = gain * Mathf.SmoothStep(0, 1, envelope);
        if (!Mathf.Approximately(source.volume, level)) source.volume = level;
        if (current == requested || envelope > 0) return;

        if (current == WindTune.Morning) home.Pause();
        else preview.Stop();

        current = requested;
        if (current == WindTune.Morning)
        {
            preview.clip = null;
            home.UnPause();
        }
        else
        {
            preview.clip = tunes[(int)current];
            preview.Play();
        }
    }

    public void SetPaused(bool paused)
    {
        if (paused) Playing.Pause();
        else Playing.UnPause();
    }
}
