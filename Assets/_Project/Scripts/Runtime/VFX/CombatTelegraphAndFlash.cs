using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 现代动作战斗视觉反馈系统：
/// 1. 程序化地面攻击预警（Boss 圆形范围蓄力红圈 / 直线冲锋红带、小怪轻量化攻击预警圈），使用常驻 Sprites/Default 着色器零粉屏；
/// 2. 零材质分配的受击纯白闪光（通过 MaterialPropertyBlock 驱动 UndeadRemasterLighting._HitFlash）。
/// </summary>
public static class CombatTelegraphAndFlash
{
	private static readonly int HitFlashPropId = Shader.PropertyToID("_HitFlash");

	private static readonly int ColorPropId = Shader.PropertyToID("_Color");

	private struct FlashEntry
	{
		public Renderer renderer;
		public float remaining;
		public float duration;
	}

	private class TelegraphVisual
	{
		public GameObject root;
		public Transform outerTr;
		public Transform innerTr;
		public MeshRenderer outerMr;
		public MeshRenderer innerMr;
		public MeshFilter outerMf;
		public MeshFilter innerMf;
		public bool isLane;
		public float lastUpdatedAt;
	}

	private struct PulseRingEntry
	{
		public GameObject obj;
		public MeshRenderer mr;
		public float elapsed;
		public float duration;
		public float maxRadius;
		public Color baseColor;
	}

	private static TelegraphFlashRunner runner;

	private static Mesh discMesh;

	private static Mesh ringMesh;

	private static Mesh quadMesh;

	private static Material sharedTelegraphMat;

	private static readonly Dictionary<Transform, TelegraphVisual> activeTelegraphs = new Dictionary<Transform, TelegraphVisual>(16);

	private static readonly List<FlashEntry> activeFlashes = new List<FlashEntry>(32);

	private static readonly List<PulseRingEntry> activePulses = new List<PulseRingEntry>(12);

	private static readonly List<Transform> cleanupKeys = new List<Transform>(16);

