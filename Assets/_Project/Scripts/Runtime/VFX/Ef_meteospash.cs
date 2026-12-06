using UnityEngine;

/// <summary>
/// 陨石落地后的 4×4 UV 序列帧爆炸扩散特效：挂载到 <c>SkillEf</c> 下边放大边播完一轮动画后关闭渲染与触发器。
/// </summary>
public class Ef_meteospash : MonoBehaviour
{
	private int uvAnimationTileX = 4;

	private int uvAnimationTileY = 4;

	private int framesPerSecond = 22;

	private float index;

	private float starttime;

	private float currenttime;

	private int lastframe;

	private int var;

	private Renderer cachedRenderer;

	private Collider cachedCollider;

	private Material cachedMaterial;

	private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

	private void Start()
	{
		starttime = Time.time;
		currenttime = Time.time;
		lastframe = uvAnimationTileX * uvAnimationTileY;
		base.transform.localScale = new Vector3(1.3f, 1.3f, 1.3f);
		GameObject skillEfObj = GameObject.Find("SkillEf");
		if (skillEfObj != null)
		{
			base.transform.parent = skillEfObj.transform;
		}
		cachedCollider = base.GetComponent<Collider>();
		cachedRenderer = base.GetComponent<Renderer>();
		if (cachedCollider != null) cachedCollider.isTrigger = true;
		if (cachedRenderer != null)
		{
			cachedRenderer.enabled = true;
			cachedMaterial = cachedRenderer.material;
		}
	}

	/// <summary>每帧扩张爆炸尺寸并按 22 FPS 推进 4×4 UV 序列帧，单轮回绕结束时关闭渲染与触发碰撞。</summary>
	private void Update()
	{
		if (cachedRenderer != null && cachedRenderer.enabled)
		{
			if (base.transform.localScale.x < 3.5f)
			{
				base.transform.localScale += Vector3.one * Time.deltaTime;
			}
			currenttime = Time.time - starttime;
			index = currenttime * (float)framesPerSecond;
			index = (int)(index % (float)lastframe);
			var -= (int)index;
			Vector2 scale = new Vector2(1f / (float)uvAnimationTileX, 1f / (float)uvAnimationTileY);
			float tileCol = index % (float)uvAnimationTileX;
			int tileRow = (int)index / uvAnimationTileX;
			Vector2 offset = new Vector2(tileCol * scale.x, 1f - scale.y - (float)tileRow * scale.y);
			// var 在播过非零帧后变为非零，当 index 再次回绕至 0 时结束单轮爆炸动画
			if (index == 0f && var != 0)
			{
				cachedRenderer.enabled = false;
				base.transform.localScale = Vector3.zero;
				var = 0;
				if (cachedCollider != null) cachedCollider.isTrigger = false;
			}
			if (cachedMaterial != null)
			{
				cachedMaterial.SetTextureOffset(MainTexId, offset);
				cachedMaterial.SetTextureScale(MainTexId, scale);
			}
		}
	}
}
