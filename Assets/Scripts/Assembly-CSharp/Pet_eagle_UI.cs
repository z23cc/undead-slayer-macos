using UnityEngine;

/// <summary>
/// 界面展示用飞鹰模型控制器：配置滑翔与扇翅动画参数，并在界面预览中播放扇翅动画。
/// </summary>
public class Pet_eagle_UI : MonoBehaviour
{
	/// <summary>初始化飞鹰展示动画层级与播放速度，并开始播放扇翅动画。</summary>
	private void Start()
	{
		base.GetComponent<Animation>()["fly_glide"].layer = 1;
		base.GetComponent<Animation>()["fly_flap"].layer = 1;
		base.GetComponent<Animation>()["fly_glide"].speed = 0.4f;
		base.GetComponent<Animation>()["fly_flap"].speed = 0.4f;
		base.GetComponent<Animation>().Play("fly_flap");
	}

	private void Update()
	{
	}
}
