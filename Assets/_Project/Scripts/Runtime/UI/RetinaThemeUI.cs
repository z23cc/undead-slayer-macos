using UnityEngine;

/// <summary>
/// macOS Retina 原生高分矢量 UI 绘制套件（物理像素坐标系 GUI.matrix = Matrix4x4.identity）：
/// 彻底摆脱旧 480×320 矩阵拉伸造成的文字与边框发糊，统一提供「暗黑水墨鎏金」卡片、
/// 双层鎏金边框、矢量锐利标题/正文、高分按钮与平滑进度条，供更新弹窗、演武场、战魂栏与终局面板复用。
/// </summary>
public static class RetinaThemeUI
{
	public static readonly Color PanelBg = new Color(0.055f, 0.062f, 0.088f, 0.94f);
	public static readonly Color PanelInnerBg = new Color(0.032f, 0.036f, 0.052f, 0.88f);
	public static readonly Color GoldOuter = new Color(0.84f, 0.65f, 0.28f, 0.94f);
	public static readonly Color GoldInner = new Color(0.42f, 0.31f, 0.14f, 0.72f);
	public static readonly Color TextPrimary = new Color(0.96f, 0.93f, 0.86f, 1f);
	public static readonly Color TextGold = new Color(1.00f, 0.86f, 0.44f, 1f);
	public static readonly Color TextMuted = new Color(0.74f, 0.73f, 0.70f, 0.92f);
	public static readonly Color AccentEmerald = new Color(0.30f, 0.80f, 0.46f, 0.95f);
	public static readonly Color AccentCrimson = new Color(0.92f, 0.30f, 0.26f, 0.95f);

	private static Texture2D whiteTex;
	private static Texture2D btnNormalTex;
	private static Texture2D btnHoverTex;
	private static Texture2D btnPrimaryNormalTex;
	private static Texture2D btnPrimaryHoverTex;

