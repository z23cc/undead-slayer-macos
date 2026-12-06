using UnityEngine;

/// <summary>
/// 主角弓箭投射物组件，沿正前方匀速飞行并在高度低于地面（Y &lt; 0）时自动隐藏回池。
/// </summary>
public class Bullet_chaarrow : MonoBehaviour
{
	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Start()
	{
	}

	private void Update()
	{
		mytransform.position += 4f * base.transform.forward * Time.deltaTime;
		if (mytransform.position.y < 0f)
		{
			base.gameObject.SetActive(false);
		}
	}
}
