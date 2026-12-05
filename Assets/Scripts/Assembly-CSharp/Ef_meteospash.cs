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

	private void Start()
	{
		starttime = Time.time;
		currenttime = Time.time;
		lastframe = uvAnimationTileX * uvAnimationTileY;
		base.transform.localScale = new Vector3(1.3f, 1.3f, 1.3f);
		base.transform.parent = GameObject.Find("SkillEf").transform;
		base.GetComponent<Collider>().isTrigger = true;
		base.GetComponent<Renderer>().enabled = true;
	}

	/// <summary>每帧扩张爆炸尺寸并按 22 FPS 推进 4×4 UV 序列帧，单轮回绕结束时关闭渲染与触发碰撞。</summary>
	private void Update()
	{
		if (base.GetComponent<Renderer>().enabled)
		{
			if (base.transform.localScale.x < 3.5f)
			{
				base.transform.localScale += new Vector3(1f, 1f, 1f) * Time.deltaTime;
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
				base.GetComponent<Renderer>().enabled = false;
				base.transform.localScale = new Vector3(0f, 0f, 0f);
				var = 0;
				base.GetComponent<Collider>().isTrigger = false;
			}
			base.GetComponent<Renderer>().material.SetTextureOffset("_MainTex", offset);
			base.GetComponent<Renderer>().material.SetTextureScale("_MainTex", scale);
		}
	}
}
