using UnityEngine;

/// <summary>
/// 剧情序章/教学关卡专属敌人 AI 控制器，固定追击剧情 NPC（NPC1）并轮流施展三段剧情攻击，
/// 支持玩家受击与格挡判定，阵亡时通知 Spawn_story 推进剧情流程。
/// </summary>
public class AI_StoryEnemy : MonoBehaviour, IGrabbable
{
	public int enemykind;

	private Texture originTex;

	public int monmovestat;

	public AudioClip move;

	public AudioClip scream;

	public AudioClip death;

	public AudioClip stab;

	public AudioClip kick;

	private Transform mon_destroy;

	private Transform mytransform;

	private Transform hpbar;

	private Vector3 chapos;

	private Vector3 targetpos;

	private bool life = true;

	private bool impact;

	private bool attackstart;

	private bool dash;

	private int currentattack;

	private float movespeed;

	private float attackrange;

	private bool downhigh;

	private bool downhigh2;

	private int hp;

	private int maxhp;

	private int block;

	private float runspeed;

	private float firerange;

	public Transform target;

	private Transform cha1;

	private Quaternion lookrotation;

	private Vector3 directionVector;

	private float damage;

	private int accuracy;

	private Cha_Control script_cha;

	private SoundEf_slash script_sound;

	private Cam_Move script_cam;

	private Hp_bar script_hpbar;

	private NPC1 script_npc;

	private Monster_efs script_monEf;

	private monster enemy;

	private Animation myanimation;

	private AudioSource myaudio;

	private Rigidbody myrigidbody;

	/// <summary>
	/// 缓存自身 Transform、Animation、AudioSource 与 Rigidbody 引用。
	/// </summary>
	private void Awake()
	{
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		myaudio = base.GetComponent<AudioSource>();
		myrigidbody = base.GetComponent<Rigidbody>();
	}

	/// <summary>
	/// 初始化剧情敌人固定低血量（5 点）与动画层速度，创建隐藏血条和脚底阴影并开始朝目标移动。
	/// </summary>
	private void Start()
	{
		GameObject respawnObject = GameObject.FindWithTag("Respawn");
		enemy = respawnObject.GetComponent<DB_Monster>().enemy[enemykind];
		maxhp = 5;
		block = enemy._block;
		runspeed = enemy._runspeed;
		firerange = 0.22f;
		myanimation["move"].speed = enemy._speed_move;
		myanimation["down"].speed = 0.24f;
		myanimation["down_high"].speed = 0.28f;
		myanimation["stop"].speed = 0.1f;
		myanimation["story_attack1"].speed = 0.3f;
		myanimation["story_attack1_i"].speed = 0.3f;
		myanimation["story_attack2"].speed = 0.3f;
		myanimation["story_attack2_i"].speed = 0.3f;
		myanimation["story_attack3"].speed = 0.3f;
		myanimation["story_attack3_i"].speed = 0.3f;
		myanimation["idle"].speed = enemy._speed_idle;
		myanimation["down"].layer = 2;
		myanimation["down_high"].layer = 2;
		myanimation["move"].layer = 0;
		myanimation["stop"].layer = 0;
		myanimation["story_attack1"].layer = 1;
		myanimation["story_attack1_i"].layer = 1;
		myanimation["story_attack2"].layer = 1;
		myanimation["story_attack2_i"].layer = 1;
		myanimation["story_attack3"].layer = 1;
		myanimation["story_attack3_i"].layer = 1;
		myanimation["idle"].layer = 0;
		monmovestat = 0;
		originTex = mytransform.Find("mon").GetComponent<Renderer>().material.mainTexture;
		cha1 = GameObject.FindWithTag("Player").transform;
		script_cha = cha1.gameObject.GetComponent<Cha_Control>();
		script_sound = GameObject.FindWithTag("sound").GetComponent<SoundEf_slash>();
		script_cam = Camera.main.GetComponent<Cam_Move>();
		script_monEf = GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>();
		hpbar = script_monEf.CreatHpbar(new Vector2(0.05f, 0.01f), false, false);
		script_npc = target.GetComponent<NPC1>();
		script_hpbar = hpbar.GetComponent<Hp_bar>();
		hp = maxhp;
		accuracy = script_cha.hitrate;
		script_hpbar.Damaged(maxhp, hp, mytransform, 0.15f, 0);
		script_monEf.CreatShadow(mytransform.Find("Bone_pelvis"), 1f);
		hpbar.GetComponent<Renderer>().enabled = false;
		myanimation.Play("move");
	}

