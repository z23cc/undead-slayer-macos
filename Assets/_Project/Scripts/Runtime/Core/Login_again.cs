using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 跨场景常驻返回键智能监听组件。
/// 防止全面屏侧滑返回手势直接杀进程：
/// - 商城浮层打开时逐级返回/关闭商城；
/// - 战斗场景（Stage/Stage_ride）呼出暂停菜单；
/// - 养成子界面（Forge/Status/Skill/Pet/Archive）返回世界地图；
/// - 标题页与世界地图呼出原生二次确认退出弹窗（Resources/Quit）。
/// </summary>
public class Login_again : MonoBehaviour
{
	private void Awake()
	{
		Object.DontDestroyOnLoad(base.gameObject);
	}

	private void Update()
	{
		if (KeyBindings.IsCapturing || RogueliteBoons.IsDraftOpen)
		{
			return;
		}
		if (!Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.JoystickButton7))
		{
			return;
		}
		// 若退出确认弹窗已打开，交由 QuitGUI 自身关闭，避免重复实例化
		if (GameObject.Find("Quit(Clone)") != null)
		{
			return;
		}
		// 若商城浮层已打开，优先由商城逐级返回或关闭
		GameObject cashShopObj = GameObject.Find("CashShop(Clone)");
		if (cashShopObj != null)
		{
			UI_cashshop cashShop = cashShopObj.GetComponent<UI_cashshop>();
			if (cashShop != null)
			{
				cashShop.HandleBackKey();
			}
			return;
		}

		string sceneName = SceneManager.GetActiveScene().name;
		if (sceneName == "Stage" || sceneName == "Stage_ride")
		{
			GameObject uiObj = GameObject.FindWithTag("ui");
			if (uiObj != null)
			{
				UI_Ingame ingame = uiObj.GetComponent<UI_Ingame>();
				if (ingame != null)
				{
					if (Time.timeScale != 0f)
					{
						ingame.PauseOn();
					}
					else if (ingame.ui_ingame_gui != null && ingame.ui_ingame_gui.gameObject.activeSelf)
					{
						UI_Ingame_GUI ingameGui = ingame.ui_ingame_gui.GetComponent<UI_Ingame_GUI>();
						if (ingameGui != null)
						{
							ingameGui.HandleEscapeKey();
						}
					}
				}
			}
			return;
		}
		if (sceneName == "Forge" || sceneName == "Status" || sceneName == "Skill" || sceneName == "Pet" || sceneName == "Archive")
		{
			Time.timeScale = 1f;
			SceneManager.LoadScene("Map");
			return;
		}
		if ((sceneName == "Intro" || sceneName == "Map") && Time.timeScale != 0f)
		{
			if (sceneName == "Map")
			{
				UI_map mapUi = Object.FindAnyObjectByType<UI_map>();
				if (mapUi != null && mapUi.TryDismissBossRushModal())
				{
					return;
				}
			}
			GameObject quitPrefab = Resources.Load("Quit") as GameObject;
			if (quitPrefab != null)
			{
				Object.Instantiate(quitPrefab, Vector3.zero, Quaternion.identity);
			}
		}
	}
}
