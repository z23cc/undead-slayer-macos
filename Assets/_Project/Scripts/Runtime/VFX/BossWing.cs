using UnityEngine;

/// <summary>
/// Boss 翅膀动画速率初始化组件，启动时将飞行与攻击翅膀动画播放速率统一调整为 0.24 倍。
/// </summary>
public class BossWing : MonoBehaviour
{
	private void Start()
	{
		base.GetComponent<Animation>()["wing_fly"].speed = 0.24f;
		base.GetComponent<Animation>()["wing_attack"].speed = 0.24f;
	}
}
