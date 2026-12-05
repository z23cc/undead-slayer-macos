using UnityEngine;

/// <summary>
/// 怪物战斗特效与共享对象池管理器：负责预创建并复用怪物阴影、血条、受击闪光、飙血、地面血迹、伤害飘字与掉落宝箱，并提供受击/击飞动画参数配置。
/// </summary>
public class Monster_efs : MonoBehaviour
{
	private const int MONNUM = 15;

	private const int SHORTMONNUM = 10;

	public Transform shadow;

	public Transform ef_hit;

	public Transform ef_blood;

	public Transform ef_block;

	public Transform arrowmark;

	public Transform num_damage;

	public Texture[] attribute_tex = new Texture[4];

	public Material[] blood_mat = new Material[5];

	public Material split_material;

	public Material item_material;

	public Material hp_bar;

	public AnimationClip[] begrab = new AnimationClip[6];

	public AnimationClip[] bethrust = new AnimationClip[6];

	public AnimationClip[] bekicked = new AnimationClip[6];

	public AnimationClip[] getup = new AnimationClip[6];

	public AnimationClip pierce;

	public AnimationClip[] summon = new AnimationClip[2];

	public float[] speed_begrab = new float[7];

	public float[] speed_bethrust = new float[7];

	public float[] speed_bekicked = new float[7];

	public float[] speed_getup = new float[7];

	public int[] force_grab = new int[7];

	public int[] force_kick = new int[7];

	public AudioClip[] snd_move = new AudioClip[3];

	public AudioClip[] snd_scream = new AudioClip[4];

	private Transform mytransform;

	private Transform[] c_shadow = new Transform[15];

	private int selectshadow;

	private Transform grab_blood;

	private Transform[] c_damagenum = new Transform[10];

	private Transform[] c_ef_hit = new Transform[10];

	private Transform[] c_ef_blood = new Transform[10];

	private Transform[] c_ef_split = new Transform[10];

	private Transform[] c_hpbar = new Transform[15];

	private Transform[] c_item = new Transform[15];

	private Mesh[] m_item = new Mesh[15];

	private Transform selecthpbar;

	private Vector2 hpsize = new Vector2(0.05f, 0.01f);

	private int count_item;

	private int count_damagenum;

	private int ef_attribute;

	private Vector3 originpos = Vector3.one * 3f;

	public bool story;

	private bool infinitymode;

	private int index_ef;

	private int index_destroy;

	private Spawn script_spawn;

	private Spawn_story script_spawn_story;

	private float limit_x = 2.65f;

	private float limit_y_b = -2.6f;

	private float limit_y_f = 2.5f;

	/// <summary>预初始化血条、阴影、伤害飘字、受击/飙血/血迹特效及掉落物对象池。</summary>
	private void Awake()
	{
		mytransform = base.transform;
		for (int i = 0; i < 15; i++)
		{
			c_hpbar[i] = CreatHpbar(hpsize, false, false);
			c_hpbar[i].position = Vector3.one * 4f; // 空闲血条停放在 y > 2 的待命位置
			c_shadow[i] = (Transform)Object.Instantiate(shadow, originpos, Quaternion.identity);
			c_shadow[i].gameObject.SetActive(false);
		}
		for (int j = 0; j < 10; j++)
		{
			c_damagenum[j] = (Transform)Object.Instantiate(num_damage, originpos, num_damage.rotation);
			c_ef_hit[j] = (Transform)Object.Instantiate(ef_hit, originpos, Quaternion.identity);
			c_ef_blood[j] = (Transform)Object.Instantiate(ef_blood, originpos, Quaternion.identity);
			c_ef_split[j] = SplitOn((j + 1) % 4);
			c_ef_split[j].position = originpos;
			c_ef_hit[j].parent = mytransform;
			c_ef_blood[j].parent = mytransform;
			c_ef_split[j].parent = mytransform;
			if (!infinitymode)
			{
				c_item[j] = CreatItemBox();
				c_item[j].position = Vector3.one * 5f;
			}
		}
	}

