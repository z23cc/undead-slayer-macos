using Unity.Profiling;
using UnityEngine;

/// <summary>
/// 现代 3D 实时动态武器刀光拖尾（零每帧 GC 分配，预分配网格缓冲 + 平滑插值）：
/// 1. 自动从武器网格包围盒测算刀身根部到刀尖的局部 Z 轴区间，挂载在主手/双持副手武器上；
/// 2. 仅当武器握持于手部（非收背/非锻造台展示）且刀身角速度/相对挥速超过挥砍阈值时发射拖尾，行走待机零杂斑；
/// 3. 按武器品阶与当前战斗状态实时变色：
///    - 常规神兵（wp_0..15）：月白寒银刃芒
///    - 传奇神兵（wp_16..25）：炽金赤焰余烬
///    - 切刃增益（SwiftBlade / 天雷切刃）：苍雷电弧
///    - 极限闪避反击 / 血怒无双高连击：炽金圣焰 / 猩红血气
/// 4. 严格响应 GraphicsRemaster.Enabled（F8 一键开关高清增强做原版/高清 A/B 对比）。
/// </summary>
[DisallowMultipleComponent]
public class WeaponRibbonTrail : MonoBehaviour
{
	private static readonly ProfilerMarker s_LateUpdateMarker = new ProfilerMarker("UndeadSlayer.WeaponRibbonTrail.LateUpdate");
	private struct Slice
	{
		public Vector3 basePos;
		public Vector3 tipPos;
		public float birthTime;
		public Color edgeColor;
		public Color coreColor;
	}

	private const int MaxSlices = 22;

	private const float MinSampleDistance = 0.008f;

	private const float MinSwingRelativeSpeed = 0.62f;

	private const float MinSwingAngularSpeedRad = 3.2f;

	private Transform ownerHand;

	private Transform heroRoot;

	private Renderer weaponRenderer;

	private int weaponMeshIndex;

	private Vector3 localBasePoint = new Vector3(0f, 0f, 0.02f);

	private Vector3 localTipPoint = new Vector3(0f, 0f, 0.14f);

	private GameObject ribbonHost;

	private Mesh ribbonMesh;

	private MeshRenderer ribbonRenderer;

	private readonly Slice[] slices = new Slice[MaxSlices];

	private int sliceCount;

	private Vector3 prevTipLocalToRoot;

	private Vector3 prevBladeDir;

	private bool hasPrevSample;

	private float emitKeepAliveUntil;

	private readonly Vector3[] verts = new Vector3[MaxSlices * 2];

	private readonly Color[] colors = new Color[MaxSlices * 2];

	private readonly Vector2[] uvs = new Vector2[MaxSlices * 2];

	private readonly int[] tris = new int[(MaxSlices - 1) * 6];

	private static Material sharedRibbonMaterial;

