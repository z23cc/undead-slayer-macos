using UnityEngine;

/// <summary>
/// 通用 UV 序列帧动画特效组件：支持循环或单次播完自动隐藏，并可在到达指定命中帧（<c>impact</c>）后自动开启触发碰撞体。
/// </summary>
public class Ef_ani_loop : MonoBehaviour
{
	public int uvAnimationTileX = 4;

	public int uvAnimationTileY = 4;

	public int framesPerSecond = 20;

	public int impact = 1;

	public bool loop;

	public bool sharedmtl;

	private int index;

	private int oldindex = -1;

	private float starttime;

	private int lastframe;

	private Vector2 size;

	private Vector2 offset;

	private float uIndex;

	private int vIndex;

	private Renderer myrenderer;

	private Material mymaterial;

	private Collider mycollider;

	private void Awake()
	{
		myrenderer = base.GetComponent<Renderer>();
		if ((bool)base.GetComponent<Collider>())
		{
			mycollider = base.GetComponent<Collider>();
			mycollider.enabled = false;
			mycollider.isTrigger = true;
		}
	}

	private void Start()
	{
		starttime = 0f;
		lastframe = uvAnimationTileX * uvAnimationTileY;
		size = new Vector2(1f / (float)uvAnimationTileX, 1f / (float)uvAnimationTileY);
		if (sharedmtl)
		{
			mymaterial = myrenderer.sharedMaterial;
		}
		else
		{
			mymaterial = myrenderer.material;
		}
	}

	/// <summary>逐帧推进 UV 序列帧并在命中帧开启触发碰撞体，非循环模式下播完后失活回收。</summary>
	private void Update()
	{
		if (!myrenderer.enabled)
		{
			return;
		}
		starttime += Time.deltaTime;
		index = (int)(starttime * (float)framesPerSecond);
		if (loop)
		{
			index %= lastframe;
		}
		uIndex = index % uvAnimationTileX;
		vIndex = index / uvAnimationTileX;
		if (index != oldindex)
		{
			if (index >= lastframe)
			{
				starttime = 0f;
				oldindex = -1;
				base.gameObject.SetActive(false);
				mycollider.enabled = false;
			}
			else if (index >= impact)
			{
				mycollider.enabled = true;
			}
			offset = Vector2.right * uIndex * size.x + Vector2.up * (1f - size.y - (float)vIndex * size.y);
			mymaterial.mainTextureOffset = offset;
			mymaterial.mainTextureScale = size;
			oldindex = index;
		}
	}
}