	/// <summary>绑定刷怪管理器、初始化抓取飙血特效，并配置 7 类敌人的受控动画速率与击飞力度表。</summary>
	private void Start()
	{
		if (!story)
		{
			script_spawn = GameObject.FindWithTag("Respawn").GetComponent<Spawn>();
			infinitymode = script_spawn.infinitymode;
		}
		else
		{
			script_spawn_story = GameObject.FindWithTag("Respawn").GetComponent<Spawn_story>();
		}
		grab_blood = (Transform)Object.Instantiate(ef_blood, originpos, Quaternion.identity);
		grab_blood.parent = mytransform;
		grab_blood.localScale = new Vector3(0.5f, 1.2f, 1.2f);
		count_item = 0;
		speed_begrab[0] = 0.25f;
		speed_bethrust[0] = 0.5f;
		speed_bekicked[0] = 0.2f;
		speed_getup[0] = 0.25f;
		speed_begrab[1] = 0.28f;
		speed_bethrust[1] = 0.28f;
		speed_bekicked[1] = 0.25f;
		speed_getup[1] = 0.25f;
		speed_begrab[2] = 0.24f;
		speed_bethrust[2] = 0.28f;
		speed_bekicked[2] = 0.25f;
		speed_getup[2] = 0.25f;
		speed_begrab[3] = 0.35f;
		speed_bethrust[3] = 0.25f;
		speed_bekicked[3] = 0.3f;
		speed_getup[3] = 0.25f;
		speed_begrab[4] = 0.4f;
		speed_bethrust[4] = 0.25f;
		speed_bekicked[4] = 0.25f;
		speed_getup[4] = 0.25f;
		speed_begrab[5] = 0.22f;
		speed_bethrust[5] = 0.25f;
		speed_bekicked[5] = 0.28f;
		speed_getup[5] = 0.25f;
		speed_begrab[6] = 0.35f;
		speed_bethrust[6] = 0.35f;
		speed_bekicked[6] = 0.25f;
		speed_getup[6] = 0.25f;
		force_grab[0] = 40;
		force_grab[1] = 40;
		force_grab[2] = 30;
		force_grab[3] = 80;
		force_grab[4] = 60;
		force_grab[5] = 80;
		force_grab[6] = 60;
		force_kick[0] = -200;
		force_kick[1] = -10;
		force_kick[2] = -10;
		force_kick[3] = 240;
		force_kick[4] = 20;
		force_kick[5] = -160;
		force_kick[6] = -100;
	}

	/// <summary>设置掉落物生成位置的可落点边界范围。</summary>
	public void RestrictArea(float _limit_x, float _limit_y_b, float _limit_y_f)
	{
		limit_x = _limit_x;
		limit_y_b = _limit_y_b;
		limit_y_f = _limit_y_f;
	}

	/// <summary>随机返回一条怪物惨叫音效。</summary>
	public AudioClip ScreamSFX()
	{
		return snd_scream[Random.Range(0, 4)];
	}

	/// <summary>按主角武器属性批量切换飙血特效材质（0=普通/暗，1=火，2=冰，3=雷）。</summary>
	public void BloodAttribute(int _index)
	{
		if (ef_attribute != _index)
		{
			for (int i = 0; i < 10; i++)
			{
				c_ef_blood[i].GetComponent<Renderer>().material = blood_mat[_index];
			}
		}
		ef_attribute = _index;
	}

