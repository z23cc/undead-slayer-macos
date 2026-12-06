using UnityEngine;

/// <summary>
/// 战斗内技能栏与宠物技能 HUD 管理器，负责生成技能/宠物/暂停/低 SP 提示图标、同步冷却与灵魂石就绪状态以及控制图标栏滑入滑出。
/// </summary>
public class Icon_Skill : MonoBehaviour
{
	private const int MAXSLOT = 5;

	private const int MAXPET = 2;

	public Transform ef_activeskill;

	public Transform pack;

	public Transform icon_pet_folder;

	private Transform mytransform;

	private Transform icon_pause;

	private MakeUI script_pack;

	private int soulamount;

	private float[] _duration = new float[2];

	private int[] cur_skill_grade = new int[5];

	private int[] pet_activeskill = new int[2];

	private int[] pet_passiveskill = new int[2];

	private int[] pet_hunger = new int[2];

	private int[] skill_slot = new int[5];

	private float[] skill_colltime = new float[5];

	private short[] skill_soulcost = new short[6];

	public int[] isskillready = new int[6] { 1, 1, 1, 1, 1, 1 };

	public bool[] ispetready = new bool[2];

	private int[] skill_use = new int[5];

	private int[] pet_skill_use = new int[2];

	private Transform[] clone_skillicon = new Transform[5];

	private Transform[] clone_peticon = new Transform[2];

	private Transform[] clone_fillbox = new Transform[6];

	private Transform icon_shortsp;

	private Vector3 skill_iconpos = new Vector3(1.4f, 2.6f, 2f);

	private Vector3 movepos = Vector3.right * 0.3f;

	private Vector3 pet_iconpos = new Vector3(-1.4f, 2f, 2f);

	private float duration_delay;

	private bool timereduce;

	private bool generalskill_exist;

	private int currentpetskill;

	public bool move_icon_skill;

	public bool move_icon_pet;

	private int current_costume;

	private Cha_Control script_cha;

	/// <summary>读取技能等级、快捷槽配置、宠物状态及当前防具槽位，并缓存 UI 构建器与主角脚本。</summary>
	private void Awake()
	{
		mytransform = base.transform;
		cur_skill_grade = PlayerPrefsX.GetIntArray(SaveKeys.SkillGrades);
		pet_activeskill = PlayerPrefsX.GetIntArray(SaveKeys.PetActiveSkillLevels);
		pet_passiveskill = PlayerPrefsX.GetIntArray(SaveKeys.PetPassiveSkillLevels);
		pet_hunger = PlayerPrefsX.GetIntArray(SaveKeys.PetHunger);
		skill_slot = PlayerPrefsX.GetIntArray("skill_slot");
		script_pack = pack.GetComponent<MakeUI>();
		script_cha = GameObject.FindWithTag("Player").GetComponent<Cha_Control>();
		current_costume = Crypto.Load_int_key(SaveKeys.EquippedArmorSlotIndex);
	}

	/// <summary>生成已装备主角技能图标、宠物技能图标、暂停按钮与低气力警示图标，并向主角同步宠物技能数值。</summary>
	private void Start()
	{
		DB_PetSkill petSkillDb = GameObject.FindWithTag("ui").GetComponent<DB_PetSkill>();
		DB_Skill skillDb = GameObject.FindWithTag("ui").GetComponent<DB_Skill>();
		for (int i = 0; i < 5; i++)
		{
			if (skill_slot[i] >= 0)
			{
				skill_colltime[i] = skillDb.ss[skill_slot[i], cur_skill_grade[skill_slot[i]]]._cooltime;
				// 15 号时装/装备槽位特权：技能不消耗灵魂石（soulcost 保持为 0）
				if (current_costume != 15)
				{
					skill_soulcost[i] = skillDb.ss[skill_slot[i], cur_skill_grade[skill_slot[i]]]._soulprice;
				}
				// 技能图标在 8x8 图集中的左下角 UV 坐标（每格 1/8 = 0.125）
				Vector2 skillIconUvMin = new Vector2(0.125f * (float)(skill_slot[i] % 8), 0.125f * (float)(skill_slot[i] / 8));
				clone_skillicon[i] = script_pack.CreatCustomPlane(Vector2.one * 0.16f, 0.15f, skill_iconpos, skillIconUvMin, skillIconUvMin + Vector2.one * 0.125f, "skill_icon", "Icon_Skill_p", 0f, 1);
				clone_fillbox[i] = script_pack.CreatCustomPlane(Vector2.one * 0.16f, 0f, skill_iconpos - Vector3.forward * 0.5f, new Vector2(0.625f, 0.25f), new Vector2(0.6875f, 0.3125f), "fillbox_skill", "Icon_FillBox", 0f, 1);
				clone_skillicon[i].GetComponent<Icon_Skill_p>().SkillKind(i, skill_slot[i], false, skill_soulcost[i]);
				clone_fillbox[i].GetComponent<Icon_FillBox>().SkillKind(i, skill_colltime[i]);
				skill_iconpos -= Vector3.up * 0.32f;
			}
		}
		for (int j = 0; j < 2; j++)
		{
			_duration[j] = petSkillDb.ps[j, pet_activeskill[j]]._duration;
			Vector2 petIconUvMin = new Vector2(0.75f + 0.125f * (float)j, 0.25f);
			clone_peticon[j] = script_pack.CreatCustomPlane(Vector2.one * 0.16f, 0.15f, Vector3.one * 9f, petIconUvMin, petIconUvMin + Vector2.one * 0.125f, "pet_icon", "Icon_Skill_p", 0f, 2);
			clone_peticon[j].GetComponent<Icon_Skill_p>().SkillKind(0, j, true, 0);
		}
		icon_pause = script_pack.CreatCustomPlane(Vector2.one * 0.16f, 0.15f, new Vector3(1.38f, 2.9f, 2f), new Vector2(0.625f, 0.75f), new Vector2(0.75f, 0.875f), "icon_pause", "Icon_Skill_p", 0f, 0);
		icon_pause.GetComponent<Icon_Skill_p>().ThisisPause();
		icon_shortsp = script_pack.CreatCustomPlane(Vector2.one * 0.25f, 0f, new Vector3(-1.37f, 2.5f, 1.8f), new Vector2(0.625f, 0.625f), new Vector2(0.75f, 0.75f), "icon_shortsp", null, 0f, 0);
		icon_shortsp.gameObject.SetActive(false);
		script_cha.SetPetSkillLV(petSkillDb.ps[1, pet_passiveskill[1]]._passive, petSkillDb.ps[0, pet_activeskill[0]]._attackpoint, petSkillDb.ps[1, pet_activeskill[1]]._attackpoint);
		skill_use = PlayerPrefsX.GetIntArray("skill_use");
		pet_skill_use = PlayerPrefsX.GetIntArray("pet_skill_use");
		PetSkill_Generation();
	}

