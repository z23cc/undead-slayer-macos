# 亡灵杀手 macOS 原生版（Undead Slayer macOS）

基于经典动作游戏《亡灵杀手》（v3.1.7）重建升级的 **macOS 原生 Apple Silicon（ARM64 + Metal）桌面版** Unity 6（`6000.6.12f1`）工程：剥离全部旧移动端壳/广告/计费依赖，内置实时高清画质重制管线、120Hz 高刷 Retina 窗口/全屏适配、离线存档备份与本地排行榜，并全面重构为 **macOS 原生键盘 + 鼠标**动作操控体验。

> **开箱即用**：本仓库包含完整桌面端 Unity 6 源码与资源（场景、脚本、预制体、已修复贴图、Noto Sans SC 子集字体、高清重制 Shader 与后处理、音频、动画与 macOS/Windows/Linux 构建脚本），不含编译产物与 `Library/` 缓存。克隆后即可用 **Unity `6000.6.12f1`** 直接开发或一键出包。
>
> **免责与怀旧声明**：本项目为面向个人学习、跨平台引擎迁移研究与经典动作游戏怀旧保存的**非商业技术重制工程**，原版《亡灵杀手》全部美术、音频与品牌权利归原作者（Hidea / NHN Corp.）所有；严禁用于任何商业发行或盈利目的。

---

## 核心特性

- **Unity 6 (`6000.6.12f1`) + macOS Apple Silicon 原生规范架构**：
  - 纯 `arm64` Mach-O + Metal 渲染、启用 **macOS ProMotion 120Hz `CAMetalDisplayLink`** 帧步调、`.NET Standard 2.1`、增量 GC、`BakeCollisionMeshes`、`Fantastic` 默认 8× MSAA + VeryHigh 软阴影、严格构建（`BuildOptions.StrictMode | CompressWithLz4HC`）与 Apple 规范 `Info.plist`（`LSApplicationCategoryType`、`LSMinimumSystemVersion 13.0`、`NSSupportsAutomaticGraphicsSwitching`）；
  - 全工程严格零警告编译（`Runtime`/`Editor`/`Tests` 三程序集 `csc.rsp` 强制 `-warnaserror+ -deterministic`）、**100% Fast Enter Play Mode（全 12 个运行时管理器实现 `SubsystemRegistration` 无域重载静态重置）**、数据驱动 `ScriptableObject` 配置（`RemasterGameConfig.asset`）、解耦式 `CombatEvents` 类型化事件总线、零反射接口（`IDamageable` / `IGrabbable` / `ILoadingFinishListener`，彻底消灭 `SendMessage`）、原生 `UnityEngine.Pool.ObjectPool<T>` 对象池与 `ProfilerMarker` 性能埋点、以及 macOS 原子临时文件替换存档与 `Application.wantsToQuit` 退出安全落盘；
