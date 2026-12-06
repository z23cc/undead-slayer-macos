using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 战斗场景主角与出战副将的核心控制器。
/// 负责触控移动、双击翻滚、滑屏擒拿、长按蓄力 EX 连招、6 种武器流派普通连段、副将切换、战马/飞鹰宠物状态机，以及受击、格挡与装备特效结算。
/// </summary>
public class Cha_Control : MonoBehaviour, IDamageable, ILoadingFinishListener
{
	private Quaternion rotate;

	private Vector3 directionVector;

	private Vector3 tempdir;

	private Vector3 attackVector;

	private Vector3 chapos;

	private Vector3 arrowpos;

	private float magnitude_attackdir;

	private float combotime;

	private float speedfactor = 7f;

	private float dubbleclick = 1f;

	private int curruntattack;

	private int currentPet;

	private int autorate;

	private int attack_horse;

	private int attack_eagle;

	private int damage;

	private int special_kind = -2;

	private int special_kind_origin = -2;

	private int special_amount;

	private int guard_break;

	private int battlestyle;

	private bool isplaycha;

	private bool storyrun;

	private bool exstart;

	private bool grabstart;

	private float pressdelay;

	private float fogdelay = 0.15f;

	private float expboost = 1f;

	private float itemboolst = 1f;

	public Transform screen_effect;

	public bool rideon;

	/// <summary>
	/// 角色行为状态码，供输入判定与敌人 AI 共用：
	/// -1=受击/弹刀/闪避硬直；0=待机；1=行走；2=奔跑；3=长跑冲刺蓄力；5=换将完成；11~13=普攻连段；17=未对准目标；19=冲刺斩/蓄力起手；
	/// 53=翻滚或擒拿突进（&gt;50免疫受击）；100~103=换将与EX连招；110~114=技能与擒拿处决；151=跳斩滞空；
	/// 180~214=宠物骑乘与飞鹰状态；222=旋风斩；300=锁定控制；500=死亡。
	/// </summary>
	public int chamovestat;

	public int maxatk;

	public int defence;

	public int hitrate;

	public int vitality;

	public int evasion;

	public int minatk;

	public int endurance;

	public int critical;

	public int resist;

	public int atk;

	private int hp;

	private int cha_hp;

	private int cha_maxhp;

	private int maxhp;

	public int g_hp;

	private short g_maxhp;

	private short general_kind;

	private short general_weapon;

	public short g_atk;

	private short g_def;

	private float g_atkspd;

	public float sp;

	private float atkspd;

	private float atkspd_origin;

	private int origin_maxattack;

	private int origin_minattack;

	private int origin_hitrate;

	private int origin_defence;

	private int origin_endurance;

	private int hpplus;

	private int cur_weapon;

	public float maxsp;

	public Transform shadow;

	public Transform ef_arrow_multy;

	public Transform ef_arrow_single;

	public Transform pt_heal;

	public Transform pt_rising;

	public Transform ef_riseattack;

	private float weaponweight = 2f;

	private float movespeed;

	private float movespeed_origin = 0.48f;

	private float longdash;

	public float limit_x = 2.65f;

	public float limit_y_b = -2.6f;

	public float limit_y_f = 2.5f;

	public int level;

	public float exp;

	public AudioClip[] yell = new AudioClip[3];

	public AudioClip[] skillyell = new AudioClip[2];

	private AudioClip[] g_yell = new AudioClip[2];

	private AudioClip[] g_skillyell = new AudioClip[2];

	public AudioClip footstep;

	public AudioClip snd_getitem;

	public AudioClip boom;

	public AudioClip snd_dodge;

	public AudioClip snd_swing;

	public AudioClip snd_skillstart;

	public AudioClip snd_riseattack;

	public Camera guicam;

	private Transform ef_swing1;

	private Transform ef_swing2;

	private Transform ef_swingex1;

	private Transform ef_swingex2;

	private AudioSource myaudio;

	private Collider mapcollider;

	private bool general;

	public Transform dummy_weapon;

	public Transform ef_blur;

	public Transform txtef;

	public Transform ef_block;

	public Transform ef_blockbreak;

	public Transform dummy_general;

	public Transform ef_punch;

	public Transform ef_firesplash;

	public Transform guide_circle;

	public Transform ef_super;

	public Transform magicspear;

	private Cha_Weapon script_weapon;

	private Cam_Move script_cam;

	private Bullet_punch script_punch;

	private Txt_effect script_txtef;

	private Ef_swing1 script_swing;

	private Ef_swing1 script_swing_sub;

	private Ef_swing1 script_swingex1;

	private Ef_swing1 script_swingex2;

	private Ef_twirl script_getitem;

	private Cha_Skill script_skill;

	private Ef_swing1 script_thrust;

	private Ef_splash script_splash;

	private Ef_rotfog script_rotfog;

	private Pet_eagle script_eagle;

	private Pet_horse script_horse;

	private SoundEf_slash script_sound;

	private UI_Ingame script_ui;

	private UI_Ingame_story script_ui_story;

	private bool isinvincibility;

	private float delay_invincibility;

	private float target_invincibility;

	private bool grab_ing;

	private bool pet_ing;

	private bool skill_ing;

	private float commendDelay;

	private bool helper;

	private bool story_scene;

	private bool change_cha;

	public Transform pet_eagle;

	public Transform pet_horse;

	private int nowstep;

	private int nowthrust;

	public Transform ef_splash;

	public Transform ef_stepfog;

	public Transform ef_thrustfog;

	public Transform ef_rotfog;

	private Transform[] c_stepfog = new Transform[4];

	private Transform[] c_thrustfog = new Transform[4];

	private Transform bip01;

	private Transform targetenemy;

	private Transform mytransform;

	private Camera mainCam;

	private Vector3 currentTouchPos;

	private Vector3 prevPoint;

	private Vector3 targetpos = Vector3.zero;

	private Vector3 collider_center;

	private Vector3 collider_dodge;

	private Vector3 collider_fly;

	private Vector3 collider_horse;

	private float collider_radius;

	private Rigidbody myrigidbody;

	private SphereCollider mycollider;

	private AnimationState clone_ride;

	private AnimationState grabfinish;

	private AnimationState impact;

	private AnimationState tempani;

	private AnimationState temp_fly;

	private AnimationState temp_attack;

	private Animation myanimation;

	private RaycastHit casthit;

	private Ray ray;

	private float attackDot;

	private float magnitude_temp;

	private float spplus_amount;

	private bool keydown;

	private bool savetouchposition;

	private bool skillicondown;

	private bool gamepadChargeTriggered;

	public bool life = true;

	public bool IsGamepadControllable
	{
		get { return isplaycha && life && chamovestat != 500; }
	}

	public bool IsGeneralActive
	{
		get { return general; }
	}

	public bool CanGamepadDodge
	{
		get
		{
			float cost = weaponweight * 2f * RogueliteBoons.GetDodgeSpMultiplier();
			return chamovestat < 50 && chamovestat >= 0 && sp >= cost;
		}
	}

	public bool CanGamepadCharge
	{
		get { return !general && chamovestat < 19; }
	}

	public bool CanGamepadGrab
	{
		get { return !general && !grabstart && chamovestat < 19 && sp >= 50f; }
	}

	public bool IsExQteActive
	{
		get
		{
			if (general || myanimation == null)
			{
				return false;
			}
			return (myanimation.IsPlaying("attackex2_impact") || myanimation.IsPlaying("attackex1_impact"))
				&& commendDelay > 0.3f && commendDelay < 0.7f;
		}
	}

	public float HpRatio
	{
		get { return (maxhp > 0) ? Mathf.Clamp01((float)hp / (float)maxhp) : 1f; }
	}

	private void OnEnable()
	{
		VirtualGamepad.RegisterHero(this);
		CombatEnhancements.RegisterHero(this);
	}

	private void OnDisable()
	{
		VirtualGamepad.UnregisterHero(this);
		CombatEnhancements.UnregisterHero(this);
	}

	/// <summary>
	/// 供 PC 键盘快捷键（1~5 技能、Q 切换副将、R/F 召唤战宠）直接触发战斗技能与副将操作。
	/// </summary>
	public void TriggerDesktopSkill(int slotIndex)
	{
		if (!IsGamepadControllable || chamovestat >= 100)
		{
			return;
		}
		if (VirtualGamepad.HasValidMouseAim && mytransform != null)
		{
			mytransform.rotation = Quaternion.LookRotation(VirtualGamepad.MouseAimDirection);
		}
		// 副将出战时按 1 键自动施放副将绝杀技
		if (general && slotIndex == 0)
		{
			Icon_Skill_p[] icons = Object.FindObjectsByType<Icon_Skill_p>();
			for (int i = 0; i < icons.Length; i++)
			{
				if (icons[i] != null && icons[i].g_skill && icons[i].SkillColliderOn())
				{
					mycollider.enabled = false;
					CancelAtk();
					return;
				}
			}
			return;
		}
		GameObject skillObj = GameObject.FindWithTag("icon_skill");
		if (skillObj == null)
		{
			return;
		}
		Icon_Skill iconSkill = skillObj.GetComponent<Icon_Skill>();
		if (iconSkill != null && iconSkill.TriggerSkillSlot(slotIndex))
		{
			mycollider.enabled = false;
			CancelAtk();
		}
	}

	public void TriggerDesktopPet(int petIndex)
	{
		if (!IsGamepadControllable || chamovestat >= 100 || general)
		{
			return;
		}
		GameObject skillObj = GameObject.FindWithTag("icon_skill");
		if (skillObj == null)
		{
			return;
		}
		Icon_Skill iconSkill = skillObj.GetComponent<Icon_Skill>();
		if (iconSkill != null && iconSkill.TriggerPetSlot(petIndex))
		{
			mycollider.enabled = false;
			CancelAtk();
		}
	}

	public void TriggerDesktopGeneralSwitch()
	{
		if (!IsGamepadControllable || chamovestat >= 100 || story_scene || script_ui == null)
		{
			return;
		}
		bool switched;
		if (CombatEnhancements.IsInAssistCounterWindow)
		{
			switched = script_ui.CallGeneralAssistCounter();
			if (switched)
			{
				Invincibility(1.2f);
			}
		}
		else
		{
			switched = script_ui.CallGeneral(0);
		}
		if (switched)
		{
			mycollider.enabled = false;
			CancelAtk();
		}
	}

