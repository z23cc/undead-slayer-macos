using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 结局过渡场景触发组件，进入场景后立即跳转至 "Story" 场景播放通关剧情。
/// </summary>
public class Ending : MonoBehaviour
{
	private void Start()
	{
		SceneManager.LoadScene("Story");
	}
}