- **实时高清画质重制与高水准美术迭代（支持设置/暂停菜单一键开关对比）**：
  - 升级全工程 5 大主力 3D Shader（112 个材质）：**真正逐像素切线空间法线贴图管线（屏幕空间 CotangentFrame，兼容全部旧网格零穿模）**、自动合成并绑定 **104 张金属 BC5 切线空间法线贴图**（覆盖 6 套 3D 战场地面/城墙、全部 11 位名将 Boss、主角全套铠甲、全部敌兵与武器）、明亮冷暖半球环境光、金属高光、菲涅尔轮廓边缘光与 Apple Silicon Metal 实时软阴影；
  - **Blender 5.2 精雕全武器库 3D 化（34/34 100% 覆盖）**：重铸全游戏全部 26 把主角可用武器（`wp_0~25`）+ 全部 8 把副将专属 3D 武器（`wp_general1~4, 6~8, staff`），精确对齐毫米级握柄原点与朝向，配备四大独立 PBR 漫反射+法线图集与实时投射阴影；
  - **统一「暗黑水墨鎏金」2D 美术与战斗 VFX 全量重绘**：全新手绘主标题全景图（`bg_intro`）、汉宫回廊（`bg_castle_inner`）、无文字高清夏侯惇 macOS 应用图标与主角战斗头像（`prt_cha`）、**全部 30/30 张立绘 100% 重绘**（11 位名将 Boss + 12 位主城/剧情 NPC + 夏侯惇全 7 态表情立绘 `cc_cha0~6`）、**全部 20 枚主动技能图标（`sk_1~20`）**、**12 枚战魂赐福手绘鎏金徽章**，以及 **16 张 256²–1024² 核心战斗斩击/元素序列帧/裂地 VFX 贴图**；
  - **3D 实时动态刀光拖尾、程序化战斗音效与 macOS 全键盘菜单流**：`WeaponRibbonTrail` 为主角与副将实时渲染状态变色 3D 刀芒（支持 `F8` 一键对比）；`ProceduralCombatAudio` 以 44.1 kHz DSP 实时合成 14 组破防战锣、极限闪避、拔刀切武与双重神力音效；标题、大地图、暂停与结算界面全量支持 macOS 键盘确认/返回/战败速重开快捷操控；
  - 228 张经典贴图 2× 预乘 Alpha 超分配合 Metal **BC7 / BC5** 硬件压缩 + Kaiser Mipmap + Aniso 8；轻量 3D 后处理管线（Dual-Filter Kawase Bloom + CAS 锐化 + 自然饱和度），按 `F3` 显隐实时帧率监视条。
- **单机重制平衡（`单机平衡：重制 / 原版` 一键切换，默认重制）**：
  - 移除旧手游现实等待冷却（副将战后即时满状态恢复）；
  - 通过三星完美通关、首次击杀 Boss 关卡、封印之洞每 5 波与成就结算自然产出曲玉与高阶强化石，摆脱离线商城白嫖依赖；
  - 柔化铁匠铺强化下限（保底至少 `+1` 攻击、大幅降低强化重置与背包扩容的曲玉门槛）。
- **动作重制战斗深度升级（现代动作 2.0）**：
  - **160ms 输入缓冲与闪避取消后摇**：攻击/重击硬直期间提前按下闪避、技能、切将或换武自动缓存并即时衔接，翻滚可取消普通连招后摇；
  - **极限闪避（子弹时间）与援护反击切将**：敌方攻击命中翻滚无敌帧触发 `0.46s` 慢动作 + 金边闪光 + 回复 SP 与魂石；触发后 `1.15s` 内按 `Q` 切副将直接触发 **0 SP 援护反击**并获得 `1.2s` 无敌；
  - **打击顿帧（Hitstop）、0 分配 Shader 受击闪白与地面攻击预警**：重击/EX/擒拿/Boss 破防触发 32~52ms 微顿帧；Boss 范围技/冲锋技与小怪挥砍前在地面绘制清晰绯红圆形/冲锋走廊预警，受击瞬间通过 `MaterialPropertyBlock` 触发无 GC 炽白受击闪光；
  - **顶部 Boss 专属血条 + 金色架势破防条（Poise / Stagger）**：为全部 12 位名将显示本地化称号、拖尾扣血条、二阶段觉醒与修罗徽章；持续重击/技能/极限闪避削空架势条后触发 `5.0s` **「破防易伤 1.5×」** 爆发窗口；
  - **战中双武器快速切换（默认 `Tab`）与「切刃连携」增益**：随时循环切换背包内已拥有武器，实时切换模型/流派动画/词条并触发 `5s` 切刃强化窗口；
  - **Roguelite 局内「战魂赐福 · 三选一」与「双重神力」质变联动（默认开启，设置页可一键开关）**：在名将连战、封印之洞波间及主线多波关卡中弹出 12 种分稀有度流派强化卡（支持鼠标点击或键盘 `1/2/3` 快捷选卡）；集齐特定双赐福自动觉醒 **4 种《黑帝斯》式「双重神力」质变联动**（`天雷切刃` 换武 360° 落雷新星、`残影崩山` 极限闪避直碎 Boss 24% 架势、`血怒无双` 25+ 连击吸血回 SP +20% 增伤、`聚魂极意` 施法返还 +1 魂石并释放魂能冲击波）；
  - **左下角战术雷达小地图（`M` 键开关）与本局高光战报**：实时标出英雄朝向、小怪、Boss 与掉落物位置；战后结算界面自动呈现最高连击评级、极限闪避、Boss 破防、援护反击、总伤害与已获战魂赐福清单；
  - **铁匠铺武器词条重铸**：消耗金币重铸任意已拥有武器的千位特殊词条（火/冰/雷/暗/破防/吸SP/技伤），1 星白板武器重铸自动觉醒为 2 星并启用词条。