	/// <summary>
	/// 供 PC 快捷键（默认 Tab）在战斗中循环切换背包内已拥有的武器，实时刷新武器模型、攻击流派动画、面板数值与词条。
	/// </summary>
	public void TriggerDesktopWeaponSwap()
	{
		if (!IsGamepadControllable || story_scene || general || rideon || pet_ing || grab_ing || skill_ing || change_cha)
		{
			return;
		}
		if (chamovestat < 0 || chamovestat >= 50)
		{
			return;
		}
		int[] weaponSeeds = PlayerPrefsX.GetIntArray(SaveKeys.WeaponSeeds);
		int[] unlockedSpecials = PlayerPrefsX.GetIntArray(SaveKeys.UnlockedWeapons);
		int[] enhanceLevels = PlayerPrefsX.GetIntArray(SaveKeys.WeaponEnhanceLevels);
		CombatEnhancements.DecodedWeapon nextWeapon;
		int lang = PlayerPrefs.GetInt("language", 1);
		if (!CombatEnhancements.TryFindNextOwnedWeapon(cur_weapon, weaponSeeds, unlockedSpecials, enhanceLevels, out nextWeapon))
		{
			CombatEnhancements.ShowToast(
				(lang == 1) ? "背包中仅持有 1 把武器，无法切换" : "Only 1 weapon owned in bag",
				new Color(0.85f, 0.85f, 0.88f, 1f),
				1.1f
			);
			return;
		}

		CancelAtk();
		ResetPower();
		cur_weapon = nextWeapon.slotIndex;
		weapon_kind = nextWeapon.weaponKind;

		int newMaxAtk = nextWeapon.maxAtk;
		int newMinAtk = nextWeapon.minAtk;
		float newAtkSpd = nextWeapon.atkSpd;
		if (accessory != null && accessory.Length >= 6)
		{
			if (accessory[0] > 0)
			{
				newMaxAtk = (int)((float)newMaxAtk * 1.1f);
				newMinAtk = (int)((float)newMinAtk * 1.1f);
			}
			if (accessory[5] > 0)
			{
				newAtkSpd += 0.02f;
			}
		}
		if (selequip_special == 3)
		{
			newAtkSpd += 0.005f + (float)selequip_grade * 0.005f;
		}

		maxatk = newMaxAtk;
		minatk = newMinAtk;
		origin_maxattack = newMaxAtk;
		origin_minattack = newMinAtk;
		atkspd = newAtkSpd;
		atkspd_origin = newAtkSpd;

		// 重置并重新应用新武器词条
		guard_break = 0;
		skillboost = 1f;
		int cappedGrade = (nextWeapon.slotIndex >= 6) ? nextWeapon.grade : Mathf.Min(nextWeapon.grade, 3);
		int gradeAndSpecial = cappedGrade * 10 + nextWeapon.specialKind;
		if (gradeAndSpecial >= 20)
		{
			special_kind = gradeAndSpecial % 10;
			special_kind_origin = special_kind;
			special_amount = gradeAndSpecial / 10;
		}
		else
		{
			special_kind = -1;
			special_kind_origin = -1;
			special_amount = 0;
		}
		Weapon_Special();
		script_skill.SetBaseDamage((float)maxatk * skillboost);
		script_weapon.EquipInHandRuntime(weapon_kind, nextWeapon.meshKind);
		ChangeCharacter(weapon_kind);
		myanimation.CrossFade("idle");

		// 同步持久化当前装备武器，确保战后铁匠铺与存档一致
		Crypto.Save_int_key(SaveKeys.EquippedWeaponSlotIndex, cur_weapon);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponKindAndMesh, nextWeapon.meshKind + weapon_kind * 100);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, nextWeapon.maxAtk);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, nextWeapon.minAtk);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponAtkSpeedX100, (int)(nextWeapon.atkSpd * 100f));
		Crypto.Save_int_key(SaveKeys.EquippedWeaponGradeAndSpecial, gradeAndSpecial);

		myaudio.PlayOneShot(snd_skillstart);
		CombatEnhancements.NotifyWeaponSwapped();
		RogueliteBoons.TriggerWeaponSwapDuo(this, Mathf.Max(atk, 20));
		string wpName = (lang == 1) ? nextWeapon.nameZh : nextWeapon.nameEn;
		string kindLabel = CombatEnhancements.GetWeaponKindLabel(weapon_kind, lang);
		string enhStr = (nextWeapon.enhanceBonus > 0) ? (" +" + nextWeapon.enhanceBonus) : string.Empty;
		CombatEnhancements.ShowToast(
			((lang == 1) ? "切换武器：" : "Swapped: ") + wpName + enhStr + " (" + kindLabel + ")",
			new Color(0.55f, 0.92f, 1.0f, 1f),
			1.4f
		);
	}

	/// <summary>按最大生命比例回复主角生命（供战魂赐福嗜血/连击回血调用）。</summary>
	public void HealPercent(float ratio)
	{
		if (!life || ratio <= 0f)
		{
			return;
		}
		int healAmount = Mathf.Max(1, Mathf.RoundToInt(cha_maxhp * ratio));
		cha_hp = Mathf.Min(cha_maxhp, cha_hp + healAmount);
		if (!general)
		{
			hp = cha_hp;
			if (script_ui != null)
			{
				script_ui.StatUpdate_hp(hp, maxhp);
			}
		}
	}

	/// <summary>立即应用所选战魂赐福的即时属性增益（如不动如山增血、踏风疾行增速）。</summary>
	public void ApplyBoonImmediateEffect(RogueliteBoons.BoonId boonId)
	{
		if (boonId == RogueliteBoons.BoonId.IronWill)
		{
			int bonusHp = Mathf.Max(15, Mathf.RoundToInt(cha_maxhp * 0.18f));
			cha_maxhp += bonusHp;
			cha_hp = Mathf.Min(cha_maxhp, cha_hp + bonusHp);
			if (!general)
			{
				maxhp = cha_maxhp;
				hp = cha_hp;
				if (script_ui != null)
				{
					script_ui.StatUpdate_hp(hp, maxhp);
				}
			}
		}
		else if (boonId == RogueliteBoons.BoonId.WindStep)
		{
			MoveSpeedUp(Mathf.Min(0.72f, movespeed_origin * 1.15f));
		}
	}

	/// <summary>名将连战波次间为主角恢复生命、SP 与少量魂石。</summary>
	public void HealForBossRush(float hpRatio, float spBonus, float soulBonus)
	{
		if (!life)
		{
			return;
		}
		int healAmount = Mathf.Max(1, Mathf.RoundToInt(cha_maxhp * hpRatio));
		cha_hp = Mathf.Min(cha_maxhp, cha_hp + healAmount);
		if (!general)
		{
			hp = cha_hp;
			if (script_ui != null)
			{
				script_ui.StatUpdate_hp(hp, maxhp);
			}
		}
		Spcharge(spBonus);
		if (script_ui != null && soulBonus > 0f)
		{
			script_ui.GainSoul(soulBonus);
		}
	}

	/// <summary>
	/// 供 macOS 键鼠模式透传检测 3D HUD 图标点击（技能槽、副将切换、副将技、宠物技、暂停键）。
	/// 命中任意 HUD 图标即返回 true，避免点击图标时触发额外操作。
	/// </summary>
	public bool TryTriggerHudIconAt(Vector2 screenPos)
	{
		if (guicam == null || !guicam.pixelRect.Contains(screenPos))
		{
			return false;
		}
		Ray uiRay = guicam.ScreenPointToRay(screenPos);
		if (Physics.Raycast(uiRay, out RaycastHit uiHit, 4f))
		{
			Icon_Skill_p iconSkill = uiHit.transform.gameObject.GetComponent<Icon_Skill_p>();
			if (iconSkill != null)
			{
				if (iconSkill.IsPauseIcon)
				{
					iconSkill.SkillColliderOn();
				}
				else if (chamovestat < 100 && iconSkill.SkillColliderOn())
				{
					mycollider.enabled = false;
					CancelAtk();
				}
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// macOS 键盘与鼠标战斗输入解析：WASD/方向键 8 向走位 + 独立闪避/EX 蓄力/擒拿/切武/技能缓冲按键。
	/// </summary>
	private void HandleGamepadInput()
	{
		Vector2 joy = VirtualGamepad.MoveVector;
		float joyMag = joy.magnitude;
		Vector3 joyWorldDir = (joyMag >= 0.12f) ? new Vector3(joy.x, 0f, joy.y).normalized : Vector3.zero;

		// 150ms 输入缓冲消费：在动作收招或技能间隙无缝触发已缓冲的技能/切将/切武器
		if (chamovestat < 50 && chamovestat >= 0)
		{
			int bufferedSkill;
			if (VirtualGamepad.ConsumeBufferedSkill(out bufferedSkill))
			{
				TriggerDesktopSkill(bufferedSkill);
				if (chamovestat >= 100)
				{
					return;
				}
			}
			if (VirtualGamepad.ConsumeBufferedAllySwitch())
			{
				TriggerDesktopGeneralSwitch();
				if (chamovestat >= 100)
				{
					return;
				}
			}
			if (VirtualGamepad.ConsumeBufferedWeaponSwap())
			{
				TriggerDesktopWeaponSwap();
			}
		}

		// 闪避动画取消后摇 + 150ms 输入缓冲（支持取消普攻与 EX 蓄力）
		float dodgeSpCost = weaponweight * 2f * RogueliteBoons.GetDodgeSpMultiplier();
		if (chamovestat < 50 && chamovestat >= 0 && sp >= dodgeSpCost && VirtualGamepad.ConsumeDodge())
		{
			Vector3 dodgeDir = (joyWorldDir != Vector3.zero)
				? joyWorldDir
				: (VirtualGamepad.HasValidMouseAim ? VirtualGamepad.MouseAimDirection : mytransform.forward);
			dodgeDir.y = 0f;
			if (dodgeDir.sqrMagnitude < 0.0001f)
			{
				dodgeDir = Vector3.forward;
			}
			dodgeDir.Normalize();
			directionVector = dodgeDir;
			mytransform.rotation = Quaternion.LookRotation(directionVector);
			speedfactor = 6.5f;
			myrigidbody.mass = 2f;
			Spcharge(0f - dodgeSpCost);
			CancelAtk();
			ResetPower();
			myaudio.clip = snd_dodge;
			myaudio.Play();
			myanimation.Stop();
			myanimation.Play("dodge");
			chamovestat = 53;
			CombatEnhancements.NotifyDodgeStarted();
			myrigidbody.AddForce(directionVector * 220f);
			mycollider.enabled = false;
			pressdelay = 1f;
			return;
		}

		if (chamovestat < 19 && !general && !grabstart && sp >= 50f && VirtualGamepad.ConsumeGrab())
		{
			Vector3 grabDir = VirtualGamepad.HasValidMouseAim
				? VirtualGamepad.MouseAimDirection
				: ((joyWorldDir != Vector3.zero) ? joyWorldDir : mytransform.forward);
			grabDir.y = 0f;
			if (grabDir.sqrMagnitude < 0.0001f)
			{
				grabDir = Vector3.forward;
			}
			grabDir.Normalize();
			ResetPower();
			myaudio.clip = yell[2];
			myaudio.Play();
			grabstart = true;
			chamovestat = 53;
			myanimation.Play("grabstart");
			myaudio.PlayOneShot(snd_skillstart);
			mytransform.rotation = Quaternion.LookRotation(grabDir);
			myrigidbody.AddForce(grabDir * 300f);
			mycollider.radius = 0.1f;
			mycollider.center = collider_dodge;
			mycollider.enabled = false;
			mycollider.enabled = true;
			CancelAtk();
			pressdelay = 1f;
			return;
		}

		if (joyWorldDir != Vector3.zero)
		{
			directionVector = joyWorldDir;
			speedfactor = (joyMag >= 0.42f) ? 6.5f : 2.8f;
		}
		else
		{
			directionVector = Vector3.zero;
			speedfactor = 0f;
			if (rideon)
			{
				script_horse.RunStart(false);
				if (clone_ride != null)
				{
					clone_ride.speed = 0.1f;
				}
			}
		}

		if (!VirtualGamepad.ChargeHeld)
		{
			gamepadChargeTriggered = false;
		}
		if (VirtualGamepad.ChargeJustReleased && exstart)
		{
			ResetPower();
		}
		else if (VirtualGamepad.ChargeHeld && !gamepadChargeTriggered && !general && !exstart && chamovestat < 19)
		{
			if (VirtualGamepad.HasValidMouseAim)
			{
				mytransform.rotation = Quaternion.LookRotation(VirtualGamepad.MouseAimDirection);
			}
			gamepadChargeTriggered = true;
			Exstart();
		}
	}

	private bool noeagle;

	public int exattack;

	public int weapon_kind;

	private int attackkind_factor;

	public bool attack_rising;

	public AnimationClip[] attack_blade = new AnimationClip[13];

	public AnimationClip[] attack_dual = new AnimationClip[13];

	public AnimationClip[] attack_spear = new AnimationClip[13];

	public AnimationClip[] attack_bow = new AnimationClip[13];

	public AnimationClip[] attack_staff = new AnimationClip[13];

	public AnimationClip[] attack_magic = new AnimationClip[13];

	private float skillboost = 1f;

	private int cur_difficulty;

	private int current_costume;

	private int[] accessory = new int[6];

	private int selequip_grade;

	private int selequip_special;

	private int selequip_hp;

	/// <summary>初始化组件引用、按关卡玩法设置活动边界，并加载角色属性与饰品被动加成。</summary>
	private void Awake()
	{
		myanimation = base.GetComponent<Animation>();
		mytransform = base.transform;
		myrigidbody = base.GetComponent<Rigidbody>();
		mycollider = base.GetComponent<Collider>() as SphereCollider;
		myaudio = base.GetComponent<AudioSource>();
		cur_weapon = Crypto.Load_int_key(SaveKeys.EquippedWeaponSlotIndex);
		// play_kind：7=攻城战，6=护送马车（均使用窄长纵深地图），<=5=常规方形战场
		int playMode = Crypto.Load_int_key("play_kind");
		if (SceneManager.GetActiveScene().name == "Story")
		{
			story_scene = true;
		}
		if (playMode == 7)
		{
			limit_x = 1.1f;
			limit_y_b = -0.34f;
			limit_y_f = 9.26f;
		}
		else if (playMode > 5)
		{
			limit_x = 1.1f;
			limit_y_b = -0.34f;
			limit_y_f = 17f;
		}
		else
		{
			limit_x = 2.65f;
			limit_y_b = -2.6f;
			limit_y_f = 2.5f;
		}
		GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>().RestrictArea(limit_x, limit_y_b, limit_y_f);
		accessory = PlayerPrefsX.GetIntArray(SaveKeys.Accessories);
		current_costume = Crypto.Load_int_key(SaveKeys.EquippedArmorSlotIndex);
		level = Crypto.Load_int_key(SaveKeys.HeroLevel);
		exp = Crypto.Load_int_key(SaveKeys.HeroExp);
		maxatk = Crypto.Load_int_key(SaveKeys.EquippedWeaponMaxAtk);
		minatk = Crypto.Load_int_key(SaveKeys.EquippedWeaponMinAtk);
		atkspd = (float)Crypto.Load_int_key(SaveKeys.EquippedWeaponAtkSpeedX100) * 0.01f;
		hpplus = Crypto.Load_int_key(SaveKeys.HpBonusLevel);
		hitrate = Crypto.Load_int_key(SaveKeys.HitRateLevel);
		vitality = Crypto.Load_int_key(SaveKeys.Vitality);
		evasion = Crypto.Load_int_key(SaveKeys.EvasionLevel);
		endurance = Crypto.Load_int_key(SaveKeys.EnduranceLevel);
		critical = Crypto.Load_int_key(SaveKeys.CriticalLevel);
		maxsp = vitality;
		script_cam = Camera.main.GetComponent<Cam_Move>();
		if (!story_scene)
		{
			script_ui = GameObject.FindWithTag("ui").GetComponent<UI_Ingame>();
			// 饰品被动加成：0=攻击+10%，1=防御+20%，2=初始灵魂加成，4=SP回复+20%，5=攻速+0.02
			if (accessory[0] > 0)
			{
				maxatk = (int)((float)maxatk * 1.1f);
				minatk = (int)((float)minatk * 1.1f);
			}
			if (accessory[1] > 0)
			{
				defence = (int)((float)defence * 1.2f);
			}
			if (accessory[2] > 0)
			{
				script_ui.SoulStartplus();
			}
			if (accessory[4] > 0)
			{
				spplus_amount = 1.2f;
			}
			else
			{
				spplus_amount = 1f;
			}
			if (accessory[5] > 0)
			{
				atkspd += 0.02f;
			}
		}
		else
		{
			script_ui_story = GameObject.FindWithTag("ui").GetComponent<UI_Ingame_story>();
			script_cam.IconHideStop(true);
		}
		origin_maxattack = maxatk;
		origin_minattack = minatk;
		origin_hitrate = hitrate;
		origin_defence = defence;
		origin_endurance = endurance;
		atkspd_origin = atkspd;
		ef_swing1 = mytransform.Find("ef_swing1");
		ef_swing2 = mytransform.Find("ef_swing2");
		ef_swingex1 = mytransform.Find("ef_swing_ex1");
		ef_swingex2 = mytransform.Find("ef_swing_ex2");
		mapcollider = GameObject.Find("ground").GetComponent<Collider>();
		script_weapon = dummy_weapon.GetComponent<Cha_Weapon>();
		script_swing = ef_swing1.GetComponent<Ef_swing1>();
		script_swing_sub = ef_swing2.GetComponent<Ef_swing1>();
		script_thrust = mytransform.Find("ef_thrust").GetComponent<Ef_swing1>();
		script_swingex1 = ef_swingex1.GetComponent<Ef_swing1>();
		script_swingex2 = ef_swingex2.GetComponent<Ef_swing1>();
		script_skill = GetComponent<Cha_Skill>();
		script_punch = ef_punch.GetComponent<Bullet_punch>();
		script_getitem = mytransform.Find("ef_getitem").GetComponent<Ef_twirl>();
		script_splash = ef_splash.GetComponent<Ef_splash>();
		script_rotfog = ef_rotfog.GetComponent<Ef_rotfog>();
		script_eagle = pet_eagle.GetComponent<Pet_eagle>();
		script_horse = pet_horse.GetComponent<Pet_horse>();
		script_sound = GameObject.FindWithTag("sound").GetComponent<SoundEf_slash>();
		// 主角基础最大生命值 = 95 + 等级 * 5 + 生命强化加成
		cha_maxhp = 95 + level * 5;
		cha_maxhp += hpplus;
		maxhp = cha_maxhp;
		hp = maxhp;
		cha_hp = hp;
		sp = maxsp;
	}

	/// <summary>预创建烟尘特效池、配置各动作动画速率与混合层级，并初始化装备词条或剧情关卡参数。</summary>
	private void Start()
	{
		script_skill.Set_R_hand(dummy_weapon);
		exattack = Crypto.Load_int_key("exattack");
		for (int i = 0; i < 3; i++)
		{
			c_stepfog[i] = (Transform)Object.Instantiate(ef_stepfog, Vector3.one * 4f, base.transform.root.rotation);
			c_thrustfog[i] = (Transform)Object.Instantiate(ef_thrustfog, Vector3.one * 4f, ef_thrustfog.localRotation);
		}
		directionVector = Vector3.zero;
		myanimation["dead"].wrapMode = WrapMode.ClampForever;
		myanimation["cast1"].wrapMode = WrapMode.ClampForever;
		myanimation["cast2"].wrapMode = WrapMode.ClampForever;
		myanimation["cast3"].wrapMode = WrapMode.ClampForever;
		myanimation["cast4"].wrapMode = WrapMode.ClampForever;
		myanimation["change_out"].speed = 0.2f;
		myanimation["change_in"].speed = 0.3f;
		myanimation["change_in_atk"].speed = 0.3f;
		myanimation["dodge"].speed = 0.4f;
		myanimation["grabstart"].speed = 0.3f;
		myanimation["grab10"].speed = 0.25f;
		myanimation["grab10_finish"].speed = 0.5f;
		myanimation["grab10_finish2"].speed = 0.25f;
		myanimation["grab11"].speed = 0.28f;
		myanimation["grab11_finish"].speed = 0.28f;
		myanimation["grab11_finish2"].speed = 0.25f;
		myanimation["grab12"].speed = 0.24f;
		myanimation["grab12_finish"].speed = 0.28f;
		myanimation["grab12_finish2"].speed = 0.25f;
		myanimation["grab20"].speed = 0.35f;
		myanimation["grab20_finish"].speed = 0.25f;
		myanimation["grab20_finish2"].speed = 0.25f;
		myanimation["grab21"].speed = 0.4f;
		myanimation["grab21_finish"].speed = 0.25f;
		myanimation["grab21_finish2"].speed = 0.2f;
		myanimation["grab22"].speed = 0.22f;
		myanimation["grab22_finish"].speed = 0.25f;
		myanimation["grab22_finish2"].speed = 0.28f;
		myanimation["grab30"].speed = 0.35f;
		myanimation["grab30_finish"].speed = 0.35f;
		myanimation["grab30_finish2"].speed = 0.25f;
		myanimation["behitdown"].speed = 0.7f;
		myanimation["dead"].speed = 0.5f;
		myanimation["attackex1"].speed = 0.25f;
		myanimation["attackex1_impact"].speed = 0.25f;
		myanimation["attackex2"].speed = 0.24f;
		myanimation["attackex2_impact"].speed = 0.25f;
		myanimation["attackex3"].speed = 0.35f;
		myanimation["attackex3_impact"].speed = 0.25f;
		myanimation["dash_attack"].speed = 0.35f;
		myanimation["wing"].speed = 0.2f;
		myanimation["wing_i"].speed = 0.2f;
		myanimation["skill01"].speed = 0.2f;
		myanimation["skill02"].speed = 0.2f;
		myanimation["skill03"].speed = 0.25f;
		myanimation["skill04"].speed = 0.2f;
		myanimation["jumpattack_air"].speed = 0.3f;
		myanimation["evade"].speed = 0.35f;
		myanimation["wheelwind"].speed = 0.34f;
		myanimation["ride1"].speed = 0.6f;
		myanimation["ride_s"].speed = 0.2f;
		myanimation["attack_ride1"].speed = 0.3f;
		myanimation["attack_ride2"].speed = 0.3f;
		myanimation["blocked"].speed = 0.4f;
		myanimation["cast1"].speed = 2.5f;
		myanimation["cast2"].speed = 2.5f;
		myanimation["cast3"].speed = 2.5f;
		myanimation["cast4"].speed = 2.5f;
		myanimation["jump_changeweapon"].speed = 0.2f;
		myanimation["jump_changeweapon_i"].speed = 0.4f;
		myanimation["riseattack"].speed = 0.28f;
		myanimation["eagle"].speed = 0.1f;
		myanimation["eagle_start"].speed = 0.25f;
		myanimation["eagle_finish"].speed = 0.3f;
		myanimation["eagle_shoot"].speed = 0.5f;
		myanimation["horse_start"].speed = 0.3f;
		myanimation["horse_finish"].speed = 0.3f;
		myanimation["horse_chacry"].speed = 0.32f;
		myanimation["rapidstab"].speed = 0.3f;
		myanimation["skill_chargesmash"].speed = 0.16f;
		myanimation["change_out"].layer = 3;
		myanimation["change_in"].layer = 3;
		myanimation["change_in_atk"].layer = 1;
		myanimation["behitdown"].layer = 3;
		myanimation["dead"].layer = 4;
		myanimation["dodge"].layer = 2;
		myanimation["grabstart"].layer = 2;
		myanimation["grab10"].layer = 4;
		myanimation["grab10_finish"].layer = 4;
		myanimation["grab10_finish2"].layer = 4;
		myanimation["grab11"].layer = 4;
		myanimation["grab11_finish"].layer = 4;
		myanimation["grab11_finish2"].layer = 4;
		myanimation["grab12"].layer = 4;
		myanimation["grab12_finish"].layer = 4;
		myanimation["grab12_finish2"].layer = 4;
		myanimation["grab20"].layer = 4;
		myanimation["grab20_finish"].layer = 4;
		myanimation["grab20_finish2"].layer = 4;
		myanimation["grab21"].layer = 4;
		myanimation["grab21_finish"].layer = 4;
		myanimation["grab21_finish2"].layer = 4;
		myanimation["grab22"].layer = 4;
		myanimation["grab22_finish"].layer = 4;
		myanimation["grab22_finish2"].layer = 4;
		myanimation["grab30"].layer = 4;
		myanimation["grab30_finish"].layer = 4;
		myanimation["grab30_finish2"].layer = 4;
		myanimation["attackex1"].layer = 1;
		myanimation["attackex2"].layer = 1;
		myanimation["attackex3"].layer = 1;
		myanimation["attackex1_impact"].layer = 1;
		myanimation["attackex2_impact"].layer = 1;
		myanimation["attackex3_impact"].layer = 1;
		myanimation["dash_attack"].layer = 1;
		myanimation["wing"].layer = 2;
		myanimation["wing_i"].layer = 2;
		myanimation["skill01"].layer = 2;
		myanimation["skill02"].layer = 2;
		myanimation["skill03"].layer = 2;
		myanimation["skill04"].layer = 2;
		myanimation["jumpattack_air"].layer = 2;
		myanimation["jumpattack_impact"].layer = 2;
		myanimation["evade"].layer = 1;
		myanimation["wheelwind"].layer = 2;
		myanimation["ride1"].layer = 4;
		myanimation["ride_s"].layer = 4;
		myanimation["attack_ride1"].layer = 5;
		myanimation["attack_ride2"].layer = 5;
		myanimation["blocked"].layer = 3;
		myanimation["cast1"].layer = 3;
		myanimation["cast2"].layer = 3;
		myanimation["cast3"].layer = 3;
		myanimation["cast4"].layer = 3;
		myanimation["jump_changeweapon"].layer = 4;
		myanimation["jump_changeweapon_i"].layer = 4;
		myanimation["riseattack"].layer = 1;
		myanimation["eagle"].layer = 4;
		myanimation["eagle_start"].layer = 4;
		myanimation["eagle_finish"].layer = 4;
		myanimation["eagle_shoot"].layer = 5;
		myanimation["horse_start"].layer = 4;
		myanimation["horse_finish"].layer = 4;
		myanimation["horse_chacry"].layer = 4;
		myanimation["rapidstab"].layer = 3;
		myanimation["skill_chargesmash"].layer = 3;
		rotate = Quaternion.identity;
		combotime = 1f;
		script_txtef = txtef.GetComponent<Txt_effect>();
		Transform shadowTransform = (Transform)Object.Instantiate(shadow, mytransform.position, mytransform.rotation);
		bip01 = mytransform.Find("Bip01");
		shadowTransform.GetComponent<Shadow>().Pickparent(bip01, 1f);
		mytransform.rotation = Quaternion.Euler(0f, 40f, 0f);
		collider_dodge = new Vector3(0f, 0.05f, 0.05f);
		collider_fly = new Vector3(0f, 0.05f, 0.32f);
		collider_horse = new Vector3(0f, 0.05f, 0.22f);
		movespeed = movespeed_origin;
		RndAtk(false);
		if (!story_scene)
		{
			Costume_Special();
			InvokeRepeating("SpRecover", 3f, 3f);
			weapon_kind = Crypto.Load_int_key(SaveKeys.EquippedWeaponKindAndMesh);
			// 编码格式为 weaponKind * 100 + meshKind，取百位以上得到武器流派
			weapon_kind = (int)((float)weapon_kind * 0.01f);
			// 编码格式为 grade * 10 + specialKind，2 星及以上（>=20）才启用武器特殊词条
			int weaponGradeAndSpecial = Crypto.Load_int_key(SaveKeys.EquippedWeaponGradeAndSpecial);
			if (weaponGradeAndSpecial >= 20)
			{
				special_kind = weaponGradeAndSpecial % 10;
				special_kind_origin = special_kind;
				special_amount = weaponGradeAndSpecial / 10;
				Weapon_Special();
			}
			script_skill.SetBaseDamage((float)maxatk * skillboost);
			ChangeCharacter(weapon_kind);
			return;
		}
		collider_center = new Vector3(0f, 0.05f, 0.17f);
		collider_radius = 0.13f;
		atkspd = 0.02f;
		myanimation["attack1"].speed = 0.24f + atkspd;
		myanimation["attack2"].speed = 0.24f + atkspd;
		myanimation["attack3"].speed = 0.24f + atkspd;
		myanimation["attack4"].speed = 0.24f + atkspd;
		myanimation["attack5"].speed = 0.24f + atkspd;
		myanimation["idle"].speed = 0.1f;
		myanimation["walk"].speed = 0.9f;
		myanimation["run"].speed = 0.6f;
		myanimation["land_changeweapon"].speed = 0.2f;
		myanimation["idle"].layer = 0;
		myanimation["walk"].layer = 0;
		myanimation["run"].layer = 0;
		myanimation["1t"].layer = 1;
		myanimation["2t"].layer = 1;
		myanimation["3t"].layer = 1;
		myanimation["4t"].layer = 1;
		myanimation["attack1"].layer = 1;
		myanimation["attack2"].layer = 1;
		myanimation["attack3"].layer = 1;
		myanimation["attack4"].layer = 1;
		myanimation["attack5"].layer = 1;
		myanimation["land_changeweapon"].layer = 4;
		maxhp = 100;
		hp = maxhp;
		isplaycha = false;
	}

	/// <summary>场景加载完成回调：开放玩家操作，并在未达到指定关卡进度时移除飞鹰宠物。</summary>
	public void LoadingFinish()
	{
		int maxStageIndex = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
		pet_ing = true;
		PetSkillFinish(0);
		// 未解锁第 6 关（索引 5）前禁用飞鹰
		if (maxStageIndex < 5)
		{
			Object.Destroy(pet_eagle.gameObject);
			noeagle = true;
		}
		isplaycha = true;
		cur_difficulty = script_ui.cur_difficulty;
	}

	/// <summary>每 3 秒周期回复 SP；穿戴 6 号及以上防具/时装时为主角额外回复 1 点生命。</summary>
	public void SpRecover()
	{
		Spcharge(spplus_amount * 3f);
		if (current_costume >= 6)
		{
			if (!general)
			{
				hp = Mathf.Min(hp + 1, maxhp);
			}
			script_ui.StatUpdate_hp(hp, maxhp);
		}
	}

	/// <summary>按增益量提升 5 段普通攻击动画的播放速率。</summary>
	public void AttackSpeedUp(float _amount)
	{
		_amount *= 0.02f;
		myanimation["attack1"].speed += _amount;
		myanimation["attack2"].speed += _amount;
		myanimation["attack3"].speed += _amount;
		myanimation["attack4"].speed += _amount;
		myanimation["attack5"].speed += _amount;
	}

	/// <summary>调整基础移动速度并同步奔跑动画播放速率。</summary>
	public void MoveSpeedUp(float _amount)
	{
		myanimation["run"].speed = _amount * 1.25f;
		movespeed_origin = _amount;
		movespeed = movespeed_origin;
	}

	/// <summary>解码防具种子：舍去低 2 位外观码后，依次提取品级、特殊词条类型与防御加成值。</summary>
	public void SetUpArmor(int _index)
	{
		_index /= 100;
		int[] armorDigits = new int[2];
		for (int i = 0; i < 2; i++)
		{
			armorDigits[i] = _index % 10;
			_index /= 10;
		}
		selequip_grade = armorDigits[0];
		selequip_special = armorDigits[1];
		selequip_hp = _index;
	}

	/// <summary>应用当前穿戴防具的防御值与特殊词条（1=道具回复增强，2=经验倍率，3=攻速提升）。</summary>
	public void Costume_Special()
	{
		int[] armorSeeds = PlayerPrefsX.GetIntArray(SaveKeys.ArmorSeeds);
		int equippedArmorSeed = armorSeeds[current_costume];
		SetUpArmor(equippedArmorSeed);
		defence += selequip_hp;
		origin_defence = defence;
		switch (selequip_special)
		{
		case 1:
			itemboolst = (short)((float)(selequip_grade - 1) * 0.1f);
			break;
		case 2:
			expboost = 1.2f + (float)(selequip_grade - 1) * 0.1f;
			break;
		case 3:
			atkspd_origin += 0.005f + (float)selequip_grade * 0.005f;
			break;
		}
	}

	/// <summary>按武器特殊词条配置挥砍属性与被动加成（-1=无属性，0=火，1=冰，2=雷，3=暗，4=破防率，5=击杀回SP，6=技伤倍率）。</summary>
	public void Weapon_Special()
	{
		switch (special_kind)
		{
		case -1:
			ef_swing1.GetComponent<Attribute_swing>().ChangeAttribute(0, 0);
			ef_swing2.GetComponent<Attribute_swing>().ChangeAttribute(0, 0);
			GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>().BloodAttribute(0);
			break;
		case 0:
			ef_swing1.GetComponent<Attribute_swing>().ChangeAttribute(1, special_amount);
			ef_swing2.GetComponent<Attribute_swing>().ChangeAttribute(1, special_amount);
			GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>().BloodAttribute(1);
			break;
		case 1:
			ef_swing1.GetComponent<Attribute_swing>().ChangeAttribute(2, special_amount);
			ef_swing2.GetComponent<Attribute_swing>().ChangeAttribute(2, special_amount);
			GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>().BloodAttribute(2);
			break;
		case 2:
			ef_swing1.GetComponent<Attribute_swing>().ChangeAttribute(3, special_amount);
			ef_swing2.GetComponent<Attribute_swing>().ChangeAttribute(3, special_amount);
			GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>().BloodAttribute(3);
			break;
		case 3:
			ef_swing1.GetComponent<Attribute_swing>().ChangeAttribute(4, special_amount);
			ef_swing2.GetComponent<Attribute_swing>().ChangeAttribute(4, special_amount);
			GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>().BloodAttribute(0);
			break;
		case 4:
			guard_break = special_amount * 20;
			break;
		case 6:
			if (special_amount == 4)
			{
				skillboost = 1.5f;
			}
			else if (special_amount == 3)
			{
				skillboost = 1.1f;
			}
			else
			{
				skillboost = 1.07f;
			}
			break;
		case 5:
			break;
		}
	}

	public void SwingStart()
	{
		myaudio.PlayOneShot(snd_swing);
	}

	/// <summary>配置本场出战副将的武器、体型缩放、基础属性与语音剪辑。</summary>
	public void Set_General(short _weapon, short _kind, short _maxhp, short _maxatk, short _def, float _atkspd, short _unique, int _hp, short _voice)
	{
		general_weapon = _weapon;
		general_kind = _kind;
		g_maxhp = _maxhp;
		g_atk = _maxatk;
		g_def = _def;
		g_atkspd = _atkspd;
		g_hp = _hp;
		dummy_general.GetComponent<General_dummy>().SetCostume(general_kind, general_weapon);
		if (general_kind == 1)
		{
			dummy_general.localScale = Vector3.one * 1.4f;
		}
		else if (general_kind == 3)
		{
			dummy_general.localScale = Vector3.one * 1.1f;
		}
		// 3 号饰品：副将攻击力 +10%
		if (accessory[3] > 0)
		{
			g_atk = (short)((float)g_atk * 1.1f);
		}
		g_yell[0] = Resources.Load("general_yell" + _voice + "a") as AudioClip;
		g_yell[1] = Resources.Load("general_yell" + _voice + "b") as AudioClip;
		g_skillyell[0] = Resources.Load("general_skillyell" + _voice + "a") as AudioClip;
		g_skillyell[1] = Resources.Load("general_skillyell" + _voice + "b") as AudioClip;
	}

	/// <summary>换将过渡动画结束回调：切入副将时切换其武器模型、时装与体型缩放。</summary>
	public void ChangeFinish(bool _generalin, bool _jumpatk)
	{
		change_cha = false;
		chamovestat = 5;
		if (_generalin)
		{
			myanimation.Stop();
			if (_jumpatk)
			{
				myanimation["1t"].speed = 0.24f;
				myanimation.Play("1t");
			}
			else
			{
				myanimation.Play("idle");
			}
			script_weapon.GeneralWeaponOn(general_kind + 1, general_weapon);
			GetComponent<Cha_Costume>().Costume(general_kind + 17);
			if (general_kind == 1)
			{
				mytransform.localScale = Vector3.one * 1.4f;
			}
			else if (general_kind == 3)
			{
				mytransform.localScale = Vector3.one * 1.1f;
			}
		}
	}

	/// <summary>任务失败处理：播放死亡动画并标记角色已阵亡。</summary>
	public void MissionFail()
	{
		myanimation.Play("dead");
		Invincibility(10f);
		life = false;
	}

	/// <summary>在主角与副将之间切换出战角色，同步切换战斗属性、武器流派与进退场斩击特效。</summary>
	public void GeneralOnOff(bool _general, short _dead)
	{
		// 主动换将消耗 10 点 SP；副将阵亡强制换回时不消耗
		if (_dead == 0)
		{
			Spcharge(-10f);
		}
		general = _general;
		change_cha = true;
		myanimation.Stop();
		script_cam.ZoomIn(3, 16, 0.5f);
		mytransform.localScale = Vector3.one;
		if (!general)
		{
			myaudio.clip = yell[0];
			base.GetComponent<AudioSource>().Play();
			special_kind = special_kind_origin;
			script_cam.IconHideStop(false);
			script_weapon.GeneralWeaponOff();
			maxhp = cha_maxhp;
			maxatk = origin_maxattack;
			minatk = origin_minattack;
			hitrate = origin_hitrate;
			defence = origin_defence;
			atkspd = atkspd_origin;
			hp = cha_hp;
			if (chamovestat < 10 && chamovestat >= 0)
			{
				myanimation.Play("change_in");
			}
			else
			{
				myanimation.Play("change_in_atk");
				temp_attack = myanimation.PlayQueued("1t", QueueMode.CompleteOthers);
				temp_attack.speed = 0.24f;
				temp_attack.layer = 1;
				ef_swingex1.localScale = Vector3.one * 2f;
				ef_swingex1.localRotation = Quaternion.Euler(0f, 0f, 180f);
				ef_swingex1.position = mytransform.position + Vector3.up * 0.055f;
				script_swingex1.SwingOn(0.6f, 2, 2, 20, 1, 120);
				curruntattack = attackkind_factor;
			}
			dummy_general.position = mytransform.position;
			dummy_general.rotation = mytransform.rotation;
			ChangeCharacter(weapon_kind);
			if (_dead == 0)
			{
				dummy_general.GetComponent<General_dummy>().ShowOut();
			}
			else
			{
				dummy_general.GetComponent<General_dummy>().Dead();
				script_ui.GeneralDead();
				change_cha = false;
				chamovestat = 0;
				Invincibility(1f);
			}
			GetComponent<Cha_Costume>().ResetCostume();
		}
		else
		{
			myaudio.clip = g_yell[0];
			base.GetComponent<AudioSource>().Play();
			special_kind = -1;
			script_cam.IconHideStop(true);
			general = true;
			maxhp = g_maxhp;
			maxatk = g_atk;
			minatk = (int)((float)g_atk * 0.8f);
			hitrate = 100;
			defence = g_def;
			atkspd = g_atkspd;
			hp = g_hp;
			if (_dead == 0)
			{
				myanimation.Play("change_out");
			}
			else
			{
				myanimation.Play("dead");
			}
			if (chamovestat > 10 || chamovestat < 0)
			{
				ef_swingex1.localScale = Vector3.one * 2f;
				ef_swingex1.localRotation = Quaternion.Euler(0f, 0f, 180f);
				ef_swingex1.position = mytransform.position + Vector3.up * 0.055f;
				script_swingex1.SwingOn(0.6f, 2, 2, 20, 1, 120);
				curruntattack = attackkind_factor;
				dummy_general.GetComponent<General_dummy>().ShowIn_atk();
			}
			else
			{
				dummy_general.GetComponent<General_dummy>().ShowIn();
			}
			dummy_general.position = mytransform.position;
			dummy_general.rotation = mytransform.rotation;
			ChangeCharacter(general_kind + 1);
		}
		Weapon_Special();
		script_ui.StatUpdate_hp(hp, maxhp);
		chamovestat = 100;
	}

	/// <summary>按武器流派（0刀剑/1双刀/2长枪/3弓箭/4棍拳/5法杖）动态替换攻击与移动动画、碰撞体参数及连招偏移基数。</summary>
	public void ChangeCharacter(int _weapon_kind)
	{
		switch (_weapon_kind)
		{
		// 0: 刀剑流派（attackkind_factor = 0）
		case 0:
		{
			collider_center = new Vector3(0f, 0.05f, 0.17f);
			collider_radius = 0.13f;
			for (int m = 0; m < 5; m++)
			{
				myanimation.AddClip(attack_blade[m], "attack" + (m + 1));
			}
			myanimation.AddClip(attack_blade[5], "1t");
			myanimation.AddClip(attack_blade[6], "2t");
			myanimation.AddClip(attack_blade[7], "3t");
			myanimation.AddClip(attack_blade[8], "4t");
			myanimation.AddClip(attack_blade[9], "run");
			myanimation.AddClip(attack_blade[10], "walk");
			myanimation.AddClip(attack_blade[11], "idle");
			myanimation.AddClip(attack_blade[12], "land_changeweapon");
			ef_swing1.localScale = new Vector3(1.6f, 2f, 2f);
			attackkind_factor = 0;
			myanimation["run"].speed = 0.6f;
			break;
		}
		// 1: 双刀流派（attackkind_factor = 10）
		case 1:
		{
			collider_center = new Vector3(0f, 0.05f, 0.16f);
			collider_radius = 0.13f;
			for (int k = 0; k < 5; k++)
			{
				myanimation.AddClip(attack_dual[k], "attack" + (k + 1));
			}
			myanimation.AddClip(attack_dual[5], "1t");
			myanimation.AddClip(attack_dual[6], "2t");
			myanimation.AddClip(attack_dual[7], "3t");
			myanimation.AddClip(attack_dual[8], "4t");
			myanimation.AddClip(attack_dual[9], "run");
			myanimation.AddClip(attack_dual[10], "walk");
			myanimation.AddClip(attack_dual[11], "idle");
			myanimation.AddClip(attack_dual[12], "land_changeweapon");
			attackkind_factor = 10;
			ef_swing1.localScale = new Vector3(1.3f, 1.7f, 1.7f);
			atkspd -= 0.02f;
			myanimation["run"].speed = 0.6f;
			break;
		}
		// 2: 长枪/重武器流派（attackkind_factor = 20）
		case 2:
		{
			collider_center = new Vector3(0f, 0.05f, 0.2f);
			collider_radius = 0.15f;
			for (int n = 0; n < 5; n++)
			{
				myanimation.AddClip(attack_spear[n], "attack" + (n + 1));
			}
			myanimation.AddClip(attack_spear[5], "1t");
			myanimation.AddClip(attack_spear[6], "2t");
			myanimation.AddClip(attack_spear[7], "3t");
			myanimation.AddClip(attack_spear[8], "4t");
			myanimation.AddClip(attack_spear[9], "run");
			myanimation.AddClip(attack_spear[10], "walk");
			myanimation.AddClip(attack_spear[11], "idle");
			myanimation.AddClip(attack_spear[12], "land_changeweapon");
			attackkind_factor = 20;
			if (!general)
			{
				ef_swing1.localScale = new Vector3(2f, 2.6f, 2.6f);
				myanimation["run"].speed = 0.6f;
			}
			else
			{
				ef_swing1.localScale = new Vector3(1.6f, 2f, 2f);
				myanimation["run"].speed = 0.45f;
			}
			break;
		}
		// 3: 弓箭流派（attackkind_factor = 30）
		case 3:
		{
			collider_center = new Vector3(0f, 0.05f, 0.25f);
			collider_radius = 0.15f;
			for (int j = 0; j < 5; j++)
			{
				myanimation.AddClip(attack_bow[j], "attack" + (j + 1));
			}
			myanimation.AddClip(attack_bow[5], "1t");
			myanimation.AddClip(attack_bow[6], "2t");
			myanimation.AddClip(attack_bow[7], "3t");
			myanimation.AddClip(attack_bow[8], "4t");
			myanimation.AddClip(attack_bow[9], "run");
			myanimation.AddClip(attack_bow[10], "walk");
			myanimation.AddClip(attack_bow[11], "idle");
			myanimation.AddClip(attack_bow[12], "land_changeweapon");
			attackkind_factor = 30;
			atkspd += 0.02f;
			myanimation["run"].speed = 0.6f;
			break;
		}
		// 4: 棍/拳套流派（attackkind_factor = 40）
		case 4:
		{
			collider_center = new Vector3(0f, 0.05f, 0.2f);
			collider_radius = 0.15f;
			for (int l = 0; l < 5; l++)
			{
				myanimation.AddClip(attack_staff[l], "attack" + (l + 1));
			}
			myanimation.AddClip(attack_staff[5], "1t");
			myanimation.AddClip(attack_staff[6], "2t");
			myanimation.AddClip(attack_staff[7], "3t");
			myanimation.AddClip(attack_staff[8], "4t");
			myanimation.AddClip(attack_staff[9], "run");
			myanimation.AddClip(attack_staff[10], "walk");
			myanimation.AddClip(attack_staff[11], "idle");
			myanimation.AddClip(attack_staff[12], "land_changeweapon");
			attackkind_factor = 40;
			atkspd -= 0.02f;
			myanimation["run"].speed = 0.6f;
			break;
		}
		// 5: 法杖/魔法流派（attackkind_factor = 50）
		case 5:
		{
			collider_center = new Vector3(0f, 0.05f, 0.25f);
			collider_radius = 0.15f;
			for (int i = 0; i < 5; i++)
			{
				myanimation.AddClip(attack_magic[i], "attack" + (i + 1));
			}
			myanimation.AddClip(attack_magic[5], "1t");
			myanimation.AddClip(attack_magic[6], "2t");
			myanimation.AddClip(attack_magic[7], "3t");
			myanimation.AddClip(attack_magic[8], "4t");
			myanimation.AddClip(attack_magic[9], "run");
			myanimation.AddClip(attack_magic[10], "walk");
			myanimation.AddClip(attack_magic[11], "idle");
			myanimation.AddClip(attack_magic[12], "land_changeweapon");
			ef_swing1.localScale = new Vector3(1.6f, 2f, 2f);
			attackkind_factor = 50;
			atkspd += 0.04f;
			myanimation["run"].speed = 0.6f;
			break;
		}
		}
		myanimation["attack1"].speed = 0.24f + atkspd;
		myanimation["attack2"].speed = 0.24f + atkspd;
		myanimation["attack3"].speed = 0.24f + atkspd;
		myanimation["attack4"].speed = 0.24f + atkspd;
		myanimation["attack5"].speed = 0.24f + atkspd;
		myanimation["idle"].speed = 0.1f;
		myanimation["walk"].speed = 0.9f;
		myanimation["land_changeweapon"].speed = 0.2f;
		myanimation["idle"].layer = 0;
		myanimation["walk"].layer = 0;
		myanimation["run"].layer = 0;
		myanimation["1t"].layer = 1;
		myanimation["2t"].layer = 1;
		myanimation["3t"].layer = 1;
		myanimation["4t"].layer = 1;
		myanimation["attack1"].layer = 1;
		myanimation["attack2"].layer = 1;
		myanimation["attack3"].layer = 1;
		myanimation["attack4"].layer = 1;
		myanimation["attack5"].layer = 1;
		curruntattack = attackkind_factor;
		mycollider.radius = collider_radius;
		mycollider.center = collider_center;
		battlestyle = _weapon_kind;
	}

	/// <summary>锁定玩家控制并隐藏武器（用于剧情演出或关卡结算）。</summary>
	public void StopControl()
	{
		isplaycha = false;
		directionVector = Vector3.zero;
		if (rideon)
		{
			script_horse.RunStart(false);
			clone_ride.speed = 0.1f;
		}
		chamovestat = 300;
		script_weapon.HideBlade();
		isinvincibility = true;
		target_invincibility = 10f;
	}

	/// <summary>恢复玩家控制并重新显示武器与飞鹰宠物。</summary>
	public void StartControl()
	{
		isplaycha = true;
		script_weapon.ShowBlade();
		if (!noeagle)
		{
			pet_eagle.gameObject.SetActive(true);
		}
		isinvincibility = false;
		target_invincibility = 0f;
	}

	/// <summary>角色复活：回满主角生命与 SP、触发清场冲击波与 3 秒无敌，并累计复活次数。</summary>
	public void Resurection()
	{
		life = true;
		Time.timeScale = 1f;
		isplaycha = true;
		maxhp = cha_maxhp;
		cha_hp = maxhp;
		hp = maxhp;
		sp = maxsp;
		script_ui.StatUpdate_hp(hp, maxhp);
		script_ui.StatUpdate_sp(sp);
		if (general)
		{
			Spcharge(100f);
			script_ui.CallGeneral(1);
		}
		else
		{
			myanimation.Stop();
			myanimation.CrossFade("idle");
		}
		target_invincibility = 0f;
		isinvincibility = false;
		Invincibility(3f);
		script_skill.BoomOn(0, true);
		int resurrectionCount = Crypto.Load_int_key("resurrection");
		resurrectionCount++;
		Crypto.Save_int_key("resurrection", resurrectionCount);
	}

	/// <summary>召唤飞鹰升空作战：切换空中动画队列、提升攻击力并切换空中攻击判定范围。</summary>
	public void Fly()
	{
		myaudio.PlayOneShot(snd_skillstart);
		pet_ing = true;
		currentPet = 1;
		myanimation.Stop();
		myanimation.Play("jump_changeweapon");
		AnimationState queuedAnimState = myanimation.PlayQueued("jump_changeweapon_i");
		queuedAnimState.speed = myanimation["jump_changeweapon_i"].speed;
		queuedAnimState = myanimation.PlayQueued("eagle_start");
		queuedAnimState.speed = myanimation["eagle_start"].speed;
		queuedAnimState = myanimation.PlayQueued("eagle");
		queuedAnimState.speed = myanimation["eagle"].speed;
		queuedAnimState.wrapMode = WrapMode.Loop;
		movespeed = 0.3f;
		if (!noeagle)
		{
			pet_eagle.gameObject.SetActive(true);
		}
		script_eagle.SkillOn();
		AttakUp((float)attack_eagle * 0.01f);
		mycollider.radius = collider_radius;
		mycollider.center = collider_fly;
	}

	/// <summary>在最小与最大攻击力间随机生成本次攻击伤害；允许暴击时按暴击率（含战魂赐福加成）取满攻击并显示暴击飘字。</summary>
	public void RndAtk(bool _critical)
	{
		atk = Random.Range(minatk, maxatk + 1);
		int effectiveCrit = Mathf.Min(100, critical + RogueliteBoons.GetBonusCritChance(CombatEnhancements.IsPerfectDodgeBuffActive));
		if (_critical && effectiveCrit >= Random.Range(0, 100))
		{
			script_txtef.TxtEfOn(2);
			atk = Mathf.Max(maxatk, Mathf.RoundToInt(maxatk * 1.25f));
		}
	}

	/// <summary>写入宠物被动自动拾取概率及战马/飞鹰的攻击力加成百分比。</summary>
	public void SetPetSkillLV(int _autorate, int _attack_horse, int _attack_eagle)
	{
		autorate = _autorate;
		attack_horse = _attack_horse;
		attack_eagle = _attack_eagle;
	}

	/// <summary>按自动拾取概率（autorate%）触发飞鹰自动飞向掉落物拾取。</summary>
	public void FindItem(Transform _finditem)
	{
		int autoPickupRoll = Random.Range(0, 100);
		if (autoPickupRoll < autorate)
		{
			pet_eagle.gameObject.SetActive(true);
			script_eagle.GetItem(_finditem);
		}
	}

	/// <summary>从循环对象池激活烟尘特效（0=脚步尘，1=角色朝向突刺气浪，2=Bip01 骨骼朝向气浪）。</summary>
	public void FogOn(int _kind)
	{
		switch (_kind)
		{
		case 0:
			c_stepfog[nowstep].gameObject.SetActive(true);
			c_stepfog[nowstep].position = mytransform.position;
			c_stepfog[nowstep].rotation = mytransform.rotation;
			nowstep = (nowstep + 1) % 3;
			break;
		case 1:
			c_thrustfog[nowthrust].gameObject.SetActive(true);
			c_thrustfog[nowthrust].position = mytransform.position + mytransform.forward * 0.2f + Vector3.up * 0.15f;
			c_thrustfog[nowthrust].up = mytransform.forward;
			c_thrustfog[nowthrust].Rotate(mytransform.forward, Random.Range(0, 360), Space.World);
			nowthrust = (nowthrust + 1) % 3;
			break;
		case 2:
			c_thrustfog[nowthrust].gameObject.SetActive(true);
			c_thrustfog[nowthrust].position = bip01.position + bip01.forward * 0.2f + Vector3.up * 0.15f;
			c_thrustfog[nowthrust].up = bip01.forward;
			c_thrustfog[nowthrust].Rotate(bip01.forward, Random.Range(0, 360), Space.World);
			nowthrust = (nowthrust + 1) % 3;
			break;
		}
	}

	/// <summary>召唤战马进入骑乘作战状态：提高移速与攻击力并切换马上攻击碰撞体。</summary>
	public void CallHorse()
	{
		myaudio.PlayOneShot(snd_skillstart);
		pet_ing = true;
		currentPet = 0;
		myanimation.Stop();
		myanimation.Play("jump_changeweapon");
		clone_ride = myanimation.PlayQueued("jump_changeweapon_i");
		clone_ride.speed = myanimation["jump_changeweapon_i"].speed;
		clone_ride = myanimation.PlayQueued("horse_start");
		clone_ride.speed = myanimation["horse_start"].speed;
		clone_ride = myanimation.PlayQueued("horse_chacry");
		clone_ride.speed = myanimation["horse_chacry"].speed;
		clone_ride = myanimation.PlayQueued("ride1");
		clone_ride.wrapMode = WrapMode.Loop;
		clone_ride.speed = 0.05f;
		script_horse.SkillOn();
		movespeed = 0.8f;
		AttakUp((float)attack_horse * 0.01f);
		mycollider.radius = collider_radius;
		mycollider.center = collider_horse;
	}

	/// <summary>结束宠物技能（0=下马，1=降落飞鹰），播放落地换武器动画并还原基础攻击力。</summary>
	public void PetSkillFinish(int i)
	{
		curruntattack = attackkind_factor;
		myanimation.Stop();
		chapos[1] = 0f;
		chamovestat = 180;
		switch (i)
		{
		case 1:
			myanimation.Play("eagle_finish");
			tempani = myanimation.PlayQueued("land_changeweapon");
			tempani.layer = 4;
			tempani.speed = myanimation["land_changeweapon"].speed;
			script_eagle.SkillOff();
			break;
		case 0:
			myrigidbody.AddForce(-mytransform.forward * 120f);
			myanimation.Play("horse_finish");
			script_horse.GetOffHorse();
			tempani = myanimation.PlayQueued("land_changeweapon");
			tempani.layer = 4;
			tempani.speed = myanimation["land_changeweapon"].speed;
			rideon = false;
			break;
		}
		currentPet = -1;
		ResetAtk();
	}

	/// <summary>剧情模式下驱动主角朝指定世界坐标行走或奔跑。</summary>
	public void WakToward(Vector3 _pos, bool _run, bool _ride)
	{
		myanimation.Stop();
		isplaycha = false;
		if (!_run)
		{
			script_weapon.SwitchWepon(3, 3, 0f, 1f);
			myanimation["walk_free"].speed = 0.45f;
			myanimation.Play("walk_free");
		}
		else
		{
			script_weapon.SetStoryBlade();
			script_weapon.ReturnBlade();
			chamovestat = 2;
			myanimation.Play("run");
		}
		targetpos = _pos;
		storyrun = _run;
		directionVector = targetpos - mytransform.position;
	}

	/// <summary>剧情演出用的上马待机切换。</summary>
	public void RideHorse()
	{
		pet_ing = true;
		myanimation.Stop();
		myanimation.Play("ride_s");
		AnimationState rideAnimState = myanimation.PlayQueued("ride1");
		rideAnimState.speed = 0f;
		movespeed = 0.8f;
	}

	/// <summary>当敌人（Layer 8）进入索敌触发器时，按当前状态自动触发普攻、马上攻击、飞鹰射击或擒拿。</summary>
	private void OnTriggerEnter(Collider other)
	{
		if (other.gameObject.layer == 8)
		{
			if (chamovestat <= 10 && chamovestat >= 0)
			{
				targetenemy = other.transform;
				AttackOn(targetenemy.position);
				mycollider.enabled = false;
			}
			else if (chamovestat == 212)
			{
				Attack_spear(other.transform.position);
			}
			else if (chamovestat == 203)
			{
				Attack_arrow(other.transform.position);
			}
			else if (grabstart && !general)
			{
				if (other.gameObject.TryGetComponent<IGrabbable>(out IGrabbable grabbable))
				{
					grabbable.Grabed();
				}
				grabstart = false;
			}
		}
	}

	/// <summary>朝目标敌人执行普通 5 段连招或冲刺斩，按武器流派偏移（attackkind_factor）分发对应动作与判定特效。</summary>
	public void AttackOn(Vector3 monpos)
	{
		attack_rising = false;
		attackVector = monpos - mytransform.position;
		attackVector[1] = 0f;
		magnitude_attackdir = attackVector.magnitude;
		attackVector /= magnitude_attackdir;
		attackDot = Vector3.Dot(attackVector, directionVector);
		// 目标朝向与当前移动方向偏差过大时暂不出招，避免背身误触发攻击
		if (magnitude_attackdir > 0.2f)
		{
			if (attackDot < 0.5f)
			{
				chamovestat = 17;
				mycollider.enabled = true;
				return;
			}
		}
		else if (attackDot < -0.2f)
		{
			chamovestat = 17;
			mycollider.enabled = true;
			return;
		}
		RndAtk(true);
		speedfactor = 5.2f;
		// chamovestat == 3 为长跑 3 秒后的冲刺蓄力状态，触发冲刺斩(-1)；否则在连击窗口内 5 段循环
		if (chamovestat == 3)
		{
			curruntattack = -1;
			Invincibility(1f);
		}
		else if (combotime > 0f)
		{
			curruntattack = (curruntattack + 1 - attackkind_factor) % 5 + attackkind_factor;
		}
		else if (combotime <= 0f)
		{
			curruntattack = attackkind_factor;
		}
		int yellIndex = Random.Range(0, 5);
		if (yellIndex < 2)
		{
			if (!general)
			{
				myaudio.clip = yell[yellIndex];
			}
			else
			{
				myaudio.clip = g_yell[yellIndex];
			}
			myaudio.Play();
		}
		mytransform.rotation = Quaternion.LookRotation(attackVector);
		FogOn(0);
		switch (curruntattack)
		{
		// -1: 长跑冲刺斩
		case -1:
			chamovestat = 19;
			pressdelay = 0f;
			myanimation.Play("dash_attack");
			temp_attack = myanimation.PlayQueued("1t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swingex1.localScale = Vector3.one * 2.4f;
			ef_swingex1.localRotation = Quaternion.Euler(0f, 0f, 180f);
			ef_swingex1.position = mytransform.position + Vector3.up * 0.055f;
			script_swingex1.SwingOn(0.48f, 2, 2, 20, 1, 120);
			myrigidbody.AddForce(attackVector * 50f);
			curruntattack = attackkind_factor;
			script_cam.ZoomIn(3, 22, 0.2f);
			break;
		// 0~4: 刀剑 5 连段
		case 0:
			chamovestat = 11;
			myanimation.Play("attack1");
			temp_attack = myanimation.PlayQueued("1t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, 180f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.055f;
			script_swing.SwingOn(0.15f - atkspd, 2, 2, 20, 1, 0);
			myrigidbody.AddForce(attackVector * 110f);
			break;
		case 1:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack2");
			temp_attack = myanimation.PlayQueued("2t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, 40f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.12f;
			script_swing.SwingOn(0.15f - atkspd, 2, 2, 20, 1, 0);
			myrigidbody.AddForce(attackVector * 110f);
			break;
		case 2:
			chamovestat = 11;
			myanimation.Play("attack3");
			temp_attack = myanimation.PlayQueued("3t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, 330f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.1f;
			script_swing.SwingOn(0.2f - atkspd, 2, 2, 20, 1, 0);
			myrigidbody.AddForce(attackVector * 110f);
			break;
		case 3:
			chamovestat = 12;
			myanimation.Play("attack4");
			temp_attack = myanimation.PlayQueued("4t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			script_thrust.SwingOn(0.28f - atkspd, 4, 1, 20, 1, 100);
			myrigidbody.AddForce(attackVector * 30f);
			break;
		case 4:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack5");
			ef_swing1.localRotation = Quaternion.identity;
			ef_swing1.position = mytransform.position + Vector3.up * 0.055f;
			script_swing.SwingOn(0.21f - atkspd, 2, 2, 20, 1, 150);
			break;
		// 10~14: 双刀 5 连段
		case 10:
			chamovestat = 11;
			myanimation.Play("attack1");
			temp_attack = myanimation.PlayQueued("1t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, 180f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.06f;
			script_swing.SwingOn(0.15f - atkspd, 2, 2, 20, 1, 0);
			ef_swing2.localRotation = Quaternion.Euler(0f, 0f, -40f);
			ef_swing2.position = mytransform.position + Vector3.up * 0.08f;
			script_swing_sub.SwingOn(0.4f - atkspd, 2, 2, 20, 1, 100);
			myrigidbody.AddForce(attackVector * 120f);
			break;
		case 11:
			chamovestat = 11;
			myanimation.Play("attack2");
			temp_attack = myanimation.PlayQueued("2t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, 340f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.06f;
			script_swing.SwingOn(0.2f - atkspd, 2, 2, 20, 1, 0);
			ef_swing2.localRotation = Quaternion.Euler(0f, 0f, 10f);
			ef_swing2.position = mytransform.position + Vector3.up * 0.06f;
			script_swing_sub.SwingOn(0.4f - atkspd, 2, 2, 20, 1, 100);
			myrigidbody.AddForce(attackVector * 120f);
			break;
		case 12:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack3");
			temp_attack = myanimation.PlayQueued("3t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, 90f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.14f;
			script_swing.SwingOn(0.15f - atkspd, 2, 2, 20, 1, 140);
			ef_swing2.localRotation = Quaternion.Euler(0f, 0f, 90f);
			ef_swing2.position = mytransform.position + Vector3.up * 0.16f;
			script_swing_sub.SwingOn(0.31f - atkspd, 2, 2, 20, 1, 80);
			break;
		case 13:
			chamovestat = 11;
			myanimation.Play("attack4");
			temp_attack = myanimation.PlayQueued("4t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(-20f, 0f, -90f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.06f;
			script_swing.SwingOn(0.11f - atkspd, 2, 2, 20, 1, 0);
			myrigidbody.AddForce(attackVector * 150f);
			break;
		case 14:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack5");
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, 170f);
			ef_swing1.position = mytransform.position - mytransform.right * 0.07f + Vector3.up * 0.06f;
			script_swing.SwingOn(0.4f - atkspd, 2, 2, 20, 1, 180);
			ef_swing2.localRotation = Quaternion.Euler(0f, 0f, 10f);
			ef_swing2.position = mytransform.position + mytransform.right * 0.07f + Vector3.up * 0.055f;
			script_swing_sub.SwingOn(0.4f - atkspd, 2, 2, 20, 1, 0);
			break;
		// 20~24: 长枪/重武器 5 连段
		case 20:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack1");
			temp_attack = myanimation.PlayQueued("1t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.identity;
			ef_swing1.position = mytransform.position + Vector3.up * 0.06f;
			script_swing.SwingOn(0.15f - atkspd, 2, 2, 20, 1, 0);
			myrigidbody.AddForce(attackVector * 160f);
			break;
		case 21:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack2");
			temp_attack = myanimation.PlayQueued("2t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, -90f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.1f;
			script_swing.SwingOn(0.42f - atkspd, 2, 2, 20, 1, 0);
			script_splash.SplashOn(true, 0.1f, 0.5f - atkspd);
			myrigidbody.AddForce(attackVector * 130f);
			break;
		case 22:
			chamovestat = 12;
			myanimation.Play("attack3");
			temp_attack = myanimation.PlayQueued("3t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, 180f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.1f;
			script_swing.SwingOn(0.5f - atkspd, 2, 2, 20, 1, 90);
			myrigidbody.AddForce(attackVector * 90f);
			break;
		case 23:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack4");
			temp_attack = myanimation.PlayQueued("4t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			ef_swingex1.localRotation = Quaternion.Euler(0f, 0f, 160f);
			ef_swingex1.localScale = Vector3.one * 2.4f;
			ef_swingex1.position = mytransform.position + Vector3.up * 0.1f;
			script_swingex1.SwingOn(0.36f - atkspd, 2, 2, 20, 1, 120);
			break;
		case 24:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack5");
			ef_swing1.localRotation = Quaternion.Euler(0f, 0f, -20f);
			ef_swing1.position = mytransform.position + Vector3.up * 0.1f;
			script_swing.SwingOn(0.4f - atkspd, 2, 2, 20, 1, 200);
			break;
		// 30~34: 弓箭 5 连段（延迟 Invoke 齐射箭矢并附带后坐力）
		case 30:
			chamovestat = 11;
			myanimation.Play("attack1");
			temp_attack = myanimation.PlayQueued("1t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			Invoke("Arrow_shoot", 0.3f - atkspd);
			myrigidbody.AddForce(attackVector * -30f);
			break;
		case 31:
			chamovestat = 11;
			myanimation.Play("attack2");
			temp_attack = myanimation.PlayQueued("2t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			Invoke("Arrow_shoot", 0.7f - atkspd);
			myrigidbody.AddForce(attackVector * -30f);
			break;
		case 32:
			attack_rising = true;
			chamovestat = 12;
			myanimation.Play("attack3");
			temp_attack = myanimation.PlayQueued("3t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			Invoke("Arrow_shoot", 0.8f - atkspd);
			myrigidbody.AddForce(attackVector * -30f);
			break;
		case 33:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack4");
			temp_attack = myanimation.PlayQueued("4t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			Invoke("Arrow_shoot", 0.8f - atkspd);
			myrigidbody.AddForce(attackVector * -30f);
			break;
		case 34:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack5");
			Invoke("Arrow_shoot", 0.8f - atkspd);
			myrigidbody.AddForce(attackVector * -30f);
			break;
		// 40~44: 棍/拳套 5 连段（近身突刺与气功弹配合）
		case 40:
			chamovestat = 11;
			myanimation.Play("attack1");
			temp_attack = myanimation.PlayQueued("1t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			script_thrust.SwingOn(0.1f - atkspd, 4, 1, 20, 1, 30);
			script_punch.PunchShoot(0.3f - atkspd, 0, targetenemy, 0f, 0f, 0.06f, false);
			break;
		case 41:
			attack_rising = true;
			chamovestat = 11;
			myanimation.Play("attack2");
			temp_attack = myanimation.PlayQueued("2t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			script_punch.PunchShoot(0.3f - atkspd, 40, targetenemy, -3f * atkspd * 15f, 0.8f, 0.1f, false);
			break;
		case 42:
			chamovestat = 11;
			myanimation.Play("attack3");
			temp_attack = myanimation.PlayQueued("3t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			script_thrust.SwingOn(0.24f - atkspd, 4, 1, 20, 1, 30);
			script_punch.PunchShoot(0.1f - atkspd, 0, targetenemy, 0f, 0f, 0.06f, false);
			break;
		case 43:
			attack_rising = true;
			chamovestat = 12;
			myanimation.Play("attack4");
			temp_attack = myanimation.PlayQueued("4t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			script_punch.PunchShoot(0.4f - atkspd, 0, targetenemy, 2f * atkspd * 15f, 0f, 0.15f, true);
			Invincibility(1.5f - atkspd);
			break;
		case 44:
			chamovestat = 11;
			myanimation.Play("attack5");
			script_thrust.SwingOn(0.2f - atkspd, 4, 1, 20, 1, 70);
			script_splash.SplashOn(true, 0.05f, 0.6f - atkspd);
			myrigidbody.AddForce(attackVector * 120f);
			break;
		// 50~54: 法杖/魔法 5 连段（延迟发射魔法枪与火焰喷发）
		case 50:
			chamovestat = 11;
			myanimation.Play("attack1");
			temp_attack = myanimation.PlayQueued("1t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			Invoke("Magic_shoot", 0.2f - atkspd);
			myrigidbody.AddForce(attackVector * 10f);
			break;
		case 51:
			chamovestat = 11;
			myanimation.Play("attack2");
			temp_attack = myanimation.PlayQueued("2t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.24f;
			temp_attack.layer = 1;
			Invoke("Magic_shoot", 0.4f - atkspd);
			myrigidbody.AddForce(attackVector * 10f);
			break;
		case 52:
			chamovestat = 11;
			myanimation.Play("attack3");
			temp_attack = myanimation.PlayQueued("3t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.4f;
			temp_attack.layer = 1;
			Invoke("Magic_shoot", 0.3f - atkspd);
			myrigidbody.AddForce(attackVector * 10f);
			break;
		case 53:
			chamovestat = 12;
			myanimation.Play("attack4");
			temp_attack = myanimation.PlayQueued("4t", QueueMode.CompleteOthers);
			temp_attack.speed = 0.4f;
			temp_attack.layer = 1;
			Invoke("FireSplash", 0.5f - atkspd);
			myrigidbody.AddForce(attackVector * -60f);
			break;
		case 54:
			chamovestat = 11;
			myanimation.Play("attack5");
			Invoke("Magic_shoot", 0.3f - atkspd);
			myrigidbody.AddForce(attackVector * 80f);
			break;
		}
		directionVector = attackVector;
	}

	public void FireSplash()
	{
		ef_firesplash.gameObject.SetActive(true);
		ef_firesplash.position = mytransform.position + mytransform.forward * 0.4f;
	}

	public void Arrow_shoot()
	{
		ef_arrow_multy.position = mytransform.position + Vector3.up * 0.05f;
		ef_arrow_multy.rotation = mytransform.rotation;
		ef_arrow_multy.gameObject.SetActive(true);
	}

	public void Magic_shoot()
	{
		magicspear.position = mytransform.position + Vector3.up * 0.05f;
		magicspear.rotation = mytransform.rotation;
		magicspear.gameObject.SetActive(true);
	}

	/// <summary>骑马奔袭状态（chamovestat == 212）下交替触发 2 段马上横扫攻击。</summary>
	public void Attack_spear(Vector3 monpos)
	{
		if (chamovestat == 212)
		{
			mycollider.enabled = false;
			RndAtk(true);
			attackVector = monpos - mytransform.position;
			attackVector[1] = 0f;
			attackVector = Vector3.Normalize(attackVector);
			myrigidbody.AddForce(attackVector * 40f);
			if (combotime > 0f)
			{
				curruntattack = (curruntattack + 1) % 2;
			}
			else if (combotime <= 0f)
			{
				curruntattack = 0;
			}
			int yellIndex = Random.Range(0, 5);
			if (yellIndex < 2)
			{
				myaudio.clip = yell[yellIndex];
				myaudio.Play();
			}
			switch (curruntattack)
			{
			case 0:
				chamovestat = 214;
				myanimation.Play("attack_ride1");
				ef_swingex1.localRotation = Quaternion.Euler(0f, 0f, 160f);
				ef_swingex1.position = mytransform.position + Vector3.up * 0.17f;
				ef_swingex1.localScale = Vector3.one * 2.8f;
				script_swingex1.SwingOn(0.18f, 2, 2, 20, 1, 0);
				break;
			case 1:
				chamovestat = 214;
				myanimation.Play("attack_ride2");
				ef_swingex1.localRotation = Quaternion.Euler(0f, 0f, 20f);
				ef_swingex1.position = mytransform.position + Vector3.up * 0.17f;
				ef_swingex1.localScale = Vector3.one * 3f;
				script_swingex1.SwingOn(0.18f, 2, 2, 20, 1, 0);
				break;
			}
		}
	}

	/// <summary>飞鹰滞空状态（chamovestat == 203）下朝目标敌人发射单支空中箭矢。</summary>
	public void Attack_arrow(Vector3 monpos)
	{
		if (chamovestat == 203)
		{
			mycollider.enabled = false;
			RndAtk(false);
			chamovestat = 192;
			directionVector = monpos - mytransform.position;
			directionVector = Vector3.right * directionVector.x + Vector3.forward * directionVector.z;
			myanimation.Play("eagle_shoot");
			mytransform.rotation = Quaternion.LookRotation(directionVector);
			arrowpos = mytransform.position + Vector3.up * 0.24f + mytransform.forward * 0.1f;
			ef_arrow_single.position = arrowpos;
			ef_arrow_single.rotation = Quaternion.LookRotation(monpos - arrowpos + Vector3.up * 0.08f);
			ef_arrow_single.gameObject.SetActive(true);
		}
	}

	/// <summary>发动擒拿技：消耗 50 点 SP，按敌人类型（kind 0~6）播放对应的三段式擒拿与处决动画并拉近镜头。</summary>
	public void Grab(int kind, Vector3 monpos)
	{
		CombatEnhancements.TriggerHitstop(0.036f);
		float delay = 0f;
		grab_ing = true;
		script_cam.LookTarget(bip01, 0, 0f);
		myanimation.Stop();
		mycollider.enabled = false;
		Spcharge(-50f);
		chamovestat = 112;
		Vector3 toTargetDir = monpos - mytransform.position;
		if (toTargetDir != Vector3.zero)
		{
			mytransform.forward = new Vector3(toTargetDir.x, 0f, toTargetDir.z);
		}
		SwingStart();
		switch (kind)
		{
		case 0:
			delay = 1.6f;
			myanimation.Play("grab10");
			grabfinish = myanimation.PlayQueued("grab10_finish", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab10_finish"].speed;
			grabfinish = myanimation.PlayQueued("grab10_finish2", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab10_finish2"].speed;
			break;
		case 1:
			delay = 1.6f;
			myanimation.Play("grab11");
			grabfinish = myanimation.PlayQueued("grab11_finish", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab11_finish"].speed;
			grabfinish = myanimation.PlayQueued("grab11_finish2", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab11_finish2"].speed;
			break;
		case 2:
			delay = 2f;
			myanimation.Play("grab12");
			grabfinish = myanimation.PlayQueued("grab12_finish", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab12_finish"].speed;
			grabfinish = myanimation.PlayQueued("grab12_finish2", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab12_finish2"].speed;
			break;
		case 3:
			delay = 1.6f;
			myanimation.Play("grab20");
			grabfinish = myanimation.PlayQueued("grab20_finish", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab20_finish"].speed;
			grabfinish = myanimation.PlayQueued("grab20_finish2", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab20_finish2"].speed;
			break;
		case 4:
			delay = 1.6f;
			myanimation.Play("grab21");
			grabfinish = myanimation.PlayQueued("grab21_finish", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab21_finish"].speed;
			grabfinish = myanimation.PlayQueued("grab21_finish2", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab21_finish2"].speed;
			break;
		case 5:
			delay = 3f;
			myanimation.Play("grab22");
			grabfinish = myanimation.PlayQueued("grab22_finish", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab22_finish"].speed;
			grabfinish = myanimation.PlayQueued("grab22_finish2", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab22_finish2"].speed;
			break;
		case 6:
			delay = 1.2f;
			myanimation.Play("grab30");
			grabfinish = myanimation.PlayQueued("grab30_finish", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab30_finish"].speed;
			grabfinish = myanimation.PlayQueued("grab30_finish2", QueueMode.CompleteOthers);
			grabfinish.speed = myanimation["grab30_finish2"].speed;
			break;
		}
		script_cam.ZoomIn(5, 13, delay);
	}

	/// <summary>擒拿过程中每帧将主角平滑对齐至目标敌人位置与朝向。</summary>
	public void Grabfinish(Vector3 monpos, Vector3 lookat)
	{
		mytransform.position = Vector3.Lerp(base.transform.position, monpos, Time.deltaTime * 15f);
		mytransform.forward = -new Vector3(lookat.x, 0f, lookat.z);
	}

	private void StepOn()
	{
		if (chamovestat <= 10)
		{
			myaudio.clip = footstep;
			myaudio.Play();
		}
	}

	/// <summary>进入技能释放状态并播放对应角色技能语音。</summary>
	public void SkillStart()
	{
		skill_ing = true;
		float spRefund = RogueliteBoons.GetSkillCastSpRefund();
		if (spRefund > 0f)
		{
			Spcharge(spRefund);
		}
		RogueliteBoons.TriggerSkillCastDuo(this, script_ui, Mathf.Max(atk, 20));
		myaudio.PlayOneShot(snd_skillstart);
		if (!general)
		{
			myaudio.PlayOneShot(skillyell[1]);
		}
		else
		{
			myaudio.PlayOneShot(g_skillyell[0]);
		}
	}

	/// <summary>受击结算：_damageVector.y 承载原始伤害，XZ 为击退方向；依次判定无敌、自动闪避、扣血/极限计数与抗击倒。</summary>
	public void Damaged(Vector3 _damageVector)
	{
		// 极限闪避判定：敌方攻击命中翻滚无敌帧内时触发子弹时间与资源回复
		if (chamovestat == 53 && myanimation != null && myanimation.IsPlaying("dodge") && !story_scene)
		{
			CombatEnhancements.TryTriggerPerfectDodge(this, script_ui);
			return;
		}
		// 无敌或处于翻滚/技能/骑乘等受保护状态（chamovestat > 50）时免疫伤害
		if (isinvincibility || chamovestat > 50)
		{
			return;
		}
		int evasionRoll = Random.Range(0, 100);
		damage = Mathf.Max(1, Mathf.RoundToInt(_damageVector.y * RogueliteBoons.GetDamageTakenMultiplier()));
		_damageVector[1] = 0f;
		if (evasion >= evasionRoll && chamovestat >= 0)
		{
			chamovestat = -1;
			script_txtef.TxtEfOn(1);
			Invincibility(1f);
			if (_damageVector != Vector3.zero)
			{
				mytransform.rotation = Quaternion.LookRotation(_damageVector);
			}
			myrigidbody.AddForce(_damageVector * 140f);
			script_cam.ZoomIn(5, 22, 0.2f);
			myanimation.Play("evade");
			myanimation.PlayQueued("idle");
		}
		else
		{
			CombatEnhancements.OnHeroDamaged();
			chamovestat = -1;
			screen_effect.gameObject.SetActive(true);
			// cur_difficulty == 2 为极限受击次数模式（3 击即败），交由 UI 计数而不扣常规血量
			if (cur_difficulty == 2)
			{
				script_ui.Damaged();
			}
			else if (general)
			{
				g_hp -= Mathf.Max(1, damage - defence);
				hp = g_hp;
			}
			else
			{
				cha_hp -= Mathf.Max(1, damage - defence);
				hp = cha_hp;
			}
			int knockdownRoll = Random.Range(0, 100);
			script_cam.ZoomIn(5, 22, 0.2f);
			myrigidbody.mass = 2f;
			combotime = 0f;
			if (hp <= 0)
			{
				if (!story_scene)
				{
					if (general)
					{
						chamovestat = 12;
						g_hp = 0;
						Spcharge(100f);
						script_ui.CallGeneral(1);
					}
					else
					{
						life = false;
						hp = 0;
						myanimation.Play("dead");
						Invincibility(10f);
						script_ui.GameOver();
					}
				}
				else
				{
					hp = 95;
				}
			}
			else if (knockdownRoll > endurance)
			{
				myanimation.Stop();
				myanimation.Play("behitdown");
				Invincibility(2f);
				myrigidbody.AddForce(_damageVector * 180f);
			}
			else
			{
				Invincibility(0.5f);
				myrigidbody.AddForce(_damageVector * 20f);
			}
			if (!story_scene)
			{
				script_ui.StatUpdate_hp(hp, maxhp);
			}
			else
			{
				script_ui_story.StatUpdate(hp, maxhp, sp);
			}
		}
		mycollider.enabled = false;
		CancelAtk();
		ResetPower();
	}

	/// <summary>按当前武器流派强制取消所有待触发的挥砍特效与延迟发射回调。</summary>
	public void CancelAtk()
	{
		switch (battlestyle)
		{
		case 0:
			script_swing.SwingOff();
			script_thrust.SwingOff();
			break;
		case 1:
			script_swing.SwingOff();
			script_swing_sub.SwingOff();
			break;
		case 2:
			script_swing.SwingOff();
			script_splash.SplashOff();
			break;
		case 3:
			CancelInvoke("Arrow_shoot");
			break;
		case 4:
			script_thrust.SwingOff();
			script_punch.PunchOff();
			script_splash.SplashOff();
			break;
		case 5:
			script_splash.SplashOff();
			CancelInvoke("Magic_shoot");
			CancelInvoke("FireSplash");
			break;
		}
	}

	/// <summary>攻击命中敌人格挡时的结算：按武器破防几率（guard_break）触发破防，否则自身弹刀硬直。</summary>
	public void Blocked(Vector3 _monpos)
	{
		if (chamovestat >= 0 && !rideon)
		{
			chamovestat = -1;
			directionVector = Vector3.Normalize(_monpos - mytransform.position);
			mytransform.rotation = Quaternion.LookRotation(directionVector);
			if (guard_break > Random.Range(0, 100))
			{
				script_sound.SoundOn(-1);
				ef_blockbreak.gameObject.SetActive(true);
				ef_blockbreak.position = _monpos + Vector3.up * 0.05f;
				ef_block.rotation = mytransform.rotation;
				myrigidbody.AddForce(directionVector * -10f);
			}
			else
			{
				script_sound.SoundOn(0);
				ef_block.gameObject.SetActive(true);
				ef_block.position = mytransform.position;
				ef_block.rotation = mytransform.rotation;
				CancelAtk();
				script_txtef.TxtEfOn(3);
				myanimation.Stop();
				myanimation.Play("blocked");
				myrigidbody.AddForce(directionVector * -80f);
			}
		}
	}

	/// <summary>拾取掉落物结算（0=金币，1=SP回复，2=HP回复，3=灵魂，4=曲玉）。</summary>
	public void GetItem(int _kind, int _level)
	{
		script_getitem.TwirlOn(4, 4, 20, false);
		myaudio.PlayOneShot(snd_getitem);
		switch (_kind)
		{
		case 0:
		{
			int coinReward = (short)(1.34f * (float)_level + 2f);
			script_ui.GainCoin(coinReward);
			break;
		}
		case 1:
			Spcharge(10f + itemboolst);
			break;
		case 2:
			Heal((int)((float)(100 + (level - 1)) * 0.1f * itemboolst));
			break;
		case 3:
			script_ui.GainSoul(1f);
			break;
		case 4:
			script_ui.GainJade(1);
			break;
		}
	}

	/// <summary>获取经验并在超过 level * 100 阈值时升级（等级上限 199，每级主角血量上限 +5）。</summary>
	public void GainExp(float _amount)
	{
		if (level >= 199)
		{
			exp = 0f;
			return;
		}
		exp += _amount * expboost;
		if (exp > (float)(level * 100))
		{
			level++;
			exp = 0f;
			cha_maxhp += 5;
			Crypto.Save_int_key(SaveKeys.HeroLevel, level);
			Crypto.Save_int_key(SaveKeys.HeroExp, (int)exp);
		}
	}

	/// <summary>开启持续 t 秒的无敌状态并临时将命中率提升至 200。</summary>
	public void Invincibility(float t)
	{
		if (life)
		{
			ef_super.gameObject.SetActive(true);
		}
		isinvincibility = true;
		target_invincibility = t;
		hitrate = 200;
	}

	/// <summary>为当前出战角色（主角或副将）恢复生命值，播放治疗粒子并刷新血条 UI。</summary>
	public void Heal(int a)
	{
		pt_heal.GetComponent<LegacyParticleEmitter>().emit = true;
		StartCoroutine(Sk_Heal());
		hp = Mathf.Min(hp + a, maxhp);
		if (general)
		{
			g_hp = hp;
		}
		else
		{
			cha_hp = hp;
		}
		if (!story_scene)
		{
			script_ui.StatUpdate_hp(hp, maxhp);
		}
		else
		{
			script_ui_story.StatUpdate(hp, maxhp, sp);
		}
	}

	public IEnumerator Sk_Heal()
	{
		yield return new WaitForSeconds(1.2f);
		pt_heal.GetComponent<LegacyParticleEmitter>().emit = false;
	}

	/// <summary>按倍率临时提升攻击力并将命中率拉满（用于宠物骑乘或技能爆发）。</summary>
	public void AttakUp(float _factor)
	{
		maxatk = (int)((float)(minatk + maxatk) * 0.5f * _factor);
		minatk = maxatk - 1;
		hitrate = 200;
	}

	/// <summary>恢复原始攻击力与命中率。</summary>
	public void ResetAtk()
	{
		maxatk = origin_maxattack;
		minatk = origin_minattack;
		hitrate = origin_hitrate;
	}

	/// <summary>临时将防御力提升至 2.4 倍并赋予霸体（抗击倒 200）。</summary>
	public void DefenceUp()
	{
		defence = (int)((float)defence * 2.4f);
		endurance = 200;
	}

	/// <summary>恢复原始防御力与抗击倒值。</summary>
	public void ResetDef()
	{
		defence = origin_defence;
		endurance = origin_endurance;
	}

	/// <summary>增减当前 SP 值（不超过上限 maxsp）并刷新 UI 能量条。</summary>
	public void Spcharge(float a)
	{
		sp = Mathf.Min(sp + a, maxsp);
		if (!story_scene)
		{
			script_ui.StatUpdate_sp(sp);
		}
		else
		{
			script_ui_story.StatUpdate(hp, maxhp, sp);
		}
	}

	/// <summary>击杀敌人回调：触发武器回 SP（词条 5）及 6 号及以上高阶武器的击杀吸血被动。</summary>
	public void KillEnemy()
	{
		if (special_kind == 5)
		{
			Spcharge(special_amount * 2);
		}
		if (!general && cur_weapon >= 6)
		{
			Heal(special_amount - 1);
		}
	}

	/// <summary>主角长按触屏进入 EX 蓄力姿态，并通知 UI 显示蓄力进度条。</summary>
	public void Exstart()
	{
		if (!general)
		{
			CancelAtk();
			myaudio.clip = skillyell[0];
			myaudio.Play();
			exstart = true;
			myanimation.Play("attackex2");
			if (directionVector != Vector3.zero)
			{
				mytransform.forward = directionVector;
			}
			commendDelay = 0f;
			helper = false;
			if (!story_scene)
			{
				script_ui.PowerCharge();
			}
			else
			{
				script_ui_story.PowerCharge();
			}
		}
	}

	/// <summary>蓄力满后由 UI 回调释放 EX 重击（attackex2_impact），后续可在 QTE 窗口追击二段/三段 EX 连招。</summary>
	public void Eximpact()
	{
		script_swingex2.SwingOn(0f, 2, 2, 20, 1, 0);
		myanimation.Play("attackex2_impact");
		exstart = false;
		myaudio.clip = boom;
		myaudio.Play();
		myrigidbody.AddForce(mytransform.forward * 30f);
		keydown = false;
		prevPoint = currentTouchPos;
	}

	/// <summary>中途松手或受击时取消未完成的 EX 蓄力，重置蓄力槽并退回闪避过渡动作。</summary>
	public void ResetPower()
	{
		if (!general && exstart)
		{
			if (!story_scene)
			{
				script_ui.ResetPower();
			}
			else
			{
				script_ui_story.ResetPower();
			}
			pressdelay = 0f;
			prevPoint = currentTouchPos;
			exstart = false;
			script_swingex2.SwingOff();
			myanimation.CrossFade("evade");
		}
	}

	/// <summary>
	/// 每帧主循环：更新无敌计时、处理剧情自动寻路或玩家触控输入（点击移动、双击翻滚、快滑擒拿、长按蓄力 EX），
	/// 并依据当前播放动画驱动 chamovestat 状态机与移动减速、战场边界裁剪。
	/// </summary>
	private void Update()
	{
		chapos = mytransform.position;
		// 1. 无敌计时器更新，结束后恢复原始命中率并关闭无敌特效
		if (isinvincibility)
		{
			if (delay_invincibility < target_invincibility)
			{
				delay_invincibility += Time.deltaTime;
			}
			else
			{
				hitrate = origin_hitrate;
				ef_super.gameObject.SetActive(false);
				isinvincibility = false;
				delay_invincibility = 0f;
			}
		}
		// 2. 剧情演出自动移动或玩家触控/点击输入解析
		if (!isplaycha)
		{
			if (targetpos != Vector3.zero)
			{
				if (!storyrun)
				{
					directionVector = targetpos - mytransform.position;
					chamovestat = 1;
					mytransform.position = Vector3.MoveTowards(mytransform.position, targetpos, Time.deltaTime * 0.1f);
					if (!myanimation.IsPlaying("ride_s"))
					{
						if (myanimation.IsPlaying("ride1"))
						{
							GameObject.Find("scene_trans").GetComponent<Story_trans>().ScreenOn(2f);
							targetpos = Vector3.zero;
						}
						else
						{
							if (!(directionVector.magnitude < 0.05f))
							{
								mytransform.rotation = Quaternion.LookRotation(directionVector);
								return;
							}
							RideHorse();
						}
					}
				}
				else
				{
					speedfactor = 6.5f;
					movespeed = movespeed_origin;
					if (directionVector != Vector3.zero)
					{
						mytransform.rotation = Quaternion.LookRotation(directionVector);
					}
					if (Vector3.Distance(mytransform.position, targetpos) < 0.35f)
					{
						targetpos = Vector3.zero;
						isplaycha = true;
						script_cam.ResetCam();
						GameObject.Find("scene_trans").GetComponent<Story_trans>().ScreenOn(0f);
						GameObject.FindWithTag("Respawn").GetComponent<Spawn_story>().RegenStart();
					}
				}
			}
			longdash = 0f;
		}
		else if (VirtualGamepad.GamepadModeEnabled)
		{
			HandleGamepadInput();
		}
		else if (Input.anyKeyDown)
		{
			savetouchposition = false;
			if (guicam != null && guicam.pixelRect.Contains(Input.mousePosition))
			{
				ray = guicam.ScreenPointToRay(Input.mousePosition);
				if (Physics.Raycast(ray, out casthit, 4f))
				{
					Icon_Skill_p iconSkill = casthit.transform.gameObject.GetComponent<Icon_Skill_p>();
					if (chamovestat < 100 && iconSkill != null && iconSkill.SkillColliderOn())
					{
						mycollider.enabled = false;
						CancelAtk();
					}
					skillicondown = true;
				}
			}
			pressdelay = 0f;
			keydown = true;
		}
		else if (Input.anyKey)
		{
			if (mainCam == null)
			{
				mainCam = Camera.main;
			}
			ray = mainCam.ScreenPointToRay(Input.mousePosition);
			if (!skillicondown && mapcollider.Raycast(ray, out casthit, 4f))
			{
				currentTouchPos = casthit.point;
				if (!savetouchposition)
				{
					prevPoint = currentTouchPos;
					savetouchposition = true;
				}
				tempdir = currentTouchPos - mytransform.position;
				tempdir[1] = 0f;
				magnitude_temp = tempdir.magnitude;
				tempdir /= magnitude_temp;
				// 短时间内原地双击（dubbleclick < 0.3s 且位移 < 0.1）消耗 SP 触发翻滚闪避
				if (dubbleclick < 0.3f && chamovestat < 50 && chamovestat >= 0 && !(sp < weaponweight * 2f) && Vector3.Distance(currentTouchPos, prevPoint) < 0.1f)
				{
					directionVector = tempdir;
					mytransform.rotation = Quaternion.LookRotation(directionVector);
					speedfactor = 6.5f;
					myrigidbody.mass = 2f;
					Spcharge((0f - weaponweight) * 2f);
					CancelAtk();
					myaudio.clip = snd_dodge;
					myaudio.Play();
					myanimation.Stop();
					myanimation.Play("dodge");
					chamovestat = 53;
					CombatEnhancements.NotifyDodgeStarted();
					myrigidbody.AddForce(directionVector * 220f);
					mycollider.enabled = false;
					pressdelay = 1f;
				}
				if (magnitude_temp < 0.05f)
				{
					directionVector = Vector3.zero;
					if (rideon)
					{
						script_horse.RunStart(false);
						if (clone_ride != null)
						{
							clone_ride.speed = 0.1f;
						}
					}
				}
				else if (magnitude_temp > 0.08f)
				{
					directionVector = tempdir;
					speedfactor = 6.5f;
				}
			}
			// 非攻击硬直时持续按住：>0.3s 触发 EX 蓄力；<0.1s 内快滑 >0.2 且 SP>=50 触发擒拿突进
			if (chamovestat < 19)
			{
				pressdelay += Time.deltaTime;
				if (pressdelay > 0.3f)
				{
					Exstart();
				}
				else if (pressdelay < 0.1f && !general && !grabstart && !(sp < 50f) && Vector3.Distance(prevPoint, currentTouchPos) > 0.2f)
				{
					myaudio.clip = yell[2];
					myaudio.Play();
					grabstart = true;
					chamovestat = 53;
					myanimation.Play("grabstart");
					myaudio.PlayOneShot(snd_skillstart);
					Vector3 swipeDirection = Vector3.Normalize(currentTouchPos - prevPoint);
					if (swipeDirection != Vector3.zero)
					{
						mytransform.rotation = Quaternion.LookRotation(swipeDirection);
					}
					myrigidbody.AddForce(swipeDirection * 300f);
					mycollider.radius = 0.1f;
					mycollider.center = collider_dodge;
					mycollider.enabled = false;
					mycollider.enabled = true;
					CancelAtk();
					pressdelay = 1f;
				}
			}
		}
		else if (keydown)
		{
			savetouchposition = false;
			dubbleclick = 0f;
			keydown = false;
			skillicondown = false;
			ResetPower();
		}
		dubbleclick += 2f * Time.deltaTime;
		// 3. 按当前播放动画驱动 chamovestat 状态机（优先级：死亡 > 换将 > 宠物骑乘 > 技能 > 擒拿 > 常规动作）
		if (myanimation.IsPlaying("dead"))
		{
			mycollider.enabled = false;
			chamovestat = 500;
			directionVector = Vector3.zero;
			combotime = 0f;
			return;
		}
		if (change_cha)
		{
			if (!myanimation.isPlaying || myanimation.IsPlaying("1t"))
			{
				change_cha = false;
				chamovestat = 5;
			}
		}
		else if (pet_ing)
		{
			if (myanimation.IsPlaying("land_changeweapon"))
			{
				if (chamovestat != 182)
				{
					script_weapon.ReturnBlade();
					chamovestat = 182;
					pet_ing = false;
				}
			}
			else if (myanimation.IsPlaying("jump_changeweapon"))
			{
				chamovestat = 180;
			}
			else if (myanimation.IsPlaying("jump_changeweapon_i"))
			{
				if (chamovestat != 181)
				{
					script_weapon.SwitchWepon(currentPet, 3, 0f, 0f);
				}
				chamovestat = 181;
			}
			else if (myanimation.IsPlaying("eagle_shoot"))
			{
				chamovestat = 192;
				chapos[1] = 0.02f * Mathf.Sin(Time.time * 8f) + 0.02f;
			}
			else if (myanimation.IsPlaying("eagle_start"))
			{
				chamovestat = 200;
				chapos[1] = 0.02f * Mathf.Sin(Time.time * 8f) + 0.02f;
			}
			else if (myanimation.IsPlaying("eagle"))
			{
				if (chamovestat != 203)
				{
					mycollider.enabled = true;
					movespeed = 0.3f;
					chamovestat = 203;
				}
				chapos[1] = 0.02f * Mathf.Sin(Time.time * 8f) + 0.02f;
			}
			else if (myanimation.IsPlaying("eagle_finish") || myanimation.IsPlaying("horse_finish"))
			{
				chamovestat = 184;
			}
			else if (myanimation.IsPlaying("horse_chacry"))
			{
				if (chamovestat != 185)
				{
					rideon = true;
					script_horse.RideandCry();
					chamovestat = 185;
				}
			}
			else if (myanimation.IsPlaying("ride_s") || myanimation.IsPlaying("horse_start"))
			{
				chamovestat = 184;
				directionVector = Vector3.zero;
				chapos = Vector3.Lerp(mytransform.position, pet_horse.position, Time.deltaTime * 5f);
				mytransform.rotation = Quaternion.Slerp(mytransform.rotation, pet_horse.rotation, Time.deltaTime * 5f);
			}
			else if (myanimation.IsPlaying("attack_ride1") || myanimation.IsPlaying("attack_ride2"))
			{
				chamovestat = 214;
				combotime = 1f;
			}
			else if (myanimation.IsPlaying("ride1") && chamovestat != 212)
			{
				chamovestat = 212;
				mycollider.enabled = true;
			}
		}
		else if (skill_ing)
		{
			if (myanimation.IsPlaying("cast1") || myanimation.IsPlaying("cast3") || myanimation.IsPlaying("cast4"))
			{
				if (directionVector != Vector3.zero)
				{
					mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(directionVector), Time.deltaTime * 80f);
				}
				chamovestat = 110;
				combotime = 0f;
			}
			else if (myanimation.IsPlaying("cast2"))
			{
				chamovestat = 110;
				combotime = 0f;
			}
			else if (myanimation.IsPlaying("skill01") || myanimation.IsPlaying("skill02") || myanimation.IsPlaying("skill03") || myanimation.IsPlaying("skill04") || myanimation.IsPlaying("rapidstab") || myanimation.IsPlaying("skill_chargesmash"))
			{
				chamovestat = 111;
				combotime = 0f;
				skill_ing = false;
			}
			else if (myanimation.IsPlaying("wing_i"))
			{
				if (chamovestat != 112)
				{
					script_skill.DelaySkill(19);
					chamovestat = 112;
					myaudio.clip = boom;
					myaudio.Play();
				}
				combotime = 0f;
				skill_ing = false;
			}
			else if (myanimation.IsPlaying("wing"))
			{
				if (fogdelay >= 0.1f)
				{
					FogOn(2);
					fogdelay = 0f;
				}
				else
				{
					fogdelay += Time.deltaTime;
				}
				chamovestat = 111;
				combotime = 0f;
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.identity, Time.deltaTime * 3f);
			}
			else if (myanimation.IsPlaying("wheelwind"))
			{
				movespeed = 0.5f;
				chamovestat = 222;
				combotime = 0f;
			}
			else if (myanimation.IsPlaying("jumpattack_air"))
			{
				chapos += directionVector * Time.deltaTime * 0.6f;
				chamovestat = 151;
				combotime = 0f;
			}
			else if (myanimation.IsPlaying("jumpattack_impact"))
			{
				if (chamovestat != 112)
				{
					script_skill.DelaySkill(2);
					chamovestat = 112;
					myaudio.clip = boom;
					myaudio.Play();
				}
				combotime = 0f;
				skill_ing = false;
			}
			else if (myanimation.IsPlaying("attackex3"))
			{
				chapos += directionVector * 0.03f * Time.deltaTime;
				if (directionVector != Vector3.zero)
				{
					mytransform.forward = directionVector;
				}
				chamovestat = 103;
			}
			else if (myanimation.IsPlaying("attackex3_impact"))
			{
				if (fogdelay >= 0.1f)
				{
					FogOn(0);
					fogdelay = 0f;
				}
				if (chamovestat != 102)
				{
					myaudio.clip = boom;
					myaudio.Play();
					myrigidbody.AddForce(mytransform.forward * 380f);
				}
				chamovestat = 102;
			}
			else
			{
				skill_ing = false;
			}
		}
		else if (grab_ing)
		{
			if (myanimation.IsPlaying("grab10_finish2") || myanimation.IsPlaying("grab20_finish2") || myanimation.IsPlaying("grab22_finish2") || myanimation.IsPlaying("grab30_finish2"))
			{
				if (chamovestat != 114)
				{
					script_cam.ResetCam();
					script_txtef.TxtEfOn(0);
					Heal((int)((float)cha_maxhp * 0.1f));
				}
				chamovestat = 114;
				combotime = 0f;
			}
			else if (myanimation.IsPlaying("grab11_finish2") || myanimation.IsPlaying("grab12_finish2") || myanimation.IsPlaying("grab21_finish2"))
			{
				if (chamovestat != 114)
				{
					Heal((int)((float)cha_maxhp * 0.1f));
					script_splash.SplashOn(true, 0.07f, 0f);
					ef_rotfog.position = mytransform.position;
					script_rotfog.RotfogOn(4f, 5f, 80, 8, 2f);
					script_cam.ResetCam();
					script_txtef.TxtEfOn(0);
				}
				chamovestat = 114;
			}
			else if (myanimation.IsPlaying("grab10_finish") || myanimation.IsPlaying("grab11_finish") || myanimation.IsPlaying("grab12_finish") || myanimation.IsPlaying("grab20_finish") || myanimation.IsPlaying("grab21_finish") || myanimation.IsPlaying("grab22_finish") || myanimation.IsPlaying("grab30_finish"))
			{
				chamovestat = 113;
				combotime = 0f;
			}
			else if (myanimation.IsPlaying("grab10") || myanimation.IsPlaying("grab11") || myanimation.IsPlaying("grab12") || myanimation.IsPlaying("grab20") || myanimation.IsPlaying("grab21") || myanimation.IsPlaying("grab22") || myanimation.IsPlaying("grab30"))
			{
				chamovestat = 112;
				combotime = 0f;
			}
			else
			{
				grab_ing = false;
			}
		}
		else if (myanimation.IsPlaying("behitdown"))
		{
			chamovestat = -1;
		}
		else if (myanimation.IsPlaying("blocked") || myanimation.IsPlaying("evade"))
		{
			chamovestat = -1;
			combotime = 0f;
		}
		else if (myanimation.IsPlaying("grabstart"))
		{
			chamovestat = 53;
		}
		else if (myanimation.IsPlaying("dodge"))
		{
			chamovestat = 53;
			combotime = 0f;
		}
		else if (myanimation.IsPlaying("attackex2"))
		{
			pressdelay = 1f;
			chamovestat = 19;
			commendDelay = 0f;
			helper = false;
		}
		else if (myanimation.IsPlaying("attackex2_impact"))
		{
			// EX 一段冲击后的 QTE 窗口（0.5s~0.7s 内点击触发二段突进 attackex1，0.3s 时亮起引导圈）
			if (!general)
			{
				commendDelay += Time.deltaTime;
				if (!helper && commendDelay > 0.3f)
				{
					guide_circle.gameObject.SetActive(true);
					helper = true;
				}
				if (VirtualGamepad.GamepadModeEnabled ? VirtualGamepad.ConsumeExQteTap() : Input.anyKeyDown)
				{
					if (commendDelay < 0.7f && commendDelay > 0.5f)
					{
						script_weapon.SwitchWepon(0, 8, 0.6f, 1f);
						myanimation.Play("attackex1");
						impact = myanimation.PlayQueued("attackex1_impact");
						impact.speed = 0.25f;
						myaudio.PlayOneShot(snd_skillstart);
						commendDelay = 1f;
					}
					else
					{
						commendDelay = 1f;
					}
				}
				pressdelay = 1f;
			}
			if (chamovestat != 102)
			{
				myaudio.clip = boom;
				myaudio.Play();
				script_splash.SplashOn(true, 0.1f, 0f);
			}
			chamovestat = 102;
		}
		else if (myanimation.IsPlaying("attackex1"))
		{
			if (fogdelay >= 0.15f)
			{
				FogOn(0);
				fogdelay = 0f;
			}
			else
			{
				fogdelay += Time.deltaTime;
			}
			chapos += directionVector * 0.5f * Time.deltaTime;
			if (directionVector != Vector3.zero)
			{
				mytransform.forward = directionVector;
			}
			chamovestat = 101;
			commendDelay = 0f;
			helper = false;
		}
		else if (myanimation.IsPlaying("attackex1_impact"))
		{
			// EX 二段冲击后的 QTE 窗口（0.5s~0.7s 内点击触发三段升龙斩 riseattack）
			fogdelay = 0.15f;
			commendDelay += Time.deltaTime;
			if (!helper && commendDelay > 0.3f)
			{
				guide_circle.gameObject.SetActive(true);
				helper = true;
			}
			if (VirtualGamepad.GamepadModeEnabled ? VirtualGamepad.ConsumeExQteTap() : Input.anyKeyDown)
			{
				if (commendDelay < 0.7f && commendDelay > 0.5f)
				{
					script_cam.Topview();
					pt_rising.position = mytransform.position;
					pt_rising.gameObject.SetActive(true);
					myanimation.Play("riseattack");
					script_weapon.SwitchWepon(1, 8, 1.4f, 1f);
					myaudio.clip = snd_riseattack;
					myaudio.PlayOneShot(snd_skillstart);
					exattack++;
					commendDelay = 1f;
				}
				else
				{
					commendDelay = 1f;
				}
			}
			if (chamovestat != 102)
			{
				script_cam.Topview();
				ef_riseattack.position = mytransform.position;
				ef_riseattack.gameObject.SetActive(true);
				myaudio.clip = boom;
				myaudio.Play();
			}
			chamovestat = 102;
		}
		else if (myanimation.IsPlaying("riseattack"))
		{
			chamovestat = 102;
			myaudio.Play();
			pt_rising.Rotate(Vector3.up * Time.deltaTime * 2000f);
		}
		else if (myanimation.IsPlaying("attack3"))
		{
			combotime = 1f;
			chamovestat = 11;
			fogdelay = 0f;
		}
		else if (myanimation.IsPlaying("attack4"))
		{
			if (weapon_kind == 0)
			{
				if (fogdelay >= 0.15f)
				{
					FogOn(1);
					fogdelay = 0f;
				}
				else
				{
					fogdelay += Time.deltaTime;
				}
			}
			combotime = 1f;
			movespeed = movespeed_origin;
			chamovestat = 12;
			commendDelay = 0f;
			helper = false;
		}
		else if (myanimation.IsPlaying("attack5"))
		{
			chamovestat = 13;
		}
		else if (myanimation.IsPlaying("attack2"))
		{
			chamovestat = 13;
			combotime = 1f;
		}
		else if (myanimation.IsPlaying("attack1"))
		{
			commendDelay = 0f;
			chamovestat = 11;
			combotime = 1f;
		}
		else if (myanimation.IsPlaying("dash_attack"))
		{
			chapos += mytransform.forward * Time.deltaTime * 0.5f;
			commendDelay = 0f;
			chamovestat = 19;
			combotime = 1f;
		}
		else if (myanimation.IsPlaying("run"))
		{
			movespeed = movespeed_origin;
			if (chamovestat == 2)
			{
				// 持续奔跑满 3 秒进入长跑冲刺态（chamovestat = 3），扩大索敌半径并触发冲刺斩
				if (longdash < 3f)
				{
					longdash += Time.deltaTime;
				}
				else if (chamovestat != 3)
				{
					ef_blur.gameObject.SetActive(true);
					if (!noeagle)
					{
						pet_eagle.gameObject.SetActive(true);
					}
					chamovestat = 3;
					mycollider.center = collider_horse;
					mycollider.radius = 0.2f;
				}
			}
			else if (chamovestat != 3)
			{
				pet_ing = false;
				skill_ing = false;
				grabstart = false;
				longdash = 0f;
				chamovestat = 2;
				mycollider.radius = collider_radius;
				mycollider.center = collider_center;
				mycollider.enabled = false;
				mycollider.enabled = true;
			}
		}
		else if (myanimation.IsPlaying("walk"))
		{
			if (chamovestat != 1)
			{
				mycollider.enabled = true;
				chamovestat = 1;
			}
		}
		else if (myanimation.IsPlaying("idle"))
		{
			chamovestat = 0;
		}
		// 4. 允许自由移动的时段（待机/移动/骑乘/旋风斩）：衰减连击计时与速度惯性，并裁剪在战场边界内
		if (!myanimation.isPlaying || chamovestat <= 10 || chamovestat > 200)
		{
			combotime -= 2f * Time.deltaTime;
			if (directionVector == Vector3.zero || chamovestat < 0)
			{
				myanimation.CrossFade("idle");
			}
			else
			{
				rotate = Quaternion.LookRotation(directionVector);
				if (rideon)
				{
					if (!(clone_ride == null) && clone_ride.speed < 0.6f)
					{
						clone_ride.speed = 0.6f;
						movespeed = 0.8f;
						clone_ride.layer = 3;
						script_horse.RunStart(true);
					}
					speedfactor = 7f;
				}
				else if (speedfactor > 4.5f)
				{
					speedfactor -= 2f * Time.deltaTime;
					myanimation.CrossFade("run");
				}
				else if (speedfactor > 0.2f)
				{
					speedfactor -= 2f * Time.deltaTime;
					myanimation.CrossFade("walk");
					myanimation["walk"].speed = speedfactor / 7.5f + 0.2f;
					movespeed = speedfactor / 12f;
				}
				else
				{
					directionVector = Vector3.zero;
				}
				chapos += directionVector * Time.deltaTime * movespeed;
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, rotate, Time.deltaTime * 8f);
			}
		}
		chapos[0] = Mathf.Clamp(chapos[0], 0f - limit_x, limit_x);
		chapos[2] = Mathf.Clamp(chapos[2], limit_y_b, limit_y_f);
		mytransform.position = chapos;
	}
}
