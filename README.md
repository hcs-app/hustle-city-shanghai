# HCS — Hustle City: Shanghai
原创生活模拟游戏：一个人到上海，从弄堂隔断间混到江景房。规则在 `Life.cs`，地图在 `City.cs`，街景在 `World.cs`，画面和界面在 `Game.cs`。

- 打包：Unity 6000.7.1f1，`-executeMethod Setup.Build`；检查规则：`-executeMethod LifeTest.Run`
- 自动拍照：`Build/HustleCityShanghai.app/Contents/MacOS/Hustle\ City\ Shanghai -shot 文件夹`；快进检查再加 `-stress`
- 店名、人物、「快达」「江鸥」都是虚构的。

素材：人物和动作 Microsoft Rocketbox（MIT，见 `Assets/Models/Rocketbox-LICENSE.md`）；贴图 Poly Haven（CC0）；街道 © OpenStreetMap contributors（ODbL）。
提示语音没有放进仓库（本机用 macOS 自带语音生成，不便分发），没有它们游戏照常运行。

## 致谢（按授权要求署名）
- 江鸥 R 改装自 “Car Concept”，Eric Chadwick / Khronos Group，基于 Unity Fan 的公有领域模型，CC BY 4.0，https://github.com/KhronosGroup/glTF-Sample-Assets 。去掉了 Khronos 标志，换了漆、灯、车牌。
- 江鸥 3 改装自 “Generic Sedan Car”，Márcio Meireles，CC BY 4.0，https://sketchfab.com/3d-models/generic-sedan-car-58c33766470d46e7b2aed542650494e5 。换了漆和材质。
- 路上的车、旧轿车、江鸥 7 改装自 “Generic passenger car pack”，Comrade1280，CC BY 4.0，https://sketchfab.com/3d-models/generic-passenger-car-pack-20f9af9b8a404d5cb022ac6fe87f21f5 。换了漆，缩放 0.94。
- 街边小物：Poly Haven，CC0。

转换脚本：`scripts/build_car.py`、`scripts/build_cars.py`（原始文件在 `data/`）。

代码暂未附开源许可证，默认保留所有权利；第三方素材按各自的授权使用。
