using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// 单条赛程的最佳计时、已领的最高奖章及最快路线。在同一份账本内结算，
/// 防止重开、退出或重复按键分开发放同一枚奖章的首次奖励。
/// </summary>
[Serializable]
public sealed class TimeTrialRecord
{
    [SerializeField] private int best, rank;
    [SerializeField] private string trace;
    public int BestMs => best>=15000 && best<=120000 ? best : 0;
    public int Rank => Mathf.Clamp(rank,0,3);
    public static int Reward(int level) => level==3 ? 25 : level==2 ? 15 : level==1 ? 10 : 0;
    public static string Format(int ms) => ms>0 ? Clock(ms)+" 秒" : "暂无纪录";
    public static string Clock(int ms) => (ms*.001f).ToString("0.00",CultureInfo.InvariantCulture);

    internal int Save(int ms,int medal,List<Vector3> path)
    {
        if (BestMs==0 || ms<BestMs)
        {
            best=ms;
            trace=Pack(path);
        }
        int value=0;
        for (int i=Rank+1;i<=medal;i++) value+=Reward(i);
        rank=Mathf.Max(Rank,medal);
        return value;
    }

    // 每秒 25 个样本。横移与高度按毫米，路程按厘米，单点 6 字节。只在刷新纪录时打包。
    internal const int Hz=25;
    private const int Stride=6;

    private static string Pack(List<Vector3> path)
    {
        var bytes=new byte[path.Count*Stride];
        int offset=0;
        void Write(int v)
        {
            bytes[offset++]=(byte)(v&255);
            bytes[offset++]=(byte)((v>>8)&255);
        }
        foreach (var p in path)
        {
            Write(Mathf.RoundToInt(p.x*1000));
            Write(Mathf.RoundToInt(p.y*1000));
            Write(Mathf.RoundToInt(p.z*100));
        }
        return Convert.ToBase64String(bytes);
    }

    internal Vector3[] ReadPath()
    {
        // 回放损坏时保留个人纪录、奖章和风印，下次打破纪录会重新生成燕子的路径。
        if (BestMs==0 || string.IsNullOrEmpty(trace) || trace.Length>26000) return null;
        byte[] bytes;
        try { bytes=Convert.FromBase64String(trace); }
        catch (FormatException) { return null; }
        int count=bytes.Length/Stride;
        if (bytes.Length%Stride!=0 || Mathf.Abs(count-1-BestMs*.001f*Hz)>1.2f) return null;
        var points=new Vector3[count];
        for (int i=0;i<count;i++)
        {
            int j=i*Stride;
            float x=(short)(bytes[j]|bytes[j+1]<<8)*.001f;
            float y=(short)(bytes[j+2]|bytes[j+3]<<8)*.001f;
            float z=(bytes[j+4]|bytes[j+5]<<8)*.01f;
            if (Mathf.Abs(x)>4 || y<-.5f || y>9 || (i>0 && z<points[i-1].z)) return null;
            points[i]=new Vector3(x,y,z);
        }
        return points[0].z<.01f && Mathf.Abs(points[count-1].z-TimeTrialCourse.Length)<.02f ? points : null;
    }
}
