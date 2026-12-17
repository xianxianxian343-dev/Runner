using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>使用当前已打开的场景，临时附加其他场景。校验不修改或保存场景。</summary>
public static class WindRunnerBuild
{
    private const string Menu = "工具/风起蒙德/";
    private const string Home = "Assets/Scenes/StartScene.unity";
    private const string Road = "Assets/Scenes/Game1.unity";

    private static void Check(bool ok, string subject)
    {
        if (!ok) throw new InvalidOperationException("风起蒙德校验失败 · " + subject);
    }

    private static T Only<T>(Scene scene) where T : Component
    {
        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
        Check(all.Length == 1, $"{scene.name} 需要一个 {typeof(T).Name}，找到 {all.Length} 个");
        return all[0];
    }

    private static void Inspect(string path, Action<Scene> verify)
    {
        var scene = SceneManager.GetSceneByPath(path);
        bool keepListed = scene.IsValid();
        bool loadedHere = !scene.isLoaded;
        if (loadedHere) scene = EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
        try
        {
            var audio = Only<AudioManager>(scene);
            Check(audio.BGM && audio.BGM.clip && audio.ad && audio.silk, scene.name + " 配乐与换装音效");
            var air = Only<WindSoundscape>(scene);
            bool home = path == Home;
            // 三条跑道曲长度必须逐采样一致，否则每次循环都会错开一些拍子。
            var score = home ? new[] {audio.BGM.clip, audio.town, audio.grove, audio.belfry} :
                new[] {audio.BGM.clip, audio.grove, audio.belfry};
            Check(audio.BGM.loop && audio.BGM.playOnAwake == home && score.All(c => c &&
                  c.loadType == AudioClipLoadType.CompressedInMemory && c.preloadAudioData &&
                  c.frequency == 44100 && c.channels == 2 && c.samples == 96*44100) &&
                  score.Select(c => c.name).SequenceEqual(home ? new[] {"Morning","Town","Grove","Belfry"} :
                  new[] {"Town","Grove","Belfry"}), scene.name + " 原创配乐、采样长度和启动方式");
            Check(home || (audio.questStart && audio.questHit && audio.questDone && audio.questPerfect),
                  "委托起始、命中、完成与完美提示音");
            Check(audio.pageOpen && audio.pageClose && (!home || audio.depart), scene.name + " 手记与出发提示音");
            Check(air.gameObject == audio.gameObject && (home ? !air.route : air.route == Only<TrackManager>(scene)) &&
                  air.layers.Length == (home ? 1 : 3) && air.layers.All(layer => layer.clip &&
                  layer.clip.channels == 2 && layer.clip.frequency == 48000 && layer.gain > 0 &&
                  layer.clip.loadType == AudioClipLoadType.CompressedInMemory) &&
                  air.layers.Select(l => l.clip.name).SequenceEqual(home ? new[] {"Lake"} :
                  new[] {"City","Forest","Ruins"}),scene.name + " 独立声场与区域顺序");
            verify(scene);
        }
        finally
        {
            if (loadedHere) EditorSceneManager.CloseScene(scene,!keepListed);
        }
    }

    private static void CheckModel(TravelerModel actor)
    {
        Check(actor && actor.body && actor.body.sharedMesh && actor.GetComponent<Animator>(), "荧的骨架与网格");
        var model = actor.body;
        string name = actor.displayName;
        Check(model.bones.Length > 0 && model.bones.All(b => b), name + " 骨骼引用");
        Check(model.sharedMaterials.Length == model.sharedMesh.subMeshCount &&
              model.sharedMaterials.All(m => m && m.shader && !ShaderUtil.ShaderHasError(m.shader)), name + " 材质");
        var names = Enum.GetNames(typeof(TravelerMotion));
        Check(actor.clips.Length == names.Length, name + " 动作数量");
        // 片段下标直接由 TravelerMotion 寻址，顺序错误时也要中止构建。
        for (int i = 0; i < names.Length; i++)
        {
            AnimationClip clip = actor.clips[i];
            var action = (TravelerMotion)i;
            bool loop = TravelerModel.Loops(action);
            Check(clip && clip.name == names[i] && clip.length > 0 && clip.isLooping == loop,
                  $"{name} 动作 {i} 应为 {names[i]}，循环 {loop}");
        }
        Debug.Log($"校验通过 · {name}，{actor.clips.Length} 段动画，{model.bones.Length} 根蒙皮骨骼");
    }

