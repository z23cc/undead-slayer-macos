using UnityEngine;

/// <summary>
/// 骑马奔袭关卡的无限卷轴道路拼接与障碍/魂石/敌人对象池控制器。
/// 负责双段道路循环滚动、定时随机布置魂石队列、拒马路障或侧翼拦截敌人，并在跑完目标段数后触发骑乘结束。
/// </summary>
public class Map_Compose : MonoBehaviour, ILoadingFinishListener
{
	private const int MAXCOIN = 14;

	private const int MAXOBJ = 7;

	private const int MAXENEMY = 3;

	public Transform[] map = new Transform[5];

	public Transform soulstone;

	public Transform barricate;

	public Transform enemy;

	public Transform dummy_gui;

	private float[] mapposZ = new float[2];

	private Transform[] clone_pmap = new Transform[2];

	private Transform[] c_soulstone = new Transform[14];

	private Transform[] c_barricate = new Transform[7];

	private Transform[] c_enemy = new Transform[3];

	private int count_soulstone;

	private int count_barricate;

	private short maplength;

	private float ss_creat_delay;

	private float ss_creat_time = 100f;

	public int finalmap = 1;

	private Transform clone_obj;

	private float ss_posX;

	private float barricate_posX;

	private int negative_factor;

	private int tutorial = -1;

	private void Awake()
	{
		GameObject loadingFlagObj = GameObject.Find("Loading_f");
		if (loadingFlagObj == null)
		{
			LoadingFinish();
			Camera.main.transform.GetChild(0).gameObject.SetActive(true);
		}
	}

	/// <summary>
	/// 加载完成后开启障碍/魂石生成节拍；首次进入骑马关（tutorial == 5）时暂停时间并弹出操作教学。
	/// </summary>
	public void LoadingFinish()
	{
		ss_creat_time = Random.Range(1.5f, 2f);
		ss_creat_delay = 0f;
		tutorial = Crypto.Load_int_key("tutorial");
		if (tutorial == 5)
		{
			dummy_gui.gameObject.SetActive(true);
			Time.timeScale = 1E-06f;
			Crypto.Save_int_key("tutorial", -1);
			GameObject.Find("pet_horse_riding").GetComponent<AudioSource>().Stop();
		}
	}

	/// <summary>
	/// 按当前章节地形实例化 2 段首尾相接（间隔 40f）的循环道路，并预分配敌人、路障与魂石对象池。
	/// </summary>
	private void Start()
	{
		base.GetComponent<AudioSource>().volume = PlayerPrefs.GetFloat("vol_bgm");
		AudioListener.volume = PlayerPrefs.GetFloat("vol_master");
		float mapOffsetZ = 0f;
		int stageKind = Crypto.Load_int_key("cur_stage_kind");
		for (int i = 0; i < 2; i++)
		{
			mapposZ[i] += mapOffsetZ;
			mapOffsetZ += 40f;
			clone_pmap[i] = (Transform)Object.Instantiate(map[stageKind - 1], Vector3.forward * mapposZ[i], Quaternion.identity);
		}
		for (int j = 0; j < 3; j++)
		{
			c_enemy[j] = (Transform)Object.Instantiate(enemy, (3 + j) * Vector3.one, Quaternion.identity);
		}
		for (int k = 0; k < 7; k++)
		{
			c_barricate[k] = (Transform)Object.Instantiate(barricate, -2f * Vector3.forward, Quaternion.identity);
		}
		for (int soulIndex = 0; soulIndex < 14; soulIndex++)
		{
			c_soulstone[soulIndex] = (Transform)Object.Instantiate(soulstone, -2f * Vector3.forward, Quaternion.identity);
		}
	}

	/// <summary>
	/// 每帧推进随机事件生成器（魂石斜列、侧翼敌兵、拒马阵）及双段道路的无限后移拼接。
	/// </summary>
	private void Update()
	{
		ss_creat_delay += Time.deltaTime;
		if (ss_creat_delay >= ss_creat_time)
		{
			// 随机事件权重（0~19）：12~19 生成 8 颗斜列魂石；6~11 刷 1 名侧翼敌兵；0~5（钳制至 >=2）生成拒马路障阵
			int spawnRoll = Random.Range(0, 20);
			if (spawnRoll < 2)
			{
				spawnRoll = 2;
			}
			if (spawnRoll >= 12)
			{
				barricate_posX = Random.Range(-0.06f, 0.06f);
				ss_posX = Random.Range(-0.3f, 0.3f);
				for (int i = 0; i < 8; i++)
				{
					c_soulstone[count_soulstone].position = Vector3.right * (ss_posX + barricate_posX * (float)i) + Vector3.forward * (2f + 0.3f * (float)i);
					count_soulstone = (count_soulstone + 1) % 14;
				}
			}
			else if (spawnRoll >= 6)
			{
				for (int j = 0; j < 3; j++)
				{
					if (!c_enemy[j].gameObject.activeSelf)
					{
						// 随机取 -1 或 +1，决定拦截敌兵从道路左/右外侧切入
						int spawnSide = Random.Range(0, 2) * 2 - 1;
						c_enemy[j].gameObject.SetActive(true);
						c_enemy[j].position = new Vector3((float)spawnSide * 1.4f, 0f, Random.Range(-0.2f, 0.7f));
						break;
					}
				}
			}
			else
			{
				ss_posX = Random.Range(-0.3f, 0.3f);
				c_soulstone[count_soulstone].position = Vector3.right * ss_posX + Vector3.forward * 3f;
				count_soulstone = (count_soulstone + 1) % 14;
				barricate_posX = ss_posX - 0.18f * (float)spawnRoll * 0.5f;
				negative_factor = 0;
				for (int k = 0; k < spawnRoll + 2; k++)
				{
					c_barricate[count_barricate].position = Vector3.right * barricate_posX + Vector3.forward * (2.2f + Random.Range(-0.1f, 0.1f));
					c_barricate[count_barricate].rotation = Quaternion.Euler(0f, negative_factor + Random.Range(-24, 24), 0f);
					barricate_posX += 0.18f;
					negative_factor += 180;
					count_barricate = (count_barricate + 1) % 7;
				}
			}
			ss_creat_time = Random.Range(1.6f, 2f);
			ss_creat_time = 1.6f;
			ss_creat_delay = 0f;
		}
		// 双段 40f 道路以 -1.8f/s 向后滚动，越过 -40f 后瞬移 +80f 接续前端并累加完成段数
		for (int segmentIndex = 0; segmentIndex < 2; segmentIndex++)
		{
			mapposZ[segmentIndex] += -1.8f * Time.deltaTime;
			if (mapposZ[segmentIndex] < -40f)
			{
				mapposZ[segmentIndex] += 80f;
				clone_pmap[segmentIndex].position = Vector3.forward * mapposZ[segmentIndex];
				maplength++;
				if (maplength >= finalmap)
				{
					GameObject.Find("pet_horse_riding").GetComponent<Cha_Control_ride_horse>().RidingFinish();
				}
			}
			clone_pmap[segmentIndex].position = Vector3.forward * mapposZ[segmentIndex];
		}
	}
}
