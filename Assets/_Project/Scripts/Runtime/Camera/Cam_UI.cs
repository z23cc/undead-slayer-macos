using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 通用 UI 正交摄像机控制器：
/// - 3:2 经典模式下固定投影为 [-1.5, 1.5] x [-1, 1]；
/// - 战斗场景开启「宽屏贴边 HUD」后，自动将投影水平扩展至当前 3D 宽屏比例（保持 1:1 不拉伸且 3D 射线点击完全精准），
///   并将左右两侧 3D HUD 元件按原始坐标缓存对称贴边吸附，支持在暂停设置中实时开关无偏移。
/// </summary>
public class Cam_UI : MonoBehaviour
{
	private struct AnchoredEntry
	{
		public Transform target;
		public float baseWorldX;
		public int side; // -1 = 左贴边，+1 = 右贴边
	}

	private Camera myCam;

	private readonly List<AnchoredEntry> anchoredItems = new List<AnchoredEntry>(24);

	private readonly HashSet<Transform> trackedTransforms = new HashSet<Transform>();

	private float appliedEdgeShift = -999f;

	private float appliedHalfWidth = -999f;

	private bool anchorsScanned;

	private void OnEnable()
	{
		if (myCam == null)
		{
			myCam = base.GetComponent<Camera>();
		}
		SyncProjection();
	}

	private void Start()
	{
		SyncProjection();
		Invoke("RefreshHudAnchors", 0.08f);
	}

	private void LateUpdate()
	{
		float desiredHalfW = ScreenAdapter.IsBattleHudWideActive ? ScreenAdapter.Active3DAspect : 1.5f;
		float desiredShift = ScreenAdapter.BattleHudEdgeShift;
		if (Mathf.Abs(desiredHalfW - appliedHalfWidth) > 0.001f || Mathf.Abs(desiredShift - appliedEdgeShift) > 0.001f)
		{
			SyncProjection();
			if (!anchorsScanned)
			{
				RefreshHudAnchors();
			}
			ApplyAnchorShifts(desiredShift);
		}
	}

	public void SyncProjection()
	{
		if (myCam == null)
		{
			myCam = base.GetComponent<Camera>();
		}
		if (myCam == null)
		{
			return;
		}
		float halfW = ScreenAdapter.IsBattleHudWideActive ? ScreenAdapter.Active3DAspect : 1.5f;
		appliedHalfWidth = halfW;
		myCam.projectionMatrix = Matrix4x4.Ortho(-halfW, halfW, -1f, 1f, 0.3f, 5f);
		ScreenAdapter.ApplyUiCamera(myCam);
		if (anchorsScanned)
		{
			ApplyAnchorShifts(ScreenAdapter.BattleHudEdgeShift);
		}
	}

	/// <summary>
	/// 扫描战斗场景中由场景静态摆放及 MakeUI 动态生成的左右边缘 3D HUD 节点并记录初始世界 X 基准值。
	/// </summary>
	private void RefreshHudAnchors()
	{
		anchorsScanned = true;
		GameObject packObj = GameObject.FindWithTag("p_plan");
		if (packObj != null)
		{
			Transform packTr = packObj.transform;
			for (int i = 0; i < packTr.childCount; i++)
			{
				Transform child = packTr.GetChild(i);
				if (child == null)
				{
					continue;
				}
				// fillbox_skill (槽位 5) 与 txt_result/gauge_power/icon_clock 由自身脚本或居中控制
				if (child.name == "fillbox_skill" || child.name == "txt_result" || child.name == "gauge_power" || child.name == "icon_clock")
				{
					continue;
				}
				RegisterAnchorIfEdge(child);
			}
		}

		TryRegisterByName("num_level", -1);
		TryRegisterByName("ef_hpshort", -1);
		TryRegisterByName("icon_dead", -1);
		GameObject prtGen = GameObject.Find("prt_general");
		if (prtGen != null)
		{
			RegisterAnchor(prtGen.transform, -1);
			// prt_general 的第 0 个子节点 general skill 位于右侧技能位，单独按右贴边校正，抵消父节点左移
			if (prtGen.transform.childCount > 0)
			{
				RegisterAnchor(prtGen.transform.GetChild(0), 1);
			}
		}

		ApplyAnchorShifts(ScreenAdapter.BattleHudEdgeShift);
	}

	private void TryRegisterByName(string objName, int side)
	{
		GameObject go = GameObject.Find(objName);
		if (go != null)
		{
			RegisterAnchor(go.transform, side);
		}
	}

	private void RegisterAnchorIfEdge(Transform tr)
	{
		float x = tr.position.x;
		if (x <= -0.45f)
		{
			RegisterAnchor(tr, -1);
		}
		else if (x >= 0.45f)
		{
			RegisterAnchor(tr, 1);
		}
	}

	private void RegisterAnchor(Transform tr, int side)
	{
		if (tr == null)
		{
			return;
		}
		if (!trackedTransforms.Add(tr))
		{
			return;
		}
		float currentShift = (appliedEdgeShift > -100f) ? appliedEdgeShift : 0f;
		AnchoredEntry entry = new AnchoredEntry
		{
			target = tr,
			baseWorldX = tr.position.x - side * currentShift,
			side = side
		};
		anchoredItems.Add(entry);
	}

	private void ApplyAnchorShifts(float edgeShift)
	{
		appliedEdgeShift = edgeShift;
		for (int i = 0; i < anchoredItems.Count; i++)
		{
			AnchoredEntry entry = anchoredItems[i];
			if (entry.target == null)
			{
				continue;
			}
			Vector3 pos = entry.target.position;
			pos.x = entry.baseWorldX + entry.side * edgeShift;
			entry.target.position = pos;
		}
	}
}
