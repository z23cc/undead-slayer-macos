# 亡灵杀手 64 位移植技术说明（Unity 3.5.6f4 → Unity 2022.3.62f3）

## 1. 移植背景与目标
原包 `com.nhncorp.skundeadgr`（v3.1.7）基于 2012 年的 **Unity 3.5.6f4 (Mono)** 构建，仅提供 32 位 `armeabi-v7a`，并叠套了腾讯乐固壳、移动咪咕计费与多家广告 SDK：
- 在现代纯 64 位 Android 设备 / Apple Silicon ARM64 模拟器（无 `abilist32`）上无法安装或运行。
- 在 Android 16 真机（OnePlus Ace 2 Pro）上，旧版 Unity 3.5 自定义动态链接代理（`libunity_proxy.so` / `libmono_proxy.so`）不支持现代 Bionic `STT_GNU_IFUNC` 符号解析，启动即触发 `SIGSEGV`。

由于原游戏托管代码 `Assembly-CSharp.dll`（263 类 / 1,399 方法）无混淆且零原生 P/Invoke（`ImplMap = 0`），采用 **AssetRipper 导出 + Unity 2022.3 LTS 重建原生 `arm64-v8a` IL2CPP** 方案完成彻底 64 位化，同时剥离壳、计费与广告层。

---

## 2. 资产导出与批量迁移
1. **AssetRipper 2.0.0（macOS ARM64）导出**：
   - 共导出 2,084 项资产：20 个场景（`Ready` ~ `Ending`）、241 个 C# 脚本、11 个 Shader、596 张 `Texture2D`、58 段音频、421 段动画、231 个网格。
2. **自动化迁移脚本（`tools/migrate_project.py`）**：
   - 清理 5 个 AssetRipper 占位程序集与冲突 `AssemblyInfo.cs`。
   - 新增运行时粒子桥接组件 `Assets/Scripts/Assembly-CSharp/LegacyParticleEmitter.cs`（固定 GUID `a1b2c3d4e5f64789a0b1c2d3e4f56789`），用 Shuriken `ParticleSystem` + `ParticleSystemRenderer` 完整承接旧版参数，并暴露 `.emit`、`.ClearParticles()`、`.minEnergy`、`.maxEnergy`、`.rndVelocity`。
   - 将 64 个 `.prefab`/`.unity` 中的全部 **93 个旧版粒子组件**（`!u!15` / `!u!87` / `!u!12` / `!u!26`）无损转换为 `LegacyParticleEmitter`（残留旧粒子数 = 0）。
   - 批量升级 **169 个 C# 脚本**：`.particleEmitter` / `.audio` / `.animation` / `.renderer` / `.rigidbody` / `.collider` / `.camera` → `GetComponent<T>()`，`.active` → `.SetActive()` / `.activeSelf`，`.castShadows` → `.shadowCastingMode`，`UI_skill.cs` 中 `WWW` → `UnityWebRequestTexture`。
   - 升级 `Assets/Shader/Mobile-BumpSpec.shader` 为标准 `MobileBlinnPhong` 法线高光 Surface Shader。

---

## 3. 关键手工适配与 Bug 修复记录

| 文件 | 修改内容 | 解决的问题 |
| :--- | :--- | :--- |
| `Assets/Plugins/Assembly-CSharp-firstpass/CmBillingAndroid.cs` | 替换为纯 C# 离线桩（`IsMusicEnabled=true`、`GetActivateFlag=true`、`DoBilling` 直接成功回调） | 彻底移除移动计费 / 乐固 / 广告 Java SDK 依赖 |
| `Assets/Scripts/Assembly-CSharp/PaymentManager.cs` | 替换为安全离线空实现 | 避免缺失第三方 Java 类崩溃 |
| `Assets/Scripts/Assembly-CSharp/UI_Ready.cs` | `SceneManager.LoadScene("Intro")` + 防重入保护 | 避免首场景跳转异常或双加载 |
| `Assets/Scripts/Assembly-CSharp/UI_intro.cs` | 语言判断兼容 `ChineseSimplified` / `ChineseTraditional`；`Resources.Load("hsp_version")` 判空 | 修复新版本 Unity 简体中文设备默认落入英文的问题 |
| `Assets/Scripts/Assembly-CSharp/Crypto.cs` | `RijndaelManaged` (256-bit BlockSize) 改为标准 `Aes.Create()` (128-bit) + 空字符串保护 | 避免 IL2CPP 环境下存档加解密异常 |
| `Assets/Scripts/Assembly-CSharp/FPS.cs` | 移除已废弃的 `GUIText` | 修复 Unity 2022 编译错误 |
| `Assets/Scripts/Assembly-CSharp/MakeUI.cs`、`Monster_efs.cs` | 6 处 `GameObject.AddComponent(string)` 改为泛型 `AddComponent<T>()` / 反射 `Type` | 修复 6 处 `CS0619` 编译报错 |
| `Assets/link.xml` | 保留 `System.Security.Cryptography`、`Assembly-CSharp`、`Assembly-CSharp-firstpass` | 防止 IL2CPP 裁剪加密与反射类型 |
| `Assets/Editor/BuildAndroid64.cs` | 无头构建脚本（`arm64-v8a` IL2CPP、`OpenGLES3`、`minSdk 24`、`targetSdk 34`、横屏） | 自动化一键出包 |
| **523 张 `ARGB4444` 贴图**（`tools/fix_argb4444_pngs.py`） | 对全部 `textureFormat: 2` PNG 做 `(R,G,B,A) → (A,R,G,B)` 通道复原（由 `.argb4444_fixed` 防重入） | 修复 AssetRipper 2.0.0 导出 `ARGB4444` 通道循环右移导致的黄块透明底、蓝白马、阴影黑框问题 |
| `Assets/Scripts/Assembly-CSharp/Scenario.cs` + `ScenarioData.cs` | 拆分 `struct scenario` 至 `ScenarioData.cs`，并将 `scenario.cs` 重命名为精确大小写 `Scenario.cs`（保留 GUID `056bcbda138332462acfc746825bd8ce`） | 修复 macOS APFS 大小写不敏感导致 Unity 误将 `Scenario` 识别为非 `MonoBehaviour`、进入大地图后 `UI_map.SceneStart_Delay` 报 `NullReferenceException` 卡死无 UI 的问题 |

---

## 4. 验证记录与已知说明
- **构建产物**：`Builds/UndeadSlayer-arm64.apk`（43 MB，仅包含 `lib/arm64-v8a/{libil2cpp.so, libmain.so, libunity.so}`）。
- **验证环境**：Android 16（API 36）ARM64 模拟器 `dcode-pja110`（`emulator-5554`，OpenGL ES 3.1）。
- **已验证路径**：
  - `Ready` → `Intro` 主界面（火焰粒子、角色披风头发透明贴图、按钮交互）
  - `Story` 序章过场与 3D 实时战斗（白马、血迹、刀光、阴影、灵魂粒子、血条/蓝条 HUD）
  - `Story` → `Map` 大地图剧情对话（`Scenario`）、大地图 HUD、金币/玉佩/钥匙栏、技能新手引导
  - 运行日志零 `Exception`、零 `NullReferenceException`、零缺失脚本告警。
- **已知无害项**：
  - `AI_StoryEnemy:OnTriggerEnter` 会打印 `PlayOneShot was called with a null AudioClip` 警告（原游戏工程未配置音效槽，不影响运行）。
  - 英文系统环境的模拟器默认显示英文文本，可在标题右上角暂停/设置图标中一键切换中文；中文系统真机默认直接显示中文。
  - **切勿删除根目录 `.argb4444_fixed` 后重复运行 `tools/fix_argb4444_pngs.py`**，否则贴图通道会被二次旋转。

---

