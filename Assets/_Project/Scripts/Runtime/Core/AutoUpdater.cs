using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// 商业级 macOS 原生 GitHub Releases 自动更新引擎：
/// - 零外部框架与 UPM 模块依赖，基于 Unity 6 .NET Standard 2.1 内置 HttpClient + RSA-3072 + SHA256；
/// - 非对称 RSA-3072 SHA-256 公私钥验签（防止 GitHub 托管或 CDN 篡改）+ 64 位 SHA-256 完整性校验；
/// - 支持 Stable / Beta 双通道、minMacOS 系统版本强拦截、302 最终落地 HTTPS 校验；
/// - 支持 HTTP Range 字节级断点续传（断网/取消后重下不浪费流量）；
/// - 优先采用 APFS CoW 克隆 + 增量差分补丁（~0.3-3 MB），校验异常自动无缝回退整包 .zip；
/// - 替换前严格校验解压包 Bundle ID、CFBundleShortVersionString/CFBundleVersion（防无限循环更新）与 codesign --verify --deep --strict；
/// - 独立 POSIX shell 原子 mv 替换（含僵尸态检测与失败自动回滚）+ 重启后成功/失败闭环提示；
/// - 处于只读 DMG 卷、AppTranslocation 隔离路径或无写权限目录时优雅降级为下载 DMG 并在 Finder 中打开。
/// </summary>
public static class AutoUpdater
{
	public const string ExpectedBundleIdentifier = "com.nhncorp.skundeadgr.macos";
	public const long MaxUpdateArchiveBytes = 1024L * 1024L * 1024L; // 1 GB 安全上限

	private const string AutoCheckPrefKey = "auto_update_enabled";
	private const string SkippedVersionPrefKey = "auto_update_skipped_ver";
	private const string ChannelPrefKey = "auto_update_channel";
	private const string PendingFromPrefKey = "auto_update_pending_from";
	private const string PendingToPrefKey = "auto_update_pending_to";
	private const string PendingBuildPrefKey = "auto_update_pending_build";

	private static readonly Regex BundleVersionRegex = new Regex(
		"<key>\\s*CFBundleVersion\\s*</key>\\s*<string>\\s*([^<]+?)\\s*</string>",
		RegexOptions.Compiled | RegexOptions.Singleline
	);

	private static readonly Regex BundleShortVersionRegex = new Regex(
		"<key>\\s*CFBundleShortVersionString\\s*</key>\\s*<string>\\s*([^<]+?)\\s*</string>",
		RegexOptions.Compiled | RegexOptions.Singleline
	);

	private static readonly Regex OsVersionExtractRegex = new Regex(
		@"(\d+\.\d+(?:\.\d+)?)",
		RegexOptions.Compiled
	);

	public enum UpdateChannel
	{
		Stable = 0,
		Beta = 1
	}

	public enum UpdateState
	{
		Idle,
		Checking,
		UpToDate,
		Available,
		Downloading,
		Verifying,
		Installing,
		FallbackReady,
		Error
	}

	[Serializable]
	public sealed class UpdateManifest
	{
		public string version;
		public int build;
		public string channel;
		public string minMacOS;
		public string zipUrl;
		public string dmgUrl;
		public string releaseUrl;
		public long sizeBytes;
		public string sha256;
		public string dmgSha256;
		public string deltaFromVersion;
		public int deltaFromBuild;
		public string deltaUrl;
		public long deltaSizeBytes;
		public string deltaSha256;
		public string signature;
		public string publishedAt;
		public string notes_zh;
		public string notes_en;
	}

	[Serializable]
	private sealed class DeltaSymlink
	{
		public string path;
		public string target;
	}

	[Serializable]
	private sealed class DeltaMeta
	{
		public int formatVersion;
		public string fromVersion;
		public int fromBuild;
		public string toVersion;
		public int toBuild;
		public bool hasOverlay;
		public int changedFileCount;
		public int deletedCount;
		public string[] deleted;
		public DeltaSymlink[] symlinks;
	}

	public readonly struct SemVer : IComparable<SemVer>, IEquatable<SemVer>
	{
		public readonly int Major;
		public readonly int Minor;
		public readonly int Patch;

		public SemVer(int major, int minor, int patch)
		{
			Major = major;
			Minor = minor;
			Patch = patch;
		}

		public int CompareTo(SemVer other)
		{
			int cmp = Major.CompareTo(other.Major);
			if (cmp != 0) return cmp;
			cmp = Minor.CompareTo(other.Minor);
			if (cmp != 0) return cmp;
			return Patch.CompareTo(other.Patch);
		}

		public bool Equals(SemVer other)
		{
			return Major == other.Major && Minor == other.Minor && Patch == other.Patch;
		}

		public override bool Equals(object obj)
		{
			return obj is SemVer other && Equals(other);
		}

		public override int GetHashCode()
		{
			unchecked
			{
				int h = Major;
				h = (h * 397) ^ Minor;
				h = (h * 397) ^ Patch;
				return h;
			}
		}

		public override string ToString()
		{
			return Major.ToString(CultureInfo.InvariantCulture)
				+ "." + Minor.ToString(CultureInfo.InvariantCulture)
				+ "." + Patch.ToString(CultureInfo.InvariantCulture);
		}
	}

	public struct UpdateSnapshot
	{
		public UpdateState State;
		public UpdateManifest Manifest;
		public long DownloadedBytes;
		public long TotalBytes;
		public float Progress01;
		public float SpeedBytesPerSec;
		public bool UsingDeltaPatch;
		public bool ResumedFromPart;
		public bool SignatureVerified;
		public string ErrorZh;
		public string ErrorEn;
		public string FallbackFilePath;
		public bool CanInstallInPlace;
		public string InPlaceBlockReason;
		public bool IsManualCheck;
		public string PostUpdateNoticeZh;
		public string PostUpdateNoticeEn;
		public bool PostUpdateIsError;
	}

	private static readonly HttpClient SharedHttpClient = CreateHttpClient();
	private static readonly object StateLock = new object();

