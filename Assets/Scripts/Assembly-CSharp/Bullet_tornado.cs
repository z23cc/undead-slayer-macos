using UnityEngine;

/// <summary>
/// 敌方龙卷风技能投射物控制器，负责蓄力放大、脱手后沿余弦蛇形轨迹推进及最终收窄消散。
/// </summary>
public class Bullet_tornado : MonoBehaviour
{
	private bool movestart;

	private int rnddir;

	private int monmovestat;

	private Vector3 targetpod;

	private AI_Enemy01 script_mon;

	private Transform mytransform;

	private Transform myparent;

	private Vector3 originscale;

	private float sintime;

	private float movedelay;

	private void Awake()
	{
		mytransform = base.transform;
		myparent = mytransform.parent;
		originscale = mytransform.localScale;
	}

	private void Start()
	{
		base.GetComponent<Animation>()["tornado"].speed = 0.3f;
		script_mon = mytransform.root.GetComponent<AI_Enemy01>();
	}

	/// <summary>
	/// 激活时随机生成左右摆动符号（-1 或 +1），重置缩放、计时并重新挂载回施法者节点。
	/// </summary>
	private void OnEnable()
	{
		// 随机映射 0/1 为 -1/+1，决定蛇形摇摆初相方向
		rnddir = Random.Range(0, 2);
		rnddir = rnddir * 2 - 1;
		mytransform.localScale = originscale;
		targetpod = Vector3.zero;
		movestart = false;
		movedelay = 0f;
		sintime = 0f;
		mytransform.parent = myparent;
		mytransform.position += Vector3.up * 0.1f;
	}

	/// <summary>
	/// 前 1.2 秒跟随施法者蓄力成长（施法者被打断则立即消失），之后脱手蛇形前进并在拉高后横向收缩消散。
	/// </summary>
	private void Update()
	{
		movedelay += Time.deltaTime;
		if (!movestart)
		{
			monmovestat = script_mon.monmovestat;
			if (movedelay < 1.2f)
			{
				if (monmovestat <= 0)
				{
					Disappear();
				}
				mytransform.localScale += Vector3.one * 0.5f * Time.deltaTime;
			}
			else
			{
				mytransform.parent = null;
				movestart = true;
				mytransform.localScale = Vector3.one * 2f;
			}
			return;
		}
		sintime += Time.deltaTime;
		targetpod = mytransform.forward * 0.8f + mytransform.right * 0.1f * Mathf.Cos(sintime * 8f) * rnddir;
		mytransform.rotation = Quaternion.LookRotation(targetpod);
		mytransform.position += targetpod * Time.deltaTime;
		if (mytransform.localScale.y > 2.2f)
		{
			// 达到最大高度后逐步缩小水平半径直至消散
			mytransform.localScale += (Vector3.right * -1f + Vector3.forward * -1f) * Time.deltaTime;
			if (mytransform.localScale.x < 1f)
			{
				Disappear();
			}
		}
		else
		{
			mytransform.localScale += Vector3.up * 0.2f;
		}
	}

	/// <summary>
	/// 隐藏龙卷风并移至场外回收位置。
	/// </summary>
	public void Disappear()
	{
		base.gameObject.SetActive(false);
		mytransform.position = Vector3.one * 5f;
	}
}