- **终局可重玩性拓展**：
  - **无双修罗难度（NG+）**：在大地图或设置页随时开关，大幅强化敌人与 Boss 血量/攻速/伤害，通关额外奖励 `1.5×` 金币、曲玉与强化石；
  - **名将连战（Boss Rush）**：世界地图新增专属入口，连续讨伐魏延至董卓全部 11 位主线名将（含刘备二阶段觉醒），波次间自动回复 35% HP/SP，记录普通/修罗本地最快通关时间并掉落丰厚奖励。
- **桌面宽屏 HUD 与透明数值对比**：
  - **可选宽屏贴边 3D 战斗 HUD**（默认开启，支持战斗暂停菜单实时切换），在 16:10 / 16:9 / 21:9 屏幕下释放中央视野且保持所有 3D 图标像素级精准点击；
  - **铁匠铺 & 副将绿/红属性对比**：浏览未穿戴武器/防具与未出战副将时实时显示绿/红差值与隐藏资质评分（`资质 X/36`）。
- **纯单机离线体验**：离线玉石/商城逻辑、封印之洞 30 人本地排行榜、**3 槽位本地多存档系统**与跨设备明文 JSON 备份恢复（剪贴板 + 本地文件 + Finder 一键打开存档目录）。

---

## macOS 键盘与鼠标操控一览

| 操作 | macOS 键盘 / 鼠标 |
| :--- | :--- |
| 8 向精准走位 / 马战变道 | `W A S D` 或 方向键（支持自定义改键） |
| 闪避翻滚 / 马战跳跃 | `Space` / `Shift` / **鼠标右键** |
| EX 蓄力 / 二三段追击 | 长按 `J`（QTE 闪烁时点按 `J` 或左键） |
| 擒拿突进（SP ≥ 50） | `K` / `E` / `L` |
| 主角技能 1 ~ 5（副将时 `1` 为绝杀） | 数字键 `1` ~ `5` 或鼠标左键点击 |
| 切换主角 / 副将（极限闪避后 0 SP 援护反击） | `Q` |
| 战中快速切换已拥有武器 | `Tab`（支持自定义改键） |
| 战魂赐福三选一快速选卡 | `1` / `2` / `3` 或鼠标点击 |
| 召唤战马 / 飞鹰宠物技 | `R` / `F` |
| 大地图缩放 & 全列表滚动 | **鼠标滚轮 / 触控板双指滚动** |
| 剧情对白推进 / 跳过 | `Space` / `Enter` / 鼠标左键 |
| 暂停 / 恢复 / 返回 / 退出确认 | `Esc`（暂停页按 `Enter`/`Space` 即刻恢复；切后台自动静音并暂停） |
| 标题页进游 / 结算返回 / 战败速重开 | `Enter` / `Space`（战败结算按 `R` 立即重开） |
| 大地图快捷进入养成 / 直接出击 | `F` 铁匠 / `C` 属性 / `K` 技能 / `P` 战宠 / `A` 图鉴 / `Enter` 出击 |
| 无边框全屏 / 窗口切换 | `Cmd + F` / `F11` / `Alt + Enter`（支持自定义改键） |
| 显隐战术雷达 / 提示条 / 性能 / 画质对比 | `M`（雷达） / `H`（提示条） / `F3`（FPS） / `F8`（经典/高清对比） |

---

## 目录结构

遵循 **Unity 6（6000.x）官方标准工程结构**：全部自研资产收归 `Assets/_Project/` 与第三方/兼容插件 `Assets/Plugins/` 隔离，脚本按职责分层并通过 Assembly Definitions（`.asmdef`）管理编译边界，根目录配备标准 `.gitignore` / `.gitattributes`（含 UnityYAMLMerge）/ `.editorconfig`。