	private static UpdateState currentState = UpdateState.Idle;
	private static UpdateManifest latestManifest;
	private static long downloadedBytes;
	private static long totalBytes;
	private static float progress01;
	private static float speedBytesPerSec;
	private static bool usingDeltaPatch;
	private static bool resumedFromPart;
	private static bool signatureVerified;
	private static string errorZh = string.Empty;
	private static string errorEn = string.Empty;
	private static string fallbackFilePath = string.Empty;
	private static bool canInstallInPlace;
	private static string inPlaceBlockReason = string.Empty;
	private static bool isManualCheck;
	private static bool startupCheckDispatched;
	private static bool autoCheckEnabled = true;
	private static UpdateChannel activeChannel = UpdateChannel.Stable;
	private static string skippedVersion = string.Empty;
	private static string cachedCurrentVersion = "3.1.7";
	private static int cachedCurrentBuild = 3001007;
	private static string cachedCurrentMacOSVersion = "13.0.0";
	private static string postUpdateNoticeZh = string.Empty;
	private static string postUpdateNoticeEn = string.Empty;
	private static bool postUpdateIsError;
	private static CancellationTokenSource activeCts;
	private static volatile bool pendingQuitAfterSwap;
	private static volatile string pendingOpenPath;
	private static string pendingSwapFromVer;
	private static string pendingSwapToVer;
	private static int pendingSwapToBuild;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		CancelActiveOperation();
		lock (StateLock)
		{
			currentState = UpdateState.Idle;
			latestManifest = null;
			downloadedBytes = 0;
			totalBytes = 0;
			progress01 = 0f;
			speedBytesPerSec = 0f;
			usingDeltaPatch = false;
			resumedFromPart = false;
			signatureVerified = false;
			errorZh = string.Empty;
			errorEn = string.Empty;
			fallbackFilePath = string.Empty;
			canInstallInPlace = false;
			inPlaceBlockReason = string.Empty;
			isManualCheck = false;
			postUpdateNoticeZh = string.Empty;
			postUpdateNoticeEn = string.Empty;
			postUpdateIsError = false;
		}
		startupCheckDispatched = false;
		autoCheckEnabled = true;
		activeChannel = UpdateChannel.Stable;
		skippedVersion = string.Empty;
		cachedCurrentVersion = "3.1.7";
		cachedCurrentBuild = 3001007;
		cachedCurrentMacOSVersion = "13.0.0";
		pendingQuitAfterSwap = false;
		pendingOpenPath = null;
		pendingSwapFromVer = null;
		pendingSwapToVer = null;
		pendingSwapToBuild = 0;
	}

	private static HttpClient CreateHttpClient()
	{
		HttpClientHandler handler = new HttpClientHandler
		{
			AllowAutoRedirect = true,
			MaxAutomaticRedirections = 8,
			AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
		};
		HttpClient client = new HttpClient(handler);
		client.Timeout = Timeout.InfiniteTimeSpan;
		client.DefaultRequestHeaders.UserAgent.ParseAdd("UndeadSlayer-macOS-Updater/2.0");
		client.DefaultRequestHeaders.Accept.ParseAdd("application/json, application/octet-stream, */*");
		return client;
	}

	public static string CurrentVersion
	{
		get { return cachedCurrentVersion; }
	}

	public static int CurrentBuildNumber
	{
		get { return cachedCurrentBuild; }
	}

	public static string CurrentMacOSVersion
	{
		get { return cachedCurrentMacOSVersion; }
	}

	public static bool AutoCheckEnabled
	{
		get { return autoCheckEnabled; }
	}

	public static UpdateChannel Channel
	{
		get { return activeChannel; }
	}

	public static bool HasUnseenAvailableUpdate
	{
		get
		{
			lock (StateLock)
			{
				if (currentState != UpdateState.Available || latestManifest == null)
				{
					return false;
				}
				return !string.Equals(latestManifest.version, skippedVersion, StringComparison.OrdinalIgnoreCase);
			}
		}
	}

	public static bool IsBusy
	{
		get
		{
			lock (StateLock)
			{
				return currentState == UpdateState.Checking
					|| currentState == UpdateState.Downloading
					|| currentState == UpdateState.Verifying
					|| currentState == UpdateState.Installing;
			}
		}
	}

	public static UpdateSnapshot GetSnapshot()
	{
		lock (StateLock)
		{
			return new UpdateSnapshot
			{
				State = currentState,
				Manifest = latestManifest,
				DownloadedBytes = downloadedBytes,
				TotalBytes = totalBytes,
				Progress01 = progress01,
				SpeedBytesPerSec = speedBytesPerSec,
				UsingDeltaPatch = usingDeltaPatch,
				ResumedFromPart = resumedFromPart,
				SignatureVerified = signatureVerified,
				ErrorZh = errorZh,
				ErrorEn = errorEn,
				FallbackFilePath = fallbackFilePath,
				CanInstallInPlace = canInstallInPlace,
				InPlaceBlockReason = inPlaceBlockReason,
				IsManualCheck = isManualCheck,
				PostUpdateNoticeZh = postUpdateNoticeZh,
				PostUpdateNoticeEn = postUpdateNoticeEn,
				PostUpdateIsError = postUpdateIsError
			};
		}
	}

	public static void DismissPostUpdateNotice()
	{
		lock (StateLock)
		{
			postUpdateNoticeZh = string.Empty;
			postUpdateNoticeEn = string.Empty;
			postUpdateIsError = false;
		}
	}

	/// <summary>
	/// 标题页启动时调用（主线程）：读取版本号/系统版本/偏好、检测上次更新重启闭环结果、清理过期缓存，并在启用自动检查时静默检查。
	/// </summary>
	public static void InitializeAndCheckIfEnabled()
	{
		RefreshRuntimeVersionAndPrefs();
		if (startupCheckDispatched)
		{
			return;
		}
		startupCheckDispatched = true;

		EvaluatePostUpdateStatus();

		if (Application.platform == RuntimePlatform.OSXPlayer)
		{
			Task.Run(CleanupOldCachedDownloads);
		}

		if (autoCheckEnabled && Application.platform == RuntimePlatform.OSXPlayer)
		{
			CheckForUpdates(false);
		}
	}

	private static void EvaluatePostUpdateStatus()
	{
		string expectedTo = PlayerPrefs.GetString(PendingToPrefKey, string.Empty);
		if (string.IsNullOrEmpty(expectedTo))
		{
			return;
		}
		string expectedFrom = PlayerPrefs.GetString(PendingFromPrefKey, string.Empty);
		int expectedBuild = PlayerPrefs.GetInt(PendingBuildPrefKey, 0);

		PlayerPrefs.DeleteKey(PendingFromPrefKey);
		PlayerPrefs.DeleteKey(PendingToPrefKey);
		PlayerPrefs.DeleteKey(PendingBuildPrefKey);
		PlayerPrefs.Save();

		bool versionMatched = TryParseSemVer(cachedCurrentVersion, out SemVer curV)
			&& TryParseSemVer(expectedTo, out SemVer expV)
			&& (curV.CompareTo(expV) > 0 || (curV.Equals(expV) && (expectedBuild <= 0 || cachedCurrentBuild >= expectedBuild)));

		lock (StateLock)
		{
			if (versionMatched)
			{
				postUpdateIsError = false;
				postUpdateNoticeZh = string.IsNullOrEmpty(expectedFrom)
					? ("已成功更新至 v" + cachedCurrentVersion)
					: ("已从 v" + expectedFrom + " 成功更新至 v" + cachedCurrentVersion);
				postUpdateNoticeEn = string.IsNullOrEmpty(expectedFrom)
					? ("Updated to v" + cachedCurrentVersion)
					: ("Updated from v" + expectedFrom + " to v" + cachedCurrentVersion);
			}
			else
			{
				postUpdateIsError = true;
				postUpdateNoticeZh = "上次更新至 v" + expectedTo + " 未生效，可在设置中重试或手动下载";
				postUpdateNoticeEn = "Previous update to v" + expectedTo + " did not complete; retry in Settings";
			}
		}
	}

	public static void RefreshRuntimeVersionAndPrefs()
	{
		RemasterGameConfig cfg = RemasterGameConfig.Current;
		int defaultAuto = cfg.checkUpdatesOnStartup ? 1 : 0;
		autoCheckEnabled = PlayerPrefs.GetInt(AutoCheckPrefKey, defaultAuto) != 0;
		activeChannel = (PlayerPrefs.GetInt(ChannelPrefKey, 0) == 1) ? UpdateChannel.Beta : UpdateChannel.Stable;
		skippedVersion = PlayerPrefs.GetString(SkippedVersionPrefKey, string.Empty);

		cachedCurrentMacOSVersion = ParseOsVersionFromSystemInfo(SystemInfo.operatingSystem);

		string rawVer = Application.version;
		if (TryParseSemVer(rawVer, out SemVer parsed))
		{
			cachedCurrentVersion = parsed.ToString();
			cachedCurrentBuild = ComputeBuildNumber(parsed);
		}
		else if (!string.IsNullOrWhiteSpace(rawVer))
		{
			cachedCurrentVersion = rawVer.Trim();
		}

		// 在 macOS 独立包中优先读取 Info.plist 的精确 CFBundleShortVersionString 与 CFBundleVersion
		if (Application.platform == RuntimePlatform.OSXPlayer)
		{
			try
			{
				string plistPath = Path.Combine(Application.dataPath, "Info.plist");
				if (File.Exists(plistPath))
				{
					string plistText = File.ReadAllText(plistPath, Encoding.UTF8);
					if (TryReadPlistVersions(plistText, out string plistVer, out int plistBuild))
					{
						if (!string.IsNullOrEmpty(plistVer))
						{
							cachedCurrentVersion = plistVer;
						}
						if (plistBuild > 0)
						{
							cachedCurrentBuild = plistBuild;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[AutoUpdater] Failed to read Info.plist versions: " + ex.Message);
			}
		}
	}

	public static void ToggleAutoCheck()
	{
		autoCheckEnabled = !autoCheckEnabled;
		PlayerPrefs.SetInt(AutoCheckPrefKey, autoCheckEnabled ? 1 : 0);
		PlayerPrefs.Save();
	}

	public static void ToggleChannel()
	{
		activeChannel = (activeChannel == UpdateChannel.Stable) ? UpdateChannel.Beta : UpdateChannel.Stable;
		PlayerPrefs.SetInt(ChannelPrefKey, (int)activeChannel);
		PlayerPrefs.Save();
	}

	public static string GetAutoCheckLabel(int language)
	{
		if (language == 1)
		{
			return autoCheckEnabled ? "更新:自动" : "更新:手动";
		}
		return autoCheckEnabled ? "Upd:Auto" : "Upd:Man";
	}

	public static string GetChannelLabel(int language)
	{
		if (language == 1)
		{
			return (activeChannel == UpdateChannel.Beta) ? "通道:测试版" : "通道:正式版";
		}
		return (activeChannel == UpdateChannel.Beta) ? "Ch:Beta" : "Ch:Stable";
	}

	public static void SkipAvailableVersion()
	{
		string verToSkip;
		lock (StateLock)
		{
			verToSkip = (latestManifest != null && !string.IsNullOrEmpty(latestManifest.version))
				? latestManifest.version
				: string.Empty;
		}
		if (!string.IsNullOrEmpty(verToSkip))
		{
			skippedVersion = verToSkip;
			PlayerPrefs.SetString(SkippedVersionPrefKey, skippedVersion);
			PlayerPrefs.Save();
		}
	}

	public static void OpenReleasesPage()
	{
		string url = null;
		lock (StateLock)
		{
			if (latestManifest != null && IsTrustedHttpsUrl(latestManifest.releaseUrl))
			{
				url = latestManifest.releaseUrl;
			}
		}
		if (string.IsNullOrEmpty(url))
		{
			RemasterGameConfig cfg = RemasterGameConfig.Current;
			string repo = string.IsNullOrWhiteSpace(cfg.githubRepository) ? "z23cc/undead-slayer-macos" : cfg.githubRepository.Trim();
			url = "https://github.com/" + repo + "/releases";
		}
		Application.OpenURL(url);
	}

	/// <summary>
	/// 由 DesktopPlatformRunner.Update() 每帧在主线程轮询，处理跨线程触发的 Finder 打开与安全落盘退出。
	/// </summary>
	public static void PollMainThread()
	{
		string openTarget = Interlocked.Exchange(ref pendingOpenPath, null);
		if (!string.IsNullOrEmpty(openTarget))
		{
			OpenInMacOS(openTarget);
		}
		if (pendingQuitAfterSwap)
		{
			pendingQuitAfterSwap = false;
			if (!string.IsNullOrEmpty(pendingSwapToVer))
			{
				PlayerPrefs.SetString(PendingFromPrefKey, pendingSwapFromVer ?? string.Empty);
				PlayerPrefs.SetString(PendingToPrefKey, pendingSwapToVer);
				PlayerPrefs.SetInt(PendingBuildPrefKey, pendingSwapToBuild);
			}
			PlayerPrefs.Save();
			Application.Quit();
		}
	}

	/// <summary>
	/// 发起异步更新检查（主线程调用）。manual=true 时展示“已是最新”或错误提示；manual=false 时失败静默。
	/// </summary>
	public static void CheckForUpdates(bool manual)
	{
		RefreshRuntimeVersionAndPrefs();
		if (IsBusy)
		{
			return;
		}

		RemasterGameConfig cfg = RemasterGameConfig.Current;
		string manifestUrl = (activeChannel == UpdateChannel.Beta && !string.IsNullOrWhiteSpace(cfg.betaManifestUrl))
			? cfg.betaManifestUrl.Trim()
			: cfg.updateManifestUrl.Trim();
		int timeoutSec = Mathf.Clamp(cfg.updateRequestTimeoutSec, 5, 60);
		string pubKeyB64 = (cfg.updatePublicKeyBase64 ?? string.Empty).Trim();
		bool requireSig = cfg.requireCryptographicSignature && !string.IsNullOrEmpty(pubKeyB64);

		if (!IsTrustedHttpsUrl(manifestUrl))
		{
			if (manual)
			{
				SetError("更新清单地址无效（仅允许 HTTPS）", "Invalid update manifest URL (HTTPS required)");
			}
			return;
		}

		string curVer = cachedCurrentVersion;
		int curBuild = cachedCurrentBuild;
		string curOsVer = cachedCurrentMacOSVersion;
		string appBundle = ResolveRunningMacOSAppBundle();
		bool inPlaceOk = CanInstallInPlace(appBundle, Application.isEditor, out string blockReason);

		CancellationTokenSource cts = ReplaceActiveCts();
		lock (StateLock)
		{
			currentState = UpdateState.Checking;
			isManualCheck = manual;
			canInstallInPlace = inPlaceOk;
			inPlaceBlockReason = blockReason;
			usingDeltaPatch = false;
			resumedFromPart = false;
			signatureVerified = false;
			errorZh = string.Empty;
			errorEn = string.Empty;
			downloadedBytes = 0;
			totalBytes = 0;
			progress01 = 0f;
			speedBytesPerSec = 0f;
		}

		Task.Run(() => CheckForUpdatesWorkerAsync(
			manifestUrl, timeoutSec, curVer, curBuild, curOsVer, pubKeyB64, requireSig, manual, cts.Token
		));
	}

	/// <summary>
	/// 开始下载并安装当前已发现的更新（主线程调用）。
	/// 若可原地替换且存在匹配的增量差分补丁则优先下载增量包（失败无缝回退整包 .zip）；否则优雅降级下载 DMG。
	/// </summary>
	public static void StartDownloadAndInstall()
	{
		UpdateManifest manifest;
		bool inPlaceOk;
		lock (StateLock)
		{
			if (latestManifest == null)
			{
				return;
			}
			if (currentState == UpdateState.Downloading || currentState == UpdateState.Verifying || currentState == UpdateState.Installing)
			{
				return;
			}
			manifest = latestManifest;
			inPlaceOk = canInstallInPlace;
		}

		string appBundle = ResolveRunningMacOSAppBundle();
		bool refreshedInPlace = CanInstallInPlace(appBundle, Application.isEditor, out string refreshedReason);
		inPlaceOk = inPlaceOk && refreshedInPlace;
		if (!inPlaceOk)
		{
			lock (StateLock)
			{
				canInstallInPlace = false;
				if (!string.IsNullOrEmpty(refreshedReason))
				{
					inPlaceBlockReason = refreshedReason;
				}
			}
		}

		bool doInPlaceZip = inPlaceOk && IsTrustedHttpsUrl(manifest.zipUrl) && IsValidSha256Hex(manifest.sha256);
		bool canTryDelta = doInPlaceZip && HasApplicableDelta(manifest, cachedCurrentVersion, cachedCurrentBuild);
		if (!doInPlaceZip && !IsTrustedHttpsUrl(manifest.dmgUrl))
		{
			OpenReleasesPage();
			return;
		}

		int currentPid = Process.GetCurrentProcess().Id;
		string curVer = cachedCurrentVersion;
		CancellationTokenSource cts = ReplaceActiveCts();
		lock (StateLock)
		{
			currentState = UpdateState.Downloading;
			usingDeltaPatch = canTryDelta;
			resumedFromPart = false;
			downloadedBytes = 0;
			totalBytes = canTryDelta ? manifest.deltaSizeBytes : (manifest.sizeBytes > 0 ? manifest.sizeBytes : 0);
			progress01 = 0f;
			speedBytesPerSec = 0f;
			errorZh = string.Empty;
			errorEn = string.Empty;
			fallbackFilePath = string.Empty;
		}

		Task.Run(() => DownloadAndInstallWorkerAsync(manifest, doInPlaceZip, canTryDelta, appBundle, curVer, currentPid, cts.Token));
	}

	public static void CancelDownload()
	{
		CancelActiveOperation();
		lock (StateLock)
		{
			if (currentState == UpdateState.Downloading || currentState == UpdateState.Verifying || currentState == UpdateState.Checking)
			{
				currentState = (latestManifest != null) ? UpdateState.Available : UpdateState.Idle;
				progress01 = 0f;
				speedBytesPerSec = 0f;
			}
		}
	}

	private static async Task CheckForUpdatesWorkerAsync(
		string manifestUrl,
		int timeoutSec,
		string curVer,
		int curBuild,
		string curOsVer,
		string pubKeyB64,
		bool requireSig,
		bool manual,
		CancellationToken outerCt)
	{
		try
		{
			using (CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(outerCt))
			{
				timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));
				using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, manifestUrl))
				using (HttpResponseMessage resp = await SharedHttpClient.SendAsync(req, HttpCompletionOption.ResponseContentRead, timeoutCts.Token).ConfigureAwait(false))
				{
					if (!IsSecureFinalUri(resp))
					{
						if (manual)
						{
							SetError("更新清单重定向至非 HTTPS 地址，已拒绝", "Rejected insecure non-HTTPS redirect");
						}
						else
						{
							SetIdleSilent();
						}
						return;
					}
					if (resp.StatusCode == HttpStatusCode.NotFound)
					{
						if (manual)
						{
							SetError("GitHub 当前通道暂未发布版本清单", "No published update manifest in this channel yet");
						}
						else
						{
							SetIdleSilent();
						}
						return;
					}
					if (!resp.IsSuccessStatusCode)
					{
						if (manual)
						{
							SetError(
								"检查更新失败（HTTP " + (int)resp.StatusCode + "）",
								"Update check failed (HTTP " + (int)resp.StatusCode + ")"
							);
						}
						else
						{
							SetIdleSilent();
						}
						return;
					}

					string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
					if (!TryParseManifest(json, out UpdateManifest manifest, out string parseErr))
					{
						if (manual)
						{
							SetError("更新清单格式无效：" + parseErr, "Invalid update manifest: " + parseErr);
						}
						else
						{
							SetIdleSilent();
						}
						return;
					}

					// RSA-3072 SHA-256 非对称数字签名校验（防托管或 CDN 篡改）
					bool sigOk = false;
					if (!string.IsNullOrEmpty(pubKeyB64))
					{
						sigOk = VerifyManifestSignature(manifest, pubKeyB64);
						if (!sigOk && requireSig)
						{
							Debug.LogWarning("[AutoUpdater] RSA-3072 signature verification FAILED for v" + manifest.version);
							if (manual)
							{
								SetError("更新清单数字签名校验未通过，已拒绝安装", "Cryptographic signature verification failed; update rejected");
							}
							else
							{
								SetIdleSilent();
							}
							return;
						}
					}

					if (!IsNewerManifest(curVer, curBuild, manifest))
					{
						lock (StateLock)
						{
							latestManifest = manifest;
							signatureVerified = sigOk;
							currentState = manual ? UpdateState.UpToDate : UpdateState.Idle;
						}
						return;
					}

					// minMacOS 系统版本强拦截
					if (!IsMacOSVersionSupported(curOsVer, manifest.minMacOS))
					{
						if (manual)
						{
							SetError(
								"新版本 v" + manifest.version + " 需要 macOS " + manifest.minMacOS + " 及以上（当前 macOS " + curOsVer + "）",
								"v" + manifest.version + " requires macOS " + manifest.minMacOS + "+ (current: " + curOsVer + ")"
							);
						}
						else
						{
							SetIdleSilent();
						}
						return;
					}

					bool deltaReady = HasApplicableDelta(manifest, curVer, curBuild);
					lock (StateLock)
					{
						latestManifest = manifest;
						signatureVerified = sigOk;
						usingDeltaPatch = deltaReady && canInstallInPlace;
						totalBytes = (deltaReady && canInstallInPlace) ? manifest.deltaSizeBytes : manifest.sizeBytes;
						currentState = UpdateState.Available;
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
			if (!outerCt.IsCancellationRequested && manual)
			{
				SetError("连接 GitHub 超时，请稍后重试", "Connection to GitHub timed out");
			}
			else if (!manual)
			{
				SetIdleSilent();
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[AutoUpdater] CheckForUpdates failed: " + ex.Message);
			if (manual)
			{
				SetError("无法连接 GitHub（请检查网络）", "Cannot reach GitHub (check network)");
			}
			else
			{
				SetIdleSilent();
			}
		}
	}

	private static async Task DownloadAndInstallWorkerAsync(
		UpdateManifest manifest,
		bool doInPlaceZip,
		bool tryDeltaFirst,
		string appBundlePath,
		string curVer,
		int currentPid,
		CancellationToken ct)
	{
		string safeVersion = SanitizePathToken(manifest.version);
		string cacheDir = GetUpdateCacheDirectory();
		Directory.CreateDirectory(cacheDir);

		try
		{
			// 1. 优先尝试增量差分补丁（失败无缝回退整包 .zip）
			if (doInPlaceZip && tryDeltaFirst)
			{
				string deltaFile = Path.Combine(cacheDir, "UndeadSlayer-delta-" + safeVersion + ".zip");
				bool deltaDownloaded = await DownloadWithResumeAndVerifyAsync(
					manifest.deltaUrl,
					deltaFile,
					manifest.deltaSha256,
					manifest.deltaSizeBytes,
					true,
					ct
				).ConfigureAwait(false);

				if (deltaDownloaded)
				{
					lock (StateLock)
					{
						currentState = UpdateState.Installing;
					}
					if (PrepareAndLaunchMacOSAtomicSwapFromDelta(deltaFile, manifest, appBundlePath, cacheDir, curVer, currentPid, out string deltaErr))
					{
						pendingQuitAfterSwap = true;
						return;
					}
					Debug.LogWarning("[AutoUpdater] Delta patch failed (" + deltaErr + "); falling back to full ZIP download.");
					TryDeleteFile(deltaFile);
				}

				// 无缝回退到完整 .zip 下载
				lock (StateLock)
				{
					currentState = UpdateState.Downloading;
					usingDeltaPatch = false;
					resumedFromPart = false;
					downloadedBytes = 0;
					totalBytes = manifest.sizeBytes > 0 ? manifest.sizeBytes : 0;
					progress01 = 0f;
					speedBytesPerSec = 0f;
				}
			}

			// 2. 完整 .zip（原地替换）或 .dmg（只读环境降级）断点续传下载 + SHA-256 强校验
			string downloadUrl = doInPlaceZip ? manifest.zipUrl : manifest.dmgUrl;
			string expectedSha256 = doInPlaceZip ? manifest.sha256 : manifest.dmgSha256;
			long expectedSize = doInPlaceZip ? manifest.sizeBytes : 0;
			string ext = doInPlaceZip ? ".zip" : ".dmg";
			string finalFilePath = Path.Combine(cacheDir, "UndeadSlayer-" + safeVersion + ext);

			bool ok = await DownloadWithResumeAndVerifyAsync(
				downloadUrl,
				finalFilePath,
				expectedSha256,
				expectedSize,
				doInPlaceZip || IsValidSha256Hex(expectedSha256),
				ct
			).ConfigureAwait(false);

			if (!ok)
			{
				return;
			}

			// 3. 降级模式：直接打开已校验的 DMG 安装镜像
			if (!doInPlaceZip)
			{
				lock (StateLock)
				{
					fallbackFilePath = finalFilePath;
					currentState = UpdateState.FallbackReady;
				}
				pendingOpenPath = finalFilePath;
				return;
			}

			// 4. macOS 原地原子替换：ditto 解压 -> Bundle ID + 版本防死循环 + codesign 校验 -> 独立 swap helper + 安全退出
			lock (StateLock)
			{
				currentState = UpdateState.Installing;
			}
			if (!PrepareAndLaunchMacOSAtomicSwapFromFullZip(finalFilePath, manifest, appBundlePath, cacheDir, curVer, currentPid, out string swapErrZh, out string swapErrEn))
			{
				SetError(swapErrZh, swapErrEn);
				return;
			}

			pendingQuitAfterSwap = true;
		}
		catch (OperationCanceledException)
		{
			// 保留 .part 与 .part.meta 以便下次点击继续断点续传
			lock (StateLock)
			{
				currentState = UpdateState.Available;
				speedBytesPerSec = 0f;
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[AutoUpdater] Download/install error: " + ex.Message);
			SetError("更新过程出错：" + ex.Message, "Update failed: " + ex.Message);
		}
	}

	/// <summary>
	/// 支持 HTTP Range 字节级断点续传的流式下载与 SHA-256 校验。
	/// 若已有完整文件或匹配 .part 文件，自动跳过或从断点位置续传。
	/// </summary>
	private static async Task<bool> DownloadWithResumeAndVerifyAsync(
		string downloadUrl,
		string finalFilePath,
		string expectedSha256,
		long expectedSize,
		bool requireSha256,
		CancellationToken ct)
	{
		// 若上次已下载完成的最终文件哈希匹配，直接复用零流量
		if (File.Exists(finalFilePath) && IsValidSha256Hex(expectedSha256))
		{
			lock (StateLock)
			{
				currentState = UpdateState.Verifying;
				progress01 = 1f;
			}
			if (VerifySha256Match(ComputeFileSha256Hex(finalFilePath), expectedSha256))
			{
				return true;
			}
			TryDeleteFile(finalFilePath);
		}

		string partFilePath = finalFilePath + ".part";
		string metaFilePath = partFilePath + ".meta";

		long resumeOffset = 0;
		if (File.Exists(partFilePath) && File.Exists(metaFilePath))
		{
			if (TryReadPartMeta(metaFilePath, out string savedUrl, out string savedSha, out long savedTotal)
				&& string.Equals(savedUrl, downloadUrl, StringComparison.Ordinal)
				&& string.Equals(savedSha, expectedSha256 ?? string.Empty, StringComparison.OrdinalIgnoreCase))
			{
				long existingLen = new FileInfo(partFilePath).Length;
				if (existingLen > 0 && (savedTotal <= 0 || existingLen <= savedTotal) && existingLen < MaxUpdateArchiveBytes)
				{
					resumeOffset = existingLen;
					if (savedTotal > 0 && expectedSize <= 0)
					{
						expectedSize = savedTotal;
					}
				}
			}
			if (resumeOffset == 0)
			{
				TryDeleteFile(partFilePath);
				TryDeleteFile(metaFilePath);
			}
		}

		// 若断点文件恰好已满长度，先直接校验 SHA-256
		if (resumeOffset > 0 && expectedSize > 0 && resumeOffset == expectedSize && IsValidSha256Hex(expectedSha256))
		{
			lock (StateLock)
			{
				currentState = UpdateState.Verifying;
				downloadedBytes = resumeOffset;
				totalBytes = expectedSize;
				progress01 = 1f;
			}
			if (VerifySha256Match(ComputeFileSha256Hex(partFilePath), expectedSha256))
			{
				TryDeleteFile(metaFilePath);
				if (File.Exists(finalFilePath)) File.Delete(finalFilePath);
				File.Move(partFilePath, finalFilePath);
				return true;
			}
			TryDeleteFile(partFilePath);
			TryDeleteFile(metaFilePath);
			resumeOffset = 0;
		}

		using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, downloadUrl))
		{
			if (resumeOffset > 0)
			{
				req.Headers.Range = new RangeHeaderValue(resumeOffset, null);
			}
			using (HttpResponseMessage resp = await SharedHttpClient.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
			{
				if (!IsSecureFinalUri(resp))
				{
					SetError("下载链接重定向至非 HTTPS 地址，已中止", "Rejected insecure non-HTTPS download redirect");
					return false;
				}
				if (resp.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable && resumeOffset > 0)
				{
					TryDeleteFile(partFilePath);
					TryDeleteFile(metaFilePath);
					return await DownloadWithResumeAndVerifyAsync(downloadUrl, finalFilePath, expectedSha256, expectedSize, requireSha256, ct).ConfigureAwait(false);
				}
				if (!resp.IsSuccessStatusCode)
				{
					SetError(
						"下载更新失败（HTTP " + (int)resp.StatusCode + "）",
						"Download failed (HTTP " + (int)resp.StatusCode + ")"
					);
					return false;
				}

				bool isPartial = (resp.StatusCode == HttpStatusCode.PartialContent && resumeOffset > 0);
				if (!isPartial)
				{
					resumeOffset = 0;
				}

				long contentLen = 0;
				if (isPartial && resp.Content.Headers.ContentRange != null && resp.Content.Headers.ContentRange.Length.HasValue)
				{
					contentLen = resp.Content.Headers.ContentRange.Length.Value;
				}
				else if (resp.Content.Headers.ContentLength.HasValue)
				{
					contentLen = resumeOffset + resp.Content.Headers.ContentLength.Value;
				}
				else if (expectedSize > 0)
				{
					contentLen = expectedSize;
				}

				if (contentLen > MaxUpdateArchiveBytes)
				{
					SetError("更新包体积异常，已中止下载", "Update archive exceeds safety size limit");
					return false;
				}

				WritePartMeta(metaFilePath, downloadUrl, expectedSha256 ?? string.Empty, contentLen);

				lock (StateLock)
				{
					currentState = UpdateState.Downloading;
					resumedFromPart = isPartial;
					downloadedBytes = resumeOffset;
					totalBytes = contentLen;
					progress01 = (contentLen > 0) ? Math.Min(1f, (float)resumeOffset / (float)contentLen) : 0f;
				}

				FileMode fm = isPartial ? FileMode.Append : FileMode.Create;
				using (Stream netStream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
				using (FileStream fs = new FileStream(partFilePath, fm, FileAccess.Write, FileShare.None, 65536, true))
				{
					byte[] buffer = new byte[65536];
					long received = resumeOffset;
					Stopwatch sw = Stopwatch.StartNew();
					long lastSampleMs = 0;
					long lastSampleBytes = received;

					while (true)
					{
						int read = await netStream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false);
						if (read <= 0)
						{
							break;
						}
						received += read;
						if (received > MaxUpdateArchiveBytes)
						{
							TryDeleteFile(partFilePath);
							TryDeleteFile(metaFilePath);
							throw new InvalidOperationException("Downloaded bytes exceeded safety limit.");
						}
						await fs.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);

						long nowMs = sw.ElapsedMilliseconds;
						if (nowMs - lastSampleMs >= 180 || (contentLen > 0 && received >= contentLen))
						{
							float dtSec = Math.Max(0.05f, (nowMs - lastSampleMs) / 1000f);
							float speed = (received - lastSampleBytes) / dtSec;
							float pct = (contentLen > 0) ? Math.Min(1f, (float)received / (float)contentLen) : 0f;
							lock (StateLock)
							{
								downloadedBytes = received;
								progress01 = pct;
								speedBytesPerSec = speed;
							}
							lastSampleMs = nowMs;
							lastSampleBytes = received;
						}
					}
					await fs.FlushAsync(ct).ConfigureAwait(false);
					lock (StateLock)
					{
						downloadedBytes = received;
						if (totalBytes <= 0) totalBytes = received;
						progress01 = 1f;
					}
				}
			}
		}

		// SHA-256 强校验
		lock (StateLock)
		{
			currentState = UpdateState.Verifying;
		}
		if (requireSha256)
		{
			string actualSha = ComputeFileSha256Hex(partFilePath);
			if (!VerifySha256Match(actualSha, expectedSha256))
			{
				TryDeleteFile(partFilePath);
				TryDeleteFile(metaFilePath);
				SetError("更新包 SHA-256 校验失败，已删除损坏文件", "SHA-256 verification failed; corrupted file removed");
				return false;
			}
		}

		TryDeleteFile(metaFilePath);
		if (File.Exists(finalFilePath))
		{
			File.Delete(finalFilePath);
		}
		File.Move(partFilePath, finalFilePath);
		return true;
	}

	private static bool PrepareAndLaunchMacOSAtomicSwapFromFullZip(
		string zipPath,
		UpdateManifest manifest,
		string targetAppPath,
		string cacheDir,
		string curVer,
		int currentPid,
		out string errZh,
		out string errEn)
	{
		errZh = string.Empty;
		errEn = string.Empty;

		string parentDir = Path.GetDirectoryName(targetAppPath);
		if (string.IsNullOrEmpty(parentDir))
		{
			errZh = "无法定位应用安装目录";
			errEn = "Cannot resolve application parent directory";
			return false;
		}

		string appName = Path.GetFileName(targetAppPath);
		string stagingDir = Path.Combine(parentDir, "." + appName + ".staging");
		string newAppPath = Path.Combine(parentDir, "." + appName + ".new");

		try
		{
			TryDeleteDirectory(stagingDir);
			TryDeleteDirectory(newAppPath);
			Directory.CreateDirectory(stagingDir);

			if (!RunTool("/usr/bin/ditto", new[] { "-x", "-k", zipPath, stagingDir }, out string dittoOut))
			{
				TryDeleteDirectory(stagingDir);
				Debug.LogWarning("[AutoUpdater] ditto extract failed: " + dittoOut);
				errZh = "解压更新包失败";
				errEn = "Failed to extract update archive";
				return false;
			}

			string extractedApp = FindExtractedAppBundle(stagingDir, appName);
			if (string.IsNullOrEmpty(extractedApp))
			{
				TryDeleteDirectory(stagingDir);
				errZh = "更新包内未找到有效的 .app 应用";
				errEn = "No valid .app bundle found inside update archive";
				return false;
			}

			if (!VerifyStagedAppBundle(extractedApp, manifest, out errZh, out errEn))
			{
				TryDeleteDirectory(stagingDir);
				return false;
			}

			Directory.Move(extractedApp, newAppPath);
			return LaunchDetachedSwapHelper(cacheDir, currentPid, targetAppPath, newAppPath, stagingDir, curVer, manifest, out errZh, out errEn);
		}
		catch (Exception ex)
		{
			TryDeleteDirectory(stagingDir);
			TryDeleteDirectory(newAppPath);
			Debug.LogWarning("[AutoUpdater] Full ZIP staging failed: " + ex.Message);
			errZh = "准备替换新版失败：" + ex.Message;
			errEn = "Failed to stage update: " + ex.Message;
			return false;
		}
	}

	private static bool PrepareAndLaunchMacOSAtomicSwapFromDelta(
		string deltaZipPath,
		UpdateManifest manifest,
		string targetAppPath,
		string cacheDir,
		string curVer,
		int currentPid,
		out string failReason)
	{
		failReason = string.Empty;
		string parentDir = Path.GetDirectoryName(targetAppPath);
		if (string.IsNullOrEmpty(parentDir))
		{
			failReason = "missing parent dir";
			return false;
		}

		string appName = Path.GetFileName(targetAppPath);
		string stagingDir = Path.Combine(parentDir, "." + appName + ".staging");
		string newAppPath = Path.Combine(parentDir, "." + appName + ".new");

		try
		{
			TryDeleteDirectory(stagingDir);
			TryDeleteDirectory(newAppPath);
			Directory.CreateDirectory(stagingDir);

			string clonedApp = Path.Combine(stagingDir, appName);
			string deltaUnpack = Path.Combine(stagingDir, ".delta_unpack");

			// 1. APFS CoW 快速克隆现有 .app（不支持 CoW 的卷自动退回普通 cp -R）
			if (!RunTool("/bin/cp", new[] { "-cR", targetAppPath, clonedApp }, out _))
			{
				TryDeleteDirectory(clonedApp);
				if (!RunTool("/bin/cp", new[] { "-R", targetAppPath, clonedApp }, out string cpOut))
				{
					TryDeleteDirectory(stagingDir);
					failReason = "clone failed: " + cpOut;
					return false;
				}
			}

			// 2. 应用差分补丁包到克隆目录
			if (!ApplyDeltaPackageToBundle(deltaZipPath, clonedApp, deltaUnpack, out failReason))
			{
				TryDeleteDirectory(stagingDir);
				return false;
			}

			// 3. 完整校验 Bundle ID、目标版本号防死循环 + Apple codesign --verify --deep --strict
			if (!VerifyStagedAppBundle(clonedApp, manifest, out _, out string verifyEn))
			{
				TryDeleteDirectory(stagingDir);
				failReason = verifyEn;
				return false;
			}

			Directory.Move(clonedApp, newAppPath);
			if (!LaunchDetachedSwapHelper(cacheDir, currentPid, targetAppPath, newAppPath, stagingDir, curVer, manifest, out _, out string launchEn))
			{
				TryDeleteDirectory(stagingDir);
				TryDeleteDirectory(newAppPath);
				failReason = launchEn;
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			TryDeleteDirectory(stagingDir);
			TryDeleteDirectory(newAppPath);
			failReason = ex.Message;
			return false;
		}
	}

	/// <summary>
	/// 将 tools/build_delta.py 生成的差分包应用到目标 .app 副本目录（支持删文件、overlay.zip 覆盖与符号链接重建）。
	/// 含严格路径穿越防护（拒绝任何 ".." 或根路径）。
	/// </summary>
	public static bool ApplyDeltaPackageToBundle(string deltaZipPath, string targetBundleDir, string unpackTempDir, out string error)
	{
		error = string.Empty;
		TryDeleteDirectory(unpackTempDir);
		Directory.CreateDirectory(unpackTempDir);

		if (!RunTool("/usr/bin/ditto", new[] { "-x", "-k", deltaZipPath, unpackTempDir }, out string unpackOut))
		{
			error = "delta unpack failed: " + unpackOut;
			return false;
		}

		string metaPath = Path.Combine(unpackTempDir, "delta-meta.json");
		if (!File.Exists(metaPath))
		{
			error = "missing delta-meta.json";
			return false;
		}

		DeltaMeta meta = JsonUtility.FromJson<DeltaMeta>(File.ReadAllText(metaPath, Encoding.UTF8));
		if (meta == null || meta.formatVersion != 1)
		{
			error = "unsupported delta formatVersion";
			return false;
		}

		string fullBundleRoot = Path.GetFullPath(targetBundleDir);
		if (!fullBundleRoot.EndsWith(Path.DirectorySeparatorChar.ToString()))
		{
			fullBundleRoot += Path.DirectorySeparatorChar;
		}

		if (meta.deleted != null)
		{
			for (int i = 0; i < meta.deleted.Length; i++)
			{
				string rel = meta.deleted[i];
				if (!IsSafeRelativeBundlePath(rel))
				{
					error = "unsafe deleted path in delta: " + rel;
					return false;
				}
				string fullPath = Path.GetFullPath(Path.Combine(targetBundleDir, rel));
				if (!fullPath.StartsWith(fullBundleRoot, StringComparison.Ordinal))
				{
					error = "path traversal blocked: " + rel;
					return false;
				}
				DeletePathIfExists(fullPath);
			}
		}

		if (meta.hasOverlay)
		{
			string overlayZip = Path.Combine(unpackTempDir, "overlay.zip");
			if (!File.Exists(overlayZip))
			{
				error = "missing overlay.zip";
				return false;
			}
			if (!RunTool("/usr/bin/ditto", new[] { "-x", "-k", overlayZip, targetBundleDir }, out string ovOut))
			{
				error = "overlay extract failed: " + ovOut;
				return false;
			}
		}

		if (meta.symlinks != null)
		{
			for (int i = 0; i < meta.symlinks.Length; i++)
			{
				DeltaSymlink link = meta.symlinks[i];
				if (link == null || !IsSafeRelativeBundlePath(link.path) || string.IsNullOrEmpty(link.target))
				{
					error = "unsafe symlink entry in delta";
					return false;
				}
				string fullLinkPath = Path.GetFullPath(Path.Combine(targetBundleDir, link.path));
				if (!fullLinkPath.StartsWith(fullBundleRoot, StringComparison.Ordinal))
				{
					error = "symlink path traversal blocked";
					return false;
				}
				string linkDir = Path.GetDirectoryName(fullLinkPath);
				if (!string.IsNullOrEmpty(linkDir) && !Directory.Exists(linkDir))
				{
					Directory.CreateDirectory(linkDir);
				}
				DeletePathIfExists(fullLinkPath);
				if (!RunTool("/bin/ln", new[] { "-sfn", link.target, fullLinkPath }, out string lnOut))
				{
					error = "symlink create failed: " + lnOut;
					return false;
				}
			}
		}

		return true;
	}

	/// <summary>
	/// 替换前四重强校验：结构完整 + Bundle ID 一致 + Info.plist 版本/构建号匹配（防死循环）+ codesign --verify --deep --strict。
	/// </summary>
	public static bool VerifyStagedAppBundle(string extractedApp, UpdateManifest expectedManifest, out string errZh, out string errEn)
	{
		errZh = string.Empty;
		errEn = string.Empty;

		string extractedPlist = Path.Combine(extractedApp, "Contents", "Info.plist");
		string extractedMacOsDir = Path.Combine(extractedApp, "Contents", "MacOS");
		if (!File.Exists(extractedPlist) || !Directory.Exists(extractedMacOsDir) || Directory.GetFiles(extractedMacOsDir).Length == 0)
		{
			errZh = "更新包结构不完整";
			errEn = "Extracted app bundle structure is incomplete";
			return false;
		}

		string plistContent = File.ReadAllText(extractedPlist, Encoding.UTF8);
		if (!plistContent.Contains(ExpectedBundleIdentifier))
		{
			errZh = "更新包 Bundle ID 不匹配，已拒绝替换";
			errEn = "Bundle identifier mismatch; update rejected";
			return false;
		}

		// 防无限循环更新：严格核对解压包的实际版本与构建号匹配清单声明
		if (expectedManifest != null)
		{
			if (!TryReadPlistVersions(plistContent, out string actualVer, out int actualBuild))
			{
				errZh = "无法读取新版 Info.plist 版本号";
				errEn = "Could not read version fields from staged Info.plist";
				return false;
			}
			if (TryParseSemVer(expectedManifest.version, out SemVer expV)
				&& (!TryParseSemVer(actualVer, out SemVer actV) || !actV.Equals(expV)))
			{
				errZh = "新版实际版本号（" + actualVer + "）与清单（" + expectedManifest.version + "）不符，已拒绝替换";
				errEn = "Staged version (" + actualVer + ") does not match manifest (" + expectedManifest.version + ")";
				return false;
			}
			if (expectedManifest.build > 0 && actualBuild > 0 && actualBuild != expectedManifest.build)
			{
				errZh = "新版构建号（" + actualBuild + "）与清单（" + expectedManifest.build + "）不符，已拒绝替换";
				errEn = "Staged build (" + actualBuild + ") does not match manifest (" + expectedManifest.build + ")";
				return false;
			}
		}

		if (!RunTool("/usr/bin/codesign", new[] { "--verify", "--deep", "--strict", extractedApp }, out string signOut))
		{
			Debug.LogWarning("[AutoUpdater] codesign verify failed: " + signOut);
			errZh = "新版应用签名校验失败，已取消替换";
			errEn = "Extracted app codesign verification failed";
			return false;
		}

		return true;
	}

	private static bool LaunchDetachedSwapHelper(
		string cacheDir,
		int currentPid,
		string targetAppPath,
		string newAppPath,
		string stagingDir,
		string curVer,
		UpdateManifest manifest,
		out string errZh,
		out string errEn)
	{
		errZh = string.Empty;
		errEn = string.Empty;

		string scriptPath = Path.Combine(cacheDir, "apply_update.sh");
		string logPath = Path.Combine(cacheDir, "apply_update.log");
		File.WriteAllText(scriptPath, BuildAtomicSwapScript(), new UTF8Encoding(false));

		string detachedCmd = "nohup /bin/sh "
			+ ShellQuote(scriptPath) + " "
			+ ShellQuote(currentPid.ToString(CultureInfo.InvariantCulture)) + " "
			+ ShellQuote(targetAppPath) + " "
			+ ShellQuote(newAppPath) + " "
			+ ShellQuote(stagingDir) + " "
			+ ShellQuote(logPath) + " "
			+ ShellQuote("open")
			+ " </dev/null >>" + ShellQuote(logPath) + " 2>&1 &";

		ProcessStartInfo psi = new ProcessStartInfo
		{
			FileName = "/bin/sh",
			UseShellExecute = false,
			CreateNoWindow = true
		};
		psi.ArgumentList.Add("-c");
		psi.ArgumentList.Add(detachedCmd);
		using (Process p = Process.Start(psi))
		{
			if (p != null)
			{
				p.WaitForExit(3000);
			}
		}

		pendingSwapFromVer = curVer;
		pendingSwapToVer = manifest.version;
		pendingSwapToBuild = manifest.build;
		return true;
	}

	/// <summary>
	/// 生成独立 POSIX shell 原子替换脚本：等待旧 PID 退出（兼容僵尸态检测）-> 原子备份旧版 -> 原子切入新版（失败自动回滚）-> 清理并重启。
	/// </summary>
	public static string BuildAtomicSwapScript()
	{
		return "#!/bin/sh\n"
			+ "set -eu\n"
			+ "OLD_PID=\"$1\"\n"
			+ "TARGET_APP=\"$2\"\n"
			+ "NEW_APP=\"$3\"\n"
			+ "STAGING_DIR=\"$4\"\n"
			+ "LOG_FILE=\"$5\"\n"
			+ "RELAUNCH_MODE=\"${6:-open}\"\n"
			+ "BACKUP_APP=\"${TARGET_APP}.bak\"\n"
			+ "\n"
			+ "echo \"[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Starting atomic swap for PID $OLD_PID\" >> \"$LOG_FILE\"\n"
			+ "\n"
			+ "i=0\n"
			+ "while kill -0 \"$OLD_PID\" 2>/dev/null; do\n"
			+ "  STAT=\"$(/bin/ps -o stat= -p \"$OLD_PID\" 2>/dev/null || true)\"\n"
			+ "  case \"$STAT\" in\n"
			+ "    \"\"|Z*) break ;;\n"
			+ "  esac\n"
			+ "  i=$((i + 1))\n"
			+ "  if [ \"$i\" -ge 150 ]; then\n"
			+ "    echo \"Timed out waiting for PID $OLD_PID to exit\" >> \"$LOG_FILE\"\n"
			+ "    exit 1\n"
			+ "  fi\n"
			+ "  sleep 0.2\n"
			+ "done\n"
			+ "\n"
			+ "sleep 0.3\n"
			+ "rm -rf \"$BACKUP_APP\"\n"
			+ "\n"
			+ "if ! mv \"$TARGET_APP\" \"$BACKUP_APP\"; then\n"
			+ "  echo \"Failed to move current app to backup\" >> \"$LOG_FILE\"\n"
			+ "  exit 1\n"
			+ "fi\n"
			+ "\n"
			+ "if ! mv \"$NEW_APP\" \"$TARGET_APP\"; then\n"
			+ "  echo \"Failed to move new app into place; rolling back\" >> \"$LOG_FILE\"\n"
			+ "  mv \"$BACKUP_APP\" \"$TARGET_APP\" || true\n"
			+ "  exit 1\n"
			+ "fi\n"
			+ "\n"
			+ "rm -rf \"$BACKUP_APP\" \"$STAGING_DIR\"\n"
			+ "echo \"[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Atomic swap succeeded\" >> \"$LOG_FILE\"\n"
			+ "\n"
			+ "if [ \"$RELAUNCH_MODE\" = \"open\" ]; then\n"
			+ "  /usr/bin/open -n \"$TARGET_APP\"\n"
			+ "fi\n";
	}

	/// <summary>
	/// 构造用于 RSA-3072 SHA-256 签名与验签的规范化多行负载（覆盖版本、系统门槛、通道、整包与增量补丁哈希）。
	/// 必须与 tools/release_macos.sh 中的签名负载逐字节保持一致。
	/// </summary>
	public static string BuildCanonicalSigningPayload(UpdateManifest m)
	{
		if (m == null)
		{
			return string.Empty;
		}
		string ch = string.IsNullOrWhiteSpace(m.channel) ? "stable" : m.channel.Trim().ToLowerInvariant();
		string minOs = string.IsNullOrWhiteSpace(m.minMacOS) ? "13.0" : m.minMacOS.Trim();
		return "undead-slayer-update-v2\n"
			+ "version=" + (m.version ?? string.Empty).Trim() + "\n"
			+ "build=" + m.build.ToString(CultureInfo.InvariantCulture) + "\n"
			+ "channel=" + ch + "\n"
			+ "minMacOS=" + minOs + "\n"
			+ "zipSha256=" + (m.sha256 ?? string.Empty).Trim().ToLowerInvariant() + "\n"
			+ "zipSize=" + m.sizeBytes.ToString(CultureInfo.InvariantCulture) + "\n"
			+ "dmgSha256=" + (m.dmgSha256 ?? string.Empty).Trim().ToLowerInvariant() + "\n"
			+ "deltaFrom=" + (m.deltaFromVersion ?? string.Empty).Trim() + "\n"
			+ "deltaFromBuild=" + m.deltaFromBuild.ToString(CultureInfo.InvariantCulture) + "\n"
			+ "deltaSha256=" + (m.deltaSha256 ?? string.Empty).Trim().ToLowerInvariant() + "\n"
			+ "deltaSize=" + m.deltaSizeBytes.ToString(CultureInfo.InvariantCulture) + "\n";
	}

	/// <summary>
	/// 使用内置 RSA（推荐 RSA-3072）SPKI DER 公钥校验清单的 SHA-256 PKCS#1 v1.5 非对称签名。
	/// 100% 兼容 Unity 6 Mono 与 IL2CPP 以及 macOS openssl dgst -sha256 -sign。
	/// </summary>
	public static bool VerifyManifestSignature(UpdateManifest manifest, string publicKeyBase64)
	{
		if (manifest == null || string.IsNullOrWhiteSpace(manifest.signature) || string.IsNullOrWhiteSpace(publicKeyBase64))
		{
			return false;
		}
		try
		{
			if (!TryParseRsaPublicKeySpkiDer(publicKeyBase64, out RSAParameters rsaParams))
			{
				return false;
			}
			byte[] sigBytes = Convert.FromBase64String(manifest.signature.Trim());
			byte[] payloadBytes = Encoding.UTF8.GetBytes(BuildCanonicalSigningPayload(manifest));
			using (RSA rsa = RSA.Create())
			{
				rsa.ImportParameters(rsaParams);
				return rsa.VerifyData(payloadBytes, sigBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
			}
		}
		catch
		{
			return false;
		}
	}

	/// <summary>
	/// 解析标准 OpenSSL SubjectPublicKeyInfo (X.509 SPKI) DER Base64 RSA 公钥（支持 RSA-2048/3072/4096）。
	/// </summary>
	public static bool TryParseRsaPublicKeySpkiDer(string base64, out RSAParameters rsaParams)
	{
		rsaParams = default;
		if (string.IsNullOrWhiteSpace(base64))
		{
			return false;
		}
		try
		{
			byte[] der = Convert.FromBase64String(base64.Trim());
			int idx = 0;
			// 外层 SubjectPublicKeyInfo SEQUENCE
			if (!ReadDerTagAndLength(der, ref idx, 0x30, out int outerEnd) || outerEnd != der.Length)
			{
				return false;
			}
			// AlgorithmIdentifier SEQUENCE（跳过其内容，验证包含 rsaEncryption OID 1.2.840.113549.1.1.1）
			int algStart = idx;
			if (!ReadDerTagAndLength(der, ref idx, 0x30, out int algEnd))
			{
				return false;
			}
			byte[] rsaOid = new byte[] { 0x06, 0x09, 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01 };
			if (!ContainsSubsequence(der, algStart, algEnd - algStart, rsaOid))
			{
				return false;
			}
			idx = algEnd;

			// subjectPublicKey BIT STRING (首字节为 unused bits = 0x00)
			if (!ReadDerTagAndLength(der, ref idx, 0x03, out int bitEnd) || idx >= bitEnd || der[idx++] != 0x00)
			{
				return false;
			}

			// 内层 RSAPublicKey SEQUENCE { INTEGER modulus, INTEGER publicExponent }
			if (!ReadDerTagAndLength(der, ref idx, 0x30, out int keyEnd) || keyEnd > bitEnd)
			{
				return false;
			}
			if (!ReadDerUnsignedInteger(der, ref idx, out byte[] modulus)
				|| !ReadDerUnsignedInteger(der, ref idx, out byte[] exponent)
				|| idx != keyEnd)
			{
				return false;
			}
			// 强制至少 2048-bit RSA 密钥强度
			if (modulus.Length < 256 || exponent.Length == 0)
			{
				return false;
			}
			rsaParams = new RSAParameters
			{
				Modulus = modulus,
				Exponent = exponent
			};
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool ReadDerTagAndLength(byte[] der, ref int idx, byte expectedTag, out int endOffset)
	{
		endOffset = 0;
		if (idx + 2 > der.Length || der[idx++] != expectedTag)
		{
			return false;
		}
		int lenByte = der[idx++];
		int len;
		if ((lenByte & 0x80) == 0)
		{
			len = lenByte;
		}
		else
		{
			int numBytes = lenByte & 0x7F;
			if (numBytes < 1 || numBytes > 4 || idx + numBytes > der.Length)
			{
				return false;
			}
			len = 0;
			for (int i = 0; i < numBytes; i++)
			{
				len = (len << 8) | der[idx++];
			}
		}
		if (len < 0 || idx + len > der.Length)
		{
			return false;
		}
		endOffset = idx + len;
		return true;
	}

	private static bool ReadDerUnsignedInteger(byte[] der, ref int idx, out byte[] value)
	{
		value = null;
		if (!ReadDerTagAndLength(der, ref idx, 0x02, out int endOffset))
		{
			return false;
		}
		int start = idx;
		int len = endOffset - start;
		while (len > 1 && der[start] == 0x00)
		{
			start++;
			len--;
		}
		if (len <= 0)
		{
			return false;
		}
		value = new byte[len];
		Buffer.BlockCopy(der, start, value, 0, len);
		idx = endOffset;
		return true;
	}

	private static bool ContainsSubsequence(byte[] haystack, int offset, int count, byte[] needle)
	{
		int limit = offset + count - needle.Length;
		for (int i = offset; i <= limit; i++)
		{
			bool match = true;
			for (int j = 0; j < needle.Length; j++)
			{
				if (haystack[i + j] != needle[j])
				{
					match = false;
					break;
				}
			}
			if (match) return true;
		}
		return false;
	}

	public static bool HasApplicableDelta(UpdateManifest manifest, string currentVersion, int currentBuild)
	{
		if (manifest == null
			|| string.IsNullOrWhiteSpace(manifest.deltaFromVersion)
			|| !IsTrustedHttpsUrl(manifest.deltaUrl)
			|| !IsValidSha256Hex(manifest.deltaSha256)
			|| manifest.deltaSizeBytes <= 0)
		{
			return false;
		}
		if (!TryParseSemVer(currentVersion, out SemVer curV) || !TryParseSemVer(manifest.deltaFromVersion, out SemVer fromV))
		{
			return false;
		}
		if (!curV.Equals(fromV))
		{
			return false;
		}
		if (manifest.deltaFromBuild > 0 && currentBuild > 0 && manifest.deltaFromBuild != currentBuild)
		{
			return false;
		}
		return true;
	}

	public static bool IsMacOSVersionSupported(string currentOsVersion, string minMacOs)
	{
		if (string.IsNullOrWhiteSpace(minMacOs))
		{
			return true;
		}
		if (!TryParseSemVer(minMacOs, out SemVer required))
		{
			return true;
		}
		if (!TryParseSemVer(currentOsVersion, out SemVer current))
		{
			return true;
		}
		return current.CompareTo(required) >= 0;
	}

	public static string ParseOsVersionFromSystemInfo(string operatingSystem)
	{
		if (!string.IsNullOrWhiteSpace(operatingSystem))
		{
			Match m = OsVersionExtractRegex.Match(operatingSystem);
			if (m.Success && TryParseSemVer(m.Groups[1].Value, out SemVer v))
			{
				return v.ToString();
			}
		}
		return "13.0.0";
	}

	public static bool TryReadPlistVersions(string plistXml, out string shortVersion, out int buildNumber)
	{
		shortVersion = string.Empty;
		buildNumber = 0;
		if (string.IsNullOrWhiteSpace(plistXml))
		{
			return false;
		}
		Match sm = BundleShortVersionRegex.Match(plistXml);
		if (sm.Success)
		{
			shortVersion = sm.Groups[1].Value.Trim();
		}
		Match bm = BundleVersionRegex.Match(plistXml);
		if (bm.Success && int.TryParse(bm.Groups[1].Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int b) && b > 0)
		{
			buildNumber = b;
		}
		return !string.IsNullOrEmpty(shortVersion) || buildNumber > 0;
	}

	public static bool IsSafeRelativeBundlePath(string relPath)
	{
		if (string.IsNullOrWhiteSpace(relPath))
		{
			return false;
		}
		if (relPath.StartsWith("/") || relPath.StartsWith("\\") || relPath.Contains("\\"))
		{
			return false;
		}
		string[] parts = relPath.Split('/');
		for (int i = 0; i < parts.Length; i++)
		{
			if (parts[i] == ".." || parts[i] == "." || parts[i].Length == 0)
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsSecureFinalUri(HttpResponseMessage resp)
	{
		Uri finalUri = resp != null && resp.RequestMessage != null ? resp.RequestMessage.RequestUri : null;
		if (finalUri == null)
		{
			return true;
		}
		return string.Equals(finalUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
	}

	private static void WritePartMeta(string metaPath, string url, string sha256, long totalLen)
	{
		try
		{
			string content = url + "\n" + sha256 + "\n" + totalLen.ToString(CultureInfo.InvariantCulture) + "\n";
			File.WriteAllText(metaPath, content, new UTF8Encoding(false));
		}
		catch
		{
			// ignore metadata write errors
		}
	}

	private static bool TryReadPartMeta(string metaPath, out string url, out string sha256, out long totalLen)
	{
		url = string.Empty;
		sha256 = string.Empty;
		totalLen = 0;
		try
		{
			string[] lines = File.ReadAllLines(metaPath, Encoding.UTF8);
			if (lines.Length < 3)
			{
				return false;
			}
			url = lines[0].Trim();
			sha256 = lines[1].Trim();
			return long.TryParse(lines[2].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out totalLen);
		}
		catch
		{
			return false;
		}
	}

	private static void DeletePathIfExists(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			else if (Directory.Exists(path))
			{
				Directory.Delete(path, true);
			}
			else
			{
				// 处理悬空符号链接
				FileAttributes attrs = File.GetAttributes(path);
				if ((attrs & FileAttributes.ReparsePoint) != 0)
				{
					File.Delete(path);
				}
			}
		}
		catch
		{
			// ignore missing/dangling path
		}
	}

	private static string FindExtractedAppBundle(string stagingDir, string expectedAppName)
	{
		string preferred = Path.Combine(stagingDir, expectedAppName);
		if (Directory.Exists(preferred))
		{
			return preferred;
		}
		string[] apps = Directory.GetDirectories(stagingDir, "*.app", SearchOption.TopDirectoryOnly);
		if (apps.Length > 0)
		{
			return apps[0];
		}
		return null;
	}

	private static bool RunTool(string fileName, string[] args, out string combinedOutput)
	{
		combinedOutput = string.Empty;
		ProcessStartInfo psi = new ProcessStartInfo
		{
			FileName = fileName,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		for (int i = 0; i < args.Length; i++)
		{
			psi.ArgumentList.Add(args[i]);
		}
		using (Process proc = Process.Start(psi))
		{
			if (proc == null)
			{
				return false;
			}
			string stdout = proc.StandardOutput.ReadToEnd();
			string stderr = proc.StandardError.ReadToEnd();
			proc.WaitForExit();
			combinedOutput = (stdout + "\n" + stderr).Trim();
			return proc.ExitCode == 0;
		}
	}

	private static void OpenInMacOS(string path)
	{
		try
		{
			ProcessStartInfo psi = new ProcessStartInfo
			{
				FileName = "/usr/bin/open",
				UseShellExecute = false,
				CreateNoWindow = true
			};
			psi.ArgumentList.Add(path);
			Process.Start(psi);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[AutoUpdater] Failed to open file in macOS: " + ex.Message);
		}
	}

	private static string ResolveRunningMacOSAppBundle()
	{
		if (Application.platform != RuntimePlatform.OSXPlayer)
		{
			return string.Empty;
		}
		try
		{
			DirectoryInfo parent = Directory.GetParent(Application.dataPath);
			if (parent != null && parent.FullName.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
			{
				return parent.FullName;
			}
		}
		catch
		{
			// ignore
		}
		return string.Empty;
	}

	/// <summary>
	/// 检测当前 .app 是否满足原地安全替换条件（非 Editor、非只读 DMG /Volumes、非 AppTranslocation 隔离路径且父目录可写）。
	/// </summary>
	public static bool CanInstallInPlace(string appBundlePath, bool isEditor, out string reason)
	{
		if (isEditor)
		{
			reason = "Running inside Unity Editor";
			return false;
		}
		if (string.IsNullOrWhiteSpace(appBundlePath) || !appBundlePath.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
		{
			reason = "Not running from a macOS .app bundle";
			return false;
		}
		if (appBundlePath.StartsWith("/Volumes/", StringComparison.OrdinalIgnoreCase))
		{
			reason = "Running directly from mounted disk image (/Volumes)";
			return false;
		}
		if (appBundlePath.IndexOf("/AppTranslocation/", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			reason = "Running from macOS AppTranslocation quarantine path";
			return false;
		}

		string parentDir = Path.GetDirectoryName(appBundlePath);
		if (string.IsNullOrEmpty(parentDir) || !Directory.Exists(parentDir))
		{
			reason = "Application directory does not exist";
			return false;
		}

		string probePath = Path.Combine(parentDir, ".undead_slayer_write_probe_" + Process.GetCurrentProcess().Id);
		try
		{
			File.WriteAllText(probePath, "ok");
			File.Delete(probePath);
			reason = string.Empty;
			return true;
		}
		catch (Exception ex)
		{
			reason = "No write permission on " + parentDir + " (" + ex.GetType().Name + ")";
			return false;
		}
	}

	/// <summary>
	/// 严格校验更新源 URL：仅允许 HTTPS 且主机位于可信 GitHub 域名下，防止明文传输或非可信来源。
	/// </summary>
	public static bool IsTrustedHttpsUrl(string url)
	{
		if (string.IsNullOrWhiteSpace(url))
		{
			return false;
		}
		if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri uri))
		{
			return false;
		}
		if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string host = uri.Host;
		return string.Equals(host, "github.com", StringComparison.OrdinalIgnoreCase)
			|| host.EndsWith(".github.com", StringComparison.OrdinalIgnoreCase)
			|| host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase)
			|| host.EndsWith(".github.io", StringComparison.OrdinalIgnoreCase);
	}

	public static bool TryParseSemVer(string raw, out SemVer version)
	{
		version = default;
		if (string.IsNullOrWhiteSpace(raw))
		{
			return false;
		}
		string s = raw.Trim();
		if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
		{
			s = s.Substring(1);
		}
		int suffixIdx = s.IndexOfAny(new[] { '-', '+', ' ' });
		if (suffixIdx >= 0)
		{
			s = s.Substring(0, suffixIdx);
		}
		string[] parts = s.Split('.');
		if (parts.Length < 2 || parts.Length > 3)
		{
			return false;
		}
		if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major))
		{
			return false;
		}
		if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor))
		{
			return false;
		}
		int patch = 0;
		if (parts.Length == 3 && !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out patch))
		{
			return false;
		}
		version = new SemVer(major, minor, patch);
		return true;
	}

	public static int ComputeBuildNumber(SemVer version)
	{
		return version.Major * 1000000 + version.Minor * 1000 + version.Patch;
	}

	public static bool TryParseManifest(string json, out UpdateManifest manifest, out string error)
	{
		manifest = null;
		error = string.Empty;
		if (string.IsNullOrWhiteSpace(json))
		{
			error = "empty JSON";
			return false;
		}
		try
		{
			manifest = JsonUtility.FromJson<UpdateManifest>(json);
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return false;
		}
		if (manifest == null || !TryParseSemVer(manifest.version, out _))
		{
			error = "invalid version field";
			return false;
		}
		bool hasValidZip = IsTrustedHttpsUrl(manifest.zipUrl) && IsValidSha256Hex(manifest.sha256);
		bool hasValidDmg = IsTrustedHttpsUrl(manifest.dmgUrl);
		bool hasValidRelease = IsTrustedHttpsUrl(manifest.releaseUrl);
		if (!hasValidZip && !hasValidDmg && !hasValidRelease)
		{
			error = "no trusted HTTPS download URL";
			return false;
		}
		return true;
	}

	public static bool IsNewerManifest(string currentVersion, int currentBuild, UpdateManifest remote)
	{
		if (remote == null || !TryParseSemVer(remote.version, out SemVer remoteVer))
		{
			return false;
		}
		if (!TryParseSemVer(currentVersion, out SemVer curVer))
		{
			return true;
		}
		int cmp = remoteVer.CompareTo(curVer);
		if (cmp != 0)
		{
			return cmp > 0;
		}
		return remote.build > 0 && currentBuild > 0 && remote.build > currentBuild;
	}

	public static bool IsValidSha256Hex(string hex)
	{
		if (string.IsNullOrWhiteSpace(hex))
		{
			return false;
		}
		string s = hex.Trim();
		if (s.Length != 64)
		{
			return false;
		}
		for (int i = 0; i < s.Length; i++)
		{
			char c = s[i];
			bool isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
			if (!isHex)
			{
				return false;
			}
		}
		return true;
	}

	public static string ComputeFileSha256Hex(string filePath)
	{
		using (SHA256 sha = SHA256.Create())
		using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536))
		{
			byte[] hash = sha.ComputeHash(fs);
			StringBuilder sb = new StringBuilder(64);
			for (int i = 0; i < hash.Length; i++)
			{
				sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
			}
			return sb.ToString();
		}
	}

	public static bool VerifySha256Match(string actualHex, string expectedHex)
	{
		if (!IsValidSha256Hex(actualHex) || !IsValidSha256Hex(expectedHex))
		{
			return false;
		}
		return string.Equals(actualHex.Trim(), expectedHex.Trim(), StringComparison.OrdinalIgnoreCase);
	}

	public static string FormatBytes(long bytes)
	{
		if (bytes <= 0) return "0 B";
		if (bytes < 1024L) return bytes + " B";
		if (bytes < 1024L * 1024L) return (bytes / 1024f).ToString("F1", CultureInfo.InvariantCulture) + " KB";
		return (bytes / (1024f * 1024f)).ToString("F1", CultureInfo.InvariantCulture) + " MB";
	}

	public static string ShellQuote(string value)
	{
		if (value == null)
		{
			return "''";
		}
		return "'" + value.Replace("'", "'\"'\"'") + "'";
	}

	private static string GetUpdateCacheDirectory()
	{
		string home = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
		if (!string.IsNullOrEmpty(home))
		{
			return Path.Combine(home, "Library", "Caches", ExpectedBundleIdentifier, "Updates");
		}
		return Path.Combine(Path.GetTempPath(), "undead-slayer-updates");
	}

	private static void CleanupOldCachedDownloads()
	{
		try
		{
			string dir = GetUpdateCacheDirectory();
			if (!Directory.Exists(dir))
			{
				return;
			}
			DateTime cutoff = DateTime.UtcNow.AddHours(-24);
			foreach (string file in Directory.GetFiles(dir))
			{
				string ext = Path.GetExtension(file);
				if (string.Equals(ext, ".zip", StringComparison.OrdinalIgnoreCase)
					|| string.Equals(ext, ".part", StringComparison.OrdinalIgnoreCase)
					|| string.Equals(ext, ".meta", StringComparison.OrdinalIgnoreCase)
					|| string.Equals(ext, ".dmg", StringComparison.OrdinalIgnoreCase))
				{
					if (File.GetLastWriteTimeUtc(file) < cutoff)
					{
						TryDeleteFile(file);
					}
				}
			}
		}
		catch
		{
			// ignore cache cleanup failures
		}
	}

	private static string SanitizePathToken(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw)) return "latest";
		StringBuilder sb = new StringBuilder(raw.Length);
		for (int i = 0; i < raw.Length; i++)
		{
			char c = raw[i];
			if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '.' || c == '-' || c == '_')
			{
				sb.Append(c);
			}
		}
		return sb.Length > 0 ? sb.ToString() : "latest";
	}

	private static CancellationTokenSource ReplaceActiveCts()
	{
		CancelActiveOperation();
		CancellationTokenSource next = new CancellationTokenSource();
		lock (StateLock)
		{
			activeCts = next;
		}
		return next;
	}

	private static void CancelActiveOperation()
	{
		CancellationTokenSource old;
		lock (StateLock)
		{
			old = activeCts;
			activeCts = null;
		}
		if (old != null)
		{
			try { old.Cancel(); } catch { }
			try { old.Dispose(); } catch { }
		}
	}

	private static void SetIdleSilent()
	{
		lock (StateLock)
		{
			currentState = UpdateState.Idle;
			errorZh = string.Empty;
			errorEn = string.Empty;
		}
	}

	private static void SetError(string zh, string en)
	{
		lock (StateLock)
		{
			currentState = UpdateState.Error;
			errorZh = zh;
			errorEn = en;
		}
	}

	private static void TryDeleteFile(string path)
	{
		try
		{
			if (!string.IsNullOrEmpty(path) && File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
			// ignore
		}
	}

	private static void TryDeleteDirectory(string path)
	{
		try
		{
			if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
			{
				Directory.Delete(path, true);
			}
		}
		catch
		{
			// ignore
		}
	}
}