	/// <summary>怪物死亡回调：通知刷怪器处理死亡结算，并在地面生成随机朝向的血迹贴花。</summary>
	public void EnemyDead(int _destroy, Vector3 _pos, Texture _tex, Vector3 _scale, Vector3 _forcedir)
	{
		if (!story)
		{
			script_spawn.EnemyDead(_destroy, _pos, _tex, _scale, _forcedir);
		}
		else
		{
			script_spawn_story.EnemyDead(_destroy, _pos, _tex, _scale, _forcedir);
		}
		_pos[1] = 0f;
		c_ef_split[index_destroy].gameObject.SetActive(true);
		c_ef_split[index_destroy].position = _pos + _forcedir * 0.2f;
		c_ef_split[index_destroy].rotation = Quaternion.Euler(Vector3.up * Random.Range(0, 360));
		index_destroy = (index_destroy + 1) % 10;
	}

	/// <summary>从阴影对象池分配一个空闲阴影并绑定到目标怪物，返回池索引。</summary>
	public int CreatShadow(Transform _mon, float _size)
	{
		for (int i = 0; i < 15; i++)
		{
			// 停放在 y > 2 处表示该阴影槽位当前空闲
			if (c_shadow[i].position.y > 2f)
			{
				selectshadow = i;
				break;
			}
		}
		c_shadow[selectshadow].position = Vector3.one * -1f;
		c_shadow[selectshadow].GetComponent<Shadow>().Pickparent(_mon, _size);
		c_shadow[selectshadow].gameObject.SetActive(true);
		return selectshadow;
	}

	/// <summary>按池索引回收指定怪物的地面阴影。</summary>
	public void DestroyShadow(int _index)
	{
		c_shadow[_index].GetComponent<Shadow>().Finish();
	}

	/// <summary>从飘字池取出下一个伤害数字并在指定位置弹出。</summary>
	public void SetDamageNum(Vector3 _pos, short _damage, Vector3 _dir)
	{
		c_damagenum[count_damagenum].GetComponent<DamageNum>().TextOn(_pos, _damage, _dir);
		count_damagenum = (count_damagenum + 1) % 10;
	}

	/// <summary>在受击点同时触发定向飙血特效与随机旋转的命中闪光特效。</summary>
	public void CreatBlood(Vector3 _pos, Vector3 _dir)
	{
		c_ef_blood[index_ef].gameObject.SetActive(true);
		c_ef_blood[index_ef].position = _pos + Vector3.up * 0.05f;
		if (_dir != Vector3.zero)
		{
			c_ef_blood[index_ef].rotation = Quaternion.LookRotation(-_dir);
		}
		c_ef_hit[index_ef].gameObject.SetActive(true);
		c_ef_hit[index_ef].position = _pos + _dir * 0.1f + Vector3.up * 0.05f;
		c_ef_hit[index_ef].rotation = Quaternion.Euler(Vector3.up * Random.Range(0, 360));
		index_ef = (index_ef + 1) % 10;
	}

	/// <summary>仅在受击点触发命中闪光特效（不生成飙血）。</summary>
	public void CreatBlood_Only(Vector3 _pos, Vector3 _dir)
	{
		c_ef_hit[index_ef].gameObject.SetActive(true);
		c_ef_hit[index_ef].position = _pos + _dir * -0.1f + Vector3.up * 0.05f;
		c_ef_hit[index_ef].rotation = Quaternion.Euler(Vector3.up * Random.Range(0, 360));
		index_ef = (index_ef + 1) % 10;
	}

	/// <summary>在指定位置和朝向激活投技/抓取专用的放大飙血特效。</summary>
	public void CreatGrabBlood(Vector3 _pos, Quaternion _dir)
	{
		grab_blood.gameObject.SetActive(true);
		grab_blood.position = _pos;
		grab_blood.rotation = _dir;
	}

