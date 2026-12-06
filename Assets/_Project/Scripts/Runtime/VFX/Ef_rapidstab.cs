using UnityEngine;

/// <summary>
/// 连续突刺技能的 UV 序列帧特效控制器：延迟显现后缓慢前移，并按固定帧间隔间歇开启伤害碰撞体直至完成指定循环次数。
/// </summary>
public class Ef_rapidstab : MonoBehaviour
{
	private int index;

	private int oldindex = -1;

	private float starttime;

	private Transform mytransform;

	private Renderer myrenderer;

	private Collider mycollider;

	private Vector2 size;

	private Vector2 offset;

	public float showtime = 0.15f;

	public int uvAnimationTileX = 4;

	public int uvAnimationTileY = 4;

	public int framesPerSecond = 18;

	public int damagerate = 2;

	public int loopcount;

	private int count;

	private int lastframe;

	private bool show;

	private void Awake()
	{
		mytransform = base.transform;
		myrenderer = base.GetComponent<Renderer>();
		mycollider = base.GetComponent<Collider>();
		mycollider.enabled = false;
	}

	private void Start()
	{
		myrenderer.enabled = false;
		size = new Vector2(1f / (float)uvAnimationTileX, 1f / (float)uvAnimationTileY);
		lastframe = uvAnimationTileX * uvAnimationTileY;
	}

	/// <summary>处理起手等待、匀速前推、序列帧更新以及按 <c>damagerate</c> 间隔开关伤害触发器。</summary>
	private void Update()
	{
		if (!show)
		{
			if (starttime < showtime)
			{
				starttime += Time.deltaTime;
				return;
			}
			myrenderer.enabled = true;
			starttime = 0f;
			show = true;
			return;
		}
		mytransform.position += mytransform.forward * Time.deltaTime * 0.1f;
		starttime += Time.deltaTime;
		index = (int)(starttime * (float)framesPerSecond);
		float tileCol = index % uvAnimationTileX;
		int tileRow = index / uvAnimationTileX;
		if (index == oldindex)
		{
			return;
		}
		// 按指定帧间隔周期性开启碰撞盒以产生多段突刺伤害
		if (index % damagerate == 1)
		{
			mycollider.enabled = true;
		}
		else
		{
			mycollider.enabled = false;
		}
		if (index >= lastframe)
		{
			if (count >= loopcount)
			{
				myrenderer.enabled = false;
				mycollider.enabled = false;
				base.gameObject.SetActive(false);
				mytransform.position = Vector3.one * 10f;
				oldindex = -1;
				starttime = 0f;
				count = 0;
				show = false;
			}
			else
			{
				count++;
			}
			index = 0;
			oldindex = -1;
			starttime = 0f;
		}
		offset = new Vector2(tileCol * size.x, 1f - size.y - (float)tileRow * size.y);
		myrenderer.sharedMaterial.SetTextureOffset("_MainTex", offset);
		myrenderer.sharedMaterial.SetTextureScale("_MainTex", size);
		oldindex = index;
	}
}