## 5. Unity 2022.3.62f3 → Unity 6（`6000.6.12f1`）升级记录
稳定版 2022.3 已打标签 `v2022.3-stable`，随后完整升级至 **Unity `6000.6.12f1`（Apple Silicon）**，主要改动如下：
1. **场景管理 API 现代迁移**：将 23 个脚本中的全部 45 处 `Application.LoadLevel*` / `Application.loadedLevel*` 替换为 `UnityEngine.SceneManagement.SceneManager`（含 `Loading_horse.cs` 的 `LoadSceneAsync(..., LoadSceneMode.Additive)` 与 `Login_again.cs` 的 `GetActiveScene().buildIndex`）。
2. **构建脚本与包清单升级**：
   - `Assets/Editor/BuildAndroid64.cs` 切换为 `UnityEditor.Build.NamedBuildTarget.Android`、`AndroidSdkVersions.AndroidApiLevelAuto`（自动对齐 SDK 36）。
   - 清理 `Packages/manifest.json` 中 2022.3 遗留的无用包及 Unity 6.6 已移除的 `com.unity.modules.vr`。
   - 安装 Unity 6.6 Android 工具链（NDK r27c、OpenJDK 17、SDK Build Tools 36、Platforms 34/36/37），实测 `libil2cpp.so`（15.5 MB）、`libunity.so`、`libmain.so` 的所有 `PT_LOAD` 段均原生满足 **16KB（`0x4000`）页对齐**。
3. **修复 Unity 6 IMGUI TextCore 位图字体失效问题**：
   - Unity 6.6 的 IMGUI 切至 TextCore 渲染，加载 Unity 3.5 无 `m_FontData` 的静态位图字体 `KE_12.asset` / `KE_bold_14.asset` 时报错导致 UI 文本空白。
   - 替换为开源 SIL OFL 1.1 协议的 **Noto Sans SC** 动态矢量字体（`Assets/Font/KE_12.otf` `fontSize=24`、`Assets/Font/KE_bold_14.otf` `fontSize=28`，保留原 GUID 并启用 `includeFontData: 1`），同步更新 17 个 `.guiskin`/`.prefab`/`.unity` 引用为 `type: 3` 及 `ingame_txt.prefab` 的字体材质。
4. **Unity 6.6 Android 16 实机全链路验证**：
   - 在 `dcode-pja110`（Android 16 / API 36）实测通过：中/英双语切换弹窗、标题页、大地图 HUD、第一关关卡弹窗、奔马异步叠加加载场景（`Loading` → `Stage`）、第一关 3D 庭院战斗与新手教学弹窗均清晰渲染，Logcat 零字体警告、零 C# 异常、零崩溃。

---

## 6. 全面优化记录（稳定性、全面屏适配、包体瘦身与 0 告警构建）
在 `v6000.6-stable` 基础上完成一轮工程级全面优化：
1. **关键 Bug 修复与运行时健壮性**：
   - **修复离线商城曲玉充值阻断**：`CmBillingAndroid.GetActivateFlag` 原返回 `true` 导致 `UI_cashshop.cs` 逻辑 `!GetActivateFlag(...)` 恒为 `false`（且原代码含字面量 `"itemindex[select_itemidx]"` 笔误），已修复为 `false` 与正确索引传参，实测商城点击曲玉包可直接触发 `DoBilling → OnBillingResult → ItemDelivery` 到账。
   - **补齐文件/网络/存档容错**：`UI_cashshop.cs` 购买记录增加 `File.Exists` 与 `using` 释放，并给 `Resources.Load("hsp_version")` 与 `Application.OpenURL` 增加空值/异常保护；`UI_skill.cs` 移除已失效的 `http://ozd.dn.hangame.com/...` 明文 HTTP 请求及 `UnityWebRequest` 泄漏，改为离线展示技能 Lv1~Lv5 完整数值预览表；`Crypto.cs` 为 `Decode`/`DecryptRJ256` 补充 `try/catch`；`AI_StoryEnemy.cs` 为 `PlayOneShot` 补充 `AudioClip` 判空。
   - **清理全部废弃 API 与构建报错**：`BuildAndroid64.cs` 同步 `minSdkVersion = AndroidApiLevel26` 并显式关闭 Swappy（避免模拟器 `EGL_emulation` 首帧死锁），构建前自动清理 `Library/Bee/.../assets/bin/Data/` 防止增量构建残留旧 `.split*` 分片导致包体膨胀或 `Loading.AsyncRead` 死循环；替换全工程残留的 `GetChildCount()`、`Rigidbody.drag`、`Transform.RotateAround`，实现全工程 **0 Error / 0 Warning** 编译。
2. **现代全面屏与 SafeArea 适配（`ScreenAdapter.cs`）**：
   - 新增 `Assets/Scripts/Assembly-CSharp/ScreenAdapter.cs`：在满足 `Screen.safeArea` 的前提下将 960×640（3:2）IMGUI 与 3D UI 相机（`Cam_UI`）保持原始比例对称居中，消除 20:9 全面屏横向拉伸；同时让 3D 战斗与过场主相机（`Stage`/`Story`/`Stage_ride`/`Loading`/`Story_2~4`）以真实宽高比全屏渲染，电影上下黑边与转场黑幕自动铺满物理屏幕；同步修正全部 25 个 `OnGUI` 与 9 个拖拽/音量滑条脚本的触控坐标映射。
3. **高频热路径性能缓存**：
   - 在 `AI_StoryEnemy.cs`（消除 52 处重复 `GetComponent`）、`Cha_Control_ride_horse.cs`、`Cha_Control.cs`（含 `guicam.pixelRect` 边界过滤与 `Camera.main` 缓存）、`AI_Enemy01.cs`、`AI_Boss01.cs`、`Cam_intro.cs` 中缓存高频组件引用。
4. **Noto Sans SC 字体子集化与包体瘦身**：
   - 新增可复现裁剪脚本 `tools/subset_fonts.py`（基于 HarfBuzz `hb-subset`），保留全工程 100% 出现字符 + ASCII/标点 + 全部 3,755 个 GB2312 一级常用汉字（共 4,615 码位），双字体总大小由 **16.09 MB 降至 1.91 MB（-88.1%）**，最终 `Builds/UndeadSlayer-arm64.apk` 由 **57.7 MB 缩减至 44.8 MB（-12.9 MB / -22.4%）**，全部原生 `.so` 仍保持 16KB（`0x4000`）页对齐。
5. **场景旧组件清理与审计增强**：
   - 批量移除全部 19 个场景中 Unity 6 已废弃的 `GUILayer`（`!u!92`）组件，并在 `tools/audit_scripts.py` 中新增零 `GUILayer` 校验项。

---

## 7. 深度体验与极致瘦身优化记录（第二轮）
1. **防误触返回键、画质解放与防熄屏**：
   - 重构 `Login_again.cs` + `QuitGUI.cs` + `UI_cashshop.cs`：战斗内按 Android 返回键呼出暂停菜单，养成子界面返回大地图，商城逐级关闭，大地图与标题页呼出原版原生二次确认退出弹窗（`Resources/Quit.prefab`），杜绝全面屏侧滑返回直接杀进程。
   - `QualitySettings.asset`（Android 默认档）与 `ScreenAdapter.cs` 启用 **4× MSAA 抗锯齿**、强制各向异性过滤与 `SleepTimeout.NeverSleep` 防熄屏。
2. **封印之洞本地排行榜 & 跨设备 JSON 存档备份**：
   - `RankingManager.cs` 改造为纯离线 30 人三国名将排行榜（双语名称），自动整合 `score_cave` / `score_cave_best` 并高亮当前玩家排名，彻底盘活封印之洞无尽模式。
   - 新增 `SaveBackup.cs`，在标题设置页（`UI_intro.cs`）提供一键**“备份存档 / 恢复存档”**，以明文 JSON 同步读写系统剪贴板与 `save_backup.json`，并在恢复时按新设备密钥重新加密写回 `PlayerPrefs`，彻底解决换机/重装丢档问题。
