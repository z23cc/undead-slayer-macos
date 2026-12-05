using System.Collections;
using UnityEngine;

/// <summary>
/// 主角与副将技能释放核心控制器，负责施法前摇慢动作、方向提示、20 个主角技能（0~19）与 20 个副将技能（21~40）的对象池复用、多段连放与增益协程管理。
/// </summary>
public class Cha_Skill : MonoBehaviour
{
	private const int MAXSKILL = 20;

	private Ef_rotfog script_rotfog;

	private Cam_Move script_cam;

	private Cha_Control script_cha1;

	private Cha_Costume script_costume;

	private DB_Skill script_DBskill;

	public AudioClip snd_jin;

	private int[] cur_skill_grade = new int[20];

	private int skill_index = -1;

	private float castingdelay;

	private float skillatk;

	private float repeatatk;

	private short motionkind;

	private short g_skillatk;

	private short g_motionkind;

	private int repeattime;

	private int repeatkind;

	private float repeatdelay;

	private float currentdelay = 10f;

	private float pt_off_delay = 10f;

	private bool repeat;

	private float basedamage = 1f;

	private float tempradian;

	public Transform swordwind;

	public Transform rapidstab;

	public Transform wheelwind;

	public Transform meteo;

	public Transform supersword;

	public Transform energypillar;

	public Transform pt_attackup;

	public Transform pt_defenceup;

	public Transform pt_boom;

	public Transform sworddance;

	public Transform pt_poison;

	public Transform ef_gather;

	public Transform deathhand;

	public Transform chosun;

	public Transform junwui;

	public Transform jin;

	public Transform dragonhead;

	public Transform ef_rotfog;

	public Transform fincanon;

	public Transform bamboo;

	public Transform crow;

	public Transform bamboobase;

	public Transform swordrain_b;

	public Transform swordrain_s;

	public Transform swordrain;

	public Transform wing;

	public Transform ef_groundbreak;

	public Transform bombsphere;

	public Transform lightningblade;

	private Transform directionArrow;

	private Transform pt_ki;

	private Transform mytransform;

	private Animation myanimation;

	private Transform c_defenceup;

	private Transform c_sworddance;

	private Transform c_poison;

	private Transform c_rapidstab;

	private Transform c_wheelwind;

	private Transform c_hand;

	private Transform c_chosun;

	private Transform c_junwui;

	private Transform c_dragonhead;

	private Transform c_swordwind;

	private Transform c_fincanon;

	private Transform c_crow;

	private Transform c_bamboobase;

	private Transform c_swordrain_b;

	private Transform c_swordrain_s;

	private Transform c_swordrain;

	private Transform c_wing;

	private Transform c_groundbreak;

	private Transform c_bombsphere;

	private Transform c_icespear;

	private Transform c_lightningblade;

	private Transform[] c_bamboo = new Transform[3];

	private Transform c_energypillar;

	private Transform c_supersword;

	private Transform r_hand;

	private Transform[] c_generalskill = new Transform[7];

	private GameObject load_skobj;

	private Vector3 rndpos;

	private AnimationState temp;

	/// <summary>缓存自身 Transform 与 Animation 组件。</summary>
	private void Awake()
	{
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
	}

	/// <summary>绑定技能数据库、主角控制/外观/相机脚本，读取存档技能等级并定位聚气粒子与方向箭头。</summary>
	private void Start()
	{
		GameObject uiObject = GameObject.FindWithTag("ui");
		script_DBskill = uiObject.GetComponent<DB_Skill>();
		cur_skill_grade = PlayerPrefsX.GetIntArray(SaveKeys.SkillGrades);
		script_cha1 = GetComponent<Cha_Control>();
		script_costume = GetComponent<Cha_Costume>();
		script_rotfog = ef_rotfog.GetComponent<Ef_rotfog>();
		script_cam = Camera.main.GetComponent<Cam_Move>();
		pt_ki = mytransform.Find("pt_ki");
		directionArrow = mytransform.Find("directionArrow");
	}

	/// <summary>设置主角基础攻击力，用于按技能百分比倍率换算最终伤害。</summary>
	public void SetBaseDamage(float _dmg)
	{
		basedamage = _dmg;
	}

	/// <summary>按出战副将的最大攻击力与技能倍率计算副将绝杀技伤害（保底为 1）并记录施法动作类型。</summary>
	public void Set_General_Skill(short _maxatk, short _skillatk, short _motionkind)
	{
		g_skillatk = (short)((float)(_maxatk * _skillatk) * 0.01f);
		g_skillatk = (short)Mathf.Max(g_skillatk, 1);
		g_motionkind = _motionkind;
	}

	/// <summary>绑定右手骨骼挂点，供巨剑、旋斧等手持技能特效挂载。</summary>
	public void Set_R_hand(Transform _hand)
	{
		r_hand = _hand;
	}

