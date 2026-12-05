using UnityEngine;

/// <summary>
/// 铁匠铺锻造界面的落锤 4×4 UV 序列帧特效：启用时从 0 弹入缩放，并在播放到第 2 帧时回调 <see cref="UI_forge.Impact"/> 触发锻造火花与音效。
/// </summary>
public class Ef_forge_hammer : MonoBehaviour
{
	private int framesPerSecond = 20;

	private int uvAnimationTileX = 4;

	private int uvAnimationTileY = 4;

	private int index;

	private int oldindex = -1;

	private float starttime;

	private int lastframe;

	private Transform mytransform;

	private Vector2 size;

	private Vector2 offset;

	private float uIndex;

	private int vIndex;

	private Material mymaterial;

	private bool anistart;

	private bool impact;

	private UI_forge script_ui;

	private void Awake()
	{
		mytransform = base.transform;
		mymaterial = base.GetComponent<Renderer>().material;
		script_ui = GameObject.FindWithTag("ui").GetComponent<UI_forge>();
	}

	private void Start()
	{
		starttime = 0f;
		lastframe = uvAnimationTileX * uvAnimationTileY;
		size = new Vector2(1f / (float)uvAnimationTileX, 1f / (float)uvAnimationTileY);
	}

	private void OnEnable()
	{
		mytransform.localScale = Vector3.zero;
	}

	/// <summary>开始播放一次落锤序列帧动画并重置命中回调标记。</summary>
	public void HammerHit()
	{
		index = 0;
		starttime = 0f;
		oldindex = -1;
		impact = false;
		anistart = true;
	}

	/// <summary>平滑放大至目标尺寸，并逐帧推进落锤 UV 序列帧及在第 2 帧触发锻造命中反馈。</summary>
	private void Update()
	{
		mytransform.localScale = Vector3.MoveTowards(mytransform.localScale, Vector3.one * 2f, Time.deltaTime * 15f);
		if (!anistart)
		{
			return;
		}
		starttime += Time.deltaTime;
		index = (int)(starttime * (float)framesPerSecond);
		uIndex = index % uvAnimationTileX;
		vIndex = index / uvAnimationTileY;
		if (index != oldindex)
		{
			if (index >= 2 && !impact)
			{
				script_ui.Impact();
				impact = true;
			}
			if (index >= lastframe)
			{
				anistart = false;
				return;
			}
			offset = Vector2.right * uIndex * size.x + Vector2.up * (1f - size.y - (float)vIndex * size.y);
			mymaterial.SetTextureOffset("_MainTex", offset);
			mymaterial.SetTextureScale("_MainTex", size);
			oldindex = index;
		}
	}
}
