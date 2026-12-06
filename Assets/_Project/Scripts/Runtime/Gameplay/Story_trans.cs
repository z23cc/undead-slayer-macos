using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 跨场景持久化的序章/尾声过场剧情总控脚本（DontDestroyOnLoad）。
/// 负责串联 Story_1 至 Story_5 的黑屏转场、旁白字幕、电影宽银幕黑边与跳过按钮，
/// 在首次序章结束时解锁初始双宠物等级并切入世界地图 Map。
/// </summary>
public class Story_trans : MonoBehaviour
{
	public Texture2D black2;

	private bool b_delay = true;

	private bool cinema_window = true;

	private float f_delay = 2f;

	private float color_alpha = 1f;

	private int story_index;

	private GameObject cha1;

	private GameObject horse;

	private Cha_Control script_cha;

	public GUISkin basicSkin;

	public GUIStyle bt_skip;

	private string[] storytxt = new string[8];

	private int language;

	private int max_stage_index = -1;

	private void Awake()
	{
		Object.DontDestroyOnLoad(base.transform.gameObject);
	}

	/// <summary>
	/// 根据最高通关进度加载对应多语言旁白字幕（-1 为新档开场序章，否则为通关后尾声剧情）。
	/// </summary>
	private void Start()
	{
		language = PlayerPrefs.GetInt("language");
		cha1 = GameObject.FindWithTag("Player");
		horse = GameObject.Find("pet_horse");
		script_cha = cha1.GetComponent<Cha_Control>();
		max_stage_index = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
		// max_stage_index == -1：新档开场序章（夏侯惇与曹操）；否则为通关尾声（夏侯惇与夏侯渊）
		if (max_stage_index == -1)
		{
			storytxt[0] = Language.intxt[language, 37];
			storytxt[1] = " ";
			storytxt[2] = Language.intxt[language, 38];
			storytxt[3] = Language.intxt[language, 39];
			storytxt[4] = Language.intxt[language, 40];
			storytxt[5] = Language.intxt[language, 41];
			storytxt[6] = Language.intxt[language, 42];
			storytxt[7] = Language.intxt[language, 43];
		}
		else
		{
			storytxt[0] = Language.intxt[language, 362];
			storytxt[1] = " ";
			storytxt[2] = Language.intxt[language, 363];
			storytxt[3] = Language.intxt[language, 364];
			storytxt[4] = Language.intxt[language, 365];
			storytxt[5] = Language.intxt[language, 366];
			storytxt[6] = Language.intxt[language, 367];
			storytxt[7] = Language.intxt[language, 368];
		}
	}

	/// <summary>
	/// 触发持续 t 秒的黑屏字幕遮罩，倒计时归零后执行下一幕剧情切换。
	/// </summary>
	public void ScreenOn(float t)
	{
		b_delay = true;
		f_delay = t;
	}

	/// <summary>
	/// 按当前幕次 story_index（0~7）执行镜头调度、角色脚本切换与过场场景加载。
	/// </summary>
	public void Story_Contents()
	{
		switch (story_index)
		{
		case 0:
			cinema_window = true;
			break;
		case 1:
			cinema_window = false;
			base.GetComponent<AudioSource>().Play();
			break;
		case 2:
		{
			cinema_window = true;
			cha1.transform.position = Vector3.zero;
			GameObject npcObj = GameObject.Find("npc");
			npcObj.transform.position = Vector3.right * -0.1f;
			Camera.main.GetComponent<Cam_Move>().LookTarget(npcObj.transform, 25, 10f);
			script_cha.WakToward(horse.transform.position, false, true);
			break;
		}
		case 3:
			SceneManager.LoadScene("Story_2");
			break;
		case 4:
			GameObject.Find("cha1_riding").GetComponent<Cha_Control_ride_cha_story1>().CrynStop();
			GameObject.Find("pet_horse_riding").GetComponent<Cha_Control_ride_horse_story>().Scene_third();
			SceneManager.LoadScene("Story_3");
			break;
		case 5:
		{
			Object.Destroy(GameObject.Find("pet_horse_riding"));
			GameObject ridingHeroObj = GameObject.Find("cha1_riding");
			Object.Destroy(ridingHeroObj.GetComponent<Cha_Control_ride_cha_story1>());
			ridingHeroObj.AddComponent<Cha_Control_ride_cha_story2>();
			SceneManager.LoadScene("Story_4");
			break;
		}
		case 6:
			GameObject.Find("Main_Camera").GetComponent<Cam_Move_story2>().ShowOff();
			Object.Destroy(GameObject.Find("cha1_riding"));
			SceneManager.LoadScene("Story_5");
			break;
		case 7:
			GameObject.Find("Main_Camera").GetComponent<Cam_Move_story>().ShowOff();
			// 新档首次结束序章时初始化两只宠物的默认等级 {1, 1}
			if (max_stage_index == -1)
			{
				int[] initialPetGrades = new int[2] { 1, 1 };
				PlayerPrefsX.SetIntArray("petgrade", initialPetGrades);
			}
			SceneManager.LoadScene("Map");
			cinema_window = false;
			break;
		}
	}

	/// <summary>
	/// 驱动黑屏透明度淡入/淡出，并在黑屏延时结束后推进 story_index。
	/// </summary>
	private void Update()
	{
		if (b_delay)
		{
			color_alpha += Time.deltaTime * 2f;
			color_alpha = Mathf.Clamp(color_alpha, 0f, 1f);
			f_delay -= Time.deltaTime;
			if (f_delay <= 0f)
			{
				f_delay = 0f;
				b_delay = false;
				Story_Contents();
				story_index++;
			}
		}
		else
		{
			color_alpha -= Time.deltaTime * 2f;
			color_alpha = Mathf.Clamp(color_alpha, 0f, 1f);
		}
	}

	/// <summary>
	/// 渲染电影上下黑边、过场黑幕旁白、NEXT 跳过按钮（第 4 幕起可用），并在终幕淡出后销毁自身。
	/// </summary>
	private void OnGUI()
	{
		GUI.skin = basicSkin;
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.depth = -1;
		if (cinema_window)
		{
			ScreenAdapter.DrawFullScreenCinemaBars(black2, 64f, 64f);
		}
		if (color_alpha == 0f)
		{
			if (story_index >= 8)
			{
				Object.Destroy(base.gameObject);
			}
			else if (story_index > 3 && GUI.Button(Crypto.Rect2(400f, 290f, 64f, 32f), "NEXT", bt_skip))
			{
				ScreenOn(1f);
			}
		}
		else if (b_delay)
		{
			GUI.depth = -8;
			GUI.color = new Color(0f, 0f, 0f, color_alpha);
			ScreenAdapter.DrawFullScreenTexture(black2);
			GUI.color = Color.white;
			GUI.Label(Crypto.Rect2(0f, 0f, 480f, 320f), string.Empty + storytxt[story_index], "txt12_w");
			if (story_index >= 7)
			{
				base.GetComponent<AudioSource>().volume -= Time.deltaTime;
			}
		}
		else if (!b_delay)
		{
			GUI.color = new Color(0f, 0f, 0f, color_alpha);
			ScreenAdapter.DrawFullScreenTexture(black2);
		}
	}
}
