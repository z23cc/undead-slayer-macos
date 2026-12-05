using UnityEngine;

/// <summary>
/// 调试期帧率显示占位组件，运行启动时立即禁用自身脚本更新。
/// </summary>
public class FPS : MonoBehaviour
{
	public float updateInterval = 0.5f;

	private void Start()
	{
		base.enabled = false;
	}
}
