using UnityEngine;

/// <summary>
/// 怪物受击飙血的 4×4 UV 序列帧特效（22 FPS）：被对象池放置到战场高度（y &lt; 1）后播完 16 帧并归位待命点失活。
/// </summary>
public class Ef_blood : MonoBehaviour
{
	private int index;

	private int oldindex = -1;

	private float starttime;

	private Renderer myrenderer;

	private Transform mytransform;

	private Vector2 size;

	private Vector2 offset;

	private float uIndex;

	private int vIndex;

	private void Awake()
	{
		mytransform = base.transform;
		myrenderer = base.GetComponent<Renderer>();
		size = Vector2.one * 0.25f;
		base.gameObject.SetActive(false);
	}

	/// <summary>位于战场高度时按 22 FPS 推进 4×4 飙血序列帧，播满 16 帧后移回 (3,3,3) 待命位置并失活。</summary>
	private void Update()
	{
		if (!(mytransform.position.y < 1f))
		{
			return;
		}
		starttime += Time.deltaTime;
		index = (int)(starttime * 22f);
		uIndex = index % 4;
		vIndex = index / 4;
		offset = new Vector2(uIndex * size.x, 1f - size.y - (float)vIndex * size.y);
		if (index != oldindex)
		{
			if (index >= 16)
			{
				mytransform.position = Vector3.one * 3f;
				starttime = 0f;
				index = 0;
				base.gameObject.SetActive(false);
			}
			myrenderer.material.mainTextureOffset = offset;
			myrenderer.material.mainTextureScale = size;
			oldindex = index;
		}
	}
}
