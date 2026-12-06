using UnityEngine;

/// <summary>
/// 世界地图与关卡前后的 AVG 剧情对白播放器。
/// 负责按 DB_Scenario 与 Language_Scenario 演出左右双角色立绘的滑入、换图、震动与退场动画，
/// 渲染电影黑边、插图图标及对话框，并在剧情结束后回调 UI_map.ScenarioFinish。
/// </summary>
public class Scenario : MonoBehaviour
{
	private DB_Scenario script_db;

	private Language_Scenario script_scenetxt;

	public Texture2D black;

	public Texture2D txtbox1;

	public GUISkin basicSkin;

	private Texture2D[] portrait = new Texture2D[2];

	private Texture2D temp;

	private Texture2D extraimg;

	private UI_map script_uimap;

	private int cur_difficulty;

	private float[] startposX = new float[2] { -320f, 480f };

	private float[] targetposX = new float[2] { 20f, 180f };

	private float[] remainposX = new float[2] { -80f, 240f };

	private float[] currentposX = new float[2] { -320f, 480f };

	private float[] movetowardX = new float[2];

	private float temptowardX;

	private float input_delay = 0.2f;

	private float txtboxscale;

	private short pos_idx;

	private short scenecount;

	private float f_delay;

	private bool b_delay;

	private bool shake;

	private short finish;

	private bool disappear;

	private int dx = 3;

	private int language;

	private int showef = 1;

	private short extraimg_num;

	private void Awake()
	{
		script_uimap = GameObject.FindWithTag("ui").GetComponent<UI_map>();
		script_db = GetComponent<DB_Scenario>();
		script_scenetxt = GetComponent<Language_Scenario>();
		language = PlayerPrefs.GetInt("language");
	}

	/// <summary>
	/// 激活剧情面板并从第 0 条对白开始播放指定编号/难度的剧情段。
	/// </summary>
	public void SceneStart(int _difficulty)
	{
		base.gameObject.SetActive(true);
		cur_difficulty = _difficulty;
		NextScene(0);
		scenecount++;
		showef = 1;
		finish = 0;
		disappear = false;
	}

	/// <summary>
	/// 解析并应用指定序号的剧情指令，根据 showef 控制说话人立绘入场、替换、震动、对侧退场及结束状态。
	/// </summary>
	public void NextScene(short _scenenum)
	{
		targetposX[0] = 20f;
		targetposX[1] = 180f;
		pos_idx = script_db.sn[cur_difficulty, _scenenum]._pos;
		showef = script_db.sn[cur_difficulty, _scenenum]._showef;
		extraimg_num = script_db.sn[cur_difficulty, _scenenum]._extraimg;
		// extraimg_num > 1000 时表示附加提示插图资源编号，<= 1000 则作为结束回调事件码传递给 UI_map
		if (extraimg_num > 1000)
		{
			extraimg = Resources.Load("extraimg" + extraimg_num) as Texture2D;
		}
		// 对侧无立绘时将当前说话人居中偏左（X=80）展示
		if (portrait[(pos_idx + 1) % 2] == null)
		{
			targetposX[pos_idx] = 80f;
		}
		// showef 演出类型：0=直接切换说话人，1=新立绘入场/延时换人，2=说话人震动，3=对侧离场，4/5=终句标记（5 附带换图）
		if (showef >= 4)
		{
			finish = 1;
			movetowardX[pos_idx] = targetposX[pos_idx];
			movetowardX[(pos_idx + 1) % 2] = remainposX[(pos_idx + 1) % 2];
			if (showef == 5)
			{
				Delay(0.3f);
				movetowardX[pos_idx] = startposX[pos_idx];
				temp = Resources.Load(script_db.sn[cur_difficulty, _scenenum]._chaimg) as Texture2D;
				movetowardX[(pos_idx + 1) % 2] = remainposX[(pos_idx + 1) % 2];
				return;
			}
		}
		else if (showef == 3)
		{
			targetposX[pos_idx] = 80f;
			disappear = true;
			movetowardX[(pos_idx + 1) % 2] = startposX[(pos_idx + 1) % 2];
			Delay(0.5f);
		}
		else if (showef == 2)
		{
			if (movetowardX[(pos_idx + 1) % 2] == 80f)
			{
				movetowardX[(pos_idx + 1) % 2] = targetposX[(pos_idx + 1) % 2];
			}
			movetowardX[pos_idx] = targetposX[pos_idx];
			temptowardX = movetowardX[pos_idx];
			shake = true;
			Delay(0.5f);
			InvokeRepeating("ShakePos", 0.05f, 0.05f);
			movetowardX[(pos_idx + 1) % 2] = remainposX[(pos_idx + 1) % 2];
		}
		else if (showef == 1)
		{
			if (movetowardX[(pos_idx + 1) % 2] == 80f)
			{
				movetowardX[(pos_idx + 1) % 2] = targetposX[(pos_idx + 1) % 2];
			}
			if (portrait[pos_idx] != null)
			{
				Delay(0.3f);
				movetowardX[pos_idx] = startposX[pos_idx];
				temp = Resources.Load(script_db.sn[cur_difficulty, _scenenum]._chaimg) as Texture2D;
				movetowardX[(pos_idx + 1) % 2] = remainposX[(pos_idx + 1) % 2];
				return;
			}
			currentposX[pos_idx] = startposX[pos_idx];
			movetowardX[pos_idx] = targetposX[pos_idx];
			movetowardX[(pos_idx + 1) % 2] = remainposX[(pos_idx + 1) % 2];
		}
		else if (showef == 0)
		{
			movetowardX[pos_idx] = targetposX[pos_idx];
			movetowardX[(pos_idx + 1) % 2] = remainposX[(pos_idx + 1) % 2];
		}
		portrait[pos_idx] = Resources.Load(script_db.sn[cur_difficulty, _scenenum]._chaimg) as Texture2D;
	}