    private static void CheckPickup(TreasurePickup pickup, TreasureKind kind)
    {
        string tag = kind == TreasureKind.StarCoin ? "Coin" : "Item";
        Check(pickup && pickup.kind == kind && pickup.art && pickup.CompareTag(tag) &&
              pickup.TryGetComponent<BoxCollider>(out var box) && box.enabled && box.isTrigger &&
              pickup.art.GetComponentInChildren<MeshFilter>(true), kind + " 拾取范围、标签与显示网格");
    }

    private static void CheckGround(GameObject road, PlayerControlScript pilot)
    {
        var floors = road.GetComponentsInChildren<BoxCollider>(true)
            .Where(c => !c.isTrigger && c.gameObject.layer == LayerMask.NameToLayer("Ground")).ToArray();
        Check(floors.Length == 1 && floors[0].enabled,road.name + " 需要一段启用的地面碰撞");
        var floor = floors[0];
        for (var t=floor.transform; t && t!=road.transform; t=t.parent)
            Check(t.gameObject.activeSelf,road.name + " 的路面节点被关闭");
        Check((pilot.groundLayer.value & (1 << floor.gameObject.layer)) != 0, "玩家的落地层不包含路面");

        // 预制体未放入物理世界，直接把路面的四个采样角变换至碰撞盒空间。
        // 盒子是凸体。四角和表面高度都满足约束，换道途中也会有连续的支撑。
        var root = road.transform;
        var local = root.worldToLocalMatrix * floor.transform.localToWorldMatrix;
        var half = floor.size * .5f;
        Vector3 top = local.MultiplyPoint3x4(floor.center + Vector3.up*half.y);
        Vector3 normal = local.MultiplyVector(Vector3.up).normalized;
        Check(Mathf.Abs(top.y)<.025f && Vector3.Dot(normal,Vector3.up)>.99999f,
              road.name + " 路面需要水平，顶面高度误差不得超过 2.5 厘米");
        var inverse = local.inverse;
        for (int i=0; i<4; i++)
        {
            float x = ((i&1)==0 ? -1 : 1)*(pilot.laneWidth+.25f);
            float z = (i&2)==0 ? .003f : 39.997f;
            Vector3 delta = inverse.MultiplyPoint3x4(new Vector3(x,top.y,z))-floor.center;
            Check(Mathf.Abs(delta.x)<=half.x && Mathf.Abs(delta.z)<=half.z,road.name + " 未覆盖三道全长");
        }
    }

