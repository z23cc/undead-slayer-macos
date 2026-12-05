using UnityEngine;

/// <summary>
/// 附加特效延时关闭组件，激活时播放 "uvU_rotY" 动画并在 3 秒倒计时结束后隐藏对象与停止动画。
/// </summary>
public class Delay_extraEf : MonoBehaviour
{
	private float dis_delay;

	private void Start()
	{
	}

	private void OnEnable()
	{
		base.GetComponent<Animation>().Play("uvU_rotY");
		dis_delay = 3f;
	}

	private void Update()
	{
		dis_delay -= Time.deltaTime;
		if (dis_delay <= 0f)
		{
			base.gameObject.SetActive(false);
			base.GetComponent<Animation>().Stop();
		}
	}
}
