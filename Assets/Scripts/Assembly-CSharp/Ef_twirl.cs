using UnityEngine;

/// <summary>
/// 通用旋转/光效 UV 序列帧组件：支持在运行时通过 <see cref="TwirlOn"/> 动态指定贴图行列数、帧率与循环模式。
/// </summary>
public class Ef_twirl : MonoBehaviour
{
	private int uvAnimationTileX = 4;

	private int uvAnimationTileY = 4;

	private int framesPerSecond = 180;

	private int index;

	private int oldindex;

	private float starttime;

	private int lastframe;

	private bool isloop;

	private Renderer myrenderer;

	private Vector2 size;

	private Vector2 offset;

	private float uIndex;

	private int vIndex;

	private void Awake()
	{
		myrenderer = base.GetComponent<Renderer>();
	}

	private void Start()
	{
		starttime = 0f;
		lastframe = uvAnimationTileX * uvAnimationTileY;
		myrenderer.enabled = false;
	}

	/// <summary>按给定网格行列、播放帧率和循环开关启动 UV 序列帧渲染。</summary>
	public void TwirlOn(int x, int y, int fps, bool loop)
	{
		uvAnimationTileX = x;
		uvAnimationTileY = y;
		framesPerSecond = fps;
		myrenderer.enabled = true;
		starttime = 0f;
		lastframe = uvAnimationTileX * uvAnimationTileY;
		isloop = loop;
		size = new Vector2(1f / (float)uvAnimationTileX, 1f / (float)uvAnimationTileY);
	}

	/// <summary>立即关闭序列帧渲染器。</summary>
	public void TwirlOff()
	{
		myrenderer.enabled = false;
	}

	/// <summary>推进序列帧索引并更新共享材质的 UV 偏移与缩放。</summary>
	private void Update()
	{
		if (!myrenderer.enabled)
		{
			return;
		}
		starttime += Time.deltaTime;
		index = (int)(starttime * (float)framesPerSecond);
		if (isloop)
		{
			index %= lastframe;
		}
		uIndex = index % uvAnimationTileX;
		vIndex = index / uvAnimationTileX;
		if (index != oldindex)
		{
			if (index >= lastframe)
			{
				myrenderer.enabled = false;
				oldindex = -1;
			}
			offset = new Vector2(uIndex * size.x, 1f - size.y - (float)vIndex * size.y);
			myrenderer.sharedMaterial.SetTextureOffset("_MainTex", offset);
			myrenderer.sharedMaterial.SetTextureScale("_MainTex", size);
			oldindex = index;
		}
	}
}