    private static void CheckHorizon(Scene scene, TrackManager track)
    {
        // 取本场景的雾参数。编辑器可能正打开主页，检查完仍保留原活动场景。
        var original = SceneManager.GetActiveScene();
        try
        {
            if (scene != original) Check(SceneManager.SetActiveScene(scene),"无法读取跑道场景的远景设置");
            var camera = Only<RunnerCamera>(scene);
            float margin = (track.activeTrackCount-1)*40-track.recycleBuffer;
            Check(track.recycleBuffer >= Mathf.Max(Only<WindSoundscape>(scene).radius, camera.distance+2.6f+1.34f),
                  "回收缓冲需要覆盖相机后退和环境声过渡范围");
            Check(camera.GetComponent<Camera>().farClipPlane >= margin && RenderSettings.fog &&
                  RenderSettings.fogMode == FogMode.Linear && RenderSettings.fogEndDistance+5 <= margin &&
                  RenderSettings.fogStartDistance < RenderSettings.fogEndDistance,
                  "新段应在雾层远端之外铺设，远裁切面须覆盖可用视野");
        }
        finally
        {
            if (scene != original && original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
        }
    }

    private static void CheckArt(GameObject prefab, MeshRenderer body)
    {
        // 只数渲染器无法发现首次导入时丢失的子网格。按每个部件核对网格与材质，
        // 也让错误信息直接指出需修复的预制体和节点。
        Check(body, prefab.name + " 缺少渲染器");
        string label = prefab.name + " / " + body.name;
        var filter = body.GetComponent<MeshFilter>();
        Mesh mesh = filter ? filter.sharedMesh : null;
        Check(mesh && mesh.vertexCount > 0 && mesh.subMeshCount > 0 && mesh.GetIndexCount(0) > 0,
              label + " 缺少可绘制网格");
        var materials = body.sharedMaterials;
        Check(materials.Length >= mesh.subMeshCount && materials.All(m => m && m.shader &&
              m.shader.name != "Hidden/InternalErrorShader" && !ShaderUtil.ShaderHasError(m.shader)),
              label + " 缺少材质或着色器编译失败");
    }

    // 委托与祈愿路标由运行时代码创建，单看场景引用查不到丢失的图集、材质和目录编号。
    private static void CheckFestival()
    {
        var plate = Resources.Load<Texture2D>("Festival");
        Check(plate && plate.width == 2048 && plate.height == 2048, "风花纪行图集");
        var icons = Enum.GetValues(typeof(FestivalArt)).Cast<FestivalArt>().Select(FestivalIcons.UV).ToArray();
        Check(icons.Length == 25 && icons.Distinct().Count() == icons.Length &&
              icons.All(r => r.width > 0 && r.height > 0 && r.xMin >= 0 && r.yMin >= 0 &&
                             r.xMax <= 1 && r.yMax <= 1), "商店与路标图章采样范围");
        foreach (var key in new[] {"Signet","GaleSilk"})
        {
            var paint = Resources.Load<Material>(key);
            Check(paint && paint.shader && !ShaderUtil.ShaderHasError(paint.shader), key+" 材质和着色器");
        }
        var jobs = WindCommission.Book;
        Check(jobs.Length == 3*CommissionRoute.RegionKinds && jobs.Select((j,i) =>
              (int)j.Kind == i+1 && j.Goal > 0 && j.Goal <= j.Perfect && j.Perfect <= j.Full &&
              (uint)j.Icon < icons.Length && !string.IsNullOrEmpty(j.Rules)).All(ok => ok),
              "委托编号、图章和完成条件");
        // 固定赛程不依赖轮换种子。每区一项，三次比赛能覆盖全册，奖章线按百分秒结算。
        var trials=TimeTrialCourse.All;
        Check(trials.Length==3 && trials.Select(c=>c.Seed).Distinct().Count()==trials.Length &&
              trials.All(c=>!string.IsNullOrEmpty(c.Name) && (uint)c.Icon<icons.Length &&
                  c.SilverMs>c.GoldMs && c.GoldMs>0 && c.GoldMs%10==0 && c.SilverMs%10==0 &&
                  c.Stops.Length==3 && c.Stops.Select((job,index)=>job!=Commission.None &&
                      ((int)job-1)/CommissionRoute.RegionKinds==index).All(ok=>ok)) &&
              trials.SelectMany(c=>c.Stops).Distinct().Count()==jobs.Length,
              "追风竞速的赛程、奖章时间与地区委托");
        var shelf = WindGoods.Shelf;
        Check(shelf.Length == Enum.GetValues(typeof(WindItem)).Length &&
              shelf.Select(item => item.Id).Distinct().Count() == shelf.Length &&
              shelf.All(item => (uint)item.Art < icons.Length && item.Price >= 0) &&
              shelf[shelf.Length-1].Id == WindItem.Laureate, "商店条目、价格与集章奖励");
    }

    private static void CheckRoad(Scene scene, TravelerModel[] outfits)
    {
        var pilot = Only<PlayerControlScript>(scene);
        var wardrobe = pilot.GetComponent<TravelerWardrobe>();
        Check(wardrobe && wardrobe.outfits.SequenceEqual(outfits), "主页与对局的衣装顺序不一致");
        Check(pilot.traveler && pilot.traveler.body.sharedMesh == outfits[0].body.sharedMesh, "出生衣装");
        Check(Only<RunnerCamera>(scene).target == pilot.transform, "跟拍镜头");
        Check(pilot.GetComponent<WindBlessings>()?.ward, "护盾外观");
        var glide = Only<RunnerGlide>(scene);
        var wings = glide.wingPrefab;
        Check(wings && wings.left && wings.right && wings.left != wings.right, "左右翼骨");
        Check(glide.cost == RunnerGlide.RushCost*2 && new[] {wings.left, wings.right}.All(half =>
              half.GetComponentsInChildren<MeshRenderer>(true).Any(part => part.sharedMaterial &&
              part.sharedMaterial.HasProperty("_Dye") && !ShaderUtil.ShaderHasError(part.sharedMaterial.shader))),
              "左右翼片染色与破风能量");
        CheckFestival();
        var track = Only<TrackManager>(scene);
        var roads = track.trackPrefabs;
        Check(track.player == pilot.transform && roads.Length == 13 &&
              track.activeTrackCount == 7 && roads.Distinct().Count() == roads.Length &&
              track.forestStart == 5 && track.ruinsStart == 9, "三地十三段跑道与在场数量");
        for (int i=0; i<roads.Length; i++)
        {
            var road = roads[i];
            Check(road && road.name.StartsWith($"Track_{i+1:D2}_") && road.transform.Find("Obstacles")
                  && road.transform.Find("Coins"), $"第 {i+1} 段名称、机关与星币锚点");
            CheckGround(road,pilot);
            if (i < track.forestStart)
            {
                var batch = road.GetComponent<StreetBatch>();
                Check(batch && batch.bodies.Length > 0 && batch.sources.Length > 0 &&
                      batch.sources.All(key => track.GetComponent<WindCity>().palette.Any(p => p.source == key)),
                      road.name+" 的街景合批和材质索引");
                foreach (var body in batch.bodies) CheckArt(road,body);
            }
            else
            {
                // 野外生成器分别创建路面、地貌、植被和光效。自加的装饰也要有有效引用。
                var views = road.GetComponentsInChildren<MeshRenderer>(true);
                Check(views.Length >= 4, road.name+" 缺少野外景观部件");
                foreach (var body in views) CheckArt(road,body);
            }
            var tip = road.transform.Find("EndPoint");
            Check(tip && (tip.localPosition - Vector3.forward * 40).sqrMagnitude < 1e-6f,
                  road.name + " 的拼接点须正对前方 40 米");
        }
        Check(track.streetDecorations.Length == track.forestStart &&
              track.streetDecorations.Select((trim,i) => trim && trim.name == roads[i].name.Replace("Track_","Trim_")
                  && trim.GetComponentsInChildren<Collider>(true).Length == 0 &&
                  trim.GetComponentsInChildren<MeshRenderer>(true).Length == 3).All(ok => ok),
              "城内五段附加景物不应携带碰撞体");
        foreach (var trim in track.streetDecorations)
            foreach (var body in trim.GetComponentsInChildren<MeshRenderer>(true)) CheckArt(trim,body);
        CheckHorizon(scene,track);
        var city = Only<WindCity>(scene);
        Check(city.landscape && !ShaderUtil.ShaderHasError(city.landscape) && city.palette.Length > 0, "跑道材质");
        var spawner = Only<TrackContentGenerator>(scene);
        Check(spawner.player == pilot.transform && Mathf.Approximately(spawner.laneWidth,pilot.laneWidth),
              "障碍生成器与玩家的车道对齐");
        Check(spawner.overheadBeamPrefab && spawner.woodenRampPrefab && spawner.movingCarriagePrefab &&
              spawner.wideLowBarrierPrefab && spawner.lowObstacles.Length > 0 && spawner.lowObstacles.All(x => x) &&
              spawner.tallObstacles.Length > 0 && spawner.tallObstacles.All(x => x), "低门、跳台、马车和路障");
        CheckPickup(glide.starPrefab,TreasureKind.StarCoin);
        Check(spawner.coinPrefab == glide.starPrefab.gameObject, "地面与空中星币预制体");
        var extras = Enum.GetValues(typeof(TreasureKind)).Cast<TreasureKind>().Where(k => k != TreasureKind.StarCoin).ToArray();
        Check(spawner.blessings.Length == extras.Length, "祝福种类");
        for (int i = 0; i < extras.Length; i++) CheckPickup(spawner.blessings[i],extras[i]);
        var hud = Only<UIManager>(scene);
        Check(hud.coinText && hud.coinText.font && hud.gameOverUI && hud.pausePanel, "局内界面");
        var sound = Only<AudioManager>(scene);
        Check(sound.coin && sound.leap && sound.tumble && sound.soar && sound.arrive &&
              sound.feather && sound.shield && sound.twins && sound.shatter, "跑道音效");
        var fx = Only<EffectManager>(scene).coinEffectPrefab;
        Check(fx && fx.GetComponent<ParticleSystemRenderer>()?.sharedMaterial, "星币拾取特效");
    }

    [MenuItem(Menu + "校验资源和场景")]
    public static void Validate()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "请在编辑模式下校验");
        var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Check(paths.Length >= 2 && paths[0] == Home && paths.Contains(Road), "构建须启用 StartScene 和 Game1，主页排首位");
        TravelerModel[] outfits = null;
        Inspect(Home, scene =>
        {
            var title = Only<WindTitle>(scene);
            Check(title.canvas && title.stage && title.lookout && title.wardrobe && title.font, "主页展示");
            var view = title.lookout;
            Check(view == Only<LakesideStage>(scene) && view.atmosphere && view.lake && view.sunlight &&
                  view.sunlight.GetComponent<MeshFilter>().sharedMesh && view.footing && view.wisp &&
                  !ShaderUtil.ShaderHasError(view.footing.shader) && !ShaderUtil.ShaderHasError(view.wisp.shader) &&
                  view.rotors.Length == 3 && view.rotors.All(p => p.node && p.reflection) &&
                  view.swallows.Length == 5 && view.swallows.All(p => p.node) &&
                  view.clouds.Length == 3 && view.clouds.All(p => p.node) && view.boats.Length == 2 &&
                  view.boats.All(p => p.node && p.reflection), "湖畔观景台、风车、倒影和燕群");
            Check(view.GetComponentsInChildren<MeshRenderer>().All(r => r.sharedMaterial &&
                  r.sharedMaterial.shader && !ShaderUtil.ShaderHasError(r.sharedMaterial.shader)) &&
                  !ShaderUtil.ShaderHasError(view.atmosphere.shader), "湖面与城镇着色器");
            var folios = Resources.Load<Texture2D>("WindFolios");
            Check(folios && folios.width == 2048 && folios.height == 2048, "界面图集");
            outfits = title.wardrobe.outfits;
            Check(outfits.Length >= 2 && outfits.Distinct().Count() == outfits.Length, "衣装列表缺失或重复");
            foreach (var model in outfits) CheckModel(model);
        });
        Inspect(Road, scene => CheckRoad(scene,outfits));
        Debug.Log("风起蒙德校验通过 · 主页、角色、动作、道具、跑道与界面");
    }

    [MenuItem(Menu + "构建 Windows 64 位")]
    public static void BuildWindows()
    {
        Validate();
        // 默认每次生成一个独立目录。批处理可通过 -runnerOutput 指定空目录，避免混入上一次的文件。
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args,"-runnerOutput");
        Check(index < 0 || index + 1 < args.Length, "-runnerOutput 缺少目录参数");
        string folder = index >= 0 ? args[index+1] :
            Path.Combine("Builds","Windows64",DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        folder = Path.GetFullPath(folder);
        Check(!Directory.Exists(folder) || !Directory.EnumerateFileSystemEntries(folder).Any(), "请选择空目录 " + folder);
        Directory.CreateDirectory(folder);
        var settings = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = Path.Combine(folder,"Windrise.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var summary = BuildPipeline.BuildPlayer(settings).summary;
        Check(summary.result == BuildResult.Succeeded && summary.totalErrors == 0,
              $"Windows 64 位构建 {summary.result}，错误数 {summary.totalErrors}");
        Debug.Log($"风起蒙德构建完成 · {summary.outputPath}，{summary.totalSize} 字节，{summary.totalWarnings} 条警告");
    }
}
