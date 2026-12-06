using UnityEngine;

/// <summary>
/// 挂载于 "dummy" 节点下的特效缩放组件，激活时对齐父节点并从零开始放大，同时启用首个子特效节点。
/// </summary>
public class PickParent : MonoBehaviour
{
	private Transform mytransform;

	private Renderer myrenderer;

	private Transform split;

	private Transform parentdummy;

	/// <summary>
	/// 缓存自身、渲染器、子节点并将父级绑定至场景中的 "dummy" 对象。
	/// </summary>
	private void Awake()
	{
		split = base.transform.GetChild(0);
		mytransform = base.transform;
		myrenderer = base.GetComponent<Renderer>();
		parentdummy = GameObject.FindWithTag("dummy").transform;
		base.transform.parent = parentdummy;
	}

	/// <summary>
	/// 激活时贴齐父节点位置与水平朝向，归零缩放并先隐藏子特效。
	/// </summary>
	private void OnEnable()
	{
		mytransform.position = parentdummy.position + Vector3.up * 0.1f;
		mytransform.rotation = Quaternion.Euler(0f, parentdummy.eulerAngles.y, 0f);
		mytransform.localScale = Vector3.zero;
		split.gameObject.SetActive(false);
	}

	/// <summary>
	/// 渲染器开启后匀速放大至原始尺寸（1），并同步激活子特效节点。
	/// </summary>
	private void Update()
	{
		if (myrenderer.enabled && mytransform.localScale.x < 1f)
		{
			mytransform.localScale += Vector3.one * Time.deltaTime * 2f;
			split.gameObject.SetActive(true);
		}
	}
}