3. **ASTC 贴图硬件压缩、音频流式化与引擎模块裁剪**：
   - 新增 `Assets/Editor/OptimizeAndroidAssets.cs`：保留 `.png` 原像素不变，为全工程 756 张贴图配置 Android ASTC 压缩（UI/立绘/法线 `ASTC 4×4`，3D/特效 `ASTC 6×6`，应用图标保持 `RGBA32`），**纹理显存由 110.5 MB 降至 31.7 MB（-71.3%）**；为 83 段音频配置 Android Vorbis（长 BGM 使用 `Streaming`，短音效使用 `DecompressOnLoad + ForceToMono`）。
   - `Packages/manifest.json` 从 37 个模块精简至 7 个核心模块并启用 `stripEngineCode = true`（配 `Assets/link.xml` 保底），`libunity.so` 从 **30.0 MB 缩减至 20.37 MB（-32.2%）**。
   - 合成 512×512 高清桌面图标及 Android 自适应前景/背景图标（`app_icon_512.png` / `app_icon_bg.png` / `app_icon_fg.png`），启动背景设为纯黑。
   - 最终 `Builds/UndeadSlayer-arm64.apk` 由最初 Unity 6 版本的 **57.7 MB 压至 39.85 MB（38.0 MiB，累计瘦身 17.9 MB / -31.0%）**，全工程 0 Error / 0 Warning，全部 `.so` 原生保持 16KB（`0x4000`）页对齐，并在 OnePlus Ace 2 Pro（Android 16）真机实测通过。

---

## 8. 引擎级实时高清画质重制记录（方案 A）
1. **主力 3D Shader 光影重制（112 个 3D 材质）**：
   - 新增统一光照头 `Assets/Shader/UndeadRemasterLighting.cginc`，升级 `Mobile-VertexLit-OnlyDirectionalLights.shader`、`Mobile-Diffuse.shader`、`Mobile-VertexLit.shader`、`Mobile-BumpSpec.shader` 与 `Mobile Lightmap Only.shader`：
     - 保留原版明亮通透的日照/月光基调，用明亮冷暖半球环境光替代 `{1,1,1}` 死平纯白环境光，增加纹理引导金属高光（Blinn-Phong）与菲涅尔轮廓边缘光（Rim Light）；无方向光的养成/战宠场景自动提供影棚主光。
     - 通过全局 Shader 参数 `_RemasterStrength` 支持零变体开销的实时原版/高清切换。
2. **轻量 3D 后处理管线与实时开关**：
   - 新增 `Assets/Resources/Shaders/RemasterPostFX.shader`（Dual-Filter Kawase Bloom 辉光 + CAS 对比度自适应锐化 + 保亮柔和高光肩部 + 智能自然饱和度，零暗角/零压暗）与全局控制器 `Assets/Scripts/Assembly-CSharp/GraphicsRemaster.cs`，仅作用于 3D 主相机，严格跳过 `Cam_UI` 与纯 2D 菜单。
   - 在标题页设置（`UI_intro.cs`）、战斗暂停菜单与战斗设置（`UI_Ingame_GUI.cs`）加入一键实时切换按钮「高清画质：开 / 关」。
3. **3D 贴图抗闪烁与高精压缩**：
   - 升级 `Assets/Editor/OptimizeAndroidAssets.cs`，自动识别全部 114 张 3D 材质贴图（严格不碰 UI/2D）启用 **Kaiser Mipmap + Trilinear 三线性过滤 + Aniso 8**，并将 102 张 `≤256×256` 角色/武器/Boss 贴图提升为近无损 **ASTC 4×4**。
   - 最终 `Builds/UndeadSlayer-arm64.apk` 为 **41.75 MiB（43,779,598 B）**，全工程 0 Error / 0 Warning（C# 与 Shader 全零警告），全部 `.so` 原生保持 16KB（`0x4000`）页对齐，真机实测通过。

---

## 9. 现代双指浮动虚拟手柄与国风勋章按键（默认开启）
1. **左半屏浮动 360° 虚拟摇杆 + 右手国风金属勋章按键（`VirtualGamepad.cs`）**：
   - 新增可复现的 4× 超采样国风美术生成脚本 `tools/generate_gamepad_art.py`，输出 8 张 256×256 青铜金纹金属勋章与罗盘摇杆贴图至 `Assets/Resources/Gamepad/`（ASTC 4×4、Clamp、关闭 Mipmap）：含「闪避」疾风双刃、「蓄力」鎏金光翼剑、「擒拿」赤焰铁爪、「跳跃」翠影双翼、青铜四向罗盘底盘、锻铁凹面摇杆帽及随推杆角度动态旋转的金色方向光弧。
   - 依据 `Camera_UI`（`y=2, orthoSize=1`）与 `ScreenAdapter` 精确计算 5 个技能槽的物理像素通道，在宽屏与刘海/挖孔安全区下自动保证右侧 3 枚勋章按键与 5 号最底技能槽**零重叠**。
2. **战斗多点触控与全模式无缝接入**：
   - 接入 `Cha_Control.cs`、`Cha_Control_ride_horse.cs` 与 `Icon_Skill_p.cs`：战斗内自动解锁多点触控并按 `fingerId` 独立追踪，左手拉摇杆走位的同时右手可无缝点击技能/副将/宠物/暂停或触发翻滚闪避、EX 蓄力（含 QTE 窗口「追击!」脉冲高亮）、SP≥50 擒拿突进；马战关自动切换左摇杆控马 + 「跳跃」键；顺带支持蓝牙/USB 实体手柄与键盘输入。
   - 在标题设置（`UI_intro.cs`）、战斗暂停与战斗设置（`UI_Ingame_GUI.cs`）加入一键切换「虚拟手柄：开 / 关」，默认开启虚拟手柄，随时可切回原版单指触屏。

---

## 10. macOS 原生桌面版独立仓库拆分与桌面化改造
1. **纯 macOS 桌面仓库瘦身与隔离**：
   - 剥离全部 Android 专用脚本与依赖（`BuildAndroid64.cs`、`OptimizeAndroidAssets.cs`、`build_android64.sh`、`com.unity.modules.androidjni`、`AndroidJavaObject` 及移动端触屏勋章资源），`Packages/manifest.json` 精简至 6 个纯桌面核心模块。
   - 新增 `Assets/Editor/BuildMacOS.cs` 与 `tools/build_macos.sh`，一键无头构建 Apple Silicon 原生 `arm64` + Metal 渲染的 `Builds/UndeadSlayer.app`（自动 Ad-hoc 签名、1440×900 可缩放 Retina 窗口）。
2. **原生键鼠 + 实体手柄与桌面窗口体验**：
   - 新增 `DesktopPlatform.cs`（120Hz VSync、`Cmd+F` / `F11` / `Alt+Enter` 无边框全屏切换、`H` 隐藏底部键位条）。
   - 重构 `VirtualGamepad.cs`、`Cha_Control.cs`、`Icon_Skill.cs`、`UI_map.cs`、`Login_again.cs` 与 `UI_Ingame_GUI.cs`：支持 `WASD` 移动、`Space/Shift/右键` 闪避与跳马、`J` 长按 EX 蓄力及金色 QTE 追击提示、`K/E` 擒拿、`1~5` 技能、`Q` 副将、`R/F` 战宠、大地图滚轮缩放以及 `Esc` 暂停/恢复切换。

---

