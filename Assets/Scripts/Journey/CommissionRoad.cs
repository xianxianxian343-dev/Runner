using System.Collections.Generic;
using UnityEngine;

/// <summary>委托两段使用专门的谱面。所有可拾取物、车辆和路障继续复用原有对象池。</summary>
public partial class TrackContentGenerator
{
    private bool PlaceCommission(int section,Transform props,Transform coins,List<SpawnedItem> items)
    {
        var game=GameManager.Instance;
        var run=game ? game.Journey : null;
        if (run==null || !run.Available) return false;
        var route=run.Schedule.OnSection(section,out int half);
        if (route.Kind==Commission.None) return false;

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

    private void MedalTrail(Transform root,List<SpawnedItem> items,int lane,float z,float y=-1)
    {
        Trail(root,items,lane,z-5,z-3.18f,2,y);
        Trail(root,items,lane,z+3.18f,z+5,2,y);
    }
}
