using UnityEngine;

/// <summary>
/// 角色与怪物脚底圆形阴影贴片控制器：将材质渲染队列置为 2001，每帧投影到绑定目标的水平地面（Y=0），目标丢失时自动移出回收。
/// </summary>
public class Shadow : MonoBehaviour
{
	private Transform pickparent;

	private Transform mytransform;

	private Vector3 shadowpos;

	private void Awake()
	{
		mytransform = base.transform;
		base.GetComponent<Renderer>().sharedMaterial.renderQueue = 2001;
	}

	/// <summary>绑定阴影跟随的目标节点，并在 shadowscale > 1 时按体型放大阴影。</summary>
	public void Pickparent(Transform pick, float shadowscale)
	{
		pickparent = pick;
		if (shadowscale > 1f)
		{
			mytransform.localScale = Vector3.one * shadowscale;
		}
	}

	/// <summary>解除父节点绑定，将阴影移至场景外暂存并失活。</summary>
	public void Finish()
	{
		mytransform.position = Vector3.one * 3f;
		base.gameObject.SetActive(false);
		pickparent = null;
	}

	private void Update()
	{
		if (pickparent != null)
		{
			shadowpos = pickparent.position;
			shadowpos[1] = 0f;
			mytransform.position = shadowpos;
		}
		else
		{
			Finish();
		}
	}
}