	/// <summary>在槽位 5 初始化出战副将绝杀技的冷却遮罩与灵魂石消耗。</summary>
	public void Set_General(short _soulcost, float _cooltime, short _generalkind)
	{
		clone_fillbox[5] = script_pack.CreatCustomPlane(Vector2.one * 0.16f, 0f, Vector3.one * 5f, new Vector2(0.625f, 0.25f), new Vector2(0.6875f, 0.3125f), "fillbox_skill", "Icon_FillBox", 0f, 0);
		clone_fillbox[5].GetComponent<Icon_FillBox>().SkillKind(5, _cooltime);
		skill_soulcost[5] = _soulcost;
		generalskill_exist = true;
	}

	/// <summary>副将释放绝杀技后重置槽位 5 的就绪状态与冷却进度条。</summary>
	public void ResetCooltime_general()
	{
		isskillready[5] = 0;
		clone_fillbox[5].GetComponent<Icon_FillBox>().ResetScale();
	}

	/// <summary>当剩余气力 SP 低于 10 时显示低气力警告图标，否则隐藏。</summary>
	public void ShortSp(float _sp)
	{
		if (_sp >= 10f)
		{
			icon_shortsp.gameObject.SetActive(false);
		}
		else
		{
			icon_shortsp.gameObject.SetActive(true);
		}
	}

	/// <summary>主角释放指定槽位技能后累加使用次数并重置冷却遮罩。</summary>
	public void ResetCooltime_skill(int _currentslot)
	{
		skill_use[skill_slot[_currentslot]]++;
		isskillready[_currentslot] = 0;
		clone_fillbox[_currentslot].GetComponent<Icon_FillBox>().ResetScale();
	}

	/// <summary>冷却结束回调：按当前灵魂石余额将槽位标记为可释放（2）或灵魂石不足（1）。</summary>
	public void Skill_Possible(int _index)
	{
		if (skill_soulcost[_index] <= soulamount)
		{
			isskillready[_index] = 2;
			return;
		}
		isskillready[_index] = 1;
		clone_fillbox[_index].GetComponent<Icon_FillBox>().SoulLack();
	}

	/// <summary>灵魂石数量变更时刷新全部 6 个技能槽（含槽位 5 副将技能）的可用状态与高亮表现。</summary>
	public void SoulMeasure(int _soul)
	{
		soulamount = _soul;
		// isskillready 状态值：0=冷却中，1=冷却完毕但灵魂石不足，2=可释放
		for (int i = 0; i < 6; i++)
		{
			if (isskillready[i] > 0)
			{
				if (skill_soulcost[i] <= soulamount)
				{
					isskillready[i] = 2;
					clone_fillbox[i].GetComponent<Icon_FillBox>().SoulFull();
				}
				else
				{
					isskillready[i] = 1;
					clone_fillbox[i].GetComponent<Icon_FillBox>().SoulLack();
				}
			}
		}
	}