```text
undead-slayer-macos/
├── Assets/
│   ├── _Project/
│   │   ├── Art/
│   │   │   ├── Animations/                  # 全部 421 段角色/技能/过场动画 (.anim)
│   │   │   ├── Fonts/                       # Noto Sans SC 子集矢量字体、位图数字字体与 OFL 协议
│   │   │   ├── Materials/                   # 3D 与特效材质球 (.mat)
│   │   │   ├── Meshes/                      # 3D 网格资产 (.asset)
│   │   │   ├── Shaders/                     # 高清重制光照头 (UndeadRemasterLighting.cginc) 及主力 Shader
│   │   │   ├── Textures/                    # 已修复通道的 2D/3D 贴图纹理 (.png)
│   │   │   └── UI/                          # IMGUI 皮肤 (basic.guiskin)
│   │   ├── Audio/
│   │   │   ├── Music/                       # 背景音乐 (BGM)
│   │   │   └── SFX/                         # 战斗/UI/角色音效
│   │   ├── Prefabs/
│   │   │   ├── Characters/                  # Boss、小怪及残骸预制体
│   │   │   ├── Combat/                      # 投射物、召唤技与武器预制体
│   │   │   ├── Environment/                 # 关卡地形、马战道路、建筑与载具
│   │   │   ├── UI/                          # 关卡节点图标、方位箭头、伤害飘字与 UI 音效
│   │   │   └── VFX/                         # 粒子与序列帧战斗特效、阴影
│   │   ├── Resources/                       # 运行时 Resources.Load 动态加载资源
│   │   │   └── Shaders/RemasterPostFX.shader # 轻量 3D 后处理 Shader (Bloom + CAS + 色彩分级)
│   │   ├── Scenes/
│   │   │   ├── Boot/                        # Ready / Intro / Loading / Loading2
│   │   │   ├── Gameplay/                    # Stage / Stage_ride
│   │   │   ├── Menus/                       # Map / Forge / Status / Skill / Pet / Archive / Result / Result_ride
│   │   │   └── Story/                       # Story / Story_2~5 / Ending
│   │   ├── Scripts/
│   │   │   ├── Runtime/                     # 主运行时程序集 (UndeadSlayer.Runtime.asmdef)
│   │   │   │   ├── AI/                      # Boss、敌兵、副将、马战与剧情 AI
│   │   │   │   ├── Audio/                   # UI 与战斗打击音效
│   │   │   │   ├── Camera/                  # 战斗/过场/地图/UI 摄像机控制
│   │   │   │   ├── Combat/                  # 主角控制、武器、技能、弹幕与召唤技
│   │   │   │   ├── Core/                    # DesktopPlatform / ScreenAdapter / GraphicsRemaster / SaveBackup / Crypto 等
│   │   │   │   ├── Data/                    # 静态配置表 (DB_*)、双语文本表 (Language_*) 与数据结构
│   │   │   │   ├── Gameplay/                # 刷怪、关卡流程、剧情、战宠、建筑与掉落
│   │   │   │   ├── Input/                   # 桌面键鼠/手柄输入 (VirtualGamepad.cs) 与自定义改键 (KeyBindings.cs)
│   │   │   │   ├── UI/                      # 全场景 UI、HUD、背包、排行榜与弹窗
│   │   │   │   └── VFX/                     # 特效、粒子、阴影与拖尾
│   │   │   ├── Editor/                      # 编辑器专用程序集 (UndeadSlayer.Editor.asmdef)
│   │   │   │   ├── Assets/
│   │   │   │   │   ├── ApplyRemasterArtAssets.cs  # 法线贴图、立绘、VFX 与 34 把 Blender 武器自动装配
│   │   │   │   │   ├── ApplyUnity6Standards.cs    # Unity 6 Fast Enter Play Mode 与 RemasterGameConfig 生成
│   │   │   │   │   └── OptimizeMacOSAssets.cs     # macOS Metal 专属 BC7/BC5 纹理 + Vorbis/Streaming 音频优化
│   │   │   │   └── Build/
│   │   │   │       └── BuildMacOS.cs              # Unity 6 macOS ARM64 (Metal) StrictMode + LZ4HC 构建与 Info.plist 规范脚本
│   │   │   └── Tests/                       # Unity 6 自动化测试套件 (UndeadSlayer.Tests.Editor.asmdef)
│   │   │       └── Editor/ProjectIntegrityTests.cs
│   │   └── Settings/
│   │       ├── Icons/app_icon_512.png       # 512×512 高清应用图标
│   │       └── link.xml                     # Managed Code Stripping 保留清单
│   └── Plugins/
│       └── OfflineBilling/                  # 离线计费兼容桩 (UndeadSlayer.Plugins.OfflineBilling.asmdef)
├── Packages/                                # 精简 6 模块桌面端 UPM 依赖清单
├── ProjectSettings/                         # Unity 6 macOS Metal 项目配置
├── tools/
│   ├── build_macos.sh                       # 一键自检 + Unity 6 无头编译 + Ad-hoc 签名 + 启动
│   ├── audit_scripts.py                     # 场景/GUID/.meta/.asmdef/旧组件完整性自检
│   └── subset_fonts.py                      # 基于 hb-subset 的中文字体子集化脚本
├── docs/
│   ├── CODE_ARCHITECTURE.md                 # 全工程脚本架构与模块索引
│   ├── SAVE_KEYS.md                         # 存档键名完整对照表
│   └── PORTING_NOTES.md                     # 迁移、高清重制、桌面化与目录标准化记录
├── .editorconfig                            # 统一编码与缩进规范
├── .gitattributes                           # Unity YAML Smart Merge 与二进制行尾规范
├── .gitignore                               # Unity 6 标准忽略清单
└── .argb4444_fixed                          # 贴图通道修复防重入标记（勿删）
```