	/// <summary>
	/// 抓取处决空实现：剧情演出敌人不允许被玩家抓取处决。
	/// </summary>
	public void Grabed()
	{
	}

	/// <summary>
	/// 响应玩家攻击碰撞体触发，按攻击层级结算格挡、击退、受击动画及剧情敌人死亡回调。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		// 仅响应玩家普通/重击/击退等攻击层（Layer >= 20）
		if (other.gameObject.layer < 20)
		{
			return;
		}
		currentattack = 0;
		hpbar.GetComponent<Renderer>().enabled = true;
		accuracy = script_cha.hitrate;
		attackstart = false;
		downhigh2 = script_cha.attack_rising;
		Vector3 knockbackDir = Vector3.Normalize(mytransform.position - chapos);
		float knockbackForce = 0f;
		int blockRoll = 0;
		switch (other.gameObject.layer)
		{
		case 20:
			// Layer 20：普通攻击（随机掷骰参与格挡判定）
			knockbackForce = 50f;
			blockRoll = Random.Range(0, 100);
			damage = script_cha.atk;
			script_cam.Hitcam();
			downhigh = false;
			break;
		case 21:
			// Layer 21：重击（blockRoll 固定为 100 以跳过格挡，强制高浮空）
			knockbackForce = 30f;
			blockRoll = 100;
			damage = script_cha.atk;
			script_cam.Hitcam2(1f);
			downhigh = true;
			break;
		case 28:
			// Layer 28：击退攻击
			knockbackForce = 50f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			movespeed = 0f;
			break;
		}
		if (blockRoll < block - accuracy && monmovestat >= 0)
		{
			script_cha.Blocked(mytransform.position);
			myrigidbody.AddForce(knockbackDir * 10f);
		}
		else
		{
			script_sound.SoundOn(1);
			myanimation.Stop();
			if (downhigh || downhigh2)
			{
				mytransform.Rotate(0f, Random.Range(0, 360), 0f);
				myanimation.Play("down_high");
			}
			else
			{
				myanimation.Play("down");
			}
			myrigidbody.AddForce(knockbackDir * knockbackForce);
			script_monEf.CreatBlood(mytransform.position, directionVector);
			hp -= (int)damage;
			script_hpbar.Damaged(maxhp, hp, mytransform, 0.15f, 0);
			if (scream != null)
			{
				myaudio.PlayOneShot(scream);
			}
		}
		if (hp <= 0 && life)
		{
			monmovestat = -4;
			life = false;
			script_sound.SoundOn(4);
			Object.Destroy(base.gameObject);
			Object.Destroy(hpbar.gameObject);
			Vector3 deathPosition = mytransform.position;
			deathPosition[1] = 0f;
			script_monEf.EnemyDead(2, deathPosition, originTex, mytransform.localScale, knockbackDir);
			GameObject.FindWithTag("Respawn").GetComponent<Spawn_story>().StoryEnemyDead();
		}
	}

	/// <summary>
	/// 按连击段数索引（0~2）播放对应的剧情攻击前摇及其排队命中动画。
	/// </summary>
	public void Attack(int _kind)
	{
		switch (_kind)
		{
		case 0:
		{
			myanimation.Play("story_attack1");
			AnimationState attack1ImpactState = myanimation.PlayQueued("story_attack1_i", QueueMode.CompleteOthers);
			attack1ImpactState.speed = myanimation["story_attack1_i"].speed;
			break;
		}
		case 1:
		{
			myanimation.Play("story_attack2");
			AnimationState attack2ImpactState = myanimation.PlayQueued("story_attack2_i", QueueMode.CompleteOthers);
			attack2ImpactState.speed = myanimation["story_attack2_i"].speed;
			break;
		}
		case 2:
		{
			myanimation.Play("story_attack3");
			AnimationState attack3ImpactState = myanimation.PlayQueued("story_attack3_i", QueueMode.CompleteOthers);
			attack3ImpactState.speed = myanimation["story_attack3_i"].speed;
			break;
		}
		}
	}

	/// <summary>
	/// 逐帧更新剧情敌人的动画状态机、朝向 NPC 目标的位移与三段攻击触发节奏。
	/// </summary>
	private void Update()
	{
		if (!life)
		{
			return;
		}
		targetpos = target.position;
		chapos = cha1.position;
		attackrange = Vector3.Distance(mytransform.position, targetpos);
		// monmovestat 状态值：-4 死亡，-1 受击倒地，1 移动/停驻，11 攻击前摇，12 攻击命中帧（触发 NPC1 受击）
		if (myanimation.IsPlaying("down_high"))
		{
			directionVector = Vector3.Normalize(targetpos - mytransform.position);
			monmovestat = -1;
		}
		else if (myanimation.IsPlaying("down"))
		{
			directionVector = Vector3.Normalize(targetpos - mytransform.position);
			monmovestat = -1;
		}
		else if (myanimation.IsPlaying("story_attack1") || myanimation.IsPlaying("story_attack2") || myanimation.IsPlaying("story_attack3"))
		{
			directionVector = Vector3.Normalize(targetpos - mytransform.position);
			impact = false;
			monmovestat = 11;
			if (directionVector != Vector3.zero)
			{
				lookrotation = Quaternion.LookRotation(directionVector);
				mytransform.rotation = Quaternion.Slerp(mytransform.rotation, lookrotation, Time.deltaTime * 6f);
			}
			// 首次突进按恒速前移，完成过一次命中后改用 Lerp 紧贴目标
			if (!dash)
			{
				mytransform.position += directionVector * Time.deltaTime * 0.7f;
			}
			else
			{
				mytransform.position = Vector3.Lerp(mytransform.position, target.position, Time.deltaTime * 5f);
			}
		}
		else if (myanimation.IsPlaying("story_attack1_i") || myanimation.IsPlaying("story_attack2_i") || myanimation.IsPlaying("story_attack3_i"))
		{
			dash = true;
			monmovestat = 12;
			if (!impact)
			{
				script_npc.Behit();
				impact = true;
				if (stab != null)
				{
					myaudio.PlayOneShot(stab);
				}
			}
			directionVector = Vector3.Normalize(targetpos - mytransform.position);
			if (directionVector != Vector3.zero)
			{
				lookrotation = Quaternion.LookRotation(directionVector);
				mytransform.rotation = Quaternion.Slerp(mytransform.rotation, lookrotation, Time.deltaTime * 6f);
			}
		}
		else if (myanimation.IsPlaying("move") || myanimation.IsPlaying("stop") || !myanimation.isPlaying)
		{
			directionVector = Vector3.Normalize(targetpos - mytransform.position);
			attackstart = false;
			monmovestat = 1;
			mytransform.position += directionVector * Time.deltaTime * movespeed;
			if (directionVector != Vector3.zero)
			{
				lookrotation = Quaternion.LookRotation(directionVector);
			}
			mytransform.rotation = Quaternion.Slerp(mytransform.rotation, lookrotation, Time.deltaTime * 3f);
		}
		else
		{
			monmovestat = 1;
		}
		// 距离判定：超出 1.1 保持追击速度，进入攻击距离 firerange 后轮流发动三段剧情攻击
		if (attackrange > 1.1f)
		{
			movespeed = runspeed;
		}
		else if (attackrange < firerange)
		{
			if (!attackstart)
			{
				if (monmovestat >= 0)
				{
					Attack(currentattack);
					currentattack = (currentattack + 1) % 3;
					attackstart = true;
				}
			}
			else
			{
				myanimation.CrossFade("stop");
			}
		}
		else
		{
			movespeed = runspeed;
			myanimation.CrossFade("move");
		}
	}
}