	/// <summary>释放宠物主动技能（0=召唤战马奔袭，1=召唤雄鹰升空），并触发旋雾与镜头拉近特效。</summary>
	public void PetSkillOn(int index)
	{
		ef_rotfog.position = mytransform.position;
		script_rotfog.RotfogOn(3f, 4f, 80, 5, 3f);
		script_cam.ZoomIn(5, 15, 1f);
		switch (index)
		{
		case 0:
			script_cha1.CallHorse();
			break;
		case 1:
			script_cha1.Fly();
			break;
		}
	}

	/// <summary>进入技能施法前摇：开启 0.1 倍慢动作、聚气粒子与方向指示，并按 motionkind（1~4）播放对应蓄力动画。</summary>
	public void SkillOn(int _index, bool _general)
	{
		script_cha1.SkillStart();
		pt_ki.GetComponent<LegacyParticleEmitter>().emit = true;
		base.GetComponent<Rigidbody>().linearDamping = 20f;
		skill_index = _index;
		ef_rotfog.position = mytransform.position;
		script_rotfog.RotfogOn(1.5f, 40f, 800, 150, 0.5f);
		Time.timeScale = 0.1f;
		if (!_general)
		{
			motionkind = script_DBskill.ss[skill_index, 0]._kind;
			cur_skill_grade[skill_index] = Mathf.Max(0, cur_skill_grade[skill_index]);
			skillatk = script_DBskill.ss[skill_index, cur_skill_grade[skill_index]]._attackpoint;
		}
		else
		{
			motionkind = g_motionkind;
			skillatk = g_skillatk;
			// 副将技能编号统一偏移 +21（映射至 LaunchSkill 的 case 21~40）
			skill_index += 21;
		}
		if (motionkind == 1)
		{
			directionArrow.GetComponent<Renderer>().enabled = true;
			myanimation.Play("cast1");
		}
		else if (motionkind == 2)
		{
			script_cam.ZoomIn(20, 16, 0.3f);
			myanimation.Play("cast2");
			if (skill_index == 13 || skill_index == 15)
			{
				base.GetComponent<AudioSource>().PlayOneShot(snd_jin);
				jin.gameObject.SetActive(true);
				jin.position = mytransform.position + mytransform.forward * 0.2f + Vector3.up * 0.01f;
			}
			else if (skill_index == 19)
			{
				wing.gameObject.SetActive(true);
			}
		}
		else if (motionkind == 3)
		{
			directionArrow.GetComponent<Renderer>().enabled = true;
			myanimation.Play("cast3");
			if (skill_index == 8)
			{
				ef_gather.position = mytransform.position + Vector3.up * 0.22f;
				ef_gather.gameObject.SetActive(true);
				ef_gather.GetComponent<Ef_energy_gather>().SetTex(0, 1.2f);
			}
			else if (skill_index == 9)
			{
				ef_gather.position = mytransform.position + Vector3.up * 0.22f;
				ef_gather.gameObject.SetActive(true);
				ef_gather.GetComponent<Ef_energy_gather>().SetTex(1, 0.8f);
			}
		}
		else
		{
			if (motionkind != 4)
			{
				return;
			}
			directionArrow.GetComponent<Renderer>().enabled = true;
			myanimation.Play("cast4");
			if (skill_index == 16)
			{
				jin.gameObject.SetActive(true);
				jin.position = mytransform.position + Vector3.up * 0.01f;
				if (c_fincanon == null)
				{
					c_fincanon = (Transform)Object.Instantiate(fincanon, mytransform.position, mytransform.rotation);
					// 约定：借助 Rigidbody.mass 携带技能伤害值供受击判定脚本读取
					c_fincanon.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
					c_fincanon.parent = mytransform;
				}
				else
				{
					c_fincanon.gameObject.SetActive(true);
					c_fincanon.position = mytransform.position;
					c_fincanon.rotation = mytransform.rotation;
					c_fincanon.parent = mytransform;
				}
			}
		}
	}

