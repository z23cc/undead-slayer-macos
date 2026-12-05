using UnityEngine;

/// <summary>
/// 界面展示用战马模型控制器：在界面预览初始化时设置战马各项展示动画的播放速度。
/// </summary>
public class Pet_horse_UI : MonoBehaviour
{
	/// <summary>设置战马奔跑、待机、嘶鸣与跳跃展示动画的播放速度。</summary>
	private void Start()
	{
		base.GetComponent<Animation>()["horse_run"].speed = 0.5f;
		base.GetComponent<Animation>()["horse_stand"].speed = 0.16f;
		base.GetComponent<Animation>()["horse_cry"].speed = 0.32f;
		base.GetComponent<Animation>()["horse_jump"].speed = 0.3f;
	}

	private void Update()
	{
	}
}
