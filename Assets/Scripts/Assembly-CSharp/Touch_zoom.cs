using UnityEngine;

/// <summary>
/// 大地图双指捏合缩放手势检测组件，检测双指滑动距离变化后通知 UI_map 执行缩放。
/// </summary>
public class Touch_zoom : MonoBehaviour
{
	private bool iszoom;

	private UI_map script_ui;

	private void Start()
	{
		script_ui = GetComponent<UI_map>();
	}

	/// <summary>
	/// 轮询双指触控阶段，移动距离差超过阈值时触发大地图缩放。
	/// </summary>
	private void Update()
	{
		float initialPinchDistance = 0f;
		float currentPinchDistance = 0f;
		if (iszoom || Input.touchCount != 2)
		{
			return;
		}
		if (Input.GetTouch(1).phase == TouchPhase.Began)
		{
			initialPinchDistance = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
		}
		else if (Input.GetTouch(0).phase == TouchPhase.Ended || Input.GetTouch(1).phase == TouchPhase.Ended)
		{
			iszoom = false;
		}
		else if (Input.GetTouch(0).phase == TouchPhase.Moved || Input.GetTouch(1).phase == TouchPhase.Moved)
		{
			currentPinchDistance = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
			// 双指距离变化超过 1 像素阈值时触发缩放回调
			if (Mathf.Abs(currentPinchDistance - initialPinchDistance) > 1f)
			{
				iszoom = true;
				script_ui.Zoom_finger(true, Vector3.one);
			}
		}
	}
}