	/// <summary>动态构建地面血迹贴花四边形网格，并按 2×2 图集象限索引设置 UV。</summary>
	public Transform SplitOn(int _rnduv)
	{
		Vector2 uvOffset = Vector2.zero;
		switch (_rnduv)
		{
		case 0:
			uvOffset = Vector2.up * 0.5f;
			break;
		case 1:
			uvOffset = Vector2.one * 0.5f;
			break;
		case 2:
			uvOffset = Vector2.zero * 0.5f;
			break;
		case 3:
			uvOffset = Vector2.right * 0.5f;
			break;
		}
		GameObject splitObject = new GameObject("split");
		MeshFilter splitMeshFilter = splitObject.AddComponent<MeshFilter>();
		Mesh splitMesh = new Mesh();
		splitObject.AddComponent<MeshRenderer>();
		float halfSize = Random.Range(0.15f, 0.2f);
		splitMesh.vertices = new Vector3[4]
		{
			new Vector3(0f - halfSize, 0.005f, halfSize),
			new Vector3(halfSize, 0.005f, halfSize),
			new Vector3(0f - halfSize, 0.005f, 0f - halfSize),
			new Vector3(halfSize, 0.005f, 0f - halfSize)
		};
		splitMesh.name = "splitmesh";
		splitMesh.uv = new Vector2[4]
		{
			Vector2.up * 0.5f + uvOffset,
			Vector2.one * 0.5f + uvOffset,
			Vector2.zero + uvOffset,
			Vector2.right * 0.5f + uvOffset
		};
		splitMesh.triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
		splitMesh.RecalculateNormals();
		Renderer splitRenderer = splitObject.GetComponent<Renderer>();
		splitRenderer.receiveShadows = false;
		splitRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		splitRenderer.sharedMaterial = split_material;
		splitRenderer.sharedMaterial.renderQueue = 2002;
		splitMeshFilter.mesh = splitMesh;
		splitObject.AddComponent<Ef_split1>();
		return splitObject.transform;
	}

	/// <summary>方向箭头预留接口（当前版本为空实现）。</summary>
	public void DirectionArrow()
	{
	}

	/// <summary>从血条对象池查找并返回一个处于待命状态（y > 2）的血条。</summary>
	public Transform SetHpbar()
	{
		for (int i = 0; i < 15; i++)
		{
			if (c_hpbar[i].position.y > 2f)
			{
				selecthpbar = c_hpbar[i];
				break;
			}
		}
		return selecthpbar;
	}

	/// <summary>动态构建单位血条四边形网格，并根据是否炮台/友军挂载对应控制脚本与图集 UV。</summary>
	public Transform CreatHpbar(Vector2 _size, bool _turretmode, bool _ally)
	{
		GameObject hpBarObject = new GameObject("hp_bar");
		MeshFilter hpBarMeshFilter = hpBarObject.AddComponent<MeshFilter>();
		Mesh hpBarMesh = new Mesh();
		hpBarObject.AddComponent<MeshRenderer>();
		hpBarMesh.vertices = new Vector3[4]
		{
			new Vector3(0f - _size.x, _size.y, 0f) * 0.5f,
			new Vector3(_size.x, _size.y, 0f) * 0.5f,
			new Vector3(0f - _size.x, 0f - _size.y, -0.02f) * 0.5f,
			new Vector3(_size.x, 0f - _size.y, -0.02f) * 0.5f
		};
		// 敌军血条位于贴图底部（V=0..0.25），友军血条位于顶部（V=0.75..1.0）
		float uvOffsetY = 0f;
		if (_ally)
		{
			uvOffsetY = 0.75f;
		}
		hpBarMesh.uv = new Vector2[4]
		{
			new Vector2(0f, 0.25f + uvOffsetY),
			new Vector2(0.5f, 0.25f + uvOffsetY),
			new Vector2(0f, uvOffsetY),
			new Vector2(0.5f, uvOffsetY)
		};
		Renderer hpBarRenderer = hpBarObject.GetComponent<Renderer>();
		hpBarRenderer.receiveShadows = false;
		hpBarRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		hpBarRenderer.sharedMaterial = hp_bar;
		hpBarMesh.triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
		hpBarMesh.RecalculateNormals();
		hpBarMeshFilter.mesh = hpBarMesh;
		hpBarObject.transform.parent = mytransform;
		if (!_turretmode)
		{
			hpBarObject.AddComponent<Hp_bar>();
		}
		else
		{
			hpBarObject.AddComponent<Hp_bar_fixed>();
		}
		return hpBarObject.transform;
	}