	/// <summary>
	/// 开启过渡延时计时器，到期后在 Update 中完成换图、清场、停震或结束回调。
	/// </summary>
	public void Delay(float _time)
	{
		b_delay = true;
		f_delay = _time;
	}

	/// <summary>
	/// 立绘受惊/强调时的水平左右抖动回调。
	/// </summary>
	private void ShakePos()
	{
		dx = -dx;
		movetowardX[pos_idx] = temptowardX + (float)dx;
	}

	/// <summary>
	/// 监听点击推进对白、处理演出延时回调并平滑插值立绘位置与对话框展开高度。
	/// </summary>
	private void Update()
	{
		if (input_delay < 0f)
		{
			bool advanceInput = Input.GetMouseButtonDown(0)
				|| Input.GetKeyDown(KeyCode.Space)
				|| Input.GetKeyDown(KeyCode.Return)
				|| Input.GetKeyDown(KeyCode.KeypadEnter)
				|| Input.GetKeyDown(KeyCode.JoystickButton0);
			if (advanceInput && finish != 2)
			{
				// finish: 0=正常对白，1=终句待确认退场，2=正在播放收尾退场动画
				if (finish == 1)
				{
					Delay(0.5f);
					finish = 2;
				}
				else
				{
					NextScene(scenecount);
					scenecount++;
					input_delay = 0.2f;
					txtboxscale = 0f;
				}
			}
		}
		else
		{
			input_delay -= Time.deltaTime;
		}
		if (b_delay)
		{
			f_delay -= Time.deltaTime;
			if (f_delay <= 0f)
			{
				b_delay = false;
				f_delay = 0f;
				movetowardX[pos_idx] = targetposX[pos_idx];
				if (finish == 2)
				{
					scenecount = 0;
					base.gameObject.SetActive(false);
					for (int i = 0; i < 2; i++)
					{
						portrait[i] = null;
					}
					script_uimap.ScenarioFinish(extraimg_num);
				}
				else if (disappear)
				{
					disappear = false;
					portrait[(pos_idx + 1) % 2] = null;
				}
				else if (shake)
				{
					shake = false;
					CancelInvoke("ShakePos");
				}
				else
				{
					portrait[pos_idx] = temp;
				}
			}
		}
		if (finish == 2)
		{
			for (short slotIndex = 0; slotIndex < 2; slotIndex++)
			{
				if (portrait[slotIndex] != null)
				{
					currentposX[slotIndex] = Mathf.MoveTowards(currentposX[slotIndex], startposX[slotIndex], Time.deltaTime * 1500f);
				}
			}
		}
		else
		{
			for (int j = 0; j < 2; j++)
			{
				currentposX[j] = Mathf.MoveTowards(currentposX[j], movetowardX[j], Time.deltaTime * 1500f);
			}
		}
		txtboxscale = Mathf.MoveTowards(txtboxscale, 64f, Time.deltaTime * 500f);
	}

	/// <summary>
	/// 绘制剧情黑边、左右立绘（非当前说话人置灰）、附加插图及底部对白框文本。
	/// </summary>
	private void OnGUI()
	{
		GUI.depth = -1;
		GUI.skin = basicSkin;
		ScreenAdapter.DrawFullScreenCinemaBars(black, 64f, 64f);
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.BeginGroup(new Rect(0f, 0f, ScreenAdapter.ReferenceWidth, ScreenAdapter.ReferenceHeight));
		try
		{
			for (short slotIndex = 0; slotIndex < 2; slotIndex++)
			{
				if (portrait[slotIndex] != null)
				{
					if (slotIndex != pos_idx)
					{
						GUI.color = Color.gray;
					}
					GUI.DrawTexture(Crypto.Rect2(currentposX[slotIndex], 0f, 300f, 300f), portrait[slotIndex]);
				}
				GUI.color = Color.white;
			}
			if (extraimg_num > 1000)
			{
				if (targetposX[pos_idx] == 80f)
				{
					GUI.DrawTexture(Crypto.Rect2(280f, 30f, 80f, 80f), extraimg);
				}
				else
				{
					GUI.DrawTexture(Crypto.Rect2(200f, 30f, 80f, 80f), extraimg);
				}
			}
			if (finish != 2)
			{
				GUI.DrawTexture(Crypto.Rect2(40f, 282f - txtboxscale * 0.5f, 400f, txtboxscale), txtbox1);
				GUI.Label(Crypto.Rect2(60f, 250f, 360f, 64f), script_scenetxt.txt_scene[language, script_db.sn[cur_difficulty, scenecount - 1]._txtidx], "txt12_0");
			}
		}
		finally
		{
			GUI.EndGroup();
		}
	}
}
