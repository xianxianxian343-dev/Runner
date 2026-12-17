using System.Collections.Generic;
using UnityEngine;

/// <summary>委托两段使用专门的谱面。所有可拾取物、车辆和路障继续复用原有对象池。</summary>
public partial class TrackContentGenerator
{
    private const float WindwayHeight=3.42f;

    private bool PlaceCommission(int section,Transform props,Transform coins,List<SpawnedItem> items)
    {
        var game=GameManager.Instance;
        var run=game ? game.Journey : null;
        if (run==null || !run.Available) return false;
        if ((run.Gifts!=null || run.Trial!=null) && CircuitGifts.IsClearing(section))
        {
            // 风门后是自由选路的休息段。三路可得的星币相同，在祈愿台前后留出完整轮廓。
            for (int lane=-1;lane<=1;lane++)
            {
                Trail(coins,items,lane,7,21,7);
                Trail(coins,items,lane,34.5f,38,3);
            }
            score.Rejoin(0);
            return true;
        }
        var route=run.Schedule.OnSection(section,out int half);
        if (route.Kind==Commission.None) return false;

        if (route.Kind==Commission.Updraft || route.Kind==Commission.Firefly)
        {
            PlaceWindway(route,half,props,coins,items);
            score.Rejoin(0);
            return true;
        }
        for (int j=0;j<2;j++)
        {
            int index=half*2+j;
            float z=route.Depth(index)-half*CommissionRoute.Tile;
            int lane=route.Lane(index);
            var anchor=new Vector3(lane*laneWidth,0,z);
            switch (route.Kind)
            {
                case Commission.Post:
                    // 送信道始终畅通，仅用货箱界定街角。标志前后留出没有星币的空隙。
                    int wall=lane==0 ? (index==0 ? -route.Side : route.Side) : -lane;
                    SpawnFromPool(Pick(tallObstacles),props,new Vector3(wall*laneWidth,0,z+1),items);
                    MedalTrail(coins,items,lane,z);
                    break;
                case Commission.Blossom:
                    // 白花与紫蝶的辨识靠轮廓而非星币泄题。奖励放在每一朵花后。
                    Trail(coins,items,lane,z+2.25f,z+6.17f,4);
                    break;
                case Commission.Chimes:
                    if (route.Upper(index))
                    {
                        SpawnFromPool(Pick(lowObstacles),props,anchor,items);
                        Trail(coins,items,lane,z-4.5f,z-2.8f,2,1.14f);
                        Trail(coins,items,lane,z+2.8f,z+4.5f,2,1.14f);
                    }
                    else
                    {
                        SpawnFromPool(overheadBeamPrefab,props,anchor,items);
                        MedalTrail(coins,items,lane,z,.43f);
                    }
                    // 旁路没有路障。未能跟上节拍也可以离开主线。
                    Trail(coins,items,-route.Side,z-1,z+1,2);
                    break;
                case Commission.Crystal:
                    // 两颗晶体间隔 12 米，提前破风也有时间横移；晶体自身绝不阻断前路。
                    MedalTrail(coins,items,lane,z);
                    if (j==1) Trail(coins,items,0,31,36,4);
                    break;
                case Commission.Descent:
                    // 星币弧线升到半空后戛然而止，落点交给玩家主动速降。
                    for (int k=0;k<4;k++)
                    {
                        float u=k/3f;
                        var point=new Vector3(anchor.x,.81f+1.44f*u*(2-u),z-CommissionRoute.JumpLead+3.9f*u);
                        SpawnFromPool(coinPrefab,coins,point,items);
                    }
                    Trail(coins,items,lane,z+3.8f,z+6.3f,3);
                    break;
                case Commission.Gates:
                    MedalTrail(coins,items,lane,z);
                    Trail(coins,items,lane,z+6.6f,z+8.15f,2);
                    break;
                case Commission.Caravan:
                    // 车只在离玩家 16 米时起步。会车位置随速度轻微偏移，但绝不封死葡萄所在车道。
                    var cart=SpawnFromPool(movingCarriagePrefab,props,
                        new Vector3(route.CartLane(index)*laneWidth,0,z+5.6f),items);
                    if (cart && cart.TryGetComponent(out MovingCarriage wagon)) wagon.Initialize(ResolvePlayer(),16);
                    MedalTrail(coins,items,lane,z);
                    break;
            }
        }
        score.Rejoin(half==0 ? route.Lane(1) : 0);
        return true;
    }

    private void PlaceWindway(CommissionRoute route,int half,Transform props,Transform coins,List<SpawnedItem> items)
    {
        bool rising=route.Kind==Commission.Updraft;
        // 飞行金币按展翼高度排布。提前收翼时下方仍有低风险的地面路线。
        for(int i=0;i<16;i++)
        {
            float local=1.25f+i*2.5f;
            float z=local+half*CommissionRoute.Tile;
            if (z<5 || z>76) continue;
            float y=rising ? WindwayHeight : .77f;
            SpawnFromPool(coinPrefab,coins,new Vector3(route.LineAt(z)*laneWidth,y,local),items);
        }
        if (rising)
        {
            int lane=half==0 ? route.Side : -route.Side;
            SpawnFromPool(Pick(lowObstacles),props,new Vector3(lane*laneWidth,0,19),items);
            Trail(coins,items,0,12,24,5);
        }
    }

    private void MedalTrail(Transform root,List<SpawnedItem> items,int lane,float z,float y=-1)
    {
        Trail(root,items,lane,z-5,z-3.18f,2,y);
        Trail(root,items,lane,z+3.18f,z+5,2,y);
    }
}
