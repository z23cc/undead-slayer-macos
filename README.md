# 亡灵杀手 macOS 原生版（Undead Slayer macOS）

基于经典动作游戏《亡灵杀手》（v3.1.7）重建升级的 **macOS 原生 Apple Silicon（ARM64 + Metal）桌面版** Unity 6（`6000.6.12f1`）工程：剥离全部旧移动端壳/广告/计费依赖，内置实时高清画质重制管线、120Hz 高刷 Retina 窗口/全屏适配、离线存档备份与本地排行榜，并全面重构为桌面端**键鼠 + 实体手柄**动作操控体验。

> **开箱即用**：本仓库包含完整 macOS Unity 6 源码与资源（场景、脚本、预制体、已修复贴图、Noto Sans SC 子集字体、高清重制 Shader 与后处理、音频、动画与构建脚本），不含 `.app` 编译产物与 `Library/` 缓存。克隆后即可用 **Unity `6000.6.12f1`** 直接开发或一键出包。

---

## 核心特性

- **原生 Apple Silicon + Metal 渲染**：纯 `arm64` Mach-O 可执行文件，零 Rosetta 转译，Retina 高分屏 + 4× MSAA + VSync + 120 FPS（ProMotion 高刷支持）。
- **实时高清画质重制（支持设置/暂停菜单一键开关对比）**：
  - 升级全工程 5 大主力 3D Shader（112 个材质）：明亮冷暖半球环境光、纹理引导金属高光、菲涅尔轮廓边缘光、养成界面的影棚主光；
  - 轻量 3D 后处理管线（Dual-Filter Kawase Bloom 辉光 + CAS 锐化 + 保亮柔和高光肩部 + 智能自然饱和度），严格跳过 UI 相机保证文字锐利；
  - 全部 114 张 3D 贴图启用 Kaiser Mipmap + 三线性过滤 + Aniso 8，彻底消除斜视角地面闪烁。
- **原生桌面键鼠 + 蓝牙/USB 实体手柄操盘**（保留原版贴身自动连招，亦可在设置中切回纯鼠标模式）：
  - 全屏/窗口自由缩放（默认 `1440×900` 可拖拉窗口，3D 战场宽屏全视野、2D 菜单等比居中无拉伸）；
  - 世界地图支持鼠标滚轮缩放。
- **纯单机离线体验**：离线玉石/商城逻辑、封印之洞 30 人本地排行榜、跨设备明文 JSON 一键存档备份与恢复（剪贴板 + 本地文件）。

---

## 操控键位一览

| 操作 | 键盘 / 鼠标 | 实体手柄 |
| :--- | :--- | :--- |
| 360° 走位 / 马战变道 | `W A S D` 或 方向键 | 左摇杆 |
| 闪避翻滚 / 马战跳跃 | `Space` / `Shift` / **鼠标右键** | `B` / `RB`（马战 `A`） |
| EX 蓄力 / 二三段追击 | 长按 `J`（QTE 闪烁时点按 `J` 或左键） | `A` |
| 擒拿突进（SP ≥ 50） | `K` / `E` / `L` | `X` / `Y` |
| 主角技能 1 ~ 5（副将时 `1` 为绝杀） | 数字键 `1` ~ `5` 或鼠标左键点击 | 鼠标点击 |
| 切换主角 / 副将 | `Q` | 鼠标点击 |
| 召唤战马 / 飞鹰宠物技 | `R` / `F` | 鼠标点击 |
| 大地图缩放 | **鼠标滚轮** | — |
| 暂停 / 恢复 / 返回 / 退出确认 | `Esc` | — |
| 无边框全屏 / 窗口切换 | `Cmd + F` / `F11` / `Alt + Enter` | — |
| 显隐底部键位提示条 | `H` | — |

---

## 目录结构

```text
undead-slayer-macos/
├── Assets/
│   ├── Editor/
│   │   └── BuildMacOS.cs                    # Unity 6 无头 macOS ARM64 (Metal) 构建脚本
│   ├── Plugins/Assembly-CSharp-firstpass/   # 离线计费桩 (CmBillingAndroid.cs)
│   ├── Resources/
│   │   └── Shaders/RemasterPostFX.shader    # 轻量 3D 后处理 Shader (Bloom + CAS + 色彩分级)
│   ├── Scripts/Assembly-CSharp/
│   │   ├── DesktopPlatform.cs               # macOS 窗口/全屏快捷键、120Hz VSync 与提示条控制
│   │   ├── VirtualGamepad.cs                # 桌面端键鼠 + 实体手柄输入与 EX QTE 提示
│   │   ├── GraphicsRemaster.cs              # 实时高清画质重制总控与后处理挂载
│   │   ├── ScreenAdapter.cs                 # 宽屏 3D 全视野与 3:2 居中 UI 适配
│   │   ├── SaveBackup.cs                    # JSON 存档一键备份/恢复
│   │   ├── RankingManager.cs                # 封印之洞离线本地排行榜
│   │   └── ...                              # 全工程 100% 中文注释的战斗/养成/UI 脚本
│   ├── Shader/                              # 重制 3D 光照头 (UndeadRemasterLighting.cginc) 及主力 Shader
│   ├── Scene/                               # 全部 20 个游戏场景 (Ready ~ Ending)
│   ├── Font/                                # Noto Sans SC 子集矢量字体 (KE_12 / KE_bold_14)
│   ├── GameObject/ Texture2D/ AudioClip/ AnimationClip/ Mesh/ Material/
│   └── link.xml
├── Packages/                                # 精简 6 模块桌面端依赖清单
├── ProjectSettings/                         # Unity 6 macOS Metal 项目配置
├── tools/
│   ├── build_macos.sh                       # 一键自检 + Unity 6 无头编译 + Ad-hoc 签名 + 启动
│   ├── audit_scripts.py                     # 场景/预制体 GUID、旧粒子与 GUILayer 完整性自检
│   └── subset_fonts.py                      # 基于 hb-subset 的中文字体子集化脚本
├── docs/
│   ├── CODE_ARCHITECTURE.md                 # 全工程脚本架构与模块索引
│   ├── SAVE_KEYS.md                         # 存档键名完整对照表
│   └── PORTING_NOTES.md                     # 迁移、高清重制与 macOS 桌面化记录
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
