# 巡卫飞行测试

在仓库根目录运行 `python3 tests/mining/run.py "/path/to/tModLoader"`。需要 Python 3、dotnet 和本机 tModLoader。测试沿用采矿测试的临时服务端，在内存中搭建地形，不加载个人角色或世界。

`FlightChecks.cs` 使用巡卫实际寻路代码和 28 × 30 像素碰撞箱，检查平地、12 格阶梯上下坡、封闭房间和屋顶转角。测试直接推进速度，不模拟客户端动画、完整 NPC 物理和砍伐掉落。
