using UnityEngine;

/// <summary>
/// 怪物死亡地面血迹贴花的生命周期控制器：在地面保留 3 秒，随后在 1 秒内通过更新网格顶点色渐隐并归位对象池待命。
/// </summary>
public class Ef_split1 : MonoBehaviour
{
	private float destroydelay;

	private float alphadelay;

	private Mesh mymesh;

	private Color p_color = Color.white;

	private Transform mytransform;

	private Color[] temp = new Color[4];

	private void Awake()
	{
		mytransform = base.transform;
		mymesh = GetComponent<MeshFilter>().mesh;
	}

	private void Start()
	{
		base.gameObject.SetActive(false);
	}

	/// <summary>累计停留时间：0~3 秒保持显示，3~4 秒按 0.1 秒间隔刷新顶点透明度渐隐，超过 4 秒重置并回收。</summary>
	private void Update()
	{
		destroydelay += Time.deltaTime;
		if (destroydelay > 4f)
		{
			mytransform.position = Vector3.one * 3f;
			p_color = Color.white;
			destroydelay = 0f;
			for (int i = 0; i < 4; i++)
			{
				temp[i] = Color.white;
			}
			mymesh.colors = temp;
			base.gameObject.SetActive(false);
		}
		else
		{
			if (!(destroydelay > 3f))
			{
				return;
			}
			p_color = Color.Lerp(p_color, Color.clear, Time.deltaTime * 5f);
			if (alphadelay > 0.1f)
			{
				for (int j = 0; j < 4; j++)
				{
					temp[j] = p_color;
				}
				alphadelay = 0f;
				mymesh.colors = temp;
			}
			else
			{
				alphadelay += Time.deltaTime;
			}
		}
	}
}
