using UnityEngine;

/// <summary>
/// 旋风斩/飓风技能的 2×2 UV 循环序列帧特效：快速扩张至 1.8 倍尺寸，并在第 0、3 帧间歇开启触发碰撞体，持续 1.6 秒后自动重置失活。
/// </summary>
public class Ef_wheelwind : MonoBehaviour
{
	private int index;

	private int oldindex = -1;

	private float starttime;

	private float finishtime = 1.6f;

	private Transform mytransform;

	private Renderer myrenderer;

	private Vector2 size;

	private Vector2 offset;

	private float uIndex;

	private int vIndex;

	private void Awake()
	{
		mytransform = base.transform;
		myrenderer = base.GetComponent<Renderer>();
	}

	private void Start()
	{
		mytransform.localScale = Vector3.one * 0.3f;
		base.GetComponent<Collider>().isTrigger = true;
		base.GetComponent<Renderer>().enabled = false;
		size = Vector2.one * 0.5f;
	}

	/// <summary>控制旋风放大显现、超时复位、16 FPS 的 2×2 UV 循环以及间隔伤害碰撞体开关。</summary>
	private void Update()
	{
		if (mytransform.localScale.x > 1f)
		{
			base.GetComponent<Renderer>().enabled = true;
		}
		if (mytransform.localScale.x < 1.8f)
		{
			mytransform.localScale += Vector3.one * 4f * Time.deltaTime;
		}
		else
		{
			mytransform.localScale = Vector3.one * 1.8f;
		}
		if (starttime > finishtime)
		{
			base.GetComponent<Renderer>().enabled = false;
			base.gameObject.SetActive(false);
			mytransform.localScale = Vector3.one * 0.3f;
			starttime = 0f;
		}
		starttime += Time.deltaTime;
		index = (int)(starttime * 16f);
		index %= 4;
		uIndex = index % 2;
		vIndex = index / 2;
		if (index != oldindex)
		{
			if (index == 0 || index == 3)
			{
				base.GetComponent<Collider>().enabled = true;
			}
			else
			{
				base.GetComponent<Collider>().enabled = false;
			}
			offset = new Vector2(uIndex * size.x, 1f - size.y - (float)vIndex * size.y);
			myrenderer.sharedMaterial.SetTextureOffset("_MainTex", offset);
			myrenderer.sharedMaterial.SetTextureScale("_MainTex", size);
			oldindex = index;
		}
	}
}