## 11. Unity 6 标准项目目录重构与程序集模块化
彻底清除 AssetRipper 导出残留的旧目录命名（`AnimationClip/`、`AudioClip/`、`GameObject/`、`MonoBehaviour/`、`Texture2D/`、`Scripts/Assembly-CSharp/`、`Plugins/Assembly-CSharp-firstpass/` 等），升级为标准 Unity 6（`6000.x`）工程架构：
1. **顶层隔离**：`Assets/` 根目录仅保留 `_Project/`（全部自研资产，下划线置顶）与 `Plugins/`（外部/离线兼容层），消除所有松散顶层文件。
2. **语义分层与零 GUID 损失**：全部 2,320 项资产连同 `.meta` 原子迁移至 `Art/`（`Animations`/`Fonts`/`Materials`/`Meshes`/`Shaders`/`Textures`/`UI`）、`Audio/`（`Music`/`SFX`）、`Prefabs/`（`Characters`/`Combat`/`Environment`/`UI`/`VFX`）、`Resources/`（内部相对路径 100% 保持兼容）、`Scenes/`（`Boot`/`Gameplay`/`Menus`/`Story`）、`Scripts/`（`Runtime/*` + `Editor/Build`）与 `Settings/`（`Icons`/`link.xml`）。
3. **Assembly Definitions（`.asmdef`）模块化**：建立 `UndeadSlayer.Plugins.OfflineBilling`、`UndeadSlayer.Runtime` 与 `UndeadSlayer.Editor` 三层显式程序集边界，并同步更新 `Assets/_Project/Settings/link.xml`、`ProjectSettings/EditorBuildSettings.asset` 及 `tools/` 脚本。
4. **工程规范文件**：补齐标准 Unity 6 `.gitattributes`（含 `UnityYAMLMerge` 规则与二进制保护）、`.editorconfig` 及完整 `.gitignore`。

---

## 12. 桌面端分辨率、Retina 与宽屏全面适配优化
1. **Retina 安全的桌面分辨率管理与持久化（`DesktopPlatform.cs`）**：
   - 基于 Unity 6 `Screen.mainWindowDisplayInfo` 读取当前显示器的物理像素与安全工作区（`workArea`），修复原逻辑在 2× Retina 屏退出全屏时被封顶在 1080 物理像素导致窗口过小的问题；首次启动按工作区自动计算舒适窗口尺寸，支持常用 16:9 / 16:10 / 3:2 无黑边 / 21:9 档位切换，并持久化保存全屏偏好与鼠标拖拽后的窗口大小（0.6 秒防抖）。
   - 在标题设置（`UI_intro`）、大地图设置（`UI_map`）与战斗设置（`UI_Ingame_GUI`）统一新增「全屏/窗口」与「分辨率」切换按钮。
2. **全相机动态宽高比与超宽屏防护**：
   - 修复 `Cam_Loading`、`Cam_Loading_Story`、`Cam_Move_story`、`Cam_Move_story2` 运行中改分辨率或切全屏时不刷新 `projectionMatrix` 导致的画面拉伸。
   - `ScreenAdapter` 将 3D/大地图宽屏视口安全封顶在 `21:9`（`2.4f`），`Cam_Move` 在 `aspect > 1.85f` 时动态收紧水平移动边界，避免超宽屏露出战场边缘。
3. **大地图真宽屏展开、高分提示条缩放与精致桌面画框**：
   - `Map` 世界大地图升级为真宽屏正交视野（`CamScroll` 动态同步宽高比并按底图实际 `±3.55` 边界钳制，16:10 / 16:9 / 21:9 零黑边）；同步为 `UI_map`、`Scenario`、`UI_cashshop`、`UI_Ingame_GUI`、`RankingUI`、`QuitGUI` 补齐 3:2 IMGUI 裁剪与全屏暗化/宽屏电影遮幅。
   - 纯 2D 3:2 菜单页与 32:9 超宽屏边缘将纯黑边升级为暗墨渐变 + 暖铜细边画框；修复 `VirtualGamepad` 在 4K/Retina 屏下底部键位提示条与 QTE 字号上限过低的问题，并消除 `BuildMacOS.cs` 的 Standalone 图标数量告警。

---

## 13. macOS 全面优化（桌面操控、Metal 软阴影、120Hz 插值、BC7/Vorbis 瘦身与绝对 0 告警）
1. **桌面操控与系统融合**：
   - 全量列表接入鼠标滚轮与触控板滑动：`UI_forge`、`UI_skill`、`UI_cashshop`（横向商品 + 纵向记录）、`UI_map`（副将列表）、`UI_archive` 与 `RankingUI`。
   - 完整实体手柄战斗映射：`LB + A/B/X/Y/RB` 释放 1~5 号技能，`Select/L3` 切副将，`R3` / `LB+R3` 唤战宠，`Start` 暂停/返回；`Scenario` 与 `Cam_Move_story2` 支持 `Space`/`Enter`/`A` 推进与跳过剧情。
   - `DesktopPlatform.OnApplicationFocus` 实现切后台自动静音 + 战斗自动暂停；`SaveBackup.OpenBackupFolder` 支持在设置页一键打开 Finder 存档目录。
2. **Apple Silicon Metal 实时软阴影与 120Hz 平滑**：
   - 为 4 个主力 3D 角色 Shader 增补 `ShadowCaster` 通道，为战场地面 `Mobile Lightmap Only.shader` 接入 `ForwardBase` 阴影采样（随 `_RemasterStrength` 实时 A/B 切换）；`GraphicsRemaster` 动态配置方向光 `VeryHigh` 软阴影并为战斗刚体启用 `RigidbodyInterpolation.Interpolate`。
3. **绝对 0 告警与包体/显存深度瘦身**：
   - 为全工程 16 个纯代码初始化的静态数据表与语言表字段补齐 `[System.NonSerialized]`，彻底消除全部 Unity 6 `UAC1001`/`UAC1009` Roslyn 分析器告警；移除 3 处局内强制 `GC.Collect()` 卡顿点及死代码 `CmBillingAndroidDemo.cs`。
   - 新增 `OptimizeMacOSAssets.cs` 为 macOS Standalone 全量配置高质量 **BC7** 硬件纹理压缩与 **Vorbis / Streaming** 音频，并扩展 `tools/build_macos.sh --dmg` 支持一键生成压缩 `.dmg` 安装镜像。

---

## 14. 次世代高清超分、多存档位、自定义改键与 Unity 6 自动化测试体系
1. **228 张核心美术贴图 2× 预乘 Alpha 保边超分（`tools/upscale_textures.py`）**：
   - 自动排除全部 60 个 `GUIStyle` 9 宫格贴图（避免 `m_Border` 像素切边变形），对世界大地图（2048²）、标题与场景背景（1920×1280）、全部 3D 角色/Boss/怪物/武器贴图（512²）及剧情/Boss 立绘（1024²）执行预乘 Alpha Lanczos4 + 双边去块 + 细节保边锐化（`.textures_upscaled_2x` 防重入），并统一以高质量 BC7 重新导入。
2. **地面程序化浮雕质感、8× MSAA / 帧率档位与 `F3` 实时性能 HUD**：
   - `Mobile Lightmap Only.shader` 新增零额外采样的屏幕导数微浮雕算法，增强石板/城墙立体层次；`DesktopPlatform` 默认启用 Apple Silicon 8× MSAA，提供设置内 `4x/8x MSAA` 与 `60/120/不限 FPS` 切换及 `F3` 极简实时帧率/帧时间监视条。
3. **3 槽位本地多存档、自定义键位与大地图快捷键**：
   - 扩展 `SaveBackup` 支持 3 个独立本地槽位（`slots/slot_1~3.json`）及等级/通关/货币/时间摘要，可在标题页多存档面板自由保存、读取、清空或导入导出 JSON。
   - 新增 `KeyBindings.cs` 支持 15 项战斗键位自由改键（含鼠标侧键、冲突自动互换与一键恢复默认），同步实时更新底部键位提示与 EX QTE 提示；大地图新增 `F`/`C`/`K`/`P`/`A` 快捷进入各养成界面及 `Enter`/`Space` 快速出击。