---

## 环境要求

- **macOS**：Apple Silicon Mac（M1/M2/M3/M4，macOS 12+）
- **Unity Editor**：`6000.6.12f1`（Unity 6.6，安装 `Mac Build Support (Mono)` 模块）
- **Python 3**（用于构建前完整性自检）

---

## 快速开始

### 1. 克隆仓库
```bash
git clone git@github.com:z23cc/undead-slayer-macos.git
cd undead-slayer-macos
```

### 2. 一键构建并直接启动 macOS 原生应用
```bash
./tools/build_macos.sh --launch
# 完整自检 + Unity 6 EditMode 测试 + 压缩 .dmg 安装镜像
./tools/build_macos.sh --test --dmg
```
构建产物输出至 `Builds/UndeadSlayer.app`（原生 `arm64` Mach-O + Metal，自动完成 Ad-hoc 签名），编译日志位于 `Logs/build-macos.log`。

### 3. 跨平台构建 Windows / Linux（需安装对应 Unity Build Support 模块）
```bash
# Windows x64 -> Builds/Windows/UndeadSlayer.exe
/Applications/Unity/Hub/Editor/6000.6.12f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -nographics -projectPath . -executeMethod BuildWindows.PerformBuild

# Linux / Steam Deck x64 -> Builds/Linux/UndeadSlayer.x86_64
/Applications/Unity/Hub/Editor/6000.6.12f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -nographics -projectPath . -executeMethod BuildLinux.PerformBuild
```

### 4. 安装到「应用程序」文件夹（可选）
```bash
rm -rf /Applications/UndeadSlayer.app
cp -R Builds/UndeadSlayer.app /Applications/
```

### 5. 在 Unity Editor 中迭代开发
直接使用 **Unity `6000.6.12f1`** 打开项目根目录即可编辑全部 20 个场景、脚本、Shader、材质与数值。

> **注意**：工程贴图已完成 ARGB4444 通道修复并带有 `.argb4444_fixed` 标记，**切勿删除该标记或重复运行 `tools/fix_argb4444_pngs.py`**。详细技术记录见 [docs/PORTING_NOTES.md](docs/PORTING_NOTES.md)。
