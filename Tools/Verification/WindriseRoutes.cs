#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class WindriseChecks
{
    // 资源采样率等静态条件由 WindRunnerBuild.Validate 检查。这里查入场后的实际分轨和音量，
    // 不要求批处理机有可用声卡，也不依赖音频线程和编辑器帧恰好同步。
    private static void CheckMusic(TrackManager.District? district = null)
    {
        var audio = AudioManager.Instance;
        Check(audio && audio.BGM && audio.BGM.clip && audio.BGM.loop,"场景没有循环配乐");
        if (!district.HasValue)
        {
            Check(audio.BGM.clip.name == "Morning" && audio.BGM.volume > 0,"起始页湖畔配乐未启用");
            return;
        }
        Check(Object.FindObjectOfType<TrackManager>().CurrentRegion == district,"练习与实际地区不符");
        var clips = new[] { audio.BGM.clip, audio.grove, audio.belfry };
        var voices = audio.BGM.GetComponents<AudioSource>();
        for (int i = 0; i < clips.Length; ++i)
        {
            var voice = voices.SingleOrDefault(v => v.clip == clips[i]);
            Check(voice && voice.enabled && voice.loop && voice.clip.loadState != AudioDataLoadState.Failed &&
                  (i == (int)district.Value ? voice.volume > 0 : voice.volume < .001f),
                  $"{district} 配乐分轨或混音错误 {clips[i].name}");
        }
        if (stage == Stage.FirstRun)
        {
            CheckChimes(audio);
            Debug.Log("WINDRISE AUDIO 四曲、五路琉璃音及两个采样率下全部 96 组和弦的首尾与回绕通过");
        }
    }

    private static void CheckChimes(AudioManager audio)
    {
        // 隔离工程里检查实际音源和运行时取音函数。无需打开系统音量，也不依赖硬件帧长。
        const BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
        var player = typeof(AudioManager).GetField("stars",instance)?.GetValue(audio);
        Check(player != null && audio.coin && audio.coin.name == "Wish","没有绑定星币琉璃音");
        var type = player.GetType();
        Check(type.GetField("clock",instance)?.GetValue(player) as AudioSource == audio.BGM,
              "星币未沿用动态配乐时钟");
        var voices = audio.ad.GetComponents<AudioSource>().Where(v => v.clip == audio.coin).ToArray();
        Check(voices.Length == 5 && voices.All(v => !v.loop && !v.playOnAwake && v.spatialBlend == 0),
              "拾币声部数量、循环或空间设置异常");

        // 与 pickups.py 的总谱校验互补。这里查采样位置转和弦时的取整以及跨循环的上下行。
        var sheet = type.Assembly.GetType("CoinNotes",true);
        var notes = (sbyte[])sheet.GetField("Notes").GetValue(null);
        int count = (int)sheet.GetField("ChordCount").GetRawConstantValue();
        int bpm = (int)sheet.GetField("BeatsPerMinute").GetRawConstantValue();
        Check(count == 96 && bpm == 120 && notes.Length == count*4,"星币分谱长度或拍速有误");
        var method = type.GetMethod("Interval",BindingFlags.NonPublic | BindingFlags.Static);
        var interval = (Func<int,int,int,int>)method.CreateDelegate(typeof(Func<int,int,int,int>));
        int[] phrase = { 0, 1, 2, 3, 2, 1 };
        foreach (int rate in new[] { 44100, 48000 })
        {
            int span = 120*rate/bpm;
            for (int chord=0; chord<count; chord++)
            for (int k=0; k<phrase.Length; k++)
            {
                int pitch = notes[chord*4+phrase[k]];
                Check(interval(chord*span,rate,k) == pitch &&
                      interval((chord+1)*span-1,rate,k) == pitch &&
                      interval((chord+count)*span,rate,k+phrase.Length) == pitch,
                      $"星币变调错位 {rate} Hz，第 {chord+1} 组，第 {k+1} 音");
            }
        }
    }

    private static void CheckSchedule()
    {
        // 一局跑满六圈与每圈结算后重新出发，看到的委托及镜像方向应完全相同。
        var ledger = new FestivalLedger();
        var trip = new CommissionSchedule(ledger);
        for (int lap = 0; lap < 6; ++lap)
        {
            var restart = new CommissionSchedule(ledger);
            for (int slot = 0; slot < CommissionRoute.LapSections; ++slot)
            {
                int section = lap * CommissionRoute.LapSections + slot;
                var route = trip.OnSection(section,out int half);
                int area = slot / 4;
                if (slot % 4 < 2 || area >= 3)
                {
                    Check(route.Kind == Commission.None,"普通路段误安排了委托");
                    continue;
                }
                int kinds = CommissionRoute.RegionKinds;
                var expected = WindCommission.Book[area * kinds + lap % kinds];
                var saved = restart.OnSection(slot,out int part);
                Check(route.Kind == expected.Kind && route.Region == area && route.Side == (lap % 2 == 0 ? 1 : -1) &&
                      route.Start == (section - half) * CommissionRoute.Tile && half == slot % 2 &&
                      saved.Kind == route.Kind && saved.Side == route.Side && part == half,
                      $"第 {lap + 1} 圈第 {slot + 1} 段委托轮换、分段或镜像异常");
                if (half == 1) ledger.Visit(area);
            }
        }
        Check(Enumerable.Range(0,3).All(region => ledger.Turn(region) == 0),"镜像轮换未回到起点");
        ledger.Mark(Commission.Post,Commendation.Perfect);
        ledger.Mark(Commission.Post,Commendation.Completed);
        Check(ledger.Stamp(Commission.Post) == Commendation.Perfect,"普通印章覆盖了完美印章");
        Debug.Log("WINDRISE SCHEDULE 三地六轮，跨段、镜像、重开与最高评价");
    }

    private static void CheckCollection()
    {
        var book = new FestivalLedger();
        int reward = System.Array.FindIndex(WindGoods.Shelf,x => x.Id == WindItem.Laureate);
        Check(reward >= 0,"商店中缺少九章花冠");
        for (int i=0; i<WindCommission.Book.Length; ++i)
        {
            Check(book.Stamps == i && !book.Owns(WindItem.Laureate) && !book.Exchange(reward),
                  "印章未集齐却能装备或购买九章花冠");
            var kind = WindCommission.Book[i].Kind;
            book.Mark(kind,Commendation.Completed);
            book.Mark(kind,Commendation.Perfect);
        }
        Check(book.Stamps == WindCommission.Book.Length && book.Owns(WindItem.Laureate) &&
              !book.Wearing(WindItem.Laureate),"不同委托集章后必须免费解锁且保留原翼色");
        Press("Help");
        Press("Journey Guide");
        Press("Core Guide");
        Press("Close Guide");
        Press("Open Journal");
        Press("Collection Reward");
        Check(!FindButton("Exchange").IsInteractable(),"新手在商店能立即领取集章翼色");
        Press("Close Market");
        Press("Close Journal");
    }

    private static void CheckGifts()
    {
        var gifts = new CircuitGifts();
        var dummy = new GameObject("祈愿逻辑测试");
        try
        {
            var ward = dummy.AddComponent<WindBlessings>();
            void Step(float x,float z) => gifts.Step(new Vector3(x,2.68f,z),2,ward);
            int gate = CircuitGifts.Gate;
            Step(-1.57f,gate-.2f);
            Step(-.93f,gate+.15f);
            Step(2,gate+.23f);
            Check(gifts.Active==CircuitGift.Energy && gifts.ChoiceCount==1 && gifts.Charge==2,
                  "飞行换道时应以跨线瞬间决定加成，经过后不能再次选择");
            gate += CircuitGifts.Lap;
            Step(0,gate-.1f);
            Step(0,gate+.1f);
            Check(gifts.Active==CircuitGift.Shelter && !ward.Shielded && gifts.Charge==1,"祈愿更替异常");
            float start = 2*CircuitGifts.Lap;
            foreach (int region in new[] {0,5,9})
            {
                float z = start+region*CommissionRoute.Tile;
                Step(0,z+.1f);
                Check(ward.Shielded,"守护未在区域起点补盾");
                if (region == 0)
                {
                    ward.Protect();
                    Step(0,z+.2f);
                    Check(!ward.Shielded,"破盾后在同一区域重复触发");
                }
            }
            gate += CircuitGifts.Lap;
            Step(2,gate-.1f);
            Step(2,gate+.1f);
            Check(gifts.Active==CircuitGift.Harvest && gifts.ChoiceCount==3 && gifts.Bonus==CircuitGifts.ExtraSeals,
                  "丰收奖励或祈愿次数异常");
        }
        finally { Object.DestroyImmediate(dummy); }
        Debug.Log("WINDRISE SCHEDULE 九章解锁、指南翻页、三路祈愿与防重复");
    }

    private static void CheckRoadScore()
    {
        // 固定种子覆盖禁用低门、禁用斜坡和不同篷车密度。跨段也保留上一拍两条路线的出口。
        int beats = 0, coaches = 0, ramps = 0;
        for (int seed = 0; seed < 64; ++seed)
        {
            var score = new RoadScore(seed);
            bool rollAllowed = (seed & 1) != 0, rampAllowed = (seed & 2) != 0;
            int guide = 0, safe = 0;
            float last = -10;
            bool ramp = false;
            for (int n = 0; n < 10 * CommissionRoute.LapSections; ++n)
            {
                int slot = n % CommissionRoute.LapSections;
                var area = slot < 5 ? TrackManager.District.City :
                           slot < 9 ? TrackManager.District.Forest : TrackManager.District.Ruins;
                score.Write(area,n,(seed % 6) * .2f,rollAllowed,rampAllowed);
                int cart = score.Coach;
                if (cart != RoadScore.Empty) ++coaches;
                Check(score.Entry == guide && cart != safe && cart != guide,"篷车切断了路段入口");
                foreach (var b in score.beats)
                {
                    string at = $"种子 {seed}，第 {n} 段 {b.z} 米";
                    float z = n * CommissionRoute.Tile + b.z;
                    Check(Mathf.Abs(b.lane) <= 1 && Mathf.Abs(b.bypass) <= 1 &&
                          Mathf.Abs(b.lane - guide) <= 1 && Mathf.Abs(b.bypass - safe) <= 1,
                          "跨两车道 " + at);
                    Check(b.wall != b.bypass && b.wall != b.lane && cart != b.lane && cart != b.bypass &&
                          (b.wall == RoadScore.Empty || Mathf.Abs(b.wall) <= 1 && b.wall != cart),
                          "路线与篷车或墙重叠 " + at);
                    bool skill = b.action == RoadScore.Step.Roll || b.action == RoadScore.Step.Leap ||
                                 b.action == RoadScore.Step.Ramp || b.action == RoadScore.Step.Bank;
                    Check((b.lane != b.bypass) == skill && (b.action != RoadScore.Step.Bank || b.bypass != 0),
                          "缺少连续绕行道 " + at);
                    Check(z - last >= 9 && b.z >= 7 && b.z <= 33,"障碍间距过短 " + at);
                    Check((rollAllowed || b.action != RoadScore.Step.Roll) &&
                          (rampAllowed || b.action != RoadScore.Step.Ramp) &&
                          (!ramp || b.action == RoadScore.Step.Rest),"坡后未留空或出现禁用动作 " + at);
                    ++beats;
                    guide = b.lane;
                    safe = b.bypass;
                    last = z;
                    ramp = b.action == RoadScore.Step.Ramp;
                    if (ramp) ++ramps;
                }
                Check(!ramp && score.Exit == guide,"末拍是斜坡或出口偏移");
            }
        }
        Check(coaches > 0 && ramps > 0,"未覆盖篷车或斜坡");
        Debug.Log($"WINDRISE SCORE 抽样 {beats} 拍，篷车 {coaches}，斜坡 {ramps}，两路连续");
    }
}
#endif
