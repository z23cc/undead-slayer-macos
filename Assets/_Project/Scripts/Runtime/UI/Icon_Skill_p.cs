using UnityEngine;

/// <summary>
/// 战斗内 3D 技能与功能图标的点击响应组件，挂载于主角技能槽、副将召唤/副将技、宠物技能及暂停按钮平面上。
/// </summary>
public class Icon_Skill_p : MonoBehaviour
{
	private UI_Ingame script_IngameUI;

	private Cha_Skill script_chaskill;

	private Icon_Skill script_skillcontrol;

	private int currentSkill = -1;

	private int slotindex;

	private int soulcost = 1;

	private int isskillready;

	private bool ispetready;

	private bool pause;

	public bool general;

	public bool g_skill;

	private bool thisispet;

	private bool clickon;

	/// <summary>
	/// 缓存主角技能、技能图标管理与战斗界面控制器引用。
	/// </summary>
	private void Start()
	{
		script_chaskill = GameObject.FindWithTag("Player").GetComponent<Cha_Skill>();
		script_skillcontrol = GameObject.FindWithTag("icon_skill").GetComponent<Icon_Skill>();
		script_IngameUI = GameObject.FindWithTag("ui").GetComponent<UI_Ingame>();
	}

	/// <summary>
	/// 配置当前图标绑定的快捷槽索引、技能或宠物类型索引、是否为宠物图标以及施放所需灵力消耗。
	/// </summary>
	public void SkillKind(int _slotindex, int _kind, bool _ispet, short _soulcost)
	{
		slotindex = _slotindex;
		currentSkill = _kind;
		thisispet = _ispet;
		soulcost = _soulcost;
	}

	public bool IsPauseIcon
	{
		get { return pause; }
	}

	/// <summary>
	/// 将当前图标标记为战斗暂停按钮。
	/// </summary>
	public void ThisisPause()
	{
		pause = true;
	}

	/// <summary>
	/// 响应射线点击事件：按图标类型分派副将召唤、副将技、暂停、主角技能或宠物技能，返回本次点击是否成功触发。
	/// </summary>
	public bool SkillColliderOn()
	{
		clickon = false;
		if (general)
		{
			clickon = script_IngameUI.CallGeneral(0);
		}
		else if (g_skill)
		{
			// 槽位索引 5 对应副将技；状态 2 表示冷却完成且灵力充足
			isskillready = script_skillcontrol.isskillready[5];
			if (isskillready == 2)
			{
				script_chaskill.SkillOn(currentSkill, true);
				script_skillcontrol.ResetCooltime_general();
				script_IngameUI.GainSoul(-soulcost);
				clickon = true;
			}
		}
		else if (pause)
		{
			script_IngameUI.PauseOn();
		}
		else if (!thisispet)
		{
			// 技能栏图标正处于滑入/滑出位移动画时忽略点击
			if (script_skillcontrol.move_icon_skill)
			{
				return clickon;
			}
			// 状态 2 表示冷却结束且灵力足够施放
			isskillready = script_skillcontrol.isskillready[slotindex];
			if (isskillready == 2)
			{
				script_skillcontrol.Ef_SkillUse(base.transform.position);
				script_skillcontrol.ResetCooltime_skill(slotindex);
				script_IngameUI.GainSoul(-soulcost);
				script_chaskill.SkillOn(currentSkill, false);
				clickon = true;
			}
		}
		else
		{
			// 宠物图标正处于位移动画时忽略点击
			if (script_skillcontrol.move_icon_pet)
			{
				return clickon;
			}
			ispetready = script_skillcontrol.ispetready[currentSkill];
			if (ispetready)
			{
				script_skillcontrol.Ef_SkillUse(base.transform.position);
				script_skillcontrol.Duration_reduce(currentSkill);
				script_chaskill.PetSkillOn(currentSkill);
				clickon = true;
			}
		}
		return clickon;
	}
}