4. **macOS `Info.plist` 规范、现代 `diskutil` DMG 与 Unity 6 EditMode 测试套件**：
   - `BuildMacOS.cs` 新增后处理自动规范化 `Info.plist`（中文本地化、有效 `CFBundleVersion`、`NSHighResolutionCapable`、`GCSupportsControllerUserInteraction`，移除多余的 `NSAllowsArbitraryLoads`）；`tools/build_macos.sh` 优先使用 macOS 现代 `diskutil image create from` 打包零警告 DMG。
   - 接入内置 `com.unity.test-framework 1.8.0`，建立标准 `Assets/_Project/Scripts/Tests/Editor/`（`UndeadSlayer.Tests.Editor.asmdef`）与 8 项核心自动化回归测试（`./tools/build_macos.sh --test`）。

---

## 15. 玩法重制平衡、动作手感深度、宽屏贴边 HUD、终局模式与跨平台构建
1. **单机重制平衡（`SinglePlayerBalance.cs`）**：
   - 默认开启并支持在标题/大地图/战斗设置中一键切换回原版数值；移除 `TimeControl` 现实等待冷却（副将战后自动满血恢复）；通过三星完美通关、首通/重复击杀 Boss 关卡、封印之洞每 5 波及成就领奖自然发放曲玉与强化石；抬高 `UI_forge` 锻打进度随机下限并保底至少 `+1` 攻击，强化重置与槽位扩容降至 2 曲玉。
2. **动作战斗手感与表现升级（`CombatEnhancements.cs` + `Cha_Control` + `Cha_Weapon` + `AI_Boss01` + `AI_Enemy01`）**：
   - **极限闪避（子弹时间）**：敌方攻击碰撞体命中翻滚无敌帧内自动触发 `0.46s` 慢动作（`0.28x` 平滑恢复，严格避让暂停与教学冻结）+ 金边闪光 + 回复 18 SP 与 0.5 魂石 + 连击加成。
   - **打击顿帧与连击评级 HUD**：重击/EX/擒拿/Boss 破防与斩杀触发 32~52ms 微顿帧（`0.08x` 防止旧脚本零时间步除零）；实时追踪连击数与 `D / C / B / A / S / SS / SSS` 动作评级。
   - **顶部 12 名将专属血条横幅**：为全部 12 名 Boss 绘制带平滑拖尾扣血条、二阶段觉醒标识与修罗标签的顶部横幅。
   - **战中双武器快速切换**：扩展 `KeyBindings` 至 16 项（新增 `SwapWeapon`，默认 `Tab`），支持战斗中循环切换背包内已拥有的武器并实时切换模型、动画流派、面板属性与特效词条。
3. **宽屏贴边战斗 HUD 与透明属性对比**：
   - 扩展 `ScreenAdapter` 与 `Cam_UI` / `Icon_Skill`：战斗场景开启「宽屏贴边 HUD」后，将 `Cam_UI` 正交投影按实际宽屏比例对称扩展并缓存锚点外移左右 HUD 元件，释放中央视野同时保证 100% 精准 3D 射线点击；支持暂停菜单实时切换。
   - `UI_forge` 新增已装备武器/防具绿红属性差值显示；`General_Stat` + `UI_map` 新增副将兵种、隐藏资质总评（`/36`）及与当前出战副将的绿红属性对比。
4. **终局可重玩性（`EndgameModes.cs` + `Spawn` + `UI_map` + `UI_result`）**：
   - **无双修罗难度（NG+）**：提升小怪与 Boss 血量/攻速/伤害并提供 `1.5×` 金币与额外曲玉/强化石奖励。
   - **名将连战（Boss Rush）**：世界地图专属入口，连续讨伐魏延至董卓全部 11 位主线名将（含刘备二阶段觉醒），波次间自动回复 35% HP/SP 与 2 魂石，持久化记录普通/修罗最快速通时间并结算高额奖励。
5. **跨平台构建脚本、回归测试与开源规范**：
   - 新增 `BuildWindows.cs`（Win64 D3D11/Vulkan）与 `BuildLinux.cs`（Linux/Steam Deck x64 Vulkan/OpenGLCore）；将 `ProjectIntegrityTests.cs` 扩充至 11 项 EditMode 自动化测试，并在 `README.md` 补充非商业怀旧技术重制声明。

---

## 16. 现代动作 ARPG 2.0 升级（输入缓冲、预警与闪白、Boss 破防、战魂赐福三选一、战术雷达与词条重铸）
1. **160ms 输入缓冲、闪避取消后摇与援护反击切将（`VirtualGamepad.cs` + `Cha_Control.cs` + `UI_Ingame.cs`）**：
   - 将闪避、擒拿、跳跃、EX QTE、技能 1~5、切将与换武升级为时间戳式 `160ms` 输入缓冲，并在普通挥砍硬直期允许翻滚取消后摇。
   - 触发极限闪避后开启 `1.15s`「援护反击」窗口（期间按 `Q` 0 SP 切换副将并赋予 `1.2s` 无敌），同时开启 `4.0s` 极限闪避反击增益与 `Tab` 换武后 `5.0s`「切刃连携」增益。
2. **地面攻击预警与 0 分配 Shader 受击闪白（`CombatTelegraphAndFlash.cs` + `UndeadRemasterLighting.cginc` + `AI_Boss01` + `AI_Enemy01`）**：
   - 使用工程 `Always Included Shaders` 内置 `Sprites/Default` 程序化绘制 Boss 圆形范围预警、前方冲锋红毯与小怪挥砍警戒环（零独立贴图依赖、跨平台零粉屏风险）。
   - 在 `UndeadRemasterLighting.cginc` 增加 `_HitFlash` 参数并通过 `MaterialPropertyBlock` 驱动 50~60ms 炽白受击闪光，避免材质实例化与 GC 分配。
3. **Boss 金色架势破防条（Poise / Stagger）与本局战斗数据追踪（`AI_Boss01.cs` + `CombatEnhancements.cs` + `UI_result.cs`）**：
   - 顶部 Boss 横幅下方新增金色架势槽：普攻/重击/技能/极限闪避持续削韧，归零后触发 5.0 秒 **「破防易伤 1.5×」** 窗口与击破顿帧。
   - `CombatEnhancements.RunStats` 全程记录最高连击、极限闪避、Boss 破防、援护反击、切刃换武、斩敌数、总伤害与赐福汇总，在结算页 `UI_result` 左上角呈现现代玻璃态「本局高光战报」卡片。
4. **Roguelite 局内「战魂赐福 · 三选一」（`RogueliteBoons.cs` + `Spawn.cs` + `UI_Ingame.cs` + `Icon_FillBox.cs`）**：
   - 实现 12 种分稀有度（普通/稀有/传说）局内强化卡，在名将连战波间、封印之洞波间与多波次主线关卡中弹出，支持鼠标、`1/2/3` 与手柄 `A/X/B` 快捷选卡；在标题、大地图与战斗暂停设置中提供一键开关（默认开启）。
5. **左下角战术雷达小地图与铁匠铺词条重铸（`CombatEnhancements.cs` + `SinglePlayerBalance.cs` + `UI_forge.cs`）**：
   - 新增左下角实时战术雷达（`M` 键或设置页一键开关），显示主角朝向、小怪红点、Boss 金点与掉落光点；铁匠铺新增「重铸」功能，消耗金币刷新武器千位特殊词条并将 1 星白板同步觉醒为 2 星。
   - `ProjectIntegrityTests.cs` 扩充至 15 项 EditMode 自动化测试，覆盖战魂赐福三选一与倍率、武器词条重铸保底算法、160ms 输入缓冲与战术雷达开关。

---

