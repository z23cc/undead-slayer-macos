# 亡灵杀手 macOS 原生版（Undead Slayer macOS）

基于经典动作游戏《亡灵杀手》（v3.1.7）重制的 **macOS Apple Silicon（ARM64 + Metal）** 原生桌面版 Unity 6（`6000.6.12f1`）工程，专注纯单机体验与 macOS 键鼠动作操控。

> **免责声明**：本项目仅用于个人学习、引擎迁移研究与经典游戏怀旧保存，严禁商业用途。原版美术、音频与品牌权利归原作者（Hidea / NHN Corp.）所有。

## 主要特性

- **macOS 原生引擎**：Unity 6 (`6000.6.12f1`)、纯 `arm64` + Metal 渲染、ProMotion 120Hz `CAMetalDisplayLink`、8× MSAA、全工程零警告编译。
- **全量高清重制**：30/30 角色立绘、34/34 Blender 3D 武器、104 张 BC5 法线贴图、6 主题 3D 战场大气粒子、Retina 原生高分矢量 UI、动态刀光与 16 组程序化打击音效 + 低通动态混音（按 `F8` 一键对比原版）。
- **现代动作玩法**：160ms 输入缓冲、可选「鼠标指针朝向 (`V`)」ARPG 模式、极限闪避与 0 SP 援护反击、Boss 二阶段狂暴与「金光破招反制」、战中切武、局内「战魂赐福」三选一与双重神力、演武场木人桩 DPS 试刀、名将连战与修罗难度。
- **纯单机离线与自动更新**：剥离全部旧移动端广告与计费依赖，支持单机重制平衡、3 槽位原子本地存档与 JSON 备份恢复，以及内置 GitHub Releases 自动检查更新与原子替换重启。

## 键鼠操作

游戏内支持自定义改键：

| 操作 | 键盘 / 鼠标 |
| :--- | :--- |
| 移动 / 马战变道 | `W A S D` 或 方向键 |
| 闪避翻滚 / 马战跳跃 | `Space` / `Shift` / 鼠标右键 |
| EX 蓄力 / 追击 | `J`（长按蓄力，QTE 点按 `J` 或左键） |
| 擒拿突进 | `K` / `E` / `L` |
| 技能 / 赐福选卡 | `1` ~ `5`（三选一选卡 `1` / `2` / `3`） |
| 切将 / 换武 / 战马 / 飞鹰 | `Q` / `Tab` / `R` / `F` |
| 地图缩放与列表滚动 | 鼠标滚轮 / 触控板双指滚动 |
| 菜单确认 / 暂停 / 速重开 | `Enter` / `Space` 确认，`Esc` 暂停或返回，战败按 `R` 重开 |
| 窗口与视图切换 | `Cmd + F` 全屏、`V` 鼠标指向、`T` 演武面板、`M` 雷达、`H` 提示、`F3` FPS、`F8` 画质对比 |

## 快速开始

**环境要求**：Apple Silicon Mac（macOS 13.0+）、Unity `6000.6.12f1`（含 `Mac Build Support (Mono)`）、Python 3。

```bash
git clone git@github.com:z23cc/undead-slayer-macos.git
cd undead-slayer-macos

# 一键自检、编译并启动 Builds/UndeadSlayer.app
./tools/build_macos.sh --launch

# 完整自检 + EditMode 单元测试 + 打包 .dmg 安装镜像
./tools/build_macos.sh --test --dmg

# 一次性初始化 RSA-3072 更新签名密钥（并查看 Apple 公证配置命令）
./tools/setup_release_keys.sh --apply-config

# 发布正式版到 GitHub Releases（Developer ID 签名 + Apple 公证 + 增量补丁 + RSA-3072 验签清单）
./tools/release_macos.sh 3.2.0 --sign auto --notarize undead-slayer-notary \
  --notes-zh "更新说明" --notes-en "Release notes"
```

也可直接用 Unity `6000.6.12f1` 打开仓库根目录进行开发，或将 `Builds/UndeadSlayer.app` 复制到 `/Applications/`。

## 文档与注意

- [迁移与重制记录](docs/PORTING_NOTES.md) · [代码架构索引](docs/CODE_ARCHITECTURE.md) · [存档键名说明](docs/SAVE_KEYS.md)
- 根目录的 `.argb4444_fixed` 为贴图通道修复防重入标记，**切勿删除**。