	private static int cachedScreenHeight = -1;
	private static Font cachedFontRef;
	private static GUIStyle titleStyle;
	private static GUIStyle subtitleStyle;
	private static GUIStyle bodyStyle;
	private static GUIStyle centeredLabelStyle;
	private static GUIStyle smallRightStyle;
	private static GUIStyle buttonStyle;
	private static GUIStyle primaryButtonStyle;
	private static GUIStyle badgeButtonStyle;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		DestroyTex(ref whiteTex);
		DestroyTex(ref btnNormalTex);
		DestroyTex(ref btnHoverTex);
		DestroyTex(ref btnPrimaryNormalTex);
		DestroyTex(ref btnPrimaryHoverTex);
		cachedScreenHeight = -1;
		cachedFontRef = null;
		titleStyle = null;
		subtitleStyle = null;
		bodyStyle = null;
		centeredLabelStyle = null;
		smallRightStyle = null;
		buttonStyle = null;
		primaryButtonStyle = null;
		badgeButtonStyle = null;
	}

	private static void DestroyTex(ref Texture2D tex)
	{
		if (tex != null)
		{
			Object.DestroyImmediate(tex);
			tex = null;
		}
	}

	public static float Scale
	{
		get { return Mathf.Clamp(Screen.height / 900f, 0.75f, 2.4f); }
	}

	public static int FontSize(float basePxAt900p)
	{
		return Mathf.Clamp(Mathf.RoundToInt(basePxAt900p * Scale), 11, 48);
	}

	public static Texture2D WhiteTexture
	{
		get
		{
			EnsureTextures();
			return whiteTex;
		}
	}

	public static GUIStyle TitleStyle { get { EnsureStyles(); return titleStyle; } }
	public static GUIStyle SubtitleStyle { get { EnsureStyles(); return subtitleStyle; } }
	public static GUIStyle BodyStyle { get { EnsureStyles(); return bodyStyle; } }
	public static GUIStyle CenteredLabelStyle { get { EnsureStyles(); return centeredLabelStyle; } }
	public static GUIStyle SmallRightStyle { get { EnsureStyles(); return smallRightStyle; } }
	public static GUIStyle ButtonStyle { get { EnsureStyles(); return buttonStyle; } }
	public static GUIStyle PrimaryButtonStyle { get { EnsureStyles(); return primaryButtonStyle; } }
	public static GUIStyle BadgeButtonStyle { get { EnsureStyles(); return badgeButtonStyle; } }

	private static void EnsureTextures()
	{
		if (whiteTex == null)
		{
			whiteTex = MakeSolid(Color.white);
		}
		if (btnNormalTex == null)
		{
			btnNormalTex = MakeSolid(new Color(0.12f, 0.13f, 0.18f, 0.94f));
		}
		if (btnHoverTex == null)
		{
			btnHoverTex = MakeSolid(new Color(0.20f, 0.19f, 0.25f, 0.98f));
		}
		if (btnPrimaryNormalTex == null)
		{
			btnPrimaryNormalTex = MakeSolid(new Color(0.36f, 0.24f, 0.08f, 0.96f));
		}
		if (btnPrimaryHoverTex == null)
		{
			btnPrimaryHoverTex = MakeSolid(new Color(0.50f, 0.34f, 0.11f, 0.98f));
		}
	}

	private static Texture2D MakeSolid(Color c)
	{
		Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
		t.SetPixel(0, 0, c);
		t.Apply();
		return t;
	}

	private static void EnsureStyles()
	{
		EnsureTextures();
		Font currentFont = VirtualGamepad.CachedFont;
		if (titleStyle != null && cachedScreenHeight == Screen.height && cachedFontRef == currentFont)
		{
			return;
		}
		cachedScreenHeight = Screen.height;
		cachedFontRef = currentFont;

		titleStyle = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleLeft,
			fontStyle = FontStyle.Bold,
			fontSize = FontSize(20f),
			wordWrap = false
		};
		titleStyle.normal.textColor = TextGold;
		if (currentFont != null) titleStyle.font = currentFont;

		subtitleStyle = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			fontStyle = FontStyle.Bold,
			fontSize = FontSize(14f),
			wordWrap = false
		};
		subtitleStyle.normal.textColor = TextPrimary;
		if (currentFont != null) subtitleStyle.font = currentFont;

		bodyStyle = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.UpperLeft,
			fontSize = FontSize(14f),
			wordWrap = true,
			padding = new RectOffset(10, 10, 8, 8)
		};
		bodyStyle.normal.textColor = TextPrimary;
		if (currentFont != null) bodyStyle.font = currentFont;

		centeredLabelStyle = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			fontStyle = FontStyle.Bold,
			fontSize = FontSize(13f),
			wordWrap = true
		};
		centeredLabelStyle.normal.textColor = TextPrimary;
		if (currentFont != null) centeredLabelStyle.font = currentFont;

		smallRightStyle = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleRight,
			fontSize = FontSize(12f),
			wordWrap = false
		};
		smallRightStyle.normal.textColor = TextMuted;
		if (currentFont != null) smallRightStyle.font = currentFont;

		buttonStyle = BuildButtonStyle(btnNormalTex, btnHoverTex, TextPrimary, FontSize(14f));
		primaryButtonStyle = BuildButtonStyle(btnPrimaryNormalTex, btnPrimaryHoverTex, TextGold, FontSize(14f));
		badgeButtonStyle = BuildButtonStyle(btnNormalTex, btnHoverTex, TextGold, FontSize(13f));
	}

	private static GUIStyle BuildButtonStyle(Texture2D normalBg, Texture2D hoverBg, Color textCol, int fontSize)
	{
		GUIStyle st = new GUIStyle(GUI.skin.button)
		{
			alignment = TextAnchor.MiddleCenter,
			fontStyle = FontStyle.Bold,
			fontSize = fontSize,
			wordWrap = false,
			padding = new RectOffset(8, 8, 4, 4)
		};
		st.normal.background = normalBg;
		st.normal.textColor = textCol;
		st.hover.background = hoverBg;
		st.hover.textColor = Color.white;
		st.active.background = hoverBg;
		st.active.textColor = TextGold;
		if (cachedFontRef != null) st.font = cachedFontRef;
		return st;
	}

	public static void DrawFullScreenBackdrop(float alpha = 0.64f)
	{
		EnsureTextures();
		Color prev = GUI.color;
		GUI.color = new Color(0.01f, 0.015f, 0.025f, alpha);
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), whiteTex);
		GUI.color = prev;
	}

	public static void DrawGildedPanel(Rect rect, Color? customBorder = null)
	{
		EnsureTextures();
		Color border = customBorder ?? GoldOuter;
		float b = Mathf.Max(1.5f, 2f * Scale);
		float innerPad = Mathf.Max(3f, 4f * Scale);

		Color prev = GUI.color;
		// 柔和外投影
		GUI.color = new Color(0f, 0f, 0f, 0.45f);
		GUI.DrawTexture(new Rect(rect.x + 4f * Scale, rect.y + 6f * Scale, rect.width, rect.height), whiteTex);

		// 暗黑水墨底板
		GUI.color = PanelBg;
		GUI.DrawTexture(rect, whiteTex);

		// 顶部鎏金高光带
		GUI.color = new Color(border.r, border.g, border.b, 0.16f);
		GUI.DrawTexture(new Rect(rect.x + b, rect.y + b, rect.width - b * 2f, Mathf.Min(42f * Scale, rect.height * 0.25f)), whiteTex);

		// 外框 + 内细线
		DrawOutline(rect, b, border);
		DrawOutline(new Rect(rect.x + innerPad, rect.y + innerPad, rect.width - innerPad * 2f, rect.height - innerPad * 2f), 1f, GoldInner);
		GUI.color = prev;
	}

	public static void DrawInsetBox(Rect rect, Color? customBg = null)
	{
		EnsureTextures();
		Color prev = GUI.color;
		GUI.color = customBg ?? PanelInnerBg;
		GUI.DrawTexture(rect, whiteTex);
		DrawOutline(rect, 1f, GoldInner);
		GUI.color = prev;
	}

	public static void DrawOutline(Rect rect, float thickness, Color color)
	{
		EnsureTextures();
		Color prev = GUI.color;
		GUI.color = color;
		GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), whiteTex);
		GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), whiteTex);
		GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), whiteTex);
		GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), whiteTex);
		GUI.color = prev;
	}

	public static bool DrawButton(Rect rect, string label, bool primary = false, Color? borderTint = null)
	{
		EnsureStyles();
		bool clicked = GUI.Button(rect, label, primary ? primaryButtonStyle : buttonStyle);
		DrawOutline(rect, 1.25f, borderTint ?? (primary ? GoldOuter : GoldInner));
		return clicked;
	}

	public static void DrawProgressBar(Rect rect, float ratio01, Color fillColor, string overlayText)
	{
		EnsureStyles();
		float fill = Mathf.Clamp01(ratio01);
		Color prev = GUI.color;
		GUI.color = PanelInnerBg;
		GUI.DrawTexture(rect, whiteTex);
		if (fill > 0.001f)
		{
			GUI.color = fillColor;
			GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * fill, rect.height - 4f), whiteTex);
		}
		DrawOutline(rect, 1.2f, GoldOuter);
		GUI.color = prev;
		if (!string.IsNullOrEmpty(overlayText))
		{
			GUI.Label(rect, overlayText, centeredLabelStyle);
		}
	}
}
