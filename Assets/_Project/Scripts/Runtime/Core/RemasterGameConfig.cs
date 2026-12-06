using UnityEngine;

/// <summary>
/// Unity 6 数据驱动核心配置资产（ScriptableObject）：
/// 将原本硬编码在各运行时管理器中的 macOS 显示/Metal 渲染、现代动作 2.0 战斗手感、
/// 3D 武器刀光色彩及程序化战斗音效参数统一收口至单一 Inspector 可视化配置资产
/// （Assets/_Project/Resources/Config/RemasterGameConfig.asset），支持无需改代码实时调优，
/// 并内置零异常默认值回退与 Fast Enter Play Mode（SubsystemRegistration）静态重置。
/// </summary>
[CreateAssetMenu(fileName = "RemasterGameConfig", menuName = "UndeadSlayer/Remaster Game Config", order = 1)]
public sealed class RemasterGameConfig : ScriptableObject
{
	public const string ResourcesPath = "Config/RemasterGameConfig";

	[Header("macOS Apple Silicon & Metal Display")]
	[Tooltip("默认启动窗口宽度（16:10 Retina 比例）")]
	[Range(960, 3840)]
	public int defaultWindowWidth = 1440;

	[Tooltip("默认启动窗口高度（16:10 Retina 比例）")]
	[Range(640, 2160)]
	public int defaultWindowHeight = 900;

	[Tooltip("默认目标帧率（Apple Silicon ProMotion 推荐 120）")]
	public int defaultTargetFps = 120;

	[Tooltip("默认多重采样抗锯齿档位（4 或 8）")]
	[Range(4, 8)]
	public int defaultMsaaLevel = 8;

	[Tooltip("3D 战场紧贴式软阴影投射距离（米）")]
	[Range(12f, 48f)]
	public float combatShadowDistance = 24f;

	[Header("Modern Action 2.0 Combat Tuning")]
	[Tooltip("按键预输入缓冲窗口（秒），推荐 0.16s")]
	[Range(0.08f, 0.30f)]
	public float inputBufferWindowSec = 0.16f;

	[Tooltip("极限闪避无敌判定窗口（秒）")]
	[Range(0.12f, 0.50f)]
	public float perfectDodgeWindowSec = 0.36f;

	[Tooltip("极限闪避触发后的内置冷却（秒）")]
	[Range(0.8f, 4.0f)]
	public float perfectDodgeCooldownSec = 2.2f;

	[Tooltip("极限闪避后的子弹时间慢动作时长（秒）")]
	[Range(0.20f, 0.80f)]
	public float bulletTimeDurationSec = 0.46f;

	[Tooltip("极限闪避后的反击增益时长（秒）")]
	[Range(2.0f, 6.0f)]
	public float perfectDodgeBuffSec = 4.0f;

	[Tooltip("切刃连携增益持续时长（秒）")]
	[Range(2.0f, 8.0f)]
	public float swiftSwapBuffSec = 5.0f;

	[Tooltip("援护反击切将窗口时长（秒）")]
	[Range(0.6f, 2.5f)]
	public float assistCounterWindowSec = 1.15f;

	[Tooltip("Boss 架势破防后倒地易伤时长（秒）")]
	[Range(3.0f, 8.0f)]
	public float bossBreakDurationSec = 5.0f;

	[Tooltip("Boss 破防期间易伤伤害倍率")]
	[Range(1.2f, 2.0f)]
	public float bossBreakDamageMultiplier = 1.5f;

	[Header("3D Dynamic Weapon Ribbon Trail")]
	[Tooltip("刀光拖尾残影持续时长（秒）")]
	[Range(0.08f, 0.32f)]
	public float ribbonLifetimeSec = 0.165f;

	[Tooltip("常规百炼钢兵刀光外缘色")]
	public Color steelRibbonEdge = new Color(0.56f, 0.82f, 1.00f, 0.78f);

	[Tooltip("传奇神兵（wp_16..25）刀光外缘色")]
	public Color legendaryRibbonEdge = new Color(1.00f, 0.44f, 0.14f, 0.88f);

	[Tooltip("切刃增益 / 天雷切刃刀光外缘色")]
	public Color swiftSwapRibbonEdge = new Color(0.28f, 0.78f, 1.00f, 0.92f);

	[Tooltip("极限闪避反击刀光外缘色")]
	public Color perfectDodgeRibbonEdge = new Color(1.00f, 0.78f, 0.18f, 0.94f);

	[Tooltip("血怒无双高连击刀光外缘色")]
	public Color crimsonRampageRibbonEdge = new Color(0.98f, 0.18f, 0.22f, 0.92f);

	[Header("Procedural Combat Audio Mix")]
	[Tooltip("程序化 DSP 战斗音效全局总增益")]
	[Range(0.1f, 1.5f)]
	public float proceduralAudioMasterGain = 1.0f;

	[Header("macOS GitHub Auto-Update")]
	[Tooltip("GitHub 仓库标识（owner/repo）")]
	public string githubRepository = "z23cc/undead-slayer-macos";

	[Tooltip("正式版通道（Stable）静态清单地址（走 CDN 302，无 API 限流）")]
	public string updateManifestUrl = "https://github.com/z23cc/undead-slayer-macos/releases/latest/download/update-manifest.json";

	[Tooltip("测试版通道（Beta）静态清单地址")]
	public string betaManifestUrl = "https://github.com/z23cc/undead-slayer-macos/releases/download/beta/update-manifest.json";

	[Tooltip("RSA-3072 更新验签公钥（SPKI DER Base64，由 tools/setup_release_keys.sh 写入）")]
	public string updatePublicKeyBase64 = "";

	[Tooltip("当配置了公钥时，强制校验清单的 RSA-3072 SHA-256 非对称数字签名")]
	public bool requireCryptographicSignature = true;

	[Tooltip("启动进入标题页时默认开启后台静默检查更新")]
	public bool checkUpdatesOnStartup = true;

	[Tooltip("检查更新单次网络请求超时时间（秒）")]
	[Range(5, 60)]
	public int updateRequestTimeoutSec = 15;

	private static RemasterGameConfig cachedInstance;

	private static bool loadAttempted;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		cachedInstance = null;
		loadAttempted = false;
	}

	/// <summary>获取全局只读配置资产（若 Resources/Config/RemasterGameConfig 尚未生成则自动回退到内存默认实例）。</summary>
	public static RemasterGameConfig Current
	{
		get
		{
			if (cachedInstance != null)
			{
				return cachedInstance;
			}
			if (!loadAttempted)
			{
				loadAttempted = true;
				cachedInstance = Resources.Load<RemasterGameConfig>(ResourcesPath);
			}
			if (cachedInstance == null)
			{
				cachedInstance = CreateInstance<RemasterGameConfig>();
				cachedInstance.hideFlags = HideFlags.HideAndDontSave;
			}
			return cachedInstance;
		}
	}
}