## 17. 高水准美术迭代里程碑 1（暗黑水墨鎏金重绘、全 3D 法线贴图 PBR 与 Blender 5.2 精雕武器）
1. **统一画风重绘与零白边透明抠图（`tools/process_remaster_art.py`）**：
   - 重绘主标题 1920×1280 全景概念图 `bg_intro.png`、汉宫木廊 `bg_castle_inner.png`、无文字高清夏侯惇 macOS 应用图标 `app_icon_512.png`。
   - 为 Roguelite 战魂赐福系统绘制全部 **12 枚分稀有度手绘鎏金徽章**（精锐银铜 / 稀有绯金 / 传说盘龙皇金，`Resources/Boons/boon_0~11.png`），同步接入 `RogueliteBoons.cs` 三选一卡面居中展示与战斗左上角图标徽章条。
   - 确立暗黑水墨厚涂 Boss 切入大立绘标准，完成首批 **吕布（`portrait_boss10.png`）** 与 **魏延（`portrait_boss1.png`）** 重绘及色键去溢色精准透明抠图（零绿边/品红边）。
2. **全工程 3D 逐像素法线贴图 PBR 管线（`tools/generate_pbr_maps.py` + 5 大 Shader + `ApplyRemasterArtAssets.cs`）**：
   - 使用双边去噪 + 多尺度 Scharr 梯度为 6 套 3D 战场（`map01~06`）、全部 11 位 Boss、全套主角铠甲（`costume01~16`）、全部敌兵与武器自动合成 **104 张切线空间法线贴图**（Metal `BC5` + Kaiser Mipmap）。
   - 在 `UndeadRemasterLighting.cginc` 引入屏幕空间 CotangentFrame 逐像素法线扰动，升级 `Mobile-Diffuse` / `Mobile-VertexLit*` / `Mobile Lightmap Only` 全部支持 `_BumpMap`（无需旧网格顶点 TANGENT），自动绑定至 86 个 3D 材质，原版/重制一键平滑切换。
3. **Blender 5.2 精雕三大主角流派 3D 武器（`tools/blender/forge_hero_weapons.py`）**：
   - 通过 Blender 5.2.1 无头 `bmesh` 建模与 EEVEE 四视图质检，重铸 `wp_0`（汉环首重剑，746 tris）、`wp_1`（狼牙双弯刀，440 tris）与 `wp_2`（鎏金龙牙枪，608 tris），配合程序化锻钢/鎏金/缠革/漆木 PBR 漫反射+法线图集（`wp_remaster_atlas`），导入 Unity 严格保持原握柄原点与 `+Z` 刃尖朝向（误差 ≤ 4mm），开启实时投射阴影。
   - `ProjectIntegrityTests.cs` 扩充至 **16 项** EditMode 自动化测试，自动校验 12 枚赐福徽章、3 把 Blender 高模武器轴向边界与 3D 法线贴图绑定。

---

## 18. 高水准美术迭代里程碑 2（全 11 名将大立绘、20 枚主动技能图标、主角头像与 4 把 Blender 传说武器）
1. **全 11 位名将 Boss 大立绘 + 主角 HUD 头像全员统一（`tools/process_remaster_art_m2.py`）**：
   - 补齐剩余全部 9 位主线名将切入大立绘（黄忠、马超、庞统、赵云、张飞、关羽、诸葛亮、刘备、董卓，`portrait_boss1~11.png` 1024² RGBA）及主角夏侯惇战斗头像（`prt_cha.png` 256² RGBA），采用色键去溢色精准抠图，在名将连战与主线全流程中实现 100% 暗黑水墨厚涂画风一致。
2. **全部 20 枚主角主动技能图标重绘（`sk_1.png` ~ `sk_20.png`）**：
   - 严格沿用原版 20 项技能主题与色彩辨识度，全套重绘为 128² `BC7` 暗黑青铜鎏金内框高清技能图标（清晰度较原版 64² 提升 4× 像素量）。
3. **Blender 5.2 精雕 4 把传说级 3D 武器（`tools/blender/forge_legendary_weapons.py`）**：
   - 新增独立传说级金属/魔钢/皇金/红缨 PBR 漫反射+法线图集（`wp_legendary_atlas`），重铸 `wp_16`（魔神对剑，480 tris）、`wp_17`（双头龙珍刃，416 tris，精准还原双端对称结构）、`wp_18`（黑作偃月大刀，320 tris，精准还原下垂弧刃）与终局神器 `wp_25`（明王圣剑，448 tris），全 7 把 Blender 武器导入 Unity 轴向与握柄误差 ≤ 2mm，并由 `ProjectIntegrityTests` 自动化回归覆盖。

---

## 19. 高水准美术迭代里程碑 3（6 位核心 NPC/主角立绘、全 10 把传说武器 Blender 完工与 4 种战魂「双重神力」质变联动）
1. **核心功能/剧情 NPC 与主角半身立绘统一重绘（`tools/process_remaster_art_m3.py`）**：
   - 完成 6 位高频核心角色暗黑水墨厚涂透明立绘：`cc_cha0`（主角夏侯惇）、`cc_shop`（女铁匠）、`cc_skill`（白发剑圣技能师）、`cc_pet`（驯宠师）、`cc_archive`（图鉴少女与熊猫玩偶）、`cc_yun0`（云夫人），全部 1024² RGBA `BC7` 零溢色透明抠图。
2. **Blender 5.2 补齐剩余全部 6 把商店传说武器（`tools/blender/forge_remaining_legendaries.py`）**：
   - 重铸 `wp_19`（七之刀）、`wp_20`（极云剑双弯钩）、`wp_21`（越王九天双月画戟）、`wp_22`（死印魔剑）、`wp_23`（太祖三刃皇拳剑）、`wp_24`（前轮魔枪），至此全部 3 大新手流派与全部 10 把商店传说武器（共 **13 把**）均为 Blender 高模 + 法线贴图 + 实时投影。
3. **《黑帝斯》式 4 种「战魂双重神力」质变联动（`RogueliteBoons.cs` + `CombatTelegraphAndFlash.cs` + `CombatEnhancements.cs` + `Cha_Control.cs` + `AI_Boss01/Enemy01`）**：
   - 集齐对应双赐福自动觉醒并弹出金色觉醒横幅 + HUD 双重徽章 + 战报汇总：`天雷切刃`（换武 360° 落雷新星冲击波）、`残影崩山`（极限闪避直碎 Boss 24% 架势）、`血怒无双`（25+ 连击增伤 +20% 且持续吸血回 SP）、`聚魂极意`（施放技能返还 +1 魂石并释放苍蓝魂波）。
   - `ProjectIntegrityTests.cs` 扩充至 **17 项** EditMode 自动化测试，覆盖全 13 把 Blender 武器、6 位 NPC 立绘与双重神力解锁/倍率逻辑。

---

## 20. 高水准美术与战斗体验里程碑 4（全 26 把可用武器 100% 3D 化、全 24 位具名角色立绘收官、3D 动态刀光与程序化音效）
1. **剩余 6 位剧情与商店核心角色立绘重绘（`tools/process_remaster_art_m4.py`）**：
   - 补齐 `cc_bro0`（曹操 · 枭雄）、`cc_bro2`（曹操 · 魔蚀）、`cc_bro3`（曹操 · 亡灵王）、`cc_dongtak`（董卓剧情暴君）、`cc_yupo`（吕布狂煞）与 `cc_shop2`（军械女将），采用边界连通域色键 + 窄带溢色消除，完整保护董卓内部翡翠肩甲同时实现零绿边透明边缘（1024² RGBA `BC7`）。至此全游戏 **24 位具名角色（11 名将 Boss + 1 主角头像 + 12 剧情/主城 NPC）** 100% 统一为暗黑水墨厚涂画风。