	private static MaterialPropertyBlock sharedPropBlock;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		EnsureRunner();
	}

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__CombatTelegraphAndFlash");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<TelegraphFlashRunner>();
	}

	private static void EnsureAssets()
	{
		if (sharedPropBlock == null)
		{
			sharedPropBlock = new MaterialPropertyBlock();
		}
		if (sharedTelegraphMat == null)
		{
			Shader sh = Shader.Find("Sprites/Default");
			if (sh == null)
			{
				sh = Shader.Find("Unlit/Transparent");
			}
			sharedTelegraphMat = new Material(sh);
			sharedTelegraphMat.renderQueue = 3020;
		}
		if (discMesh == null)
		{
			discMesh = BuildDiscMesh(32);
		}
		if (ringMesh == null)
		{
			ringMesh = BuildRingMesh(32, 0.88f, 1.0f);
		}
		if (quadMesh == null)
		{
			quadMesh = BuildForwardQuadMesh();
		}
	}

	/// <summary>
	/// 触发敌人或 Boss 的短促受击纯白闪光（55ms），使用 MaterialPropertyBlock 避免材质实例化泄漏。
	/// </summary>
	public static void TriggerHitFlash(Renderer targetRenderer, float duration = 0.055f)
	{
		if (targetRenderer == null)
		{
			return;
		}
		EnsureRunner();
		EnsureAssets();
		float dur = Mathf.Clamp(duration, 0.025f, 0.14f);
		for (int i = 0; i < activeFlashes.Count; i++)
		{
			if (activeFlashes[i].renderer == targetRenderer)
			{
				FlashEntry entry = activeFlashes[i];
				entry.remaining = dur;
				entry.duration = dur;
				activeFlashes[i] = entry;
				ApplyFlashValue(targetRenderer, 1f);
				return;
			}
		}
		activeFlashes.Add(new FlashEntry
		{
			renderer = targetRenderer,
			remaining = dur,
			duration = dur
		});
		ApplyFlashValue(targetRenderer, 1f);
	}

	/// <summary>
	/// 在地面绘制随攻击前摇蓄满的圆形红光预警圈（适用于近战范围斩击与小怪攻击前摇）。
	/// </summary>
	public static void UpdateCircleTelegraph(Transform owner, Vector3 worldCenter, float radius, float fillProgress, bool isBoss)
	{
		if (owner == null)
		{
			return;
		}
		EnsureRunner();
		EnsureAssets();
		TelegraphVisual vis = GetOrCreateVisual(owner, false);
		vis.lastUpdatedAt = Time.unscaledTime;
		vis.root.SetActive(true);

		float r = Mathf.Clamp(radius, 0.14f, 1.65f);
		float fill = Mathf.Clamp01(fillProgress);
		vis.root.transform.position = new Vector3(worldCenter.x, 0.024f, worldCenter.z);
		vis.root.transform.rotation = Quaternion.identity;

		vis.outerTr.localPosition = Vector3.zero;
		vis.outerTr.localScale = new Vector3(r, 1f, r);
		vis.innerTr.localPosition = new Vector3(0f, 0.002f, 0f);
		float innerR = Mathf.Max(r * 0.15f, r * fill);
		vis.innerTr.localScale = new Vector3(innerR, 1f, innerR);

		Color outerCol = isBoss
			? new Color(1.0f, 0.16f, 0.14f, 0.78f)
			: new Color(1.0f, 0.28f, 0.18f, 0.44f);
		Color innerCol = isBoss
			? new Color(1.0f, 0.22f, 0.12f, 0.16f + 0.32f * fill)
			: new Color(1.0f, 0.28f, 0.16f, 0.10f + 0.20f * fill);

		SetRendererColor(vis.outerMr, outerCol);
		SetRendererColor(vis.innerMr, innerCol);
	}

	/// <summary>
	/// 在地面绘制向前延伸的红色冲锋预警带（适用于 Boss 冲刺突进招式）。
	/// </summary>
	public static void UpdateLaneTelegraph(Transform owner, Vector3 origin, Vector3 forwardDir, float width, float length, float fillProgress)
	{
		if (owner == null)
		{
			return;
		}
		EnsureRunner();
		EnsureAssets();
		TelegraphVisual vis = GetOrCreateVisual(owner, true);
		vis.lastUpdatedAt = Time.unscaledTime;
		vis.root.SetActive(true);

		Vector3 dir = forwardDir;
		dir.y = 0f;
		if (dir.sqrMagnitude < 0.0001f)
		{
			dir = Vector3.forward;
		}
		dir.Normalize();

		float w = Mathf.Clamp(width, 0.22f, 1.1f);
		float len = Mathf.Clamp(length, 0.45f, 2.4f);
		float fill = Mathf.Clamp01(fillProgress);

		vis.root.transform.position = new Vector3(origin.x, 0.025f, origin.z);
		vis.root.transform.rotation = Quaternion.LookRotation(dir);

		vis.outerTr.localPosition = Vector3.zero;
		vis.outerTr.localScale = new Vector3(w, 1f, len);
		vis.innerTr.localPosition = new Vector3(0f, 0.002f, 0f);
		vis.innerTr.localScale = new Vector3(w * 0.88f, 1f, Mathf.Max(0.08f, len * fill));

		SetRendererColor(vis.outerMr, new Color(1.0f, 0.18f, 0.14f, 0.24f));
		SetRendererColor(vis.innerMr, new Color(1.0f, 0.28f, 0.12f, 0.28f + 0.34f * fill));
	}

	public static void HideTelegraph(Transform owner)
	{
		if (owner == null)
		{
			return;
		}
		TelegraphVisual vis;
		if (activeTelegraphs.TryGetValue(owner, out vis))
		{
			if (vis.root != null)
			{
				vis.root.SetActive(false);
			}
		}
	}

	/// <summary>
	/// 在地面生成一道向外扩散淡出的战魂冲击波光环（供双重神力「天雷切刃」「残影崩山」「聚魂秘法·极」等爆发反馈）。
	/// </summary>
	public static void SpawnPulseRing(Vector3 worldCenter, float maxRadius, Color color, float duration = 0.36f)
	{
		EnsureRunner();
		EnsureAssets();
		GameObject go = new GameObject("__DuoPulseRing");
		go.transform.position = new Vector3(worldCenter.x, 0.032f, worldCenter.z);
		float r = Mathf.Clamp(maxRadius, 0.35f, 5.5f);
		go.transform.localScale = new Vector3(r * 0.25f, 1f, r * 0.25f);
		MeshFilter mf = go.AddComponent<MeshFilter>();
		mf.sharedMesh = ringMesh;
		MeshRenderer mr = go.AddComponent<MeshRenderer>();
		mr.sharedMaterial = sharedTelegraphMat;
		mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		mr.receiveShadows = false;
		SetRendererColor(mr, color);
		activePulses.Add(new PulseRingEntry
		{
			obj = go,
			mr = mr,
			elapsed = 0f,
			duration = Mathf.Clamp(duration, 0.14f, 0.9f),
			maxRadius = r,
			baseColor = color
		});
	}

	public static void ClearAll()
	{
		for (int i = 0; i < activePulses.Count; i++)
		{
			if (activePulses[i].obj != null)
			{
				Object.Destroy(activePulses[i].obj);
			}
		}
		activePulses.Clear();
		for (int i = 0; i < activeFlashes.Count; i++)
		{
			if (activeFlashes[i].renderer != null)
			{
				ApplyFlashValue(activeFlashes[i].renderer, 0f);
			}
		}
		activeFlashes.Clear();
		foreach (KeyValuePair<Transform, TelegraphVisual> kv in activeTelegraphs)
		{
			if (kv.Value != null && kv.Value.root != null)
			{
				Object.Destroy(kv.Value.root);
			}
		}
		activeTelegraphs.Clear();
	}

	private static TelegraphVisual GetOrCreateVisual(Transform owner, bool lane)
	{
		TelegraphVisual vis;
		if (activeTelegraphs.TryGetValue(owner, out vis) && vis != null && vis.root != null)
		{
			if (vis.isLane != lane)
			{
				vis.isLane = lane;
				vis.outerMf.sharedMesh = lane ? quadMesh : ringMesh;
				vis.innerMf.sharedMesh = lane ? quadMesh : discMesh;
			}
			return vis;
		}

		GameObject root = new GameObject("__Telegraph");
		GameObject outerObj = new GameObject("Outer");
		outerObj.transform.SetParent(root.transform, false);
		MeshFilter outerMf = outerObj.AddComponent<MeshFilter>();
		outerMf.sharedMesh = lane ? quadMesh : ringMesh;
		MeshRenderer outerMr = outerObj.AddComponent<MeshRenderer>();
		outerMr.sharedMaterial = sharedTelegraphMat;
		outerMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		outerMr.receiveShadows = false;

		GameObject innerObj = new GameObject("Inner");
		innerObj.transform.SetParent(root.transform, false);
		MeshFilter innerMf = innerObj.AddComponent<MeshFilter>();
		innerMf.sharedMesh = lane ? quadMesh : discMesh;
		MeshRenderer innerMr = innerObj.AddComponent<MeshRenderer>();
		innerMr.sharedMaterial = sharedTelegraphMat;
		innerMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		innerMr.receiveShadows = false;

		vis = new TelegraphVisual
		{
			root = root,
			outerTr = outerObj.transform,
			innerTr = innerObj.transform,
			outerMr = outerMr,
			innerMr = innerMr,
			outerMf = outerMf,
			innerMf = innerMf,
			isLane = lane,
			lastUpdatedAt = Time.unscaledTime
		};
		activeTelegraphs[owner] = vis;
		return vis;
	}

	private static void ApplyFlashValue(Renderer r, float val)
	{
		if (r == null)
		{
			return;
		}
		r.GetPropertyBlock(sharedPropBlock);
		sharedPropBlock.SetFloat(HitFlashPropId, val);
		r.SetPropertyBlock(sharedPropBlock);
	}

	private static void SetRendererColor(MeshRenderer mr, Color c)
	{
		if (mr == null)
		{
			return;
		}
		mr.GetPropertyBlock(sharedPropBlock);
		sharedPropBlock.SetColor(ColorPropId, c);
		mr.SetPropertyBlock(sharedPropBlock);
	}

	private static Mesh BuildDiscMesh(int segments)
	{
		Mesh m = new Mesh();
		m.name = "TelegraphDisc";
		Vector3[] verts = new Vector3[segments + 1];
		int[] tris = new int[segments * 3];
		verts[0] = Vector3.zero;
		for (int i = 0; i < segments; i++)
		{
			float ang = (float)i / (float)segments * Mathf.PI * 2f;
			verts[i + 1] = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
			tris[i * 3] = 0;
			tris[i * 3 + 1] = ((i + 1) % segments) + 1;
			tris[i * 3 + 2] = i + 1;
		}
		m.vertices = verts;
		m.triangles = tris;
		m.RecalculateNormals();
		return m;
	}

	private static Mesh BuildRingMesh(int segments, float innerR, float outerR)
	{
		Mesh m = new Mesh();
		m.name = "TelegraphRing";
		Vector3[] verts = new Vector3[segments * 2];
		int[] tris = new int[segments * 6];
		for (int i = 0; i < segments; i++)
		{
			float ang = (float)i / (float)segments * Mathf.PI * 2f;
			float c = Mathf.Cos(ang);
			float s = Mathf.Sin(ang);
			verts[i * 2] = new Vector3(c * innerR, 0f, s * innerR);
			verts[i * 2 + 1] = new Vector3(c * outerR, 0f, s * outerR);
			int next = (i + 1) % segments;
			int t = i * 6;
			tris[t] = i * 2;
			tris[t + 1] = next * 2 + 1;
			tris[t + 2] = i * 2 + 1;
			tris[t + 3] = i * 2;
			tris[t + 4] = next * 2;
			tris[t + 5] = next * 2 + 1;
		}
		m.vertices = verts;
		m.triangles = tris;
		m.RecalculateNormals();
		return m;
	}

	private static Mesh BuildForwardQuadMesh()
	{
		Mesh m = new Mesh();
		m.name = "TelegraphLane";
		m.vertices = new Vector3[4]
		{
			new Vector3(-0.5f, 0f, 0f),
			new Vector3(0.5f, 0f, 0f),
			new Vector3(-0.5f, 0f, 1f),
			new Vector3(0.5f, 0f, 1f)
		};
		m.triangles = new int[6] { 0, 2, 1, 1, 2, 3 };
		m.RecalculateNormals();
		return m;
	}

	private class TelegraphFlashRunner : MonoBehaviour
	{
		private void Awake()
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
			ClearAll();
			if (discMesh != null) Destroy(discMesh);
			if (ringMesh != null) Destroy(ringMesh);
			if (quadMesh != null) Destroy(quadMesh);
			if (sharedTelegraphMat != null) Destroy(sharedTelegraphMat);
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			ClearAll();
		}

		private void Update()
		{
			float dt = Time.unscaledDeltaTime;
			for (int i = activeFlashes.Count - 1; i >= 0; i--)
			{
				FlashEntry e = activeFlashes[i];
				if (e.renderer == null)
				{
					activeFlashes.RemoveAt(i);
					continue;
				}
				e.remaining -= dt;
				if (e.remaining <= 0f)
				{
					ApplyFlashValue(e.renderer, 0f);
					activeFlashes.RemoveAt(i);
				}
				else
				{
					ApplyFlashValue(e.renderer, Mathf.Clamp01(e.remaining / e.duration));
					activeFlashes[i] = e;
				}
			}

			for (int i = activePulses.Count - 1; i >= 0; i--)
			{
				PulseRingEntry p = activePulses[i];
				if (p.obj == null)
				{
					activePulses.RemoveAt(i);
					continue;
				}
				p.elapsed += dt;
				float t = Mathf.Clamp01(p.elapsed / p.duration);
				if (t >= 1f)
				{
					Destroy(p.obj);
					activePulses.RemoveAt(i);
				}
				else
				{
					float eased = 1f - (1f - t) * (1f - t);
					float curR = Mathf.Lerp(p.maxRadius * 0.22f, p.maxRadius, eased);
					p.obj.transform.localScale = new Vector3(curR, 1f, curR);
					Color c = p.baseColor;
					c.a *= (1f - t);
					SetRendererColor(p.mr, c);
					activePulses[i] = p;
				}
			}

			// 清理已销毁或超时未刷新的预警对象
			if (activeTelegraphs.Count > 0)
			{
				float now = Time.unscaledTime;
				cleanupKeys.Clear();
				foreach (KeyValuePair<Transform, TelegraphVisual> kv in activeTelegraphs)
				{
					if (kv.Key == null)
					{
						cleanupKeys.Add(kv.Key);
					}
					else if (kv.Value != null && kv.Value.root != null && kv.Value.root.activeSelf && now - kv.Value.lastUpdatedAt > 0.18f)
					{
						kv.Value.root.SetActive(false);
					}
				}
				for (int i = 0; i < cleanupKeys.Count; i++)
				{
					TelegraphVisual stale = activeTelegraphs[cleanupKeys[i]];
					if (stale != null && stale.root != null)
					{
						Destroy(stale.root);
					}
					activeTelegraphs.Remove(cleanupKeys[i]);
				}
			}
		}
	}
}
