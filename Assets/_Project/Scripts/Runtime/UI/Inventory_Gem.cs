using UnityEngine;

/// <summary>
/// 关卡结算非装备奖励（强化石、宝物、封印之洞钥匙）的随机发放与弹窗展示控制器。
/// </summary>
public class Inventory_Gem : MonoBehaviour
{
	public Texture2D[] jeweltex = new Texture2D[5];

	private Texture2D getitem_tex;

	public GUIStyle bt_yesno;

	public Texture2D bg_material;

	public Texture2D icon_key;

	public GUISkin basicSkin;

	private int getitem_grade;

	private short getitem;

	private int cur_stage_index;

	private int language;

	private int posX = 176;

	private int posY = 94;

	private UI_result script_ui;

	/// <summary>
	/// 初始化语言配置、结算界面引用与当前关卡索引。
	/// </summary>
	private void Awake()
	{
		language = PlayerPrefs.GetInt("language");
		script_ui = GameObject.FindWithTag("ui").GetComponent<UI_result>();
		cur_stage_index = Crypto.Load_int_key("cur_stage_index");
	}

	/// <summary>
	/// 按最高通关进度与当前关卡随机发放宝物、强化石或洞穴钥匙，写入存档并打开结算奖励展示。
	/// </summary>
	public void GetItem()
	{
		int max_stage_index = script_ui.max_stage_index;
		// 随机权重范围：0~2 宝物，3~9 强化石，10~12 洞穴钥匙
		int rewardRoll = 0;
		if (cur_stage_index == max_stage_index && max_stage_index == 12)
		{
			// 首次通关第 13 关（索引 12）时固定必得首把封印之洞钥匙
			rewardRoll = 12;
		}
		else if (max_stage_index > 12)
		{
			rewardRoll = Random.Range(0, 13);
		}
		else if (max_stage_index >= 3)
		{
			rewardRoll = Random.Range(0, 10);
		}
		if (rewardRoll < 3)
		{
			// getitem = 2：获得随机宝物（编号 1~24）
			getitem = 2;
			int[] treasureCounts = PlayerPrefsX.GetIntArray("treasure");
			int treasureId = Random.Range(1, 25);
			getitem_tex = Resources.Load("treasure" + treasureId) as Texture2D;
			treasureCounts[treasureId - 1]++;
			PlayerPrefsX.SetIntArray("treasure", treasureCounts);
		}
		else if (rewardRoll < 10)
		{
			// getitem = 1：获得强化石，随机值经两次开方映射到 0~4 级（关卡越靠后越容易产出高阶强化石）
			getitem = 1;
			int[] gemCounts = PlayerPrefsX.GetIntArray(SaveKeys.GemCounts);
			int weightedRoll = Random.Range(0, 625) - cur_stage_index * 5;
			weightedRoll = Mathf.Max(0, weightedRoll);
			float sqrtRoll = Mathf.Sqrt(weightedRoll);
			getitem_grade = 4 - (int)Mathf.Sqrt(sqrtRoll);
			getitem_tex = jeweltex[getitem_grade];
			gemCounts[getitem_grade]++;
			PlayerPrefsX.SetIntArray(SaveKeys.GemCounts, gemCounts);
			script_ui.GetGem();
		}
		else
		{
			// getitem = 3：获得封印之洞钥匙
			getitem = 3;
			getitem_tex = icon_key;
			int caveKeyCount = Crypto.Load_int_key(SaveKeys.CaveKeyCount);
			caveKeyCount++;
			Crypto.Save_int_key(SaveKeys.CaveKeyCount, caveKeyCount);
		}
		script_ui.OpenShop();
	}

	/// <summary>
	/// 以 960x640 基准分辨率绘制奖励道具图标、名称及领取按钮。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.depth = -5;
		if (getitem > 0)
		{
			GUI.DrawTexture(Crypto.Rect2(posX, posY, 128f, 128f), bg_material);
			GUI.DrawTexture(Crypto.Rect2(posX + 48, posY + 46, 32f, 32f), getitem_tex);
			if (GUI.Button(Crypto.Rect2(posX + 32, posY + 92, 64f, 32f), Language.intxt[language, 45], bt_yesno))
			{
				script_ui.GoNext();
				getitem = 0;
			}
			if (getitem == 1)
			{
				GUI.Label(Crypto.Rect2(posX, posY + 10, 128f, 14f), Language.intxt[language, 253] + "  LV " + (getitem_grade + 1), "txt12_w");
			}
			else if (getitem == 2)
			{
				GUI.Label(Crypto.Rect2(posX, posY + 10, 128f, 14f), Language.intxt[language, 254], "txt12_w");
			}
			else if (getitem == 3)
			{
				GUI.Label(Crypto.Rect2(posX, posY + 10, 128f, 14f), Language.intxt[language, 255], "txt12_w");
			}
		}
	}
}