2. **Blender 5.2 补齐剩余全部 13 把常规进阶武器（`tools/blender/forge_progression_weapons.py`）**：
   - 新增独立百炼钢/古铜/淬火蓝钢/缠革 PBR 漫反射+法线图集（`wp_progression_atlas`），重铸 `wp_3`（锐刀）至 `wp_15`（气天剑，含丈八蛇矛 `wp_8`、青龙偃月刀 `wp_11`、方天画戟 `wp_14`、双铁戟 `wp_10` 等标志性三国兵器），至此全游戏 **26/26 把可用武器（100%）** 均为 Blender 高模 + 法线贴图 + 实时投影。
3. **3D 实时动态武器刀光拖尾（`WeaponRibbonTrail.cs` + `Cha_Weapon.cs`）**：
   - 零每帧 GC 预分配动态网格拖尾，自动读取当前武器 Mesh 局部 Z 轴刀锋起止点，基于相对角速度与挥速智能启停（待机/行走零杂斑），按武器品阶（常规月白银芒 / 传奇炽金赤焰）与战斗增益（切刃苍雷 / 极限闪避圣金 / 血怒猩红）实时变色，并严格跟随 `GraphicsRemaster.Enabled`（`F8`）一键对比开关。
4. **程序化战斗与赐福音效合成引擎（`ProceduralCombatAudio.cs`）**：
   - 纯数学 44.1 kHz DSP 实时合成 14 组战斗与 UI 音效（极限闪避低频下潜+刀鸣、Boss 破防青铜战锣+碎甲、拔刀切武金属颤音、援护弹反、五声音阶赐福三档选卡、双重神力觉醒和弦、四系冲击波与 S/SS/SSS 连击升段提示），同步收紧战魂双重神力地面冲击波半径至精确战场比例（`0.68~0.88` 单位）。
   - `ProjectIntegrityTests.cs` 扩充至 **19 项** EditMode 自动化测试，自动校验全部 26 把 Blender 武器、全部 12 位 NPC/剧情立绘、全部 14 组程序化音效 PCM 完整性以及动态刀光色彩优先级逻辑。

---

## 21. 终局高水准全量收官（全 30 张立绘 100%、全 34 把 3D 武器 100%、16 张高清战斗 VFX 与全菜单手柄流）
1. **主角夏侯惇全 6 组剧情表情立绘重绘（`tools/process_remaster_art_m5.py`）**：
   - 以 `cc_cha0` 为统一角色设定蓝本，补齐 `cc_cha1`（惊愕）、`cc_cha2`（沉思）、`cc_cha3`（爽笑挠头）、`cc_cha4`（战怒）、`cc_cha5`（酷飒回眸）与 `cc_cha6`（决意）全部 6 组 1024² RGBA 透明立绘（零绿边），至此全游戏 **30/30 张剧情与 Boss 立绘 100% 统一暗黑水墨厚涂画风**。
2. **Blender 5.2 补齐全部 8 把副将专属 3D 武器（`tools/blender/forge_ally_general_weapons.py`）**：
   - 新增独立翠玉钢/皇金/亮银/红缨 PBR 图集（`wp_general_atlas`），重铸 `wp_general1~4, 6~8, wp_general_staff`（保留 `wp_general5` 拳风 `TrailRenderer` 零破坏），并同步在 `Cha_Weapon.GeneralWeaponOn` 为副将武器挂载 3D 动态刀光。至此全游戏 **34/34 把 3D 武器（26 主角 + 8 副将）100% Blender 高模化**。
3. **16 张核心战斗斩击、受击爆发与元素序列帧 VFX 高清重绘（`tools/remaster_combat_vfx.py`）**：
   - 将 `ef_swordslash` / `ef_swtrail` / `ef_swtrail2` / `weapon_trail` / `att_elec` / `ef_icespear`（Voronoi 冰晶） / `ef_crack` / `ef_circle1` / `blood_split`（2×2）/ `ef_lightning`（1024×512 4×2）/ `hit_c, hit_f, hit_t, ef_firepillar1`（1024² 4×4）/ `pt_slash` / `pt_ring` 全部升级 4×–8× 分辨率并严格保持 UV 序列帧网格对齐。
4. **macOS 原生纯键盘与鼠标全菜单闭环（剥离全部手柄代码）**：
   - 全工程剥离全部 `JoystickButton*`、手柄摇杆轴混合与 `Info.plist` 中的 `GCSupportsControllerUserInteraction`，专注零漂移 macOS 键盘与鼠标/触控板操控。
   - 完善 `UI_intro`（`Enter/Space` 直接进游、`Esc` 关闭弹窗）、`UI_map`（`F/C/K/P/A` 与 `Enter/Space` 选关出击）、`UI_Ingame_GUI`（`Enter/Space/Esc` 暂停即刻恢复）及 `UI_result / UI_result_ride`（`Enter/Space/Esc` 返回地图、`R` 战败速重开）。
   - `ProjectIntegrityTests.cs` 扩充至 **21 项** EditMode 自动化测试，覆盖全部 30 张立绘、全部 34 把 Blender 3D 武器与全部 16 张高清战斗 VFX 贴图。

---

## 22. Unity 6 (`6000.6.12f1`) 官方工程规范与 macOS Apple Silicon 架构全面升级
1. **macOS Apple Silicon + Metal 引擎与编译强规范**：
   - `ProjectSettings.asset` 启用 `metalUseMetalDisplayLink: 1`（macOS ProMotion 120Hz 原生帧步调）、`bakeCollisionMeshes: 1`、`gcIncremental: 1`；`QualitySettings.asset` 默认切换为 `Fantastic (5)`（8× MSAA、VeryHigh 24m 紧贴软阴影、ForcedOn 各向异性过滤、VSync 1）。
   - 全工程移除非 macOS 的 `BuildWindows.cs` / `BuildLinux.cs`；`BuildMacOS.cs` 升级至 Unity 6 `.NET Standard 2.1` + `BuildOptions.StrictMode | BuildOptions.CompressWithLz4HC`，并补齐 Apple 规范 `Info.plist`（`LSApplicationCategoryType = public.app-category.action-games`、`LSMinimumSystemVersion = 13.0`、`NSSupportsAutomaticGraphicsSwitching = true`、`NSHighResolutionCapable = true`，彻底移除 `NSAppTransportSecurity` 与手柄元数据）。
   - 三大程序集目录（`Runtime`、`Editor`、`Tests/Editor`）全部新增 `csc.rsp`（`-warnaserror+ -deterministic`），将任何编译告警转为硬错误，从源头杜绝告警回退。
2. **Unity 6 现代模块化与数据驱动架构**：
   - **ScriptableObject 配置中心（`RemasterGameConfig.cs` + `Resources/Config/RemasterGameConfig.asset`）**：统一收口 macOS 显示/阴影参数、现代动作 2.0 手感窗口、3D 动态刀光色板与程序化音频总增益，支持 Inspector 实时调参。
   - **强类型事件总线（`CombatEvents.cs`）**：将战斗/赐福广播与 `ProceduralCombatAudio` 订阅彻底解耦，零装箱零反射。
   - **零反射接口（`ICombatInterfaces.cs`）**：引入 `IDamageable` / `IGrabbable` / `ILoadingFinishListener` 并由全工程 11 个实体类实现，彻底消除全部遗留 `SendMessage(...)`（`3 → 0`）。
   - **原生对象池与性能埋点**：`CombatTelegraphAndFlash` 的冲击波光环升级为 Unity 6 原生 `UnityEngine.Pool.ObjectPool<T>`；在 `CombatTelegraphAndFlash` 与 `WeaponRibbonTrail` 接入 `Unity.Profiling.ProfilerMarker`，并缓存 `Ef_meteo` / `Ef_meteospash` 热路径组件引用。