	/// <summary>按宠物当前饱食度依次排列并激活可用的宠物技能图标。</summary>
	public void PetSkill_Generation()
	{
		int activePetSlotIndex = 0;
		for (int i = 0; i < 2; i++)
		{
			if (pet_hunger[i] > 0)
			{
				clone_peticon[i].position = pet_iconpos + Vector3.up * -0.32f * activePetSlotIndex + icon_pet_folder.position;
				ispetready[i] = true;
				activePetSlotIndex++;
			}
		}
	}

	/// <summary>在被点击的技能图标前方播放旋转光效。</summary>
	public void Ef_SkillUse(Vector3 useiconpos)
	{
		ef_activeskill.position = useiconpos - Vector3.forward * 1.2f;
		ef_activeskill.GetComponent<Ef_twirl>().TwirlOn(4, 4, 20, false);
	}

	/// <summary>激活第 i 只宠物的主动技能：扣除 1 点饱食度并保存、移出图标并启动持续时间倒计时。</summary>
	public void Duration_reduce(int i)
	{
		pet_skill_use[i]++;
		ispetready[i] = false;
		timereduce = true;
		clone_peticon[i].position = Vector3.one * 9f;
		currentpetskill = i;
		pet_hunger[i]--;
		PlayerPrefsX.SetIntArray(SaveKeys.PetHunger, pet_hunger);
	}

	/// <summary>供 PC 键盘快捷键（1~5）触发对应槽位主角技能。</summary>
	public bool TriggerSkillSlot(int slotIndex)
	{
		if (slotIndex < 0 || slotIndex >= 5 || clone_skillicon[slotIndex] == null)
		{
			return false;
		}
		Icon_Skill_p icon = clone_skillicon[slotIndex].GetComponent<Icon_Skill_p>();
		return icon != null && icon.SkillColliderOn();
	}

	/// <summary>供 PC 键盘快捷键（R/F）触发对应槽位宠物技能。</summary>
	public bool TriggerPetSlot(int petIndex)
	{
		if (petIndex < 0 || petIndex >= 2 || clone_peticon[petIndex] == null)
		{
			return false;
		}
		Icon_Skill_p icon = clone_peticon[petIndex].GetComponent<Icon_Skill_p>();
		return icon != null && icon.SkillColliderOn();
	}

	/// <summary>将本局主角与宠物技能累计使用次数持久化写入存档。</summary>
	public void SaveSkillUse()
	{
		PlayerPrefsX.SetIntArray("skill_use", skill_use);
		PlayerPrefsX.SetIntArray("pet_skill_use", pet_skill_use);
	}

	/// <summary>控制右侧主角技能栏是否向外侧滑出隐藏。</summary>
	public void SkillIcon_Move(bool _move)
	{
		move_icon_skill = _move;
	}

	/// <summary>控制左侧宠物技能栏是否向外侧滑出隐藏。</summary>
	public void PetIcon_Move(bool _move)
	{
		move_icon_pet = _move;
	}

	/// <summary>副将阵亡时关闭低气力警示图标。</summary>
	public void GeneralDead()
	{
		icon_shortsp.gameObject.SetActive(false);
	}

	/// <summary>在副将上场/退场时切换副将技能冷却遮罩的屏幕位置。</summary>
	public void GeneralSkillFillbox(bool _active)
	{
		if (generalskill_exist)
		{
			if (!_active)
			{
				clone_fillbox[5].position = Vector3.one * 5f;
			}
			else
			{
				clone_fillbox[5].position = new Vector3(1.39f + ScreenAdapter.BattleHudEdgeShift, 2.45f, 1.5f);
			}
		}
	}

	/// <summary>推进宠物技能持续时间计时器，并平滑插值主角与宠物技能图标栏的显隐位移（自适应宽屏贴边偏移）。</summary>
	private void Update()
	{
		if (timereduce)
		{
			duration_delay += Time.deltaTime;
			if (duration_delay >= _duration[currentpetskill])
			{
				duration_delay = 0f;
				timereduce = false;
				script_cha.PetSkillFinish(currentpetskill);
			}
		}
		float edgeShift = ScreenAdapter.BattleHudEdgeShift;
		Vector3 skillBasePos = Vector3.right * edgeShift;
		Vector3 petBasePos = Vector3.left * edgeShift;
		if (move_icon_skill)
		{
			mytransform.position = Vector3.Lerp(mytransform.position, skillBasePos + movepos, Time.deltaTime * 9f);
		}
		else
		{
			mytransform.position = Vector3.Lerp(mytransform.position, skillBasePos, Time.deltaTime * 12f);
		}
		if (move_icon_pet)
		{
			icon_pet_folder.position = Vector3.Lerp(icon_pet_folder.position, petBasePos - movepos, Time.deltaTime * 9f);
		}
		else
		{
			icon_pet_folder.position = Vector3.Lerp(icon_pet_folder.position, petBasePos, Time.deltaTime * 12f);
		}
	}
}
