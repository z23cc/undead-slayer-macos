# 亡灵杀手 macOS 原生版（Undead Slayer macOS）

基于经典动作游戏《亡灵杀手》（v3.1.7）重建升级的 **macOS 原生 Apple Silicon（ARM64 + Metal）桌面版** Unity 6（`6000.6.12f1`）工程：剥离全部旧移动端壳/广告/计费依赖，内置实时高清画质重制管线、120Hz 高刷 Retina 窗口/全屏适配、离线存档备份与本地排行榜，并全面重构为桌面端**键鼠 + 实体手柄**动作操控体验。

> **开箱即用**：本仓库包含完整 macOS Unity 6 源码与资源（场景、脚本、预制体、已修复贴图、Noto Sans SC 子集字体、高清重制 Shader 与后处理、音频、动画与构建脚本），不含 `.app` 编译产物与 `Library/` 缓存。克隆后即可用 **Unity `6000.6.12f1`** 直接开发或一键出包。

---

## 核心特性

- **原生 Apple Silicon + Metal 渲染**：纯 `arm64` Mach-O 可执行文件，零 Rosetta 转译，Retina 高分屏 + 4× MSAA + VSync + 120 FPS（ProMotion 高刷支持）。
- **实时高清画质重制（支持设置/暂停菜单一键开关对比）**：
  - 升级全工程 5 大主力 3D Shader（112 个材质）：明亮冷暖半球环境光、纹理引导金属高光、菲涅尔轮廓边缘光、养成界面影棚主光、Apple Silicon Metal 实时软阴影与战场地面程序化微浮雕质感；
  - 228 张高可见度 2012 美术贴图完成 2× 预乘 Alpha 保边高清超分（世界大地图 2048²、标题背景 1920×1280、立绘 1024²、Boss/角色 3D 贴图 512²），配合 Metal **BC7** 硬件压缩 + Kaiser Mipmap + Aniso 8 + 可选 `4× / 8× MSAA` 与 `60 / 120 / 无限制` 帧率档位；
  - 轻量 3D 后处理管线（Dual-Filter Kawase Bloom 辉光 + CAS 锐化 + 保亮柔和高光肩部 + 智能自然饱和度），严格跳过 UI 相机保证文字锐利；按 `F3` 可随时显隐左上角极简实时帧率/帧时间监视条。
- **原生桌面键鼠 + 蓝牙/USB 实体手柄操盘**（保留原版贴身自动连招，亦可在设置中切回纯鼠标模式）：
  - **全面桌面分辨率与 Retina 适配**：基于 Unity 6 `DisplayInfo` 自动按显示器工作区（避开菜单栏/Dock/刘海）选择最佳默认窗口尺寸；标题/大地图/战斗设置均内置「显示模式（全屏/窗口）」与「分辨率档位（16:9 / 16:10 / 3:2 无黑边 / 21:9 / 原生）」切换并持久化记忆（含窗口拖拽自动记忆）；
  - **全场景宽屏视觉优化**：3D 战场、3D 过场与世界大地图支持最高 21:9 真宽屏全视野（含超宽屏边界防穿帮与全屏模态暗化）；纯 2D 菜单采用等比 3:2 居中 + 暗墨渐变暖铜细边画框；
  - 世界地图支持鼠标滚轮缩放。
- **纯单机离线体验**：离线玉石/商城逻辑、封印之洞 30 人本地排行榜、**3 槽位本地多存档系统**（独立保存/读取/清空并显示等级/进度/金币摘要）与跨设备明文 JSON 备份恢复（剪贴板 + 本地文件 + Finder 一键打开存档目录）。

---

## 操控键位一览

| 操作 | 键盘 / 鼠标 | 实体手柄 |
| :--- | :--- | :--- |
| 360° 走位 / 马战变道 | `W A S D` 或 方向键 | 左摇杆 |
| 闪避翻滚 / 马战跳跃 | `Space` / `Shift` / **鼠标右键** | `B` / `RB`（马战 `A`） |
| EX 蓄力 / 二三段追击 | 长按 `J`（QTE 闪烁时点按 `J` 或左键） | `A` |
| 擒拿突进（SP ≥ 50） | `K` / `E` / `L` | `X` / `Y` |
| 主角技能 1 ~ 5（副将时 `1` 为绝杀） | 数字键 `1` ~ `5` 或鼠标左键点击 | `LB + A / B / X / Y / RB` |
| 切换主角 / 副将 | `Q` | `Back / Select` 或 `L3` |
| 召唤战马 / 飞鹰宠物技 | `R` / `F` | `R3`（战马） / `LB + R3`（飞鹰） |
| 大地图缩放 & 全列表滚动 | **鼠标滚轮 / 触控板** | — |
| 剧情对白推进 / 跳过 | `Space` / `Enter` / 鼠标左键 | `A` |
| 暂停 / 恢复 / 返回 / 退出确认 | `Esc`（切后台自动静音并暂停战斗） | `Start / Menu` |
| 大地图快捷进入养成 / 直接出击 | `F` 铁匠 / `C` 属性 / `K` 技能 / `P` 战宠 / `A` 图鉴 / `Enter` 出击 | — |
| 无边框全屏 / 窗口切换 | `Cmd + F` / `F11` / `Alt + Enter`（支持自定义改键） | — |
| 显隐底部键位提示条 / 左上角性能 HUD | `H`（提示条） / `F3`（FPS 与帧时间） | — |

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
│   │   │   │   ├── Assets/OptimizeMacOSAssets.cs # macOS Metal 专属 BC7 纹理 + Vorbis/Streaming 音频优化
│   │   │   │   └── Build/BuildMacOS.cs      # Unity 6 无头 macOS ARM64 (Metal) 构建与 Info.plist 规范脚本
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

### 3. 安装到「应用程序」文件夹（可选）
```bash
rm -rf /Applications/UndeadSlayer.app
cp -R Builds/UndeadSlayer.app /Applications/
```

### 4. 在 Unity Editor 中迭代开发
直接使用 **Unity `6000.6.12f1`** 打开项目根目录即可编辑全部 20 个场景、脚本、Shader、材质与数值。

> **注意**：工程贴图已完成 ARGB4444 通道修复并带有 `.argb4444_fixed` 标记，**切勿删除该标记或重复运行 `tools/fix_argb4444_pngs.py`**。详细技术记录见 [docs/PORTING_NOTES.md](docs/PORTING_NOTES.md)。