3. **100% Fast Enter Play Mode 与 macOS 持久化加固**：
   - 全部 12 个运行时管理器均实现 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` 确定性静态状态重置，并在 `EditorSettings` 正式开启 `EnterPlayModeOptions.DisableDomainReload`（0 秒进游无域重载）。
   - `SaveBackup.cs` 升级为临时文件原子替换写入（`WriteAllTextAtomic`）与安全参数化 Finder 启动；`DesktopPlatform.cs` 注册 `Application.wantsToQuit` 保障 macOS `Cmd+Q` 退出前强制 `PlayerPrefs.Save()`。
4. **自动化门禁与回归测试升级**：
   - `tools/audit_scripts.py` 新增 Unity 6 架构门禁（`csc.rsp`、`RemasterGameConfig.asset`、0 `SendMessage`、0 `FindObjectOfType`、0 `JoystickButton`、0 非 macOS 构建脚本、`>= 12` `SubsystemRegistration`）；`ProjectIntegrityTests.cs` 扩充至 **26 项** EditMode 单元测试。

---

## 23. 商业级 macOS 自动更新系统、Apple 公证与一键发版流水线
1. **统一 SemVer 单一版本源与双通道配置**：
   - 新增根目录 `VERSION` 文件（严格 `MAJOR.MINOR.PATCH`），`BuildMacOS.ReadProjectVersion` 与 `tools/release_macos.sh` 统一计算单调递增构建号 `major * 1_000_000 + minor * 1_000 + patch` 并同步写入 `PlayerSettings.bundleVersion`、`Info.plist`（`CFBundleShortVersionString` / `CFBundleVersion`）与 `update-manifest.json`。
   - `RemasterGameConfig.asset` 扩展 `githubRepository`、`updateManifestUrl`（Stable）、`betaManifestUrl`（Beta）、`updatePublicKeyBase64`（RSA-3072 SPKI DER 公钥）、`requireCryptographicSignature`、`checkUpdatesOnStartup`、`updateRequestTimeoutSec` 配置项，默认走 GitHub CDN 302 零 API 限流。
2. **商业级原生自动更新引擎（`AutoUpdater.cs` + `AutoUpdaterUI.cs`）**：
   - 零外部框架与新增 UPM 模块，基于 Unity 6 `.NET Standard 2.1` 原生 `HttpClient` + `RSA`（RSA-3072 SHA-256 PKCS#1 v1.5）+ `SHA256`。
   - **完整安全信任链**：离线 RSA-3072 私钥签名规范化清单负载（`~/.config/undead-slayer/update_signing_private.pem`，不入库）、客户端内置公钥强验签（防止托管/CDN 篡改）、302 最终落地 HTTPS 校验、`minMacOS` 系统版本强拦截、64 位 SHA-256 校验、解压后 Bundle ID 与 `CFBundleShortVersionString`/`CFBundleVersion` 防死循环核对，以及 Apple `codesign --verify --deep --strict`。
   - **断点续传、增量差分补丁与闭环体验**：支持 HTTP `Range` 字节级断点续传；优先拉取 `tools/build_delta.py` 生成的增量差分补丁并用 APFS CoW 克隆（`cp -cR`）重建校验（小版本更新由 ~135 MB 降至 ~0.5 MB，异常自动无缝回退整包 `.zip`）；独立 POSIX shell 原子 `mv` 替换（兼容僵尸态 `Z` 检测与失败回滚）+ 重启后成功/失败闭环提示；只读 DMG `/Volumes` 或 `AppTranslocation` 自动降级下载 `.dmg` 并在 Finder 打开；支持 Stable/Beta 通道切换。
3. **Apple Developer ID 签名公证与一键发版工具链**：
   - 新增 Unity 6 Mono ARM64 Hardened Runtime 权限文件 `tools/Entitlements.plist` 与由内到外签名/公证/装订脚本 `tools/sign_and_notarize.sh`（支持 `--sign auto` 自动识别 `Developer ID Application` 证书，通过 `xcrun notarytool` Keychain Profile 完成 `.app` 与 `.dmg` 双向公证及 `xcrun stapler staple` 离线票据装订）。
   - 新增 `tools/setup_release_keys.sh`（一键生成离线 RSA-3072 密钥对并写入公钥）与 `tools/build_delta.py`（自动比对 `Builds/prev/UndeadSlayer.app` 生成差分包）；`tools/release_macos.sh` 一键串联自检、测试、签名公证、增量包、RSA-3072 清单签名与 `gh release create` 发布。
   - `tools/audit_scripts.py` 扩展至 **16 项** 门禁，`ProjectIntegrityTests.cs` 扩充至 **33 项** EditMode 自动化测试（含真实 OpenSSL RSA-3072 → Unity C# 跨端验签防篡改及真实 `build_delta.py` → `ApplyDeltaPackageToBundle` 端到端测试）。

---

## 24. Retina 原生高分 UI、3D 战场大气氛围、键鼠指向 ARPG、名将金光破招与演武场
1. **Retina 原生高分矢量 UI 套件与界面焕新（`RetinaThemeUI.cs`）**：
   - 建立统一物理像素绘制套件（`GUI.matrix = Matrix4x4.identity`、暗黑水墨鎏金双框、高分矢量字号），升级 `AutoUpdaterUI`、`UI_map` 名将连战弹窗、演武场沙盒面板及 `CombatEnhancements` 实时增益/战魂状态丝带，彻底消除旧 `480×320` 矩阵放大发糊。
2. **3D 战场大气氛围与动态屏幕反馈（`BattleAtmosphere.cs`）**：
   - 按 6 套关卡地貌主题（烽火城垣 / 秋风古道 / 霜雪北疆 / 幽冥古殿 / 赤壁焦土 / 汉宫内殿）自动生成程序化环境粒子与柔和远景大气雾，支持 `F8` 一键 A/B 对比；新增低血量脉动绯红心跳暗角、破招金光闪屏与 Boss 狂暴脉冲。
3. **macOS「鼠标指针朝向」ARPG 模式（`VirtualGamepad.cs` + `Cha_Control.cs` + `CombatTelegraphAndFlash.cs`）**：
   - 新增可持久化开关（战斗中按 `V` 或暂停设置菜单切换），在 3D 战场地面实时投射鎏金指向光环，蓄力、擒拿、技能与原地闪避自动朝鼠标光标精准出招。
4. **名将 Boss 差异化二阶段狂暴、金光破招反制与动态战斗混音（`AI_Boss01.cs` + `DynamicCombatAudio.cs` + `ProceduralCombatAudio.cs`）**：
   - Boss 血量首次跌破 50% 触发「狂暴二阶段觉醒」（攻移速 +12% + 绯红冲击波 + BGM 音高平滑提速至 `1.07×`）；重击/狂暴招式释放「金光可反制重击」预警与专属 DSP 铃音（`GoldenWarning`），玩家以重击/EX/技能打断或极限闪避反制即触发「破招反制」（`1.35×` 伤害 + 一次性削去 35%/28% Boss 架势 + 52ms 顿帧 + `GoldenCounter` 金属破招音效）。
   - 新增 `DynamicCombatAudio.cs` 为战斗 `AudioListener` 动态挂载 `AudioLowPassFilter`，极限闪避子弹时间平滑压低截止频率至 `680Hz`（BGM 音高 `0.78×`），低血量叠加密闭心跳滤波。
5. **「演武场 / 木人桩」Build 试刀模式（`TrainingArena.cs` + `EndgameModes.cs` + `Spawn.cs`）**：
   - 零新增场景文件复用 `Stage`，在大地图（`UI_map`）与铁匠铺（`UI_forge`）一键直达；内置不死陪练名将木人桩（静止打桩 / 进攻陪练实时切换，可换 5 位代表名将）、滚动 5 秒 DPS/峰值单伤/总伤/破招统计、一键满血满怒补魂与 12 枚战魂赐福自由配装网格（实时触发 4 种双重神力）。
   - `ProjectIntegrityTests.cs` 扩充至 **37 项** EditMode 自动化测试（含全部 16 组 DSP 音效校验、6 主题大气配置、鼠标指向、动态低通混音与演武场 DPS/战魂沙盒）。