	private static Texture2D sharedRibbonTexture;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		sharedRibbonMaterial = null;
		sharedRibbonTexture = null;
	}

	private static float RibbonLifetimeSecActual
	{
		get { return RemasterGameConfig.Current.ribbonLifetimeSec; }
	}

	/// <summary>配置武器刀光归属手部挂点与模型编号，并从实际 Mesh 包围盒自动校准刀锋起止点。</summary>
	public void Configure(Transform handTransform, int meshIndex)
	{
		ownerHand = handTransform;
		heroRoot = (handTransform != null) ? handTransform.root : base.transform.root;
		weaponMeshIndex = meshIndex;
		weaponRenderer = base.GetComponent<Renderer>();
		CalibrateBladeEndpoints();
		EnsureRibbonHost();
		ClearTrail();
	}

	/// <summary>纯计算接口：根据武器编号与战斗状态计算刀光外缘色与刀锋核心高亮色（支持单元测试校验）。</summary>
	public static void EvaluateRibbonColors(int meshIndex, bool swiftSwapActive, bool perfectDodgeActive, bool crimsonRampageActive, out Color edgeColor, out Color coreColor)
	{
		RemasterGameConfig cfg = RemasterGameConfig.Current;
		if (swiftSwapActive)
		{
			edgeColor = cfg.swiftSwapRibbonEdge;
			coreColor = new Color(0.88f, 0.97f, 1.00f, 1.00f);
			return;
		}
		if (perfectDodgeActive)
		{
			edgeColor = cfg.perfectDodgeRibbonEdge;
			coreColor = new Color(1.00f, 0.98f, 0.82f, 1.00f);
			return;
		}
		if (crimsonRampageActive)
		{
			edgeColor = cfg.crimsonRampageRibbonEdge;
			coreColor = new Color(1.00f, 0.76f, 0.56f, 1.00f);
			return;
		}
		if (meshIndex >= 16)
		{
			edgeColor = cfg.legendaryRibbonEdge;
			coreColor = new Color(1.00f, 0.92f, 0.68f, 0.98f);
			return;
		}
		edgeColor = cfg.steelRibbonEdge;
		coreColor = new Color(0.95f, 0.98f, 1.00f, 0.95f);
	}

	private void CalibrateBladeEndpoints()
	{
		MeshFilter mf = base.GetComponent<MeshFilter>();
		if (mf != null && mf.sharedMesh != null)
		{
			Bounds b = mf.sharedMesh.bounds;
			float minZ = b.min.z;
			float maxZ = b.max.z;
			float span = maxZ - minZ;
			if (span > 0.02f)
			{
				// 双头武器（如琵琶龙珍剑 wp_17）取前段主刃 [0.0, maxZ]，常规武器取刀身中前段 [24%..99%]
				float startZ = (minZ < -0.075f) ? 0.0f : Mathf.Lerp(minZ, maxZ, 0.26f);
				float endZ = Mathf.Max(startZ + 0.03f, maxZ * 0.99f);
				float midY = Mathf.Clamp(b.center.y, -0.015f, 0.015f);
				localBasePoint = new Vector3(0f, midY, startZ);
				localTipPoint = new Vector3(0f, midY, endZ);
				return;
			}
		}
		localBasePoint = new Vector3(0f, 0f, 0.025f);
		localTipPoint = new Vector3(0f, 0f, 0.145f);
	}

	private static Material GetSharedMaterial()
	{
		if (sharedRibbonMaterial != null)
		{
			return sharedRibbonMaterial;
		}
		Shader sh = Shader.Find("Mobile/Particles/Additive");
		if (sh == null)
		{
			sh = Shader.Find("Sprites/Default");
		}
		sharedRibbonMaterial = new Material(sh);
		sharedRibbonMaterial.mainTexture = GetSharedTexture();
		sharedRibbonMaterial.renderQueue = 3050;
		return sharedRibbonMaterial;
	}

	private static Texture2D GetSharedTexture()
	{
		if (sharedRibbonTexture != null)
		{
			return sharedRibbonTexture;
		}
		const int w = 64;
		const int h = 64;
		Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
		tex.wrapMode = TextureWrapMode.Clamp;
		tex.filterMode = FilterMode.Bilinear;
		Color[] px = new Color[w * h];
		for (int y = 0; y < h; y++)
		{
			// v = 0 (blade base) -> soft fade; v = 1 (razor blade tip edge) -> hot bright edge
			float v = y / (float)(h - 1);
			float edgeMask = Mathf.Pow(v, 1.35f) * Mathf.Clamp01((1.0f - v) * 9.0f);
			for (int x = 0; x < w; x++)
			{
				// u = 0 (newest leading edge) -> bright; u = 1 (tail) -> smooth feathered fade
				float u = x / (float)(w - 1);
				float headFeather = Mathf.Clamp01(u * 12.0f);
				float tailFade = Mathf.Pow(1.0f - u, 1.45f);
				float a = Mathf.Clamp01(edgeMask * headFeather * tailFade * 1.25f);
				float coreBoost = Mathf.Lerp(0.75f, 1.0f, v);
				px[y * w + x] = new Color(coreBoost, coreBoost, coreBoost, a);
			}
		}
		tex.SetPixels(px);
		tex.Apply(false, true);
		sharedRibbonTexture = tex;
		return sharedRibbonTexture;
	}

	private void EnsureRibbonHost()
	{
		if (ribbonHost != null)
		{
			return;
		}
		ribbonHost = new GameObject("__WeaponRibbon_" + base.gameObject.name);
		ribbonMesh = new Mesh();
		ribbonMesh.name = "WeaponRibbonMesh";
		ribbonMesh.MarkDynamic();
		MeshFilter mf = ribbonHost.AddComponent<MeshFilter>();
		mf.sharedMesh = ribbonMesh;
		ribbonRenderer = ribbonHost.AddComponent<MeshRenderer>();
		ribbonRenderer.sharedMaterial = GetSharedMaterial();
		ribbonRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		ribbonRenderer.receiveShadows = false;
		ribbonRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
		ribbonRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
	}

	public void ClearTrail()
	{
		sliceCount = 0;
		hasPrevSample = false;
		emitKeepAliveUntil = 0f;
		if (ribbonMesh != null)
		{
			ribbonMesh.Clear();
		}
	}

	private void OnDisable()
	{
		ClearTrail();
		if (ribbonHost != null)
		{
			ribbonHost.SetActive(false);
		}
	}

	private void OnEnable()
	{
		if (ribbonHost != null)
		{
			ribbonHost.SetActive(true);
		}
		hasPrevSample = false;
	}

	private void OnDestroy()
	{
		if (ribbonMesh != null)
		{
			Object.Destroy(ribbonMesh);
			ribbonMesh = null;
		}
		if (ribbonHost != null)
		{
			Object.Destroy(ribbonHost);
			ribbonHost = null;
		}
	}

	private void LateUpdate()
	{
		if (ribbonHost == null)
		{
			return;
		}
		using (s_LateUpdateMarker.Auto())
		{
		bool activeInHand = GraphicsRemaster.Enabled
			&& ownerHand != null
			&& base.transform.parent == ownerHand
			&& (weaponRenderer == null || weaponRenderer.enabled);

		if (!activeInHand)
		{
			if (sliceCount > 0)
			{
				ClearTrail();
			}
			return;
		}

		float dt = Time.deltaTime;
		if (dt <= 0.0001f)
		{
			return;
		}

		float now = Time.time;
		Vector3 baseWorld = base.transform.TransformPoint(localBasePoint);
		Vector3 tipWorld = base.transform.TransformPoint(localTipPoint);
		Vector3 bladeDir = (tipWorld - baseWorld).normalized;
		Vector3 tipLocalToRoot = (heroRoot != null) ? heroRoot.InverseTransformPoint(tipWorld) : tipWorld;

		bool isSwinging = false;
		if (hasPrevSample)
		{
			float relSpeed = (tipLocalToRoot - prevTipLocalToRoot).magnitude / dt;
			float angSpeed = Vector3.Angle(prevBladeDir, bladeDir) * Mathf.Deg2Rad / dt;
			if (relSpeed >= MinSwingRelativeSpeed || angSpeed >= MinSwingAngularSpeedRad)
			{
				isSwinging = true;
				emitKeepAliveUntil = now + 0.065f;
			}
		}
		prevTipLocalToRoot = tipLocalToRoot;
		prevBladeDir = bladeDir;
		hasPrevSample = true;

		bool shouldEmit = isSwinging || now <= emitKeepAliveUntil;
		if (shouldEmit)
		{
			bool needAppend = (sliceCount == 0) || ((slices[0].tipPos - tipWorld).sqrMagnitude >= MinSampleDistance * MinSampleDistance);
			if (needAppend)
			{
				bool swapActive = CombatEnhancements.IsSwiftSwapBuffActive;
				bool dodgeActive = CombatEnhancements.IsPerfectDodgeBuffActive;
				bool crimsonActive = CombatEnhancements.ComboCount >= 25 && RogueliteBoons.HasDuo(RogueliteBoons.DuoId.CrimsonRampage);
				EvaluateRibbonColors(weaponMeshIndex, swapActive, dodgeActive, crimsonActive, out Color edgeCol, out Color coreCol);

				int shiftEnd = Mathf.Min(sliceCount, MaxSlices - 1);
				for (int i = shiftEnd; i > 0; i--)
				{
					slices[i] = slices[i - 1];
				}
				slices[0] = new Slice
				{
					basePos = baseWorld,
					tipPos = tipWorld,
					birthTime = now,
					edgeColor = edgeCol,
					coreColor = coreCol
				};
				if (sliceCount < MaxSlices)
				{
					sliceCount++;
				}
			}
		}

		// Expire aged trail slices cleanly from tail
		float lifeSec = RibbonLifetimeSecActual;
		while (sliceCount > 0 && (now - slices[sliceCount - 1].birthTime) > lifeSec)
		{
			sliceCount--;
		}

		RebuildMesh(now, lifeSec);
		}
	}

	private void RebuildMesh(float now, float lifeSec)
	{
		if (sliceCount < 2)
		{
			if (ribbonMesh.vertexCount > 0)
			{
				ribbonMesh.Clear();
			}
			return;
		}

		int vertCount = sliceCount * 2;
		float denom = Mathf.Max(1f, sliceCount - 1);
		for (int i = 0; i < sliceCount; i++)
		{
			Slice s = slices[i];
			float age01 = Mathf.Clamp01((now - s.birthTime) / Mathf.Max(0.05f, lifeSec));
			float fade = (1.0f - age01) * (1.0f - age01);
			float u = i / denom;

			int vIdx = i * 2;
			verts[vIdx] = s.basePos;
			verts[vIdx + 1] = s.tipPos;

			uvs[vIdx] = new Vector2(u, 0f);
			uvs[vIdx + 1] = new Vector2(u, 1f);

			Color cBase = s.edgeColor;
			cBase.a *= fade * 0.45f;
			Color cTip = Color.Lerp(s.coreColor, s.edgeColor, u * 0.65f);
			cTip.a *= fade;

			colors[vIdx] = cBase;
			colors[vIdx + 1] = cTip;
		}

		int quadCount = sliceCount - 1;
		int triIdx = 0;
		for (int i = 0; i < quadCount; i++)
		{
			int v = i * 2;
			tris[triIdx++] = v;
			tris[triIdx++] = v + 1;
			tris[triIdx++] = v + 2;

			tris[triIdx++] = v + 1;
			tris[triIdx++] = v + 3;
			tris[triIdx++] = v + 2;
		}

		ribbonMesh.Clear();
		ribbonMesh.SetVertices(verts, 0, vertCount);
		ribbonMesh.SetColors(colors, 0, vertCount);
		ribbonMesh.SetUVs(0, uvs, 0, vertCount);
		ribbonMesh.SetTriangles(tris, 0, quadCount * 6, 0, true);
	}
}
