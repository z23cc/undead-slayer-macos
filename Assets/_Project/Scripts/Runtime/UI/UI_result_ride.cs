using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 骑马收集金币奖励关结算界面控制器：统计拾取金币、击杀收益、受击损失与坐骑被动加成，
/// 播放结算面板滑入与金币入账流程，并在返回世界地图时清理跨场景保留的骑乘角色对象。
/// </summary>
public class UI_result_ride : MonoBehaviour
{
	private float show_delay;

	private float posX = 1000f;

	private bool show_ui;

	private bool getpoint;

	private bool movefinish;

	private int coin;

	private int jade;

	private int getcoin;

	private int getcoin_og;

	private int count_coin;

	private int count_monster;

	private int count_behit;

	private int count_loss;

	private float getcoin_f;

	private int language;

	private bool gonext;

	public GUISkin basicSkin;

	public Texture2D bg_asset;

	public Texture2D bg_list;

	public Texture2D img_map;

	public GUIStyle bt_empty;

	private int[] pet_passiveskill = new int[2];

	private Cha_Control_ride_cha script_cha;

	/// <summary>
	/// 恢复正常时间流速。
	/// </summary>
	private void Awake()
	{
		Time.timeScale = 1f;
	}

	/// <summary>
	/// 读取资产、语言音量与坐骑被动等级，并从骑乘主角脚本汇总金币、击杀、受击损耗及宠物加成。
	/// </summary>
	private void Start()
	{
		pet_passiveskill = PlayerPrefsX.GetIntArray(SaveKeys.PetPassiveSkillLevels);
		language = PlayerPrefs.GetInt("language");
		base.GetComponent<AudioSource>().volume = PlayerPrefs.GetFloat("vol_bgm");
		AudioListener.volume = PlayerPrefs.GetFloat("vol_master");
		coin = Crypto.Load_int_key(SaveKeys.Coin);
		jade = Crypto.Load_int_key(SaveKeys.Jade);
		script_cha = GameObject.FindWithTag("Player").GetComponent<Cha_Control_ride_cha>();
		getcoin = script_cha.amount_soulstone;
		getcoin_og = getcoin;
		count_monster = script_cha.count_monster;
		count_coin = script_cha.count_coin;
		count_behit = script_cha.count_behit;
		// 每击杀 1 只怪物折合 3 枚金币，理论总收益减去最终剩余即为受击掉落损失
		count_loss = count_monster * 3 + count_coin - getcoin;
		count_loss = Mathf.Max(0, count_loss);
		// 坐骑（索引 0）被动技能每级提供 +10% 金币收益加成
		getcoin += (int)((float)(getcoin * pet_passiveskill[0]) * 0.1f);
	}

	/// <summary>
	/// 驱动面板滑入动画与 1 秒延迟后的金币滚字结算，结算完成后将收益写入存档并显示返回地图按钮。
	/// </summary>
	private void Update()
	{
		if (getpoint)
		{
			getcoin_f += Time.deltaTime * 20f;
			if (getcoin_f >= (float)getcoin)
			{
				getcoin_f = getcoin;
				getpoint = false;
				coin += getcoin;
				Crypto.Property_change(getcoin, false);
				gonext = true;
			}
		}
		else if (!show_ui)
		{
			show_delay += Time.deltaTime;
			if (show_delay > 1f)
			{
				getpoint = true;
				show_ui = true;
			}
		}
		if (!movefinish)
		{
			posX = Mathf.MoveTowards(posX, 270f, Time.deltaTime * 1200f);
			if (posX == 270f)
			{
				movefinish = true;
			}
		}
		if (DesktopPlatform.IsDesktop && gonext && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.JoystickButton1)))
		{
			SceneManager.LoadScene("Map");
			GameObject pObj = GameObject.FindWithTag("Player");
			if (pObj != null) Object.Destroy(pObj);
			GameObject gObj = GameObject.FindWithTag("general");
			if (gObj != null) Object.Destroy(gObj);
		}
	}

	/// <summary>
	/// 绘制顶部金币/曲玉资产栏、骑马奖励明细面板（含坐骑加成）及返回世界地图按钮。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.DrawTexture(Crypto.Rect2(112f, 0f, 256f, 32f), bg_asset);
		GUI.Label(Crypto.Rect2(146f, 6f, 80f, 14f), string.Empty + coin, "txt12_w");
		GUI.Label(Crypto.Rect2(280f, 6f, 64f, 14f), string.Empty + jade, "txt12_w");
		if (show_ui)
		{
			GUI.DrawTexture(Crypto.Rect2(posX, 64f, 180f, 135f), bg_list);
			GUI.Label(Crypto.Rect2(300f, 96f, 124f, 14f), string.Empty + count_coin, "txt12_0");
			GUI.Label(Crypto.Rect2(348f, 96f, 124f, 14f), string.Empty + count_coin, "txt12_0");
			GUI.Label(Crypto.Rect2(300f, 121f, 124f, 14f), string.Empty + count_monster, "txt12_0");
			GUI.Label(Crypto.Rect2(348f, 121f, 124f, 14f), string.Empty + count_monster * 3, "txt12_0");
			GUI.Label(Crypto.Rect2(300f, 146f, 124f, 14f), string.Empty + count_behit, "txt12_0");
			GUI.Label(Crypto.Rect2(348f, 146f, 124f, 14f), string.Empty + count_loss, "txt12_0");
			if (getcoin == getcoin_og)
			{
				GUI.Label(Crypto.Rect2(348f, 171f, 124f, 14f), string.Empty + getcoin, "txt12_0");
			}
			else
			{
				GUI.Label(Crypto.Rect2(320f, 171f, 124f, 14f), string.Empty + getcoin_og, "txt12_0");
				GUI.Label(Crypto.Rect2(348f, 171f, 124f, 14f), "(+" + (getcoin - getcoin_og) + ")", "txt12_b");
			}
			GUI.Label(Crypto.Rect2(posX, 70f, 180f, 14f), Language.intxt[language, 305], "txt14_w");
		}
		if (gonext)
		{
			GUI.DrawTexture(Crypto.Rect2(400f, 250f, 64f, 64f), img_map);
			if (GUI.Button(Crypto.Rect2(400f, 250f, 64f, 64f), Language.intxt[language, 202], bt_empty))
			{
				// 返回大地图并销毁从骑乘关卡 DontDestroyOnLoad 携带过来的主角与副将实例
				SceneManager.LoadScene("Map");
				Object.Destroy(GameObject.FindWithTag("Player"));
				Object.Destroy(GameObject.FindWithTag("general"));
			}
		}
	}
}