	/// <summary>按千分比概率掷骰生成战场掉落物并更新 4×4 图标 UV（0=金币，1=怒气，2=回血，3=魂，4=勾玉）。</summary>
	public void SetItemBox(int _level, Vector3 _pos)
	{
		if (!infinitymode)
		{
			int dropRoll = Random.Range(0, 1000);
			int itemType = -1;
			if (!story)
			{
				// 概率区间：[0,2)=勾玉0.2%，[2,30)=魂2.8%，[30,70)=回血4%，[70,120)=怒气5%，[120,200)=金币8%，[200,1000)=无掉落
				itemType = ((dropRoll < 2) ? 4 : ((dropRoll < 30) ? 3 : ((dropRoll < 70) ? 2 : ((dropRoll < 120) ? 1 : ((dropRoll >= 200) ? (-1) : 0)))));
			}
			if (itemType >= 0)
			{
				int atlasCol = itemType % 4;
				int atlasRow = itemType / 4;
				Vector2 uvOrigin = new Vector2((float)atlasCol * 0.25f, 0.75f - (float)atlasRow * 0.25f);
				m_item[count_item].uv = new Vector2[4]
				{
					uvOrigin + Vector2.up * 0.25f,
					uvOrigin + Vector2.one * 0.25f,
					uvOrigin,
					uvOrigin + Vector2.right * 0.25f
				};
				_pos[0] = Mathf.Clamp(_pos[0], 0f - limit_x, limit_x);
				_pos[2] = Mathf.Clamp(_pos[2], limit_y_b, limit_y_f);
				c_item[count_item].position = _pos + Vector3.up * 0.1f;
				c_item[count_item].GetComponent<Itemdrop>().Whatsindex(itemType, _level);
				c_item[count_item].gameObject.SetActive(true);
				count_item = (count_item + 1) % 10;
			}
		}
	}

	/// <summary>动态构建单个可拾取掉落物的网格、球形触发器与 <see cref="Itemdrop"/> 组件并登记到对象池。</summary>
	public Transform CreatItemBox()
	{
		GameObject itemBoxObject = new GameObject("itemBox");
		MeshFilter itemMeshFilter = itemBoxObject.AddComponent<MeshFilter>();
		Mesh itemMesh = new Mesh();
		itemBoxObject.AddComponent<MeshRenderer>();
		itemMesh.vertices = new Vector3[4]
		{
			new Vector3(-0.035f, 0.05f, 0.05f),
			new Vector3(0.035f, 0.05f, 0.05f),
			Vector3.right * -0.035f,
			Vector3.right * 0.035f
		};
		itemMesh.uv = new Vector2[4]
		{
			Vector2.up,
			Vector2.one,
			Vector2.zero,
			Vector2.right
		};
		Renderer itemRenderer = itemBoxObject.GetComponent<Renderer>();
		itemRenderer.receiveShadows = false;
		itemRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		itemRenderer.sharedMaterial = item_material;
		SphereCollider pickupCollider = itemBoxObject.AddComponent<SphereCollider>();
		pickupCollider.radius = 0.08f;
		pickupCollider.enabled = false;
		pickupCollider.isTrigger = true;
		itemMesh.triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
		itemMesh.RecalculateNormals();
		itemMeshFilter.mesh = itemMesh;
		m_item[count_item] = itemMesh;
		count_item++;
		itemBoxObject.transform.parent = mytransform;
		itemBoxObject.layer = 13; // 掉落物专用物理层
		itemBoxObject.AddComponent<Itemdrop>();
		return itemBoxObject.transform;
	}
}
