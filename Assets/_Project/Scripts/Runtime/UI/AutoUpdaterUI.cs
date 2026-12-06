using System.Globalization;
using UnityEngine;

/// <summary>
/// 商业级自动更新游戏内 IMGUI 界面组件（480×320 逻辑坐标系，配合 ScreenAdapter.GuiMatrix 自动适配 Retina 屏）：
/// - 标题页左上角低调鎏金更新提示徽章 / 重启后更新成功或失败闭环提示条；
/// - 标题页右下角极简版本号显示；
/// - 完整更新弹窗（Stable/Beta 通道切换、ECDSA 验签与增量补丁标记、版本对比、更新日志、断点续传进度条与网速）。
/// </summary>
public static class AutoUpdaterUI
{
	private static Texture2D solidTex;
	private static Vector2 notesScrollPos;
	private static GUIStyle notesStyle;
	private static GUIStyle badgeStyle;
	private static GUIStyle versionLabelStyle;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		if (solidTex != null)
		{
			Object.DestroyImmediate(solidTex);
			solidTex = null;
		}
		notesScrollPos = Vector2.zero;
		notesStyle = null;
		badgeStyle = null;
		versionLabelStyle = null;
	}

	private static void EnsureStyles()
	{
		if (solidTex == null)
		{
			solidTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
			solidTex.SetPixel(0, 0, Color.white);
			solidTex.Apply();
		}
		if (notesStyle == null)
		{
			notesStyle = new GUIStyle(GUI.skin.label);
			notesStyle.wordWrap = true;
			notesStyle.alignment = TextAnchor.UpperLeft;
			notesStyle.fontSize = 11;
			notesStyle.normal.textColor = new Color(0.93f, 0.90f, 0.84f, 1f);
			notesStyle.padding = new RectOffset(6, 6, 4, 4);
		}
		if (badgeStyle == null)
		{
			badgeStyle = new GUIStyle(GUI.skin.button);
			badgeStyle.alignment = TextAnchor.MiddleCenter;
			badgeStyle.fontSize = 11;
			badgeStyle.normal.textColor = new Color(1f, 0.88f, 0.45f, 1f);
			badgeStyle.hover.textColor = new Color(1f, 0.96f, 0.72f, 1f);
		}
		if (versionLabelStyle == null)
		{
			versionLabelStyle = new GUIStyle(GUI.skin.label);
			versionLabelStyle.alignment = TextAnchor.MiddleRight;
			versionLabelStyle.fontSize = 10;
			versionLabelStyle.normal.textColor = new Color(0.82f, 0.79f, 0.72f, 0.78f);
		}
	}

	/// <summary>
	/// 标题页右下角低调版本号展示。
	/// </summary>
	public static void DrawVersionWatermark()
	{
		EnsureStyles();
		string chTag = (AutoUpdater.Channel == AutoUpdater.UpdateChannel.Beta) ? " Beta" : string.Empty;
		string ver = "v" + AutoUpdater.CurrentVersion + chTag + " macOS";
		GUI.Label(Crypto.Rect2(326f, 294f, 146f, 18f), ver, versionLabelStyle);
	}

	/// <summary>
	/// 标题页左上角更新提示条（或重启后更新成功/失败闭环提示）；点击更新条时返回 true 打开详情弹窗。
	/// </summary>
	public static bool DrawTitleBanner(int language)
	{
		AutoUpdater.UpdateSnapshot snap = AutoUpdater.GetSnapshot();
		bool zh = (language == 1);

		// 优先展示上次自动更新重启后的闭环结果提示（点击即关闭）
		string postMsg = zh ? snap.PostUpdateNoticeZh : snap.PostUpdateNoticeEn;
		if (!string.IsNullOrEmpty(postMsg))
		{
			EnsureStyles();
			Rect toastRect = Crypto.Rect2(8f, 6f, 260f, 24f);
			Color border = snap.PostUpdateIsError
				? new Color(0.92f, 0.34f, 0.28f, 0.94f)
				: new Color(0.32f, 0.82f, 0.48f, 0.94f);
			DrawFramedRect(toastRect, new Color(0.08f, 0.09f, 0.08f, 0.88f), border);
			if (GUI.Button(toastRect, postMsg + "  ✕", badgeStyle))
			{
				AutoUpdater.DismissPostUpdateNotice();
			}
			return false;
		}

		bool show = AutoUpdater.HasUnseenAvailableUpdate
			|| snap.State == AutoUpdater.UpdateState.Downloading
			|| snap.State == AutoUpdater.UpdateState.Verifying
			|| snap.State == AutoUpdater.UpdateState.Installing
			|| snap.State == AutoUpdater.UpdateState.FallbackReady;
		if (!show || snap.Manifest == null)
		{
			return false;
		}

		EnsureStyles();
		string label;
		if (snap.State == AutoUpdater.UpdateState.Downloading)
		{
			int pct = Mathf.RoundToInt(snap.Progress01 * 100f);
			string mode = snap.UsingDeltaPatch ? (zh ? "增量 " : "Delta ") : string.Empty;
			label = zh
				? ("下载" + mode + "v" + snap.Manifest.version + " (" + pct + "%)")
				: ("Downloading " + mode + "v" + snap.Manifest.version + " (" + pct + "%)");
		}
		else if (snap.State == AutoUpdater.UpdateState.Verifying)
		{
			label = zh ? "正在校验更新包..." : "Verifying update...";
		}
		else if (snap.State == AutoUpdater.UpdateState.Installing)
		{
			label = zh ? "正在替换并重启..." : "Installing & restarting...";
		}
		else if (snap.State == AutoUpdater.UpdateState.FallbackReady)
		{
			label = zh ? "安装包已就绪 · 点击查看" : "Installer Ready · View";
		}
		else
		{
			string sizeHint = snap.UsingDeltaPatch && snap.Manifest.deltaSizeBytes > 0
				? (" · 增量" + AutoUpdater.FormatBytes(snap.Manifest.deltaSizeBytes))
				: string.Empty;
			label = zh
				? ("发现新版本 v" + snap.Manifest.version + sizeHint)
				: ("Update v" + snap.Manifest.version + " Available");
		}

		Rect rect = Crypto.Rect2(8f, 6f, 224f, 24f);
		DrawFramedRect(rect, new Color(0.10f, 0.08f, 0.06f, 0.86f), new Color(0.88f, 0.70f, 0.28f, 0.92f));
		return GUI.Button(rect, label, badgeStyle);
	}

	private static void DrawFramedRect(Rect rect, Color bg, Color border)
	{
		Color prev = GUI.color;
		GUI.color = bg;
		GUI.DrawTexture(rect, solidTex);
		GUI.color = border;
		GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1.5f), solidTex);
		GUI.DrawTexture(new Rect(rect.x, rect.yMax - 1.5f, rect.width, 1.5f), solidTex);
		GUI.DrawTexture(new Rect(rect.x, rect.y, 1.5f, rect.height), solidTex);
		GUI.DrawTexture(new Rect(rect.xMax - 1.5f, rect.y, 1.5f, rect.height), solidTex);
		GUI.color = prev;
	}

	/// <summary>
	/// 绘制软件更新弹窗；当用户点击关闭/稍后/跳过时返回 true。
	/// </summary>
	public static bool DrawUpdateModal(int language, Texture2D bgOption, GUIStyle btYesNo)
	{
		EnsureStyles();
		AutoUpdater.UpdateSnapshot snap = AutoUpdater.GetSnapshot();
		bool zh = (language == 1);

		GUI.DrawTexture(Crypto.Rect2(56f, 24f, 368f, 272f), bgOption);

		string title = zh ? "软件更新 · GitHub Releases" : "Software Update · GitHub";
		GUI.Label(Crypto.Rect2(68f, 34f, 236f, 20f), title, "txt12_w");

		// 右上角通道切换按钮（Stable / Beta）
		bool canSwitchChannel = !AutoUpdater.IsBusy;
		bool prevGuiEnabled = GUI.enabled;
		GUI.enabled = canSwitchChannel;
		if (GUI.Button(Crypto.Rect2(316f, 32f, 92f, 22f), AutoUpdater.GetChannelLabel(language), btYesNo))
		{
			AutoUpdater.ToggleChannel();
			AutoUpdater.CheckForUpdates(true);
		}
		GUI.enabled = prevGuiEnabled;

		string headerLine;
		if (snap.Manifest != null && (snap.State == AutoUpdater.UpdateState.Available
			|| snap.State == AutoUpdater.UpdateState.Downloading
			|| snap.State == AutoUpdater.UpdateState.Verifying
			|| snap.State == AutoUpdater.UpdateState.Installing
			|| snap.State == AutoUpdater.UpdateState.FallbackReady))
		{
			long effectiveBytes = (snap.UsingDeltaPatch && snap.Manifest.deltaSizeBytes > 0)
				? snap.Manifest.deltaSizeBytes
				: snap.Manifest.sizeBytes;
			string sizePart = string.Empty;
			if (effectiveBytes > 0)
			{
				sizePart = snap.UsingDeltaPatch
					? (zh ? (" · 增量 " + AutoUpdater.FormatBytes(effectiveBytes)) : (" · Delta " + AutoUpdater.FormatBytes(effectiveBytes)))
					: (" · " + AutoUpdater.FormatBytes(effectiveBytes));
			}
			string sigPart = snap.SignatureVerified ? (zh ? " · 已验签" : " · Signed") : string.Empty;
			headerLine = "v" + AutoUpdater.CurrentVersion + " -> v" + snap.Manifest.version + sizePart + sigPart;
		}
		else
		{
			headerLine = (zh ? "当前版本：v" : "Current: v") + AutoUpdater.CurrentVersion
				+ "  (Build " + AutoUpdater.CurrentBuildNumber.ToString(CultureInfo.InvariantCulture) + ")";
		}
		GUI.Box(Crypto.Rect2(72f, 58f, 336f, 22f), headerLine);

		// 中部内容区：更新日志 / 状态信息
		Rect bodyBox = Crypto.Rect2(72f, 86f, 336f, 118f);
		Color prevColor = GUI.color;
		GUI.color = new Color(0.05f, 0.05f, 0.07f, 0.72f);
		GUI.DrawTexture(bodyBox, solidTex);
		GUI.color = prevColor;

		string bodyText = BuildBodyText(snap, zh);
		Rect viewRect = new Rect(bodyBox.x + 2f, bodyBox.y + 2f, bodyBox.width - 4f, bodyBox.height - 4f);
		float contentHeight = Mathf.Max(viewRect.height - 4f, notesStyle.CalcHeight(new GUIContent(bodyText), viewRect.width - 18f) + 8f);
		notesScrollPos = GUI.BeginScrollView(viewRect, notesScrollPos, new Rect(0f, 0f, viewRect.width - 16f, contentHeight));
		GUI.Label(new Rect(0f, 0f, viewRect.width - 16f, contentHeight), bodyText, notesStyle);
		GUI.EndScrollView();

		// 进度条 / 附加提示条
		Rect barArea = Crypto.Rect2(72f, 210f, 336f, 24f);
		if (snap.State == AutoUpdater.UpdateState.Downloading
			|| snap.State == AutoUpdater.UpdateState.Verifying
			|| snap.State == AutoUpdater.UpdateState.Installing)
		{
			DrawProgressBar(barArea, snap, zh);
		}
		else if (snap.State == AutoUpdater.UpdateState.Available && !snap.CanInstallInPlace)
		{
			string hint = zh
				? "提示：当前目录不可原位替换，将下载 DMG 安装包供手动拖入应用程序"
				: "Note: Read-only location; will download DMG installer to open in Finder";
			GUI.Box(barArea, hint);
		}
		else if (snap.State == AutoUpdater.UpdateState.FallbackReady)
		{
			string hint = zh
				? "已在 Finder 中打开安装包，请将「亡灵杀手」拖入「应用程序」完成覆盖"
				: "Installer opened — drag UndeadSlayer.app to Applications to finish";
			GUI.Box(barArea, hint);
		}

		// 底部按钮行
		bool shouldClose = false;
		if (snap.State == AutoUpdater.UpdateState.Available)
		{
			string primaryLabel = snap.CanInstallInPlace
				? (snap.UsingDeltaPatch ? (zh ? "增量更新" : "Delta Upd") : (zh ? "立即更新" : "Update Now"))
				: (zh ? "下载 DMG" : "Get DMG");
			if (GUI.Button(Crypto.Rect2(72f, 244f, 88f, 28f), primaryLabel, btYesNo))
			{
				AutoUpdater.StartDownloadAndInstall();
			}
			if (GUI.Button(Crypto.Rect2(166f, 244f, 76f, 28f), zh ? "发布页" : "Release", btYesNo))
			{
				AutoUpdater.OpenReleasesPage();
			}
			if (GUI.Button(Crypto.Rect2(248f, 244f, 78f, 28f), zh ? "跳过此版" : "Skip", btYesNo))
			{
				AutoUpdater.SkipAvailableVersion();
				shouldClose = true;
			}
			if (GUI.Button(Crypto.Rect2(332f, 244f, 76f, 28f), zh ? "稍后" : "Later", btYesNo))
			{
				shouldClose = true;
			}
		}
		else if (snap.State == AutoUpdater.UpdateState.Checking)
		{
			if (GUI.Button(Crypto.Rect2(160f, 244f, 160f, 28f), zh ? "取消" : "Cancel", btYesNo))
			{
				AutoUpdater.CancelDownload();
				shouldClose = true;
			}
		}
		else if (snap.State == AutoUpdater.UpdateState.Downloading || snap.State == AutoUpdater.UpdateState.Verifying)
		{
			if (GUI.Button(Crypto.Rect2(114f, 244f, 120f, 28f), zh ? "暂停/取消" : "Pause/Cancel", btYesNo))
			{
				AutoUpdater.CancelDownload();
			}
			if (GUI.Button(Crypto.Rect2(246f, 244f, 120f, 28f), zh ? "后台继续" : "Hide", btYesNo))
			{
				shouldClose = true;
			}
		}
		else if (snap.State == AutoUpdater.UpdateState.Installing)
		{
			bool prevEnabled = GUI.enabled;
			GUI.enabled = false;
			GUI.Button(Crypto.Rect2(130f, 244f, 220f, 28f), zh ? "正在替换应用并重启..." : "Swapping & restarting...", btYesNo);
			GUI.enabled = prevEnabled;
		}
		else if (snap.State == AutoUpdater.UpdateState.Error)
		{
			if (GUI.Button(Crypto.Rect2(72f, 244f, 104f, 28f), zh ? "重试检查" : "Retry", btYesNo))
			{
				AutoUpdater.CheckForUpdates(true);
			}
			if (GUI.Button(Crypto.Rect2(188f, 244f, 108f, 28f), zh ? "浏览器下载" : "Open GitHub", btYesNo))
			{
				AutoUpdater.OpenReleasesPage();
			}
			if (GUI.Button(Crypto.Rect2(308f, 244f, 100f, 28f), zh ? "关闭" : "Close", btYesNo))
			{
				shouldClose = true;
			}
		}
		else
		{
			if (GUI.Button(Crypto.Rect2(72f, 244f, 104f, 28f), zh ? "重新检查" : "Re-check", btYesNo))
			{
				AutoUpdater.CheckForUpdates(true);
			}
			if (GUI.Button(Crypto.Rect2(188f, 244f, 108f, 28f), zh ? "GitHub 发布页" : "Releases", btYesNo))
			{
				AutoUpdater.OpenReleasesPage();
			}
			if (GUI.Button(Crypto.Rect2(308f, 244f, 100f, 28f), zh ? "关闭" : "Close", btYesNo))
			{
				shouldClose = true;
			}
		}

		return shouldClose;
	}

	private static string BuildBodyText(AutoUpdater.UpdateSnapshot snap, bool zh)
	{
		switch (snap.State)
		{
			case AutoUpdater.UpdateState.Checking:
				return zh
					? "正在连接 GitHub Releases 检查最新版本并校验数字签名..."
					: "Contacting GitHub Releases and verifying cryptographic signature...";
			case AutoUpdater.UpdateState.UpToDate:
				return zh
					? ("当前已是最新版本（v" + AutoUpdater.CurrentVersion + "，macOS " + AutoUpdater.CurrentMacOSVersion + "）。\n\n全部存档保存在 ~/Library/，后续更新不会影响任何进度。")
					: ("You are up to date (v" + AutoUpdater.CurrentVersion + ", macOS " + AutoUpdater.CurrentMacOSVersion + ").\n\nAll saves live under ~/Library/ and are preserved across updates.");
			case AutoUpdater.UpdateState.Error:
				return (zh ? snap.ErrorZh : snap.ErrorEn)
					+ (zh ? "\n\n你也可以点击下方「浏览器下载」直接前往 GitHub Releases 获取最新安装包。" : "\n\nYou can also click Open GitHub to download manually.");
			case AutoUpdater.UpdateState.FallbackReady:
				return zh
					? ("安装包已下载并校验完成：\n" + snap.FallbackFilePath + "\n\n系统已自动打开该镜像，将「亡灵杀手」拖入「应用程序」文件夹替换即可。")
					: ("Installer verified and opened:\n" + snap.FallbackFilePath + "\n\nDrag UndeadSlayer.app to Applications to finish updating.");
			case AutoUpdater.UpdateState.Available:
			case AutoUpdater.UpdateState.Downloading:
			case AutoUpdater.UpdateState.Verifying:
			case AutoUpdater.UpdateState.Installing:
				if (snap.Manifest != null)
				{
					string notes = zh ? snap.Manifest.notes_zh : snap.Manifest.notes_en;
					if (string.IsNullOrWhiteSpace(notes))
					{
						notes = zh ? snap.Manifest.notes_en : snap.Manifest.notes_zh;
					}
					if (string.IsNullOrWhiteSpace(notes))
					{
						notes = zh ? "包含稳定性优化与体验改进。" : "Includes stability and gameplay improvements.";
					}
					string title = zh ? "更新内容：\n" : "Release Notes:\n";
					return title + notes.Replace("\\n", "\n");
				}
				return string.Empty;
			default:
				return zh ? "点击「重新检查」获取 GitHub 最新版本信息。" : "Click Re-check to query GitHub Releases.";
		}
	}

	private static void DrawProgressBar(Rect area, AutoUpdater.UpdateSnapshot snap, bool zh)
	{
		Color prev = GUI.color;
		GUI.color = new Color(0.08f, 0.08f, 0.10f, 0.90f);
		GUI.DrawTexture(area, solidTex);

		float fill = (snap.State == AutoUpdater.UpdateState.Downloading) ? Mathf.Clamp01(snap.Progress01) : 1f;
		GUI.color = (snap.State == AutoUpdater.UpdateState.Downloading)
			? new Color(0.84f, 0.62f, 0.18f, 0.92f)
			: new Color(0.32f, 0.72f, 0.42f, 0.92f);
		GUI.DrawTexture(new Rect(area.x + 1f, area.y + 1f, (area.width - 2f) * fill, area.height - 2f), solidTex);
		GUI.color = prev;

		string status;
		if (snap.State == AutoUpdater.UpdateState.Downloading)
		{
			int pct = Mathf.RoundToInt(fill * 100f);
			string prefix = snap.ResumedFromPart ? (zh ? "续传 " : "Resume ") : string.Empty;
			string speed = (snap.SpeedBytesPerSec > 1024f) ? (" · " + AutoUpdater.FormatBytes((long)snap.SpeedBytesPerSec) + "/s") : string.Empty;
			string sizeStr = (snap.TotalBytes > 0)
				? (AutoUpdater.FormatBytes(snap.DownloadedBytes) + " / " + AutoUpdater.FormatBytes(snap.TotalBytes))
				: AutoUpdater.FormatBytes(snap.DownloadedBytes);
			status = prefix + pct + "%  ·  " + sizeStr + speed;
		}
		else if (snap.State == AutoUpdater.UpdateState.Verifying)
		{
			status = zh ? "正在校验 SHA-256 完整性..." : "Verifying SHA-256 checksum...";
		}
		else
		{
			status = snap.UsingDeltaPatch
				? (zh ? "正在应用增量补丁并校验签名..." : "Applying delta patch & verifying signature...")
				: (zh ? "正在解压校验并准备原子替换重启..." : "Extracting, verifying & preparing swap...");
		}

		GUI.Label(area, status, "txt12_w");
	}
}