	/// <summary>前摇结束后正式释放技能：按编号实例化或复用特效对象，并通过 Rigidbody.mass 传递伤害值（0~19=主角技能，21~40=副将绝杀技）。</summary>
	public void LaunchSkill(int index)
	{
		base.GetComponent<AudioSource>().PlayOneShot(snd_jin);
		pt_ki.GetComponent<LegacyParticleEmitter>().emit = false;
		switch (index)
		{
		case 0:
			// 0: 闪钢剑（Sword Wave）
			myanimation.Play("skill01");
			if (c_swordwind == null)
			{
				c_swordwind = (Transform)Object.Instantiate(swordwind, mytransform.position, mytransform.rotation);
				c_swordwind.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
			}
			else
			{
				c_swordwind.gameObject.SetActive(true);
				c_swordwind.position = mytransform.position;
				c_swordwind.rotation = mytransform.rotation;
			}
			break;
		case 1:
		{
			// 1: 破裂剑（Shockwave）
			myanimation.Play("jumpattack_air");
			AnimationState impactAnimState = myanimation.PlayQueued("jumpattack_impact");
			impactAnimState.speed = 0.25f;
			break;
		}
		case 2:
			// 2: 回转斩（Spinning Slash）
			myanimation.Play("wheelwind");
			if (c_wheelwind == null)
			{
				c_wheelwind = (Transform)Object.Instantiate(wheelwind, mytransform.position + Vector3.up * 0.1f, Quaternion.Euler(180f, 0f, 0f));
				c_wheelwind.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
				c_wheelwind.parent = mytransform;
			}
			else
			{
				c_wheelwind.gameObject.SetActive(true);
			}
			break;
		case 3:
			// 3: 金刚护体（Defensive Stance，防御增益）
			myanimation.Play("skill03");
			c_defenceup = (Transform)Object.Instantiate(pt_defenceup, mytransform.position, Quaternion.identity);
			pt_boom.GetComponent<Ef_boom>().SetTex(1, mytransform.position, true);
			script_cha1.DefenceUp();
			StartCoroutine(Sk_DefenceUp());
			break;
		case 4:
			// 4: 无影岛（Shadow Blade，高速连刺）
			myanimation.Play("rapidstab");
			if (c_rapidstab == null)
			{
				c_rapidstab = (Transform)Object.Instantiate(rapidstab, mytransform.position + mytransform.forward * 0.25f + Vector3.up * 0.04f, mytransform.rotation);
				c_rapidstab.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
			}
			else
			{
				c_rapidstab.gameObject.SetActive(true);
				c_rapidstab.position = mytransform.position + mytransform.forward * 0.25f + Vector3.up * 0.04f;
				c_rapidstab.rotation = mytransform.rotation;
			}
			break;
		case 5:
			// 5: 转魂斩（Charging Slash，突进雷斩）
			myanimation.Play("attackex3");
			temp = myanimation.PlayQueued("attackex3_impact");
			temp.speed = 0.25f;
			if (c_lightningblade == null)
			{
				c_lightningblade = (Transform)Object.Instantiate(lightningblade, mytransform.position + Vector3.up * 0.05f, mytransform.rotation);
				c_lightningblade.parent = mytransform;
				c_lightningblade.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
			}
			else
			{
				c_lightningblade.gameObject.SetActive(true);
			}
			break;
		case 6:
			// 6: 冰雅七巧（Icicle Shards，追踪冰刃）
			myanimation.Play("skill03");
			if (c_icespear == null)
			{
				c_icespear = (Transform)Object.Instantiate(meteo, mytransform.position + Vector3.up * 0.2f, mytransform.rotation);
				c_icespear.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
				break;
			}
			c_icespear.GetComponent<SpiritSword>().Init();
			c_icespear.position = mytransform.position + Vector3.up * 0.2f;
			c_icespear.rotation = mytransform.rotation;
			c_icespear.gameObject.SetActive(true);
			break;
		case 7:
			// 7: 贵人花（Aggression，攻击力 1.5 倍增益）
			myanimation.Play("skill03");
			pt_attackup.GetComponent<LegacyParticleEmitter>().emit = true;
			pt_boom.GetComponent<Ef_boom>().SetTex(0, mytransform.position, true);
			script_cha1.AttakUp(1.5f);
			StartCoroutine(Sk_AttackUp());
			break;
		case 8:
			// 8: 毒雾剑（Poison Cloud）
			myanimation.Play("skill02");
			c_poison = (Transform)Object.Instantiate(pt_poison, mytransform.position + Vector3.up * 0.22f, Quaternion.identity);
			c_poison.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
			if (c_poison.GetComponent<Rigidbody>().mass < 1f)
			{
				c_poison.GetComponent<Rigidbody>().mass = 1f;
			}
			c_poison.parent = mytransform;
			break;
		case 9:
			// 9: 冰白镜匠（Quivering Palm，概率即死冲击）
			myanimation.Play("skill04");
			if (c_hand == null)
			{
				c_hand = (Transform)Object.Instantiate(deathhand, mytransform.position + Vector3.up * 0.05f, mytransform.rotation);
				c_hand.GetComponent<Rigidbody>().mass = skillatk;
				c_hand.parent = mytransform;
			}
			else
			{
				c_hand.gameObject.SetActive(true);
			}
			break;
		case 10:
			// 10: 魔刀斩（Vacuum Sword，右手巨剑横斩）
			myanimation.Play("skill_chargesmash");
			if (c_supersword == null)
			{
				c_supersword = (Transform)Object.Instantiate(supersword, r_hand.position, r_hand.rotation);
				c_supersword.up = r_hand.forward;
				c_supersword.parent = r_hand;
				c_supersword.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
			}
			else
			{
				c_supersword.gameObject.SetActive(true);
			}
			break;
		case 11:
			// 11: 超裂地狱（Hellfire，无敌并连续召唤 5 道地火柱）
			script_cha1.Invincibility(5f);
			myanimation.Play("skill03");
			repeatatk = skillatk * basedamage * 0.01f;
			Repeatskill(skill_index, 5, 0.8f);
			break;
		case 12:
			// 12: 神奇之剑（Teleport Attack，隐身乱舞后现身收招）
			myanimation.Play("skill01");
			if (c_sworddance == null)
			{
				c_sworddance = (Transform)Object.Instantiate(sworddance, mytransform.position + Vector3.up * 0.05f, Quaternion.LookRotation(-mytransform.forward + mytransform.right));
				c_sworddance.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
			}
			else
			{
				c_sworddance.position = mytransform.position + Vector3.up * 0.05f;
				c_sworddance.rotation = Quaternion.LookRotation(-mytransform.forward + mytransform.right);
				c_sworddance.gameObject.SetActive(true);
			}
			StartCoroutine(Sk_SwordDance());
			script_costume.Disappear();
			script_cha1.StopControl();
			break;
		case 13:
			// 13: 贵将典韦（Summon Dian Wei）
			myanimation.Play("skill03");
			script_cha1.Invincibility(4f);
			if (c_junwui == null)
			{
				c_junwui = (Transform)Object.Instantiate(junwui, mytransform.position + mytransform.forward * 0.2f, mytransform.rotation);
				c_junwui.GetComponent<Junwui>().SetDamage(skillatk * basedamage * 0.01f);
			}
			else
			{
				c_junwui.gameObject.SetActive(false);
				c_junwui.gameObject.SetActive(true);
				c_junwui.position = mytransform.position + mytransform.forward * 0.2f;
				c_junwui.rotation = mytransform.rotation;
			}
			script_cam.LookTarget(c_junwui, 25, 0.7f);
			break;
		case 14:
			// 14: 水龙周瑜（Summon Zhou Yu）
			myanimation.Play("skill04");
			script_cha1.Invincibility(4f);
			if (c_dragonhead == null)
			{
				c_dragonhead = (Transform)Object.Instantiate(dragonhead, mytransform.position - mytransform.forward * 0.2f, mytransform.rotation);
				c_dragonhead.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
				break;
			}
			c_dragonhead.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
			c_dragonhead.gameObject.SetActive(true);
			c_dragonhead.position = mytransform.position - mytransform.forward * 0.2f;
			c_dragonhead.rotation = mytransform.rotation;
			break;
		case 15:
			// 15: 极影貂蝉（Summon Diaochan）
			myanimation.Play("skill03");
			script_cha1.Invincibility(4f);
			if (c_chosun == null)
			{
				c_chosun = (Transform)Object.Instantiate(chosun, mytransform.position + mytransform.forward * 0.2f, chosun.localRotation);
				c_chosun.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
			}
			else
			{
				c_chosun.gameObject.SetActive(false);
				c_chosun.gameObject.SetActive(true);
				c_chosun.position = mytransform.position + mytransform.forward * 0.2f;
				c_chosun.rotation = chosun.localRotation;
			}
			script_cam.LookTarget(c_chosun, 28, 0.5f);
			break;
		case 16:
			// 16: 太平妖术（Tranquility，浮游炮已于前摇阶段激活）
			myanimation.Play("skill03");
			temp = myanimation.PlayQueued("skill03");
			temp.speed = 0.2f;
			break;
		case 17:
			// 17: 竹天枪（Bamboo Spears，3 段地刺竹枪）
			if (c_crow == null)
			{
				c_crow = (Transform)Object.Instantiate(crow, mytransform.position + mytransform.forward * 0.35f + Vector3.up * 0.3f, mytransform.rotation);
				c_bamboobase = (Transform)Object.Instantiate(bamboobase, mytransform.position + mytransform.forward * 0.35f + Vector3.up * 0.01f, mytransform.rotation);
			}
			else
			{
				c_crow.position = mytransform.forward * 0.35f + Vector3.up * 0.3f;
				c_bamboobase.position = mytransform.forward * 0.35f + Vector3.up * 0.01f;
				c_crow.rotation = mytransform.rotation;
				c_bamboobase.rotation = mytransform.rotation;
			}
			myanimation.Play("skill03");
			repeatatk = skillatk * basedamage * 0.01f;
			Repeatskill(skill_index, 3, 0.2f);
			StartCoroutine(BambooFin());
			break;
		case 18:
			// 18: 天空雨剑（Rain of Swords）
			myanimation.Play("skill03");
			if (c_swordrain_s == null)
			{
				c_swordrain_s = (Transform)Object.Instantiate(swordrain_s, mytransform.position, Quaternion.identity);
				c_swordrain = (Transform)Object.Instantiate(swordrain, mytransform.position + Vector3.up * 1f, mytransform.rotation);
				c_swordrain_b = (Transform)Object.Instantiate(swordrain_b, mytransform.position + Vector3.up * -0.1f, mytransform.rotation);
				c_swordrain_b.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
				break;
			}
			c_swordrain_s.gameObject.SetActive(true);
			c_swordrain_s.position = mytransform.position;
			c_swordrain.gameObject.SetActive(true);
			c_swordrain.position = mytransform.position + Vector3.up * 1f;
			c_swordrain.rotation = mytransform.rotation;
			c_swordrain_b.gameObject.SetActive(true);
			c_swordrain_b.position = mytransform.position + Vector3.up * -0.1f;
			c_swordrain_b.rotation = mytransform.rotation;
			break;
		case 19:
			// 19: 赤土之翼（Red Hare's Wings，升空砸地由 DelaySkill 触发）
			myanimation.Play("wing");
			temp = myanimation.PlayQueued("wing_i");
			temp.speed = 0.2f;
			break;
		case 21:
			// 21: 副将绝杀技 - 双龙出踏（张颌）
			myanimation.Play("skill03");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_spiritsword") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * 0.2f, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].position = mytransform.position + Vector3.up * 0.2f;
				c_generalskill[0].rotation = mytransform.rotation;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 22:
			// 22: 副将绝杀技 - 旋转斩（许褚）
			myanimation.Play("skill_chargesmash");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_spinaxe") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, r_hand.position + r_hand.forward * 0.2f, r_hand.rotation);
				c_generalskill[0].parent = r_hand;
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].gameObject.SetActive(true);
				c_generalskill[0].GetChild(0).GetComponent<LegacyParticleEmitter>().emit = true;
			}
			pt_off_delay = 2.5f;
			StartCoroutine(Pt_Off(c_generalskill[0].GetChild(0)));
			break;
		case 23:
			// 23: 副将绝杀技 - 非常角逐（邓艾）
			myanimation.Play("skill03");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_fly") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * 0.1f, Quaternion.identity);
			}
			else
			{
				c_generalskill[0].position = mytransform.position + Vector3.up * 0.1f;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 24:
			// 24: 副将绝杀技 - 虎标记（张辽）
			myanimation.Play("skill03");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_sister") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].position = mytransform.position;
				c_generalskill[0].rotation = mytransform.rotation;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 25:
			// 25: 副将绝杀技 - 风马冰将（司马懿，扇形 5 道冰枪）
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_ice_spear") as GameObject;
				GameObject iceBgPrefab = Resources.Load("general_icebg") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(iceBgPrefab.transform, mytransform.position + mytransform.forward * 0.15f + Vector3.up * 0.01f, mytransform.rotation);
			}
			else
			{
				c_generalskill[0].GetComponent<LegacyParticleEmitter>().emit = true;
				c_generalskill[0].position = mytransform.position + mytransform.forward * 0.15f + Vector3.up * 0.01f;
				c_generalskill[0].rotation = mytransform.rotation;
			}
			myanimation.Play("skill03");
			repeatatk = skillatk;
			pt_off_delay = 6f;
			StartCoroutine(Pt_Off(c_generalskill[0]));
			Repeatskill(skill_index, 5, 0.12f);
			break;
		case 26:
			// 26: 副将绝杀技 - 飞天燥舞（乐进）
			myanimation.Play("skill03");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_sworddance") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position, Quaternion.identity);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].gameObject.SetActive(true);
				c_generalskill[0].position = mytransform.position;
			}
			break;
		case 27:
			// 27: 副将绝杀技 - 焰斩风（徐晃）
			myanimation.Play("wheelwind");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_axedance") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].position = mytransform.position;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 28:
			// 28: 副将绝杀技 - 天时雨（钟会，箭雨与地面范围判定）
			myanimation.Play("skill04");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_arrowrain") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * 1f - mytransform.forward * 0.7f, mytransform.rotation);
				c_generalskill[0].parent = mytransform;
				load_skobj = Resources.Load("general_arrowrain_base") as GameObject;
				c_generalskill[1] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * -0.03f + mytransform.forward * 0.35f, mytransform.rotation);
				c_generalskill[1].GetComponent<Rigidbody>().mass = skillatk;
				c_generalskill[1].parent = mytransform;
			}
			else
			{
				c_generalskill[0].gameObject.SetActive(true);
				c_generalskill[0].position = mytransform.position + Vector3.up * 1f - mytransform.forward * 0.7f;
				c_generalskill[0].rotation = mytransform.rotation;
				c_generalskill[1].gameObject.SetActive(true);
				c_generalskill[1].position = mytransform.position + Vector3.up * -0.03f + mytransform.forward * 0.35f;
				c_generalskill[1].rotation = mytransform.rotation;
			}
			break;
		case 29:
			// 29: 副将绝杀技 - 地陆枪（于禁，前方 6 段直线突刺）
			myanimation.Play("skill03");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_risespear") as GameObject;
			}
			repeatatk = skillatk;
			Repeatskill(skill_index, 6, 0.1f);
			break;
		case 30:
			// 30: 副将绝杀技 - 石破天惊（郭嘉，陨石坠落）
			myanimation.Play("skill02");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_meteo") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * 4.2f - mytransform.forward * 5.5f, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].position = mytransform.position + Vector3.up * 4.2f - mytransform.forward * 5.5f;
				c_generalskill[0].rotation = mytransform.rotation;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 31:
			// 31: 副将绝杀技 - 分身术（郭淮，6 方向环绕分身）
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_mirage") as GameObject;
			}
			myanimation.Play("skill03");
			repeatatk = skillatk;
			Repeatskill(skill_index, 6, 0.05f);
			StartCoroutine(Sk_Mirage());
			script_costume.Disappear();
			script_cha1.StopControl();
			break;
		case 32:
			// 32: 副将绝杀技 - 破空斩（庞德，前冲轮刃斩）
			myanimation.Play("dodge");
			temp = myanimation.PlayQueued("attackex2");
			temp.speed = 0.28f;
			temp.layer = 2;
			temp = myanimation.PlayQueued("attackex2_impact");
			temp.speed = 0.25f;
			temp.layer = 2;
			base.GetComponent<Rigidbody>().AddForce(mytransform.forward * 180f);
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_edge_wheel") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * 0.1f + mytransform.forward * 0.2f, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].position = mytransform.position + Vector3.up * 0.1f + mytransform.forward * 0.2f;
				c_generalskill[0].rotation = mytransform.rotation;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 33:
			// 33: 副将绝杀技 - 毒射盘踞（蔡琰，毒沼）
			myanimation.Play("skill04");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_swamp") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * 0.01f + mytransform.forward * 0.5f, Quaternion.identity);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].position = mytransform.position + Vector3.up * 0.01f + mytransform.forward * 0.5f;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 34:
			// 34: 副将绝杀技 - 九龙枪（文鸯）
			myanimation.Play("skill04");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_multispear") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * 0.1f, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].position = mytransform.position + Vector3.up * 0.1f;
				c_generalskill[0].rotation = mytransform.rotation;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 35:
			// 35: 副将绝杀技 - 黑鬼袍（程昱，期间关闭碰撞体并无敌 3 秒）
			myanimation.Play("skill03");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_fincanon") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
				c_generalskill[0].parent = mytransform;
			}
			else
			{
				c_generalskill[0].gameObject.SetActive(true);
				c_generalskill[0].position = mytransform.position;
				c_generalskill[0].rotation = mytransform.rotation;
				c_generalskill[0].parent = mytransform;
			}
			base.GetComponent<Collider>().enabled = false;
			script_cha1.Invincibility(3f);
			break;
		case 36:
			// 36: 副将绝杀技 - 飞仙（甄姬，扇舞）
			myanimation.Play("wheelwind");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_flowerfan") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + Vector3.up * 0.1f, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].position = mytransform.position + Vector3.up * 0.1f;
				c_generalskill[0].rotation = mytransform.rotation;
				c_generalskill[0].gameObject.SetActive(true);
			}
			break;
		case 37:
			// 37: 副将绝杀技 - 属金郎（郝昭，锁链束缚）
			myanimation.Play("skill03");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_chain") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position - Vector3.up * 0.1f, Quaternion.identity);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].gameObject.SetActive(true);
				c_generalskill[0].position = mytransform.position - Vector3.up * 0.1f;
			}
			break;
		case 38:
			// 38: 副将绝杀技 - 驱毒使（王异，毒箭）
			myanimation.Play("skill03");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_arrow_poison") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + mytransform.forward * 0.05f + Vector3.up * 0.07f, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].gameObject.SetActive(true);
				c_generalskill[0].position = mytransform.position + mytransform.forward * 0.1f + Vector3.up * 0.07f;
				c_generalskill[0].rotation = mytransform.rotation;
			}
			break;
		case 39:
			// 39: 副将绝杀技 - 百透枪（陈泰，高速突刺）
			myanimation.Play("rapidstab");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_rapidthrust") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + mytransform.forward * 0.15f + Vector3.up * 0.05f, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].gameObject.SetActive(true);
				c_generalskill[0].position = mytransform.position + mytransform.forward * 0.15f + Vector3.up * 0.05f;
				c_generalskill[0].rotation = mytransform.rotation;
			}
			break;
		case 40:
			// 40: 副将绝杀技 - 雷电破（贾诩，雷击冲击）
			myanimation.Play("skill04");
			if (load_skobj == null)
			{
				load_skobj = Resources.Load("general_elec_shock") as GameObject;
				c_generalskill[0] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position + mytransform.forward * 0.22f + Vector3.up * 0.06f, mytransform.rotation);
				c_generalskill[0].GetComponent<Rigidbody>().mass = skillatk;
			}
			else
			{
				c_generalskill[0].gameObject.SetActive(true);
				c_generalskill[0].position = mytransform.position + mytransform.forward * 0.22f + Vector3.up * 0.06f;
				c_generalskill[0].rotation = mytransform.rotation;
			}
			break;
		}
		skill_index = -1;
	}

	/// <summary>动画事件回调：释放碎地冲击波（2=回转斩收尾震地，19=赤土之翼坠地引爆并短暂慢动作）。</summary>
	public void DelaySkill(int _index)
	{
		if (c_groundbreak == null)
		{
			c_groundbreak = (Transform)Object.Instantiate(ef_groundbreak, mytransform.position, Quaternion.identity);
		}
		else
		{
			c_groundbreak.position = mytransform.position;
			c_groundbreak.gameObject.SetActive(true);
		}
		c_groundbreak.GetComponent<Rigidbody>().mass = skillatk * basedamage * 0.01f;
		switch (_index)
		{
		case 2:
			c_groundbreak.localScale = Vector3.one * 0.5f;
			script_cam.Hitcam2(2f);
			break;
		case 19:
			c_groundbreak.localScale = Vector3.one * 1f;
			script_cam.Hitcam2(4f);
			Time.timeScale = 0.6f;
			StartCoroutine(ResetTimeScale());
			c_bombsphere = (Transform)Object.Instantiate(bombsphere, mytransform.position, Quaternion.identity);
			Object.Destroy(c_bombsphere.gameObject, 1.2f);
			break;
		}
	}

	/// <summary>生成多段重复释放技能的当前段特效并安排后续段数（11=火柱，17=竹枪，25=扇形冰枪，29=直线地枪，31=六向分身）。</summary>
	public void Repeatskill(int _kind, int _count, float _delay)
	{
		repeat = true;
		repeatkind = _kind;
		repeattime = _count;
		repeatdelay = _delay;
		currentdelay = repeatdelay;
		switch (repeatkind)
		{
		case 11:
			rndpos = mytransform.position + mytransform.forward * 0.3f + mytransform.right * Random.Range(-0.2f, 0.2f);
			rndpos[1] = 0.01f;
			c_energypillar = (Transform)Object.Instantiate(energypillar, rndpos, Quaternion.identity);
			c_energypillar.GetComponent<Rigidbody>().mass = repeatatk;
			Object.Destroy(c_energypillar.gameObject, 1.5f);
			script_cam.Hitcam2(1.5f);
			break;
		case 17:
			rndpos = mytransform.position + mytransform.forward * Random.Range(0.3f, 0.45f) + mytransform.right * (2 - repeattime) * 0.5f;
			rndpos[1] = -1f;
			if (c_bamboo[3 - repeattime] == null)
			{
				c_bamboo[3 - repeattime] = (Transform)Object.Instantiate(bamboo, rndpos, Quaternion.Euler(0f, Random.Range(0, 360), 0f));
				c_bamboo[3 - repeattime].GetComponent<Rigidbody>().mass = repeatatk;
			}
			else
			{
				c_bamboo[3 - repeattime].position = rndpos;
				c_bamboo[3 - repeattime].gameObject.SetActive(true);
			}
			script_cam.Hitcam2(1.5f);
			break;
		case 25:
			// 按 45 度间隔沿角色朝向展开扇形，0.01745f 为角度转弧度系数（π/180 近似值）
			tempradian = ((float)((3 - repeattime) * 45) - mytransform.eulerAngles.y + 90f) * 0.01745f;
			rndpos = mytransform.position + 0.3f * Vector3.right * Mathf.Cos(tempradian) + 0.3f * Vector3.forward * Mathf.Sin(tempradian);
			rndpos[1] = -1f;
			if (c_generalskill[repeattime] == null)
			{
				c_generalskill[repeattime] = (Transform)Object.Instantiate(load_skobj.transform, rndpos, Quaternion.Euler(0f, Random.Range(0, 360), 0f));
				c_generalskill[repeattime].localScale = Vector3.one + Vector3.up * Random.Range(-0.1f, 0.5f);
				c_generalskill[repeattime].localScale *= Random.Range(0.7f, 1.2f);
				c_generalskill[repeattime].GetComponent<Rigidbody>().mass = repeatatk;
			}
			else
			{
				c_generalskill[repeattime].localScale = Vector3.one + Vector3.up * Random.Range(-0.1f, 0.5f);
				c_generalskill[repeattime].localScale *= Random.Range(0.7f, 1.2f);
				c_generalskill[repeattime].position = rndpos;
				c_generalskill[repeattime].gameObject.SetActive(true);
			}
			break;
		case 29:
			rndpos = mytransform.position + mytransform.forward * (0.1f + 0.14f * (float)(6 - repeattime)) + mytransform.right * Random.Range(-0.1f, 0.1f);
			rndpos[1] = -1f;
			if (c_generalskill[repeattime] == null)
			{
				c_generalskill[repeattime] = (Transform)Object.Instantiate(load_skobj.transform, rndpos, Quaternion.Euler(0f, Random.Range(0, 360), 0f));
				c_generalskill[repeattime].GetComponent<Rigidbody>().mass = repeatatk;
			}
			else
			{
				c_generalskill[repeattime].position = rndpos;
				c_generalskill[repeattime].gameObject.SetActive(true);
			}
			break;
		case 31:
			if (c_generalskill[repeattime] == null)
			{
				c_generalskill[repeattime] = (Transform)Object.Instantiate(load_skobj.transform, mytransform.position, Quaternion.Euler(0f, repeattime * 60, 0f));
				c_generalskill[repeattime].GetComponent<Rigidbody>().mass = repeatatk;
			}
			else
			{
				c_generalskill[repeattime].position = mytransform.position;
				c_generalskill[repeattime].rotation = Quaternion.Euler(0f, repeattime * 60, 0f);
				c_generalskill[repeattime].gameObject.SetActive(true);
			}
			break;
		}
	}

	/// <summary>协程：延迟 pt_off_delay 秒后关闭目标特效对象的粒子发射。</summary>
	public IEnumerator Pt_Off(Transform _pt)
	{
		yield return new WaitForSeconds(pt_off_delay);
		_pt.GetComponent<LegacyParticleEmitter>().emit = false;
	}

	/// <summary>动画事件回调：在主角位置播放指定样式的爆裂特效。</summary>
	public void BoomOn(int _index, bool _collider)
	{
		pt_boom.GetComponent<Ef_boom>().SetTex(_index, mytransform.position, _collider);
	}

	/// <summary>协程：延迟 0.5 秒恢复正常时间流速并播放收尾爆裂特效。</summary>
	public IEnumerator ResetTimeScale()
	{
		yield return new WaitForSeconds(0.5f);
		Time.timeScale = 1f;
		pt_boom.GetComponent<Ef_boom>().SetTex(0, mytransform.position, false);
	}

	/// <summary>协程：攻击力增益持续 skillatk 秒后关闭粒子并还原主角攻击力。</summary>
	public IEnumerator Sk_AttackUp()
	{
		yield return new WaitForSeconds(skillatk);
		pt_attackup.GetComponent<LegacyParticleEmitter>().emit = false;
		script_cha1.ResetAtk();
	}

	/// <summary>协程：竹天枪释放 3.5 秒后关闭乌鸦与竹底阵粒子发射。</summary>
	public IEnumerator BambooFin()
	{
		yield return new WaitForSeconds(3.5f);
		c_crow.GetComponent<LegacyParticleEmitter>().emit = false;
		c_bamboobase.GetComponent<LegacyParticleEmitter>().emit = false;
	}

	/// <summary>协程：防御增益持续 skillatk 秒后销毁护盾特效并还原主角防御力。</summary>
	public IEnumerator Sk_DefenceUp()
	{
		yield return new WaitForSeconds(skillatk);
		Object.Destroy(c_defenceup.gameObject);
		script_cha1.ResetDef();
	}

	/// <summary>协程：神奇之剑乱舞 0.5 秒后切回现身攻击动画并恢复角色显示与操控。</summary>
	public IEnumerator Sk_SwordDance()
	{
		yield return new WaitForSeconds(0.5f);
		myanimation.Stop();
		AnimationState comein = myanimation.PlayQueued("change_in_atk");
		comein.speed = 0.5f;
		script_costume.Appear();
		script_cha1.StartControl();
	}

	/// <summary>协程：分身术持续 1 秒后恢复副将显示、操控并播放落地收招动画。</summary>
	public IEnumerator Sk_Mirage()
	{
		yield return new WaitForSeconds(1f);
		script_costume.Appear();
		script_cha1.StartControl();
		base.GetComponent<Animation>().Play("attackex2_impact");
	}

	/// <summary>计时结束 0.18 秒施法前摇以发射技能，并驱动多段重复技能的间隔触发。</summary>
	private void Update()
	{
		if (skill_index != -1)
		{
			castingdelay += Time.deltaTime;
			if (castingdelay > 0.18f)
			{
				base.GetComponent<Rigidbody>().linearDamping = 5f;
				Time.timeScale = 1f;
				myanimation.Stop();
				LaunchSkill(skill_index);
				castingdelay = 0f;
				directionArrow.GetComponent<Renderer>().enabled = false;
			}
		}
		if (!repeat || !(currentdelay > 0f))
		{
			return;
		}
		currentdelay -= Time.deltaTime;
		if (currentdelay <= 0f)
		{
			repeattime--;
			if (repeattime > 0)
			{
				Repeatskill(repeatkind, repeattime, repeatdelay);
			}
			else
			{
				repeat = false;
			}
		}
	}
}
