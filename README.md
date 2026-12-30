# HCS — Hustle City: Shanghai
原创生活模拟游戏：一个人到上海，从弄堂隔断间混到江景房。规则在 `Life.cs`，地图在 `City.cs`，街景在 `World.cs`，画面和界面在 `Game.cs`。

- 打包：Unity 6000.7.1f1，`-executeMethod Setup.Build`；检查规则：`-executeMethod LifeTest.Run`
- 自动拍照：`Build/HustleCityShanghai.app/Contents/MacOS/Hustle\ City\ Shanghai -shot 文件夹`；快进检查再加 `-stress`
- 人物、「快达」「江鸥」和绝大多数店名是虚构的。代码里出现的真实品牌、楼盘和公司名只用来指代真实地点或车型，商标归各自所有者，与本项目没有关联；真车模型不在仓库里，没有它们游戏照常运行。

素材：人物和动作 Microsoft Rocketbox（MIT，见 `Assets/Models/Rocketbox-LICENSE.md`）；贴图 Poly Haven（CC0）；街道 © OpenStreetMap contributors（ODbL）。地图里没画的楼，轮廓和高度取自 3D-GloBFP（Che 等 2024，[论文](https://doi.org/10.5194/essd-16-5357-2024)，[数据](https://zenodo.org/records/15487006)，CC BY 4.0；本项目把轮廓近似成矩形，做了筛选和挪动）；两份数据都没有楼的小区、园区，由 `scripts/build_fill.py` 推测生成。
提示语音没有放进仓库（本机用 macOS 自带语音生成，不便分发），没有它们游戏照常运行。

## 致谢（按授权要求署名）
- 江鸥 R 改装自 “Car Concept”，Eric Chadwick / Khronos Group，基于 Unity Fan 的公有领域模型，CC BY 4.0，https://github.com/KhronosGroup/glTF-Sample-Assets 。去掉了 Khronos 标志，换了漆、灯、车牌。
- 江鸥 3 改装自 “Generic Sedan Car”，Márcio Meireles，CC BY 4.0，https://sketchfab.com/3d-models/generic-sedan-car-58c33766470d46e7b2aed542650494e5 。换了漆和材质。
- 江鸥 7 和路上的 SUV 改装自 “MMC Generic Small SUV Car”，MMC Works，CC BY 4.0，https://sketchfab.com/3d-models/mmc-generic-small-suv-car-5db696c6ed5d4bdc87905c1040fa072a 。换了漆。
- 路上的其他车、旧轿车改装自 “Generic passenger car pack”，Comrade1280，CC BY 4.0，https://sketchfab.com/3d-models/generic-passenger-car-pack-20f9af9b8a404d5cb022ac6fe87f21f5 。换了漆，缩放 0.94。
- 街边小物：Poly Haven，CC0。
- 录音：BigSoundBank（Joseph SARDIN），CC0，剪辑过。脚步 https://bigsoundbank.com/fast-steps-on-concrete-s1318.html 、https://bigsoundbank.com/fast-steps-on-concrete-s1319.html ；发动机 https://bigsoundbank.com/ford-courier-engine-s0896.html 、https://bigsoundbank.com/ac-cobra-engine-s0534.html ；喇叭 https://bigsoundbank.com/horn-4-s2523.html 。
- 汽车创新港的道路和楼群参考 OpenStreetMap 与设计方公开的总平面图，立面、绿化和周边为示意。

转换脚本：`scripts/build_car.py`、`scripts/build_cars.py`（原始文件在 `data/`）。

代码暂未附开源许可证，默认保留所有权利；第三方素材按各自的授权使用。
