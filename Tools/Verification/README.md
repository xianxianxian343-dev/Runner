# 风起蒙德回归检查

在工程根目录用 PowerShell 运行以下命令。默认使用 Unity 2022.3.62f3，首次导入需要时间。

```powershell
.\Tools\Verification\RunChecks.ps1
```

可用 `-Editor` 指定 Unity.exe，`-Output` 指定尚不存在的输出目录。脚本复制 Assets、Packages 和 ProjectSettings，向副本的 Assets/Editor 注入检查源码，仅在批处理产品 WindriseVerification 下重置测试记录、发放购物预算。请勿并行运行两个同名产品的检查。

检查依次覆盖资源与配乐绑定、换装锁定、暂停、碰撞与重开、速降翻滚、破风、80 圈回收、圈末换道与守护防重、集章解锁、商店交易、九项练习和正式送信结算。练习按里程调用角色动作，返回后比对账本和最高纪录。通过实际入口跑完三条竞速，第一场原路重赛，核对暂停时钟、各区委托、风燕轨迹、奖章首获防重、装备与无尽局记录。竞速样例按步行支路行进，仅在碎晶时破风，对应银章档位。道路抽样另查连续换道、篷车与跳台留空，不代替真实碰撞检查。

正常结束时打印 `WINDRISE PASS`。失败可在输出目录查看 `Verification.log` 中的 `WINDRISE FAIL`、编译错误或导入错误。保留的 Runner 副本仅用于排错，确认后可清理本次输出目录。
