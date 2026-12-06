using System.Globalization;
using UnityEngine;

/// <summary>
/// 商业级自动更新 Retina 高分矢量 IMGUI 界面组件（物理像素坐标系 GUI.matrix = Matrix4x4.identity）：
/// - 标题页左上角锐利鎏金更新提示徽章 / 重启后更新成功或失败闭环提示条；
/// - 标题页右下角极简高分版本号水印；
/// - 暗黑水墨鎏金 Retina 更新弹窗（Stable/Beta 通道切换、RSA-3072 验签与增量补丁标记、滚动更新日志、断点续传进度条）。
/// </summary>
public static class AutoUpdaterUI
{
	private static Vector2 notesScrollPos;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		notesScrollPos = Vector2.zero;
	}

	/// <summary>
	/// 标题页右下角 Retina 高分版本号展示。
	/// </summary>
	public static void DrawVersionWatermark()
	{
		Matrix4x4 prevMatrix = GUI.matrix;
		GUI.matrix = Matrix4x4.identity;
		try
		{
			float s = RetinaThemeUI.Scale;
			string chTag = (AutoUpdater.Channel == AutoUpdater.UpdateChannel.Beta) ? " Beta" : string.Empty;
			string ver = "v" + AutoUpdater.CurrentVersion + chTag + "  ·  macOS ARM64";
			float w = 240f * s;
			float h = 24f * s;
			GUI.Label(new Rect(Screen.width - w - 16f * s, Screen.height - h - 10f * s, w, h), ver, RetinaThemeUI.SmallRightStyle);
		}
		finally
		{
			GUI.matrix = prevMatrix;
		}
	}

	/// <summary>
	/// 标题页左上角 Retina 更新提示条（或重启后闭环反馈提示）；点击更新条时返回 true 打开详情弹窗。
	/// </summary>
	public static bool DrawTitleBanner(int language)
	{
		AutoUpdater.UpdateSnapshot snap = AutoUpdater.GetSnapshot();
		bool zh = (language == 1);
		float s = RetinaThemeUI.Scale;

		Matrix4x4 prevMatrix = GUI.matrix;
		GUI.matrix = Matrix4x4.identity;
		try
		{
			string postMsg = zh ? snap.PostUpdateNoticeZh : snap.PostUpdateNoticeEn;
			if (!string.IsNullOrEmpty(postMsg))
			{
				Rect toastRect = new Rect(16f * s, 14f * s, Mathf.Min(Screen.width * 0.45f, 420f * s), 36f * s);
				Color border = snap.PostUpdateIsError ? RetinaThemeUI.AccentCrimson : RetinaThemeUI.AccentEmerald;
				if (RetinaThemeUI.DrawButton(toastRect, postMsg + "   ✕", false, border))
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

			string label;
			if (snap.State == AutoUpdater.UpdateState.Downloading)
			{
				int pct = Mathf.RoundToInt(snap.Progress01 * 100f);
				string mode = snap.UsingDeltaPatch ? (zh ? "增量 " : "Delta ") : string.Empty;
				label = zh
					? ("正在下载" + mode + "v" + snap.Manifest.version + " (" + pct + "%)")
					: ("Downloading " + mode + "v" + snap.Manifest.version + " (" + pct + "%)");
			}
			else if (snap.State == AutoUpdater.UpdateState.Verifying)
			{
				label = zh ? "正在校验数字签名与哈希..." : "Verifying signature & SHA-256...";
			}
			else if (snap.State == AutoUpdater.UpdateState.Installing)
			{
				label = zh ? "正在原子替换并重启..." : "Swapping bundle & restarting...";
			}
			else if (snap.State == AutoUpdater.UpdateState.FallbackReady)
			{
				label = zh ? "安装包已就绪 · 点击查看" : "Installer Ready · View";
			}
			else
			{
				string sizeHint = snap.UsingDeltaPatch && snap.Manifest.deltaSizeBytes > 0
					? (" · 增量 " + AutoUpdater.FormatBytes(snap.Manifest.deltaSizeBytes))
					: string.Empty;
				label = zh
					? ("发现新版本 v" + snap.Manifest.version + sizeHint + " · 点击更新")
					: ("Update v" + snap.Manifest.version + " Available");
			}

			Rect rect = new Rect(16f * s, 14f * s, Mathf.Min(Screen.width * 0.42f, 360f * s), 36f * s);
			return RetinaThemeUI.DrawButton(rect, label, true, RetinaThemeUI.GoldOuter);
		}
		finally
		{
			GUI.matrix = prevMatrix;
		}
	}

	/// <summary>
	/// 绘制 Retina 原生高分软件更新弹窗；当用户点击关闭/稍后/跳过时返回 true。
	/// 参数 bgOption 与 btYesNo 保留用于兼容既有调用签名。
	/// </summary>
	public static bool DrawUpdateModal(int language, Texture2D bgOption, GUIStyle btYesNo)
	{
		Matrix4x4 prevMatrix = GUI.matrix;
		GUI.matrix = Matrix4x4.identity;
		try
		{
			float s = RetinaThemeUI.Scale;
			AutoUpdater.UpdateSnapshot snap = AutoUpdater.GetSnapshot();
			bool zh = (language == 1);

			RetinaThemeUI.DrawFullScreenBackdrop(0.68f);

			float panelW = Mathf.Min(Screen.width * 0.84f, 680f * s);
			float panelH = Mathf.Min(Screen.height * 0.80f, 490f * s);
			Rect panel = new Rect((Screen.width - panelW) * 0.5f, (Screen.height - panelH) * 0.5f, panelW, panelH);
			RetinaThemeUI.DrawGildedPanel(panel);

			float pad = 24f * s;
			float innerW = panelW - pad * 2f;

			// 顶栏标题 + 右侧 Stable/Beta 通道切换
			string title = zh ? "软件更新 · GitHub Releases" : "Software Update · GitHub Releases";
			GUI.Label(new Rect(panel.x + pad, panel.y + 16f * s, innerW - 140f * s, 32f * s), title, RetinaThemeUI.TitleStyle);

			bool prevEnabled = GUI.enabled;
			GUI.enabled = !AutoUpdater.IsBusy;
			Rect channelRect = new Rect(panel.xMax - pad - 132f * s, panel.y + 16f * s, 132f * s, 30f * s);
			if (RetinaThemeUI.DrawButton(channelRect, AutoUpdater.GetChannelLabel(language), false))
			{
				AutoUpdater.ToggleChannel();
				AutoUpdater.CheckForUpdates(true);
			}
			GUI.enabled = prevEnabled;

			// 版本对比信息条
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
						? (zh ? ("  ·  增量补丁 " + AutoUpdater.FormatBytes(effectiveBytes)) : ("  ·  Delta " + AutoUpdater.FormatBytes(effectiveBytes)))
						: ("  ·  " + AutoUpdater.FormatBytes(effectiveBytes));
				}
				string sigPart = snap.SignatureVerified ? (zh ? "  ·  RSA-3072 已验签" : "  ·  RSA-3072 Verified") : string.Empty;
				headerLine = "v" + AutoUpdater.CurrentVersion + "  →  v" + snap.Manifest.version + sizePart + sigPart;
			}
			else
			{
				headerLine = (zh ? "当前版本：v" : "Current Version: v") + AutoUpdater.CurrentVersion
					+ "  (Build " + AutoUpdater.CurrentBuildNumber.ToString(CultureInfo.InvariantCulture)
					+ "  ·  macOS " + AutoUpdater.CurrentMacOSVersion + ")";
			}
			Rect headerRect = new Rect(panel.x + pad, panel.y + 60f * s, innerW, 34f * s);
			RetinaThemeUI.DrawInsetBox(headerRect);
			GUI.Label(headerRect, headerLine, RetinaThemeUI.SubtitleStyle);

			// 中部滚动更新日志区
			float bodyY = headerRect.yMax + 14f * s;
			float footerH = 44f * s;
			float progressH = 34f * s;
			float bodyH = Mathf.Max(120f * s, panel.yMax - pad - footerH - 14f * s - progressH - 14f * s - bodyY);
			Rect bodyBox = new Rect(panel.x + pad, bodyY, innerW, bodyH);
			RetinaThemeUI.DrawInsetBox(bodyBox);

			string bodyText = BuildBodyText(snap, zh);
			Rect viewRect = new Rect(bodyBox.x + 4f, bodyBox.y + 4f, bodyBox.width - 8f, bodyBox.height - 8f);
			float contentW = viewRect.width - 20f * s;
			float contentH = Mathf.Max(viewRect.height - 4f, RetinaThemeUI.BodyStyle.CalcHeight(new GUIContent(bodyText), contentW) + 12f * s);
			notesScrollPos = GUI.BeginScrollView(viewRect, notesScrollPos, new Rect(0f, 0f, contentW, contentH));
			GUI.Label(new Rect(0f, 0f, contentW, contentH), bodyText, RetinaThemeUI.BodyStyle);
			GUI.EndScrollView();

			// 进度条 / 降级提示条
			Rect barArea = new Rect(panel.x + pad, bodyBox.yMax + 14f * s, innerW, progressH);
			if (snap.State == AutoUpdater.UpdateState.Downloading
				|| snap.State == AutoUpdater.UpdateState.Verifying
				|| snap.State == AutoUpdater.UpdateState.Installing)
			{
				DrawProgressBar(barArea, snap, zh);
			}
			else if (snap.State == AutoUpdater.UpdateState.Available && !snap.CanInstallInPlace)
			{
				string hint = zh
					? "提示：当前位于只读镜像/隔离目录，将下载 DMG 安装包供拖入「应用程序」"
					: "Read-only / translocated volume: will download DMG installer for Applications";
				RetinaThemeUI.DrawInsetBox(barArea);
				GUI.Label(barArea, hint, RetinaThemeUI.CenteredLabelStyle);
			}
			else if (snap.State == AutoUpdater.UpdateState.FallbackReady)
			{
				string hint = zh
					? "已在 Finder 中打开安装包，将「亡灵杀手」拖入「应用程序」即可完成升级"
					: "Installer opened in Finder — drag UndeadSlayer.app to Applications";
				RetinaThemeUI.DrawInsetBox(barArea);
				GUI.Label(barArea, hint, RetinaThemeUI.CenteredLabelStyle);
			}

			// 底部操作按钮行
			float btnY = panel.yMax - pad - footerH;
			float gap = 12f * s;
			bool shouldClose = false;

			if (snap.State == AutoUpdater.UpdateState.Available)
			{
				float w1 = innerW * 0.31f;
				float w2 = (innerW - w1 - gap * 3f) / 3f;
				string primaryLabel = snap.CanInstallInPlace
					? (snap.UsingDeltaPatch ? (zh ? "增量更新并重启" : "Delta Update") : (zh ? "立即更新并重启" : "Update & Restart"))
					: (zh ? "下载 DMG 安装包" : "Download DMG");
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad, btnY, w1, footerH), primaryLabel, true))
				{
					AutoUpdater.StartDownloadAndInstall();
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + w1 + gap, btnY, w2, footerH), zh ? "发布页" : "Release", false))
				{
					AutoUpdater.OpenReleasesPage();
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + w1 + gap * 2f + w2, btnY, w2, footerH), zh ? "跳过此版" : "Skip", false))
				{
					AutoUpdater.SkipAvailableVersion();
					shouldClose = true;
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + w1 + gap * 3f + w2 * 2f, btnY, w2, footerH), zh ? "稍后" : "Later", false))
				{
					shouldClose = true;
				}
			}
			else if (snap.State == AutoUpdater.UpdateState.Checking)
			{
				float bw = 200f * s;
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + (panelW - bw) * 0.5f, btnY, bw, footerH), zh ? "取消检查" : "Cancel", false))
				{
					AutoUpdater.CancelDownload();
					shouldClose = true;
				}
			}
			else if (snap.State == AutoUpdater.UpdateState.Downloading || snap.State == AutoUpdater.UpdateState.Verifying)
			{
				float bw = (innerW - gap) * 0.5f;
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad, btnY, bw, footerH), zh ? "暂停 / 取消（支持续传）" : "Pause / Cancel", false))
				{
					AutoUpdater.CancelDownload();
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + bw + gap, btnY, bw, footerH), zh ? "后台继续下载" : "Hide in Background", true))
				{
					shouldClose = true;
				}
			}
			else if (snap.State == AutoUpdater.UpdateState.Installing)
			{
				GUI.enabled = false;
				RetinaThemeUI.DrawButton(new Rect(panel.x + pad, btnY, innerW, footerH), zh ? "正在校验签名、原子替换并重启..." : "Verifying, swapping & restarting...", true);
				GUI.enabled = prevEnabled;
			}
			else if (snap.State == AutoUpdater.UpdateState.Error)
			{
				float bw = (innerW - gap * 2f) / 3f;
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad, btnY, bw, footerH), zh ? "重试检查" : "Retry", true))
				{
					AutoUpdater.CheckForUpdates(true);
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + bw + gap, btnY, bw, footerH), zh ? "浏览器下载" : "Open GitHub", false))
				{
					AutoUpdater.OpenReleasesPage();
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + (bw + gap) * 2f, btnY, bw, footerH), zh ? "关闭" : "Close", false))
				{
					shouldClose = true;
				}
			}
			else
			{
				float bw = (innerW - gap * 2f) / 3f;
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad, btnY, bw, footerH), zh ? "重新检查" : "Re-check", true))
				{
					AutoUpdater.CheckForUpdates(true);
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + bw + gap, btnY, bw, footerH), zh ? "GitHub 发布页" : "Releases", false))
				{
					AutoUpdater.OpenReleasesPage();
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + (bw + gap) * 2f, btnY, bw, footerH), zh ? "关闭" : "Close", false))
				{
					shouldClose = true;
				}
			}

			return shouldClose;
		}
		finally
		{
			GUI.matrix = prevMatrix;
		}
	}

	private static string BuildBodyText(AutoUpdater.UpdateSnapshot snap, bool zh)
	{
		switch (snap.State)
		{
			case AutoUpdater.UpdateState.Checking:
				return zh
					? "正在连接 GitHub Releases 检查最新版本并校验 RSA-3072 数字签名..."
					: "Contacting GitHub Releases and verifying RSA-3072 cryptographic signature...";
			case AutoUpdater.UpdateState.UpToDate:
				return zh
					? ("当前已是最新版本（v" + AutoUpdater.CurrentVersion + "，macOS " + AutoUpdater.CurrentMacOSVersion + "）。\n\n全部本地存档位于 ~/Library/，后续更新应用不会影响任何游戏进度。")
					: ("You are up to date (v" + AutoUpdater.CurrentVersion + ", macOS " + AutoUpdater.CurrentMacOSVersion + ").\n\nAll saves live under ~/Library/ and are preserved across updates.");
			case AutoUpdater.UpdateState.Error:
				return (zh ? snap.ErrorZh : snap.ErrorEn)
					+ (zh ? "\n\n你也可以点击下方「浏览器下载」直接前往 GitHub Releases 获取最新安装包。" : "\n\nYou can also click Open GitHub to download manually.");
			case AutoUpdater.UpdateState.FallbackReady:
				return zh
					? ("安装包已下载并通过 SHA-256 校验：\n" + snap.FallbackFilePath + "\n\n系统已自动打开该镜像，将「亡灵杀手」拖入「应用程序」文件夹替换即可。")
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
		float fill = (snap.State == AutoUpdater.UpdateState.Downloading) ? Mathf.Clamp01(snap.Progress01) : 1f;
		Color fillColor = (snap.State == AutoUpdater.UpdateState.Downloading)
			? new Color(0.84f, 0.62f, 0.18f, 0.92f)
			: RetinaThemeUI.AccentEmerald;

		string status;
		if (snap.State == AutoUpdater.UpdateState.Downloading)
		{
			int pct = Mathf.RoundToInt(fill * 100f);
			string prefix = snap.ResumedFromPart ? (zh ? "断点续传 · " : "Resumed · ") : string.Empty;
			string speed = (snap.SpeedBytesPerSec > 1024f) ? ("  ·  " + AutoUpdater.FormatBytes((long)snap.SpeedBytesPerSec) + "/s") : string.Empty;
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
				? (zh ? "正在应用增量补丁并校验 Apple 代码签名..." : "Applying delta patch & verifying codesign...")
				: (zh ? "正在解压、校验版本号与签名并准备原子替换..." : "Extracting, verifying & preparing atomic swap...");
		}

		RetinaThemeUI.DrawProgressBar(area, fill, fillColor, status);
	}
}
