using UnityEngine;

/// <summary>
/// 箭塔与城门/主城建筑基类，负责按关卡公式初始化生命值、处理玩家攻击与攻城车撞击伤害，以及击毁特效与通关触发。
/// </summary>
public class Tower_base : MonoBehaviour, IGrabbable
{
	private Hp_bar_fixed script_hpbar;

	private Cha_Control script_cha;

	private Cam_Move script_cam;

	private Transform hpbar;

	private Transform mytransform;

	private Vector3 attackdir;

	private float damage;

	private bool life = true;

	private short maxhp;

	private short hp;

	private short cur_stage_index;

	public bool iscastle;

	public Transform mydestroy;

	private bool istower;

	private void Awake()
	{
		mytransform = base.transform;
		if (mytransform.childCount != 0)
		{
			istower = true;
		}
	}

	/// <summary>
	/// 根据当前关卡索引计算最大生命值并创建固定血条。
	/// </summary>
	private void Start()
	{
		cur_stage_index = (short)Crypto.Load_int_key("cur_stage_index");
		if (iscastle)
		{
			// 主城血量随关卡二次曲线增长（系数 20）
			maxhp += (short)((0.1445f * (float)cur_stage_index * (float)cur_stage_index + 6.3873f * (float)cur_stage_index - 5f) * 20f);
		}
		else
		{
			// 普通箭塔血量随关卡二次曲线增长（系数 3）
			maxhp += (short)((0.1445f * (float)cur_stage_index * (float)cur_stage_index + 6.3873f * (float)cur_stage_index - 5f) * 3f);
		}
		hp = maxhp;
		hpbar = GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>().CreatHpbar(new Vector2(0.1f, 0.02f), true, false);
		hpbar.parent = mytransform;
		script_hpbar = hpbar.GetComponent<Hp_bar_fixed>();
		script_cha = GameObject.FindWithTag("Player").transform.gameObject.GetComponent<Cha_Control>();
		script_cam = Camera.main.GetComponent<Cam_Move>();
		hpbar.position = mytransform.position + Vector3.forward * -0.08f + Vector3.up * 0.2f;
		script_hpbar.Damaged(maxhp, hp, mytransform, 0.2f, -1);
	}

	/// <summary>
	/// 抓取技能占位回调（建筑不可被抓取）。
	/// </summary>
	public void Grabed()
	{
	}

	/// <summary>
	/// 城门被击破时的清理逻辑；若是主城则触发波次 100（关卡通关）。
	/// </summary>
	public void CastleBreak()
	{
		life = false;
		base.GetComponent<Collider>().enabled = false;
		Object.Destroy(hpbar.gameObject);
		Object.Destroy(mytransform.GetChild(0).gameObject);
		if (iscastle)
		{
			GameObject.FindWithTag("ui").GetComponent<UI_Ingame>().WaveSet(100);
		}
	}

	/// <summary>
	/// 响应攻城车撞击，每次固定扣除 10% 最大生命值，返回建筑是否仍存活。
	/// </summary>
	public bool TankDamage()
	{
		hp = (short)((float)hp - (float)maxhp * 0.1f);
		script_hpbar.Damaged(maxhp, hp, mytransform, 0.2f, -1);
		base.GetComponent<AudioSource>().Play();
		if (hp <= 0 && life)
		{
			CastleBreak();
		}
		return life;
	}

	/// <summary>
	/// 处理来自玩家普攻与各类技能碰撞体（layer &gt;= 20）的触发伤害及击毁流程。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		if (other.gameObject.layer < 20)
		{
			return;
		}
		// 根据碰撞体所属攻击层计算对应伤害（部分技能以 Rigidbody.mass 传递伤害值）
		switch (other.gameObject.layer)
		{
		case 20:
			attackdir = mytransform.position - other.transform.position;
			attackdir[1] = 0f;
			attackdir = Vector3.Normalize(attackdir);
			other.transform.root.GetComponent<Rigidbody>().AddForce(attackdir * -90f);
			damage = script_cha.atk;
			script_cam.Hitcam();
			break;
		case 21:
			damage = script_cha.atk;
			script_cam.Hitcam2(1f);
			break;
		case 22:
			damage = other.GetComponent<Rigidbody>().mass;
			script_cam.Hitcam();
			break;
		case 23:
			damage = other.GetComponent<Rigidbody>().mass * 2f;
			script_cam.Hitcam();
			break;
		case 24:
			damage = other.GetComponent<Rigidbody>().mass;
			script_cam.Hitcam();
			break;
		case 25:
			damage = script_cha.atk;
			break;
		case 26:
			// 此攻击层在 switch 内额外扣一次血，与末尾扣血叠加
			damage = other.GetComponent<Rigidbody>().mass;
			hp -= (short)damage;
			break;
		case 27:
			damage = 2f;
			break;
		case 28:
			damage = script_cha.atk;
			break;
		case 29:
			damage = (float)script_cha.atk * 0.4f;
			break;
		case 30:
			damage = script_cha.atk;
			break;
		case 31:
			damage = script_cha.atk;
			break;
		case 18:
			damage = script_cha.atk;
			break;
		case 19:
			damage = script_cha.atk;
			break;
		}
		hp -= (short)damage;
		script_hpbar.Damaged(maxhp, hp, mytransform, 0.2f, -1);
		base.GetComponent<AudioSource>().Play();
		if (hp <= 0 && life)
		{
			life = false;
			base.GetComponent<Collider>().enabled = false;
			if (iscastle)
			{
				CastleBreak();
				return;
			}
			GameObject.FindWithTag("Respawn").GetComponent<Spawn>().TowerBreak(istower);
			Transform destroyEffect = (Transform)Object.Instantiate(mydestroy, mytransform.position, mytransform.rotation);
			destroyEffect.GetComponent<Animation>()["destroy_tower"].speed = 0.3f;
			Object.Destroy(destroyEffect.gameObject, 3f);
			Object.Destroy(hpbar.gameObject);
			Object.Destroy(base.gameObject);
		}
	}
}
