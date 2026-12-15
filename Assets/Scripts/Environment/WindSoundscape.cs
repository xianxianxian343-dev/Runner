using System;
using UnityEngine;

/// <summary>
/// 湖畔单独循环，跑道则沿着实际的分界线混入下个地区。仅保留两个播放通道，
/// 再次路过同一地区时从上次停下的采样点接着播放，不反复听见相同的一声鸟鸣。
/// </summary>
[DisallowMultipleComponent, RequireComponent(typeof(AudioManager))]
public sealed class WindSoundscape : MonoBehaviour
{
    [Serializable]
    public struct Layer
    {
        public AudioClip clip;
        [Range(0,1)] public float gain;
    }

    [Tooltip("主页留空。跑道按 TrackManager.District 的顺序放入三地声音。")]
    public TrackManager route;
    public Layer[] layers;
    [Range(1,12)] public float radius = 9;

    private sealed class Channel
    {
        public readonly AudioSource source;
        public int layer = -1;

        public Channel(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0;
            source.volume = 0;
            source.priority = 162;
        }

        public void Stop(int[] bookmarks)
        {
            if (layer < 0) return;
            bookmarks[layer] = source.timeSamples;
            layer = -1;
            source.Stop();
            source.clip = null;
        }

        public void Play(int index, Layer[] clips, int[] bookmarks, float weight)
        {
            var sound = clips[index];
            float volume = sound.gain * weight;
            if (layer == index)
            {
                if (!Mathf.Approximately(source.volume,volume)) source.volume = volume;
                return;
            }

            Stop(bookmarks);
            layer = index;
            source.clip = sound.clip;
            source.volume = volume;
            source.timeSamples = Mathf.Clamp(bookmarks[index],0,sound.clip.samples-1);
            source.Play();
        }

        public void SetPaused(bool value)
        {
            if (layer < 0) return;
            if (value) source.Pause();
            else source.UnPause();
        }
    }

    private int[] bookmarks;
    private Channel here, ahead;
    private float envelope;
    private float target = 1;
    private bool paused;

    private void Awake()
    {
        bookmarks = new int[layers.Length];
        here = new Channel(gameObject);
        if (route) ahead = new Channel(gameObject);
    }

    public void SetPaused(bool value)
    {
        paused = value;
        here.SetPaused(value);
        ahead?.SetPaused(value);
    }

    public void FadeAway() => target = 0;
    public void Finish() => target = .42f;

    private void LateUpdate()
    {
        if (paused) return;
        // 主音量统一由 AudioListener 控制，单独的包络只处理开场、出发和结算。
        envelope = Mathf.MoveTowards(envelope,target,Time.unscaledDeltaTime * 1.6f);
        if (!route)
        {
            here.Play(0,layers,bookmarks,envelope);
            return;
        }

        route.Surroundings(radius,out var previous,out var next,out float t);
        // 过了混合区后直接交换通道，避免把已在播放的下个地区重启一次。
        if (ahead.layer == (int)previous) (here,ahead) = (ahead,here);
        if (previous == next)
        {
            ahead.Stop(bookmarks);
            here.Play((int)previous,layers,bookmarks,envelope);
            return;
        }

        float phase = t * Mathf.PI * .5f;
        here.Play((int)previous,layers,bookmarks,envelope * Mathf.Cos(phase));
        ahead.Play((int)next,layers,bookmarks,envelope * Mathf.Sin(phase));
    }
}
